using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Client.Services;

public class ConstantsService(ApiServiceBase api) : IConstantsService
{
    public Task<List<AppConstantDto>> GetConstantsAsync(string? category = null)
    {
        var qs = !string.IsNullOrEmpty(category) ? $"?category={Uri.EscapeDataString(category)}" : "";
        return api.GetAsync<List<AppConstantDto>>($"api/constants{qs}") ?? Task.FromResult(new List<AppConstantDto>());
    }

    public Task<bool> UpdateConstantAsync(int id, AppConstantDto dto) =>
        api.PutAsync($"api/constants/{id}", dto);
}

public interface IConstantsService
{
    Task<List<AppConstantDto>> GetConstantsAsync(string? category = null);
    Task<bool> UpdateConstantAsync(int id, AppConstantDto dto);
}
