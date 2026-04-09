# ---------------------------------------------------------------------------
# outputs.tf
# ---------------------------------------------------------------------------

output "api_url" {
  description = "HTTPS URL of the API Container App."
  value       = "https://${azurerm_container_app.api.ingress[0].fqdn}"
}

output "client_url" {
  description = "HTTPS URL of the Blazor WASM client Container App."
  value       = "https://${azurerm_container_app.client.ingress[0].fqdn}"
}

output "acr_login_server" {
  description = "Azure Container Registry login server (used in docker push commands)."
  value       = azurerm_container_registry.main.login_server
}

output "acr_name" {
  description = "Azure Container Registry resource name."
  value       = azurerm_container_registry.main.name
}

output "sql_server_fqdn" {
  description = "Fully qualified domain name of the Azure SQL Server."
  value       = azurerm_mssql_server.main.fully_qualified_domain_name
}

output "sql_database_name" {
  description = "Name of the Azure SQL Database."
  value       = azurerm_mssql_database.main.name
}

output "app_insights_connection_string" {
  description = "Application Insights connection string. Used by the API at runtime via Key Vault."
  value       = azurerm_application_insights.main.connection_string
  sensitive   = true
}

output "app_insights_instrumentation_key" {
  description = "Application Insights instrumentation key (legacy; prefer connection_string)."
  value       = azurerm_application_insights.main.instrumentation_key
  sensitive   = true
}

output "key_vault_uri" {
  description = "URI of the Azure Key Vault."
  value       = azurerm_key_vault.main.vault_uri
}

output "key_vault_name" {
  description = "Name of the Azure Key Vault."
  value       = azurerm_key_vault.main.name
}

output "log_analytics_workspace_id" {
  description = "Resource ID of the Log Analytics Workspace."
  value       = azurerm_log_analytics_workspace.main.id
}

output "container_app_environment_id" {
  description = "Resource ID of the Container App Environment."
  value       = azurerm_container_app_environment.main.id
}

output "managed_identity_client_id" {
  description = "Client ID of the user-assigned managed identity used by Container Apps."
  value       = azurerm_user_assigned_identity.container_apps.client_id
}

output "storage_account_name" {
  description = "Name of the Storage Account used for customer logos."
  value       = azurerm_storage_account.logos.name
}

output "logos_container_url" {
  description = "URL of the customer-logos blob container."
  value       = "${azurerm_storage_account.logos.primary_blob_endpoint}${local.storage_container}"
}
