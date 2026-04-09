using Microsoft.AspNetCore.Components.Forms;
using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Client.Services;

public class CustomerService : ApiServiceBase
{
    public CustomerService(HttpClient http) : base(http) { }

    public async Task<List<CustomerDto>> GetCustomersAsync(string? nameFilter = null, bool? isActive = null)
    {
        var qs = BuildQueryString(new Dictionary<string, string?>
        {
            ["nameFilter"] = nameFilter,
            ["isActive"] = isActive?.ToString()
        });
        return await GetListAsync<CustomerDto>($"api/customers{qs}");
    }

    public async Task<CustomerDto?> GetCustomerAsync(int id)
        => await GetAsync<CustomerDto>($"api/customers/{id}");

    public async Task<CustomerDto?> CreateCustomerAsync(CustomerDto dto)
        => await PostAsync<CustomerDto>("api/customers", dto);

    public async Task<bool> UpdateCustomerAsync(int id, CustomerDto dto)
        => await PutAsync($"api/customers/{id}", dto);

    public async Task<bool> DeleteCustomerAsync(int id)
        => await DeleteAsync($"api/customers/{id}");

    public async Task<string?> UploadLogoAsync(int id, IBrowserFile file)
    {
        using var content = new MultipartFormDataContent();
        var stream = file.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024);
        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
        content.Add(fileContent, "file", file.Name);

        var result = await PostMultipartAsync<LogoUploadResultDto>($"api/customers/{id}/logo", content);
        return result?.LogoUrl;
    }

    public async Task<bool> DeleteLogoAsync(int id)
        => await DeleteAsync($"api/customers/{id}/logo");
}

// Local DTO for logo upload response
file record LogoUploadResultDto(string? LogoUrl);
