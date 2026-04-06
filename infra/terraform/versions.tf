terraform {
  required_version = ">= 1.7.0"
  required_providers {
    azurerm = { source = "hashicorp/azurerm", version = "~> 3.100" }
    azuread = { source = "hashicorp/azuread", version = "~> 2.47" }
    random  = { source = "hashicorp/random", version = "~> 3.6" }
  }
  backend "azurerm" {
    # Configured via -backend-config during init:
    #   -backend-config="resource_group_name=rg-tfstate"
    #   -backend-config="storage_account_name=stpfptfstate"
    #   -backend-config="container_name=tfstate"
    #   -backend-config="key=petfoodpricing.tfstate"
  }
}

provider "azurerm" {
  features {
    key_vault {
      purge_soft_delete_on_destroy    = false
      recover_soft_deleted_key_vaults = true
    }
    resource_group {
      prevent_deletion_if_contains_resources = false
    }
  }
}

provider "azuread" {}
