# ---------------------------------------------------------------------------
# locals.tf — centralised naming, tagging, and derived values
# ---------------------------------------------------------------------------

locals {
  # -------------------------------------------------------------------------
  # Environment abbreviations used in storage account names (24-char limit)
  # -------------------------------------------------------------------------
  env_short = {
    dev     = "dev"
    staging = "stg"
    prod    = "prd"
  }

  env_abbr = local.env_short[var.environment]

  # -------------------------------------------------------------------------
  # Resource names
  # -------------------------------------------------------------------------

  # Shared resources (created once, not per-environment)
  rg_shared_name       = "rg-${var.project_name}-shared"
  log_analytics_name   = "log-${var.project_name}"
  app_insights_name    = "appi-${var.project_name}"
  key_vault_name       = "kv-${var.project_name}"
  sql_server_name      = "sql-${var.project_name}"
  sql_database_name    = "sqldb-${var.project_name}-${var.environment}"

  # Per-environment resources
  rg_env_name          = "rg-${var.project_name}-${var.environment}"
  # Storage account names: lowercase alphanumeric, max 24 chars
  storage_account_name = "st${var.project_name}${local.env_abbr}"
  storage_container    = "customer-logos"
  cae_name             = "cae-${var.project_name}-${var.environment}"
  ca_api_name          = "ca-${var.project_name}-api-${var.environment}"
  ca_client_name       = "ca-${var.project_name}-client-${var.environment}"

  # -------------------------------------------------------------------------
  # Tags — merged across default + caller-supplied
  # -------------------------------------------------------------------------
  default_tags = {
    project     = var.project_name
    environment = var.environment
    managed_by  = "terraform"
  }

  all_tags = merge(local.default_tags, var.tags)

  # -------------------------------------------------------------------------
  # Container image references (ACR)
  # -------------------------------------------------------------------------
  api_image    = "${azurerm_container_registry.main.login_server}/${var.project_name}-api:${var.container_image_tag}"
  client_image = "${azurerm_container_registry.main.login_server}/${var.project_name}-client:${var.container_image_tag}"
}
