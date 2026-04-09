using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Client.Services;

public class PackageFormatService(ApiServiceBase api) : IPackageFormatService
{
    public Task<List<PackageFormatDto>> GetPackageFormatsAsync(bool? isActive = null)
    {
        var qs = isActive.HasValue ? $"?isActive={isActive}" : "";
        return api.GetAsync<List<PackageFormatDto>>($"api/packageformats{qs}") ?? Task.FromResult(new List<PackageFormatDto>());
    }

    public Task<PackageFormatDto?> GetPackageFormatAsync(int id) => api.GetAsync<PackageFormatDto>($"api/packageformats/{id}");

    public Task<PackageFormatDto?> CreatePackageFormatAsync(PackageFormatDto dto) =>
        api.PostAsync<PackageFormatDto, PackageFormatDto>("api/packageformats", dto);

    public Task<bool> UpdatePackageFormatAsync(int id, PackageFormatDto dto) =>
        api.PutAsync($"api/packageformats/{id}", dto);

    public Task<bool> DeletePackageFormatAsync(int id) => api.DeleteAsync($"api/packageformats/{id}");
}

public interface IPackageFormatService
{
    Task<List<PackageFormatDto>> GetPackageFormatsAsync(bool? isActive = null);
    Task<PackageFormatDto?> GetPackageFormatAsync(int id);
    Task<PackageFormatDto?> CreatePackageFormatAsync(PackageFormatDto dto);
    Task<bool> UpdatePackageFormatAsync(int id, PackageFormatDto dto);
    Task<bool> DeletePackageFormatAsync(int id);
}
