using Azure.Identity;
using SmartClaims.Application.Services;
using SmartClaims.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// 1. Enterprise Secrets Setup: Use Azure Key Vault in Production, .env locally
var keyVaultUri = builder.Configuration["AZURE_KEYVAULT_URI"];
if (!builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(keyVaultUri) && !keyVaultUri.Contains("your-vault"))
{
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
}

// 2. Register Clean Architecture Layers via DI
builder.Services.AddInfrastructure();
builder.Services.AddScoped<PolicyCatalogService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapGet("/api/health", () => Results.Ok(new { service = "SmartClaims.API", status = "Healthy" }));

app.MapGet("/api/policies", async (string? keyword, PolicyCatalogService service) =>
    Results.Ok(await service.SearchPoliciesAsync(keyword)));

app.MapGet("/api/settlement-ratios", async (string? category, PolicyCatalogService service) =>
    Results.Ok(await service.GetSettlementRatiosAsync(category)));

app.Run();
