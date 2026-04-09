using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Client.Services;

public class PricingService(ApiServiceBase api) : IPricingService
{
    public Task<List<PricingRecordDto>> GetPricingRecordsAsync(
        int? formulaId = null, int? customerId = null,
        string? type = null, string? status = null,
        int page = 1, int pageSize = 50)
    {
        var qs = BuildQuery(
            ("formulaId", formulaId?.ToString()),
            ("customerId", customerId?.ToString()),
            ("type", type),
            ("status", status),
            ("page", page.ToString()),
            ("pageSize", pageSize.ToString()));
        return api.GetAsync<List<PricingRecordDto>>($"api/pricing-records{qs}") ?? Task.FromResult(new List<PricingRecordDto>());
    }

    public Task<PricingRecordDto?> GetPricingRecordAsync(int id) =>
        api.GetAsync<PricingRecordDto>($"api/pricing-records/{id}");

    public Task<PricingRecordDto?> GetActivePricingAsync(int formulaId) =>
        api.GetAsync<PricingRecordDto>($"api/pricing-records/active/{formulaId}");

    public Task<PricingRecordDto?> CreateDraftAsync(PricingRecordDto dto) =>
        api.PostAsync<PricingRecordDto, PricingRecordDto>("api/pricing-records", dto);

    public Task<bool> UpdateDraftAsync(int id, PricingRecordDto dto) =>
        api.PutAsync($"api/pricing-records/{id}", dto);

    public Task<bool> PublishAsync(int id) =>
        api.PostAsync($"api/pricing-records/{id}/publish");

    public Task<PricingRecordDto?> CloneAsync(int id) =>
        api.PostAsync<object, PricingRecordDto>($"api/pricing-records/{id}/clone", new { });

    public Task<bool> DeleteDraftAsync(int id) =>
        api.DeleteAsync($"api/pricing-records/{id}");

    public Task<PricingCalculationResultDto?> CalculateAsync(PricingCalculationRequestDto request) =>
        api.PostAsync<PricingCalculationRequestDto, PricingCalculationResultDto>("api/pricing-records/calculate", request);

    private static string BuildQuery(params (string key, string? value)[] pairs)
    {
        var parts = pairs.Where(p => p.value != null).Select(p => $"{p.key}={Uri.EscapeDataString(p.value!)}");
        var qs = string.Join("&", parts);
        return qs.Length > 0 ? "?" + qs : "";
    }
}

public interface IPricingService
{
    Task<List<PricingRecordDto>> GetPricingRecordsAsync(int? formulaId = null, int? customerId = null, string? type = null, string? status = null, int page = 1, int pageSize = 50);
    Task<PricingRecordDto?> GetPricingRecordAsync(int id);
    Task<PricingRecordDto?> GetActivePricingAsync(int formulaId);
    Task<PricingRecordDto?> CreateDraftAsync(PricingRecordDto dto);
    Task<bool> UpdateDraftAsync(int id, PricingRecordDto dto);
    Task<bool> PublishAsync(int id);
    Task<PricingRecordDto?> CloneAsync(int id);
    Task<bool> DeleteDraftAsync(int id);
    Task<PricingCalculationResultDto?> CalculateAsync(PricingCalculationRequestDto request);
}
