using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PetFoodPricing.Client;
using PetFoodPricing.Client.Services;
using Blazored.Toast;
using Blazored.Modal;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configure MSAL authentication
builder.Services.AddMsalAuthentication(options =>
{
    builder.Configuration.Bind("AzureAd", options.ProviderOptions.Authentication);
    var scopes = builder.Configuration.GetSection("ApiScopes").Get<string[]>();
    if (scopes is not null)
    {
        foreach (var scope in scopes)
        {
            options.ProviderOptions.DefaultAccessTokenScopes.Add(scope);
        }
    }
});

// Configure authorized HttpClient
var serverUrl = builder.Configuration["ServerUrl"] ?? "https://localhost:7001";
builder.Services.AddHttpClient("PetFoodPricing.ServerAPI", client =>
    client.BaseAddress = new Uri(serverUrl))
    .AddHttpMessageHandler<BaseAddressAuthorizationMessageHandler>();

// Supply the HttpClient from the factory as the default
builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IHttpClientFactory>().CreateClient("PetFoodPricing.ServerAPI"));

// Authorization
builder.Services.AddAuthorizationCore();

// Application Services
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<FormulaService>();
builder.Services.AddScoped<SkuService>();
builder.Services.AddScoped<PackageFormatService>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<ConstantsService>();

// Third-party UI libraries
builder.Services.AddBlazoredToast();
builder.Services.AddBlazoredModal();

await builder.Build().RunAsync();
