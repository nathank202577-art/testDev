using System.Net.Http.Json;
using System.Net;

namespace PetFoodPricing.Client.Services;

public abstract class ApiServiceBase
{
    protected readonly HttpClient Http;

    protected ApiServiceBase(HttpClient http)
    {
        Http = http;
    }

    protected async Task<List<T>> GetListAsync<T>(string url)
    {
        try
        {
            var result = await Http.GetFromJsonAsync<List<T>>(url);
            return result ?? [];
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"GET {url} failed: {ex.Message}");
            return [];
        }
    }

    protected async Task<T?> GetAsync<T>(string url)
    {
        try
        {
            var response = await Http.GetAsync(url);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return default;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"GET {url} failed: {ex.Message}");
            return default;
        }
    }

    protected async Task<T?> PostAsync<T>(string url, object body)
    {
        try
        {
            var response = await Http.PostAsJsonAsync(url, body);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"POST {url} failed: {ex.Message}");
            return default;
        }
    }

    protected async Task<bool> PutAsync(string url, object body)
    {
        try
        {
            var response = await Http.PutAsJsonAsync(url, body);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"PUT {url} failed: {ex.Message}");
            return false;
        }
    }

    protected async Task<T?> PutAsync<T>(string url, object body)
    {
        try
        {
            var response = await Http.PutAsJsonAsync(url, body);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"PUT {url} failed: {ex.Message}");
            return default;
        }
    }

    protected async Task<bool> DeleteAsync(string url)
    {
        try
        {
            var response = await Http.DeleteAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"DELETE {url} failed: {ex.Message}");
            return false;
        }
    }

    protected async Task<T?> PostMultipartAsync<T>(string url, MultipartFormDataContent content)
    {
        try
        {
            var response = await Http.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"POST multipart {url} failed: {ex.Message}");
            return default;
        }
    }

    protected string BuildQueryString(Dictionary<string, string?> parameters)
    {
        var parts = parameters
            .Where(kvp => kvp.Value is not null)
            .Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value!)}");
        var qs = string.Join("&", parts);
        return string.IsNullOrEmpty(qs) ? "" : $"?{qs}";
    }
}
