# ---------------------------------------------------------------------------
# environment.tf — per-environment resources
# ---------------------------------------------------------------------------

# ---------------------------------------------------------------------------
# Environment Resource Group
# ---------------------------------------------------------------------------

resource "azurerm_resource_group" "env" {
  name     = local.rg_env_name
  location = var.location
  tags     = local.all_tags
}

# ---------------------------------------------------------------------------
# Storage Account — customer logos
# ---------------------------------------------------------------------------

# Storage account names: lowercase alphanumeric, globally unique, max 24 chars
resource "azurerm_storage_account" "logos" {
  name                     = "${local.storage_account_name}${random_id.suffix.hex}"
  resource_group_name      = azurerm_resource_group.env.name
  location                 = azurerm_resource_group.env.location
  account_tier             = "Standard"
  account_replication_type = "LRS"

  # Allow anonymous blob reads so the client can display logos by URL.
  # Tighten to "Disabled" + SAS tokens if stricter security is needed.
  allow_nested_items_to_be_public = true

  blob_properties {
    cors_rule {
      allowed_headers    = ["*"]
      allowed_methods    = ["GET", "HEAD"]
      allowed_origins    = var.allowed_origins
      exposed_headers    = ["*"]
      max_age_in_seconds = 3600
    }
  }

  tags = local.all_tags
}

resource "azurerm_storage_container" "logos" {
  name                  = local.storage_container
  storage_account_name  = azurerm_storage_account.logos.name
  container_access_type = "blob"
}

# ---------------------------------------------------------------------------
# Key Vault Secrets (written after storage + SQL are known)
# ---------------------------------------------------------------------------

resource "azurerm_key_vault_secret" "sql_connection_string" {
  name = "ConnectionStrings--DefaultConnection"
  value = join("", [
    "Server=tcp:${azurerm_mssql_server.main.fully_qualified_domain_name},1433;",
    "Initial Catalog=${azurerm_mssql_database.main.name};",
    "Persist Security Info=False;",
    "User ID=${var.sql_admin_login};",
    "Password=${var.sql_admin_password};",
    "MultipleActiveResultSets=False;",
    "Encrypt=True;",
    "TrustServerCertificate=False;",
    "Connection Timeout=30;"
  ])
  key_vault_id = azurerm_key_vault.main.id
  content_type = "text/plain"
  tags         = local.all_tags

  depends_on = [azurerm_role_assignment.kv_terraform_secrets_officer]
}

resource "azurerm_key_vault_secret" "blob_connection_string" {
  name         = "BlobStorage--ConnectionString"
  value        = azurerm_storage_account.logos.primary_connection_string
  key_vault_id = azurerm_key_vault.main.id
  content_type = "text/plain"
  tags         = local.all_tags

  depends_on = [azurerm_role_assignment.kv_terraform_secrets_officer]
}

resource "azurerm_key_vault_secret" "app_insights_connection_string" {
  name         = "ApplicationInsights--ConnectionString"
  value        = azurerm_application_insights.main.connection_string
  key_vault_id = azurerm_key_vault.main.id
  content_type = "text/plain"
  tags         = local.all_tags

  depends_on = [azurerm_role_assignment.kv_terraform_secrets_officer]
}

# ---------------------------------------------------------------------------
# User-Assigned Managed Identity for Container Apps
# (allows Key Vault secret retrieval without storing credentials)
# ---------------------------------------------------------------------------

resource "azurerm_user_assigned_identity" "container_apps" {
  name                = "id-${var.project_name}-${var.environment}"
  resource_group_name = azurerm_resource_group.env.name
  location            = azurerm_resource_group.env.location
  tags                = local.all_tags
}

resource "azurerm_role_assignment" "ca_kv_secrets_user" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_user_assigned_identity.container_apps.principal_id
}

resource "azurerm_role_assignment" "ca_acr_pull" {
  scope                = azurerm_container_registry.main.id
  role_definition_name = "AcrPull"
  principal_id         = azurerm_user_assigned_identity.container_apps.principal_id
}

# ---------------------------------------------------------------------------
# Container App Environment
# ---------------------------------------------------------------------------

resource "azurerm_container_app_environment" "main" {
  name                       = local.cae_name
  resource_group_name        = azurerm_resource_group.env.name
  location                   = azurerm_resource_group.env.location
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  zone_redundancy_enabled    = var.enable_zone_redundancy
  tags                       = local.all_tags
}

# ---------------------------------------------------------------------------
# Container App — API (ASP.NET Core)
# ---------------------------------------------------------------------------

resource "azurerm_container_app" "api" {
  name                         = local.ca_api_name
  resource_group_name          = azurerm_resource_group.env.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  tags                         = local.all_tags

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.container_apps.id]
  }

  # ACR credentials pulled via the managed identity
  registry {
    server   = azurerm_container_registry.main.login_server
    identity = azurerm_user_assigned_identity.container_apps.id
  }

  ingress {
    external_enabled = true
    target_port      = 8080
    transport        = "http"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 1
    max_replicas = 5

    container {
      name   = "api"
      image  = local.api_image
      cpu    = var.container_cpu
      memory = var.container_memory

      # ---------------------------------------------------------------------------
      # Environment variables — sensitive values fetched from Key Vault at runtime.
      # The secretRef value must match a secret block name below.
      # ---------------------------------------------------------------------------

      env {
        name  = "ASPNETCORE_ENVIRONMENT"
        value = var.environment == "prod" ? "Production" : title(var.environment)
      }

      env {
        name  = "AzureAd__TenantId"
        value = var.entra_tenant_id
      }

      env {
        name  = "AzureAd__ClientId"
        value = var.entra_client_id
      }

      env {
        name  = "AllowedOrigins__0"
        value = length(var.allowed_origins) > 0 ? var.allowed_origins[0] : ""
      }

      env {
        name        = "ConnectionStrings__DefaultConnection"
        secret_name = "sql-connection-string"
      }

      env {
        name        = "BlobStorage__ConnectionString"
        secret_name = "blob-connection-string"
      }

      env {
        name        = "APPLICATIONINSIGHTS_CONNECTION_STRING"
        secret_name = "appinsights-connection-string"
      }
    }

    # HTTP concurrency-based autoscale rule
    http_scale_rule {
      name                = "http-scaler"
      concurrent_requests = "50"
    }
  }

  # Secrets reference Key Vault via the managed identity.
  # Container Apps retrieves the current secret value on each revision activation.
  secret {
    name                = "sql-connection-string"
    key_vault_secret_id = azurerm_key_vault_secret.sql_connection_string.versionless_id
    identity            = azurerm_user_assigned_identity.container_apps.id
  }

  secret {
    name                = "blob-connection-string"
    key_vault_secret_id = azurerm_key_vault_secret.blob_connection_string.versionless_id
    identity            = azurerm_user_assigned_identity.container_apps.id
  }

  secret {
    name                = "appinsights-connection-string"
    key_vault_secret_id = azurerm_key_vault_secret.app_insights_connection_string.versionless_id
    identity            = azurerm_user_assigned_identity.container_apps.id
  }

  depends_on = [
    azurerm_role_assignment.ca_kv_secrets_user,
    azurerm_role_assignment.ca_acr_pull,
  ]
}

# ---------------------------------------------------------------------------
# Container App — Client (Blazor WASM via nginx)
# ---------------------------------------------------------------------------

resource "azurerm_container_app" "client" {
  name                         = local.ca_client_name
  resource_group_name          = azurerm_resource_group.env.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  tags                         = local.all_tags

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.container_apps.id]
  }

  registry {
    server   = azurerm_container_registry.main.login_server
    identity = azurerm_user_assigned_identity.container_apps.id
  }

  ingress {
    external_enabled = true
    target_port      = 80
    transport        = "http"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = 1
    max_replicas = 3

    container {
      name   = "client"
      image  = local.client_image
      cpu    = var.container_cpu
      memory = var.container_memory

      env {
        name  = "API_BASE_URL"
        value = "https://${azurerm_container_app.api.ingress[0].fqdn}"
      }

      env {
        name  = "AzureAd__TenantId"
        value = var.entra_tenant_id
      }

      env {
        name  = "AzureAd__ClientId"
        value = var.entra_client_id_web
      }
    }

    http_scale_rule {
      name                = "http-scaler"
      concurrent_requests = "100"
    }
  }

  depends_on = [
    azurerm_role_assignment.ca_acr_pull,
    azurerm_container_app.api,
  ]
}
