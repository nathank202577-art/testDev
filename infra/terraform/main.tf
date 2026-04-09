# ---------------------------------------------------------------------------
# main.tf — shared resources created once across all environments
# ---------------------------------------------------------------------------

# Random suffix for globally-unique resource names
resource "random_id" "suffix" {
  byte_length = 4
}

# ---------------------------------------------------------------------------
# Shared Resource Group
# ---------------------------------------------------------------------------

resource "azurerm_resource_group" "shared" {
  name     = local.rg_shared_name
  location = var.location
  tags     = local.all_tags
}

# ---------------------------------------------------------------------------
# Observability — Log Analytics + Application Insights
# ---------------------------------------------------------------------------

resource "azurerm_log_analytics_workspace" "main" {
  name                = local.log_analytics_name
  resource_group_name = azurerm_resource_group.shared.name
  location            = azurerm_resource_group.shared.location
  sku                 = "PerGB2018"
  retention_in_days   = 30
  tags                = local.all_tags
}

resource "azurerm_application_insights" "main" {
  name                = local.app_insights_name
  resource_group_name = azurerm_resource_group.shared.name
  location            = azurerm_resource_group.shared.location
  workspace_id        = azurerm_log_analytics_workspace.main.id
  application_type    = "web"
  tags                = local.all_tags
}

# ---------------------------------------------------------------------------
# Azure Container Registry
# ---------------------------------------------------------------------------

resource "azurerm_container_registry" "main" {
  # Name: globally unique, lowercase alphanumeric only
  name                = "cr${var.project_name}${random_id.suffix.hex}"
  resource_group_name = azurerm_resource_group.shared.name
  location            = azurerm_resource_group.shared.location
  sku                 = "Basic"
  admin_enabled       = true
  tags                = local.all_tags
}

# ---------------------------------------------------------------------------
# Azure Key Vault
# ---------------------------------------------------------------------------

data "azurerm_client_config" "current" {}

resource "azurerm_key_vault" "main" {
  # Name: 3-24 chars, alphanumeric + hyphens
  name                        = "${local.key_vault_name}-${random_id.suffix.hex}"
  resource_group_name         = azurerm_resource_group.shared.name
  location                    = azurerm_resource_group.shared.location
  tenant_id                   = data.azurerm_client_config.current.tenant_id
  sku_name                    = "standard"
  enable_rbac_authorization   = true
  soft_delete_retention_days  = 7
  purge_protection_enabled    = false
  tags                        = local.all_tags
}

# Grant the current Terraform principal Key Vault Secrets Officer so it can
# write secrets during apply.
resource "azurerm_role_assignment" "kv_terraform_secrets_officer" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.current.object_id
}

# ---------------------------------------------------------------------------
# Azure SQL Server
# ---------------------------------------------------------------------------

# Look up the AAD group that will be the SQL AAD admin (must already exist)
data "azuread_group" "sql_admins" {
  display_name     = "sql-admins-${var.project_name}"
  security_enabled = true
}

resource "azurerm_mssql_server" "main" {
  name                         = local.sql_server_name
  resource_group_name          = azurerm_resource_group.shared.name
  location                     = azurerm_resource_group.shared.location
  version                      = "12.0"
  administrator_login          = var.sql_admin_login
  administrator_login_password = var.sql_admin_password
  minimum_tls_version          = "1.2"
  tags                         = local.all_tags

  azuread_administrator {
    login_username              = data.azuread_group.sql_admins.display_name
    object_id                   = data.azuread_group.sql_admins.object_id
    azuread_authentication_only = false
  }
}

# ---------------------------------------------------------------------------
# Azure SQL Database
# ---------------------------------------------------------------------------

resource "azurerm_mssql_database" "main" {
  name      = local.sql_database_name
  server_id = azurerm_mssql_server.main.id
  sku_name  = var.sql_sku
  tags      = local.all_tags

  lifecycle {
    prevent_destroy = false
  }
}

# Allow all Azure-internal IPs (0.0.0.0–0.0.0.0) — required for Container
# Apps and other PaaS services that do not use private endpoints.
resource "azurerm_mssql_firewall_rule" "azure_services" {
  name             = "AllowAzureServices"
  server_id        = azurerm_mssql_server.main.id
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}
