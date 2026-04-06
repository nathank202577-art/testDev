variable "project_name" {
  description = "Short project identifier used in resource naming. Must be lowercase alphanumeric."
  type        = string
  default     = "petfoodpricing"

  validation {
    condition     = can(regex("^[a-z0-9]+$", var.project_name))
    error_message = "project_name must be lowercase alphanumeric characters only."
  }
}

variable "environment" {
  description = "Deployment environment. Controls naming and certain behaviours."
  type        = string

  validation {
    condition     = contains(["dev", "staging", "prod"], var.environment)
    error_message = "environment must be one of: dev, staging, prod."
  }
}

variable "location" {
  description = "Azure region for all resources."
  type        = string
  default     = "eastus2"
}

variable "tags" {
  description = "Additional tags applied to every resource. Merged with default tags from locals."
  type        = map(string)
  default     = {}
}

# ---------------------------------------------------------------------------
# SQL Server
# ---------------------------------------------------------------------------

variable "sql_admin_login" {
  description = "SQL Server administrator login name."
  type        = string
}

variable "sql_admin_password" {
  description = "SQL Server administrator password. Treat as secret; supply via pipeline variable."
  type        = string
  sensitive   = true
}

variable "sql_sku" {
  description = "Azure SQL Database SKU name."
  type        = string
  default     = "S1"
}

# ---------------------------------------------------------------------------
# Microsoft Entra ID
# ---------------------------------------------------------------------------

variable "entra_tenant_id" {
  description = "Azure AD / Entra tenant ID."
  type        = string
}

variable "entra_client_id" {
  description = "App Registration client ID for the ASP.NET Core API."
  type        = string
}

variable "entra_client_id_web" {
  description = "App Registration client ID for the Blazor WASM front-end."
  type        = string
}

# ---------------------------------------------------------------------------
# Networking / CORS
# ---------------------------------------------------------------------------

variable "allowed_origins" {
  description = "List of allowed CORS origins (e.g. the client Container App URL)."
  type        = list(string)
}

# ---------------------------------------------------------------------------
# Container Apps
# ---------------------------------------------------------------------------

variable "container_image_tag" {
  description = "Docker image tag to deploy. Defaults to 'latest'; pipelines override with Build ID."
  type        = string
  default     = "latest"
}

variable "container_cpu" {
  description = "vCPU allocation per container replica."
  type        = number
  default     = 0.5
}

variable "container_memory" {
  description = "Memory allocation per container replica (e.g. '1.0Gi')."
  type        = string
  default     = "1.0Gi"
}

# ---------------------------------------------------------------------------
# High Availability
# ---------------------------------------------------------------------------

variable "enable_zone_redundancy" {
  description = "Enable zone-redundancy on the Container App Environment. Recommended for prod."
  type        = bool
  default     = false
}
