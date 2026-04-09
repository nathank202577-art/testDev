using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Client.Services;

public class SkuService(ApiServiceBase api) : ISkuService
{
    public Task<List<SkuDto>> GetSkusAsync(int? formulaId = null, int? customerId = null, bool? isActive = null)
    {
        var qs = BuildQuery(("formulaId", formulaId?.ToString()), ("customerId", customerId?.ToString()), ("isActive", isActive?.ToString()));
        return api.GetAsync<List<SkuDto>>($"api/skus{qs}") ?? Task.FromResult(new List<SkuDto>());
    }

    public Task<SkuDto?> GetSkuAsync(int id) => api.GetAsync<SkuDto>($"api/skus/{id}");

    public Task<SkuDto?> CreateSkuAsync(SkuDto dto) => api.PostAsync<SkuDto, SkuDto>("api/skus", dto);

    public Task<bool> UpdateSkuAsync(int id, SkuDto dto) => api.PutAsync($"api/skus/{id}", dto);

    public Task<bool> DeleteSkuAsync(int id) => api.DeleteAsync($"api/skus/{id}");

    private static string BuildQuery(params (string key, string? value)[] pairs)
    {
        var parts = pairs.Where(p => p.value != null).Select(p => $"{p.key}={Uri.EscapeDataString(p.value!)}");
        var qs = string.Join("&", parts);
        return qs.Length > 0 ? "?" + qs : "";
    }
}

public interface ISkuService
{
    Task<List<SkuDto>> GetSkusAsync(int? formulaId = null, int? customerId = null, bool? isActive = null);
    Task<SkuDto?> GetSkuAsync(int id);
    Task<SkuDto?> CreateSkuAsync(SkuDto dto);
    Task<bool> UpdateSkuAsync(int id, SkuDto dto);
    Task<bool> DeleteSkuAsync(int id);
}
