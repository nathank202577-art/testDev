using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Client.Services;

public class FormulaService : ApiServiceBase
{
    public FormulaService(HttpClient http) : base(http) { }

    public async Task<List<FormulaDto>> GetFormulasAsync(int? customerId = null, bool? isActive = null)
    {
        var qs = BuildQueryString(new Dictionary<string, string?>
        {
            ["customerId"] = customerId?.ToString(),
            ["isActive"] = isActive?.ToString()
        });
        return await GetListAsync<FormulaDto>($"api/formulas{qs}");
    }

    public async Task<FormulaDto?> GetFormulaAsync(int id)
        => await GetAsync<FormulaDto>($"api/formulas/{id}");

    public async Task<FormulaDto?> CreateFormulaAsync(FormulaDto dto)
        => await PostAsync<FormulaDto>("api/formulas", dto);

    public async Task<bool> UpdateFormulaAsync(int id, FormulaDto dto)
        => await PutAsync($"api/formulas/{id}", dto);

    public async Task<bool> DeleteFormulaAsync(int id)
        => await DeleteAsync($"api/formulas/{id}");
}
