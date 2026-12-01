using System.Text;
using Azure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SmartClaims.API.Middleware;
using SmartClaims.API.Security;
using SmartClaims.Application.DTOs;
using SmartClaims.Application.Patterns;
using SmartClaims.Application.Services;
using SmartClaims.Domain.Interfaces;
using SmartClaims.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// 1. Enterprise Secrets Setup: Use Azure Key Vault in Production, .env locally
var keyVaultUri = builder.Configuration["AZURE_KEYVAULT_URI"];
if (!builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(keyVaultUri) && !keyVaultUri.Contains("your-vault"))
{
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
}

// 2. Register Clean Architecture Layers via DI
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<PolicyCatalogService>();
builder.Services.AddScoped<PolicyPurchaseService>();
builder.Services.AddSingleton<JwtTokenGenerator>();

// Register Strategy Pattern implementations
builder.Services.AddScoped<IDiscountStrategy, SeniorCitizenDiscountStrategy>();
builder.Services.AddScoped<IDiscountStrategy, FamilyFloaterDiscountStrategy>();
builder.Services.AddScoped<IDiscountStrategy, StandardNoDiscountStrategy>();

// Register Factory Pattern & Payment Processors
builder.Services.AddScoped<IPaymentProcessor, UpiPaymentProcessor>();
builder.Services.AddScoped<IPaymentProcessor, CreditCardPaymentProcessor>();
builder.Services.AddScoped<IPaymentProcessor, NetBankingPaymentProcessor>();
builder.Services.AddScoped<IPaymentProcessorFactory, PaymentProcessorFactory>();

// 3. Configure JWT Authentication & RBAC Policies
var jwtSecret = builder.Configuration["Jwt:Secret"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapGet("/api/health", () => Results.Ok(new { service = "SmartClaims.API", status = "Healthy" }));

// Public Login Endpoint
app.MapPost("/api/auth/login", async (LoginRequest request, IClaimsRepository repo, JwtTokenGenerator tokenGen) =>
{
    string? role = await repo.ValidateUserAndGetRoleAsync(request.Username, request.Password);
    if (string.IsNullOrEmpty(role))
    {
        return Results.Unauthorized();
    }

    LoginResponse response = tokenGen.GenerateToken(request.Username, role);
    return Results.Ok(response);
});


// Public Catalog & Analytics Endpoints
app.MapGet("/api/policies", async (string? keyword, PolicyCatalogService service) =>
    Results.Ok(await service.SearchPoliciesAsync(keyword)));

app.MapGet("/api/settlement-ratios", async (string? category, PolicyCatalogService service) =>
    Results.Ok(await service.GetSettlementRatiosAsync(category)));

// Protected Customer/Admin Purchase Endpoint
app.MapPost("/api/policies/purchase", async (PurchasePolicyRequest request, PolicyPurchaseService service) =>
{
    try
    {
        return Results.Ok(await service.PurchasePolicyAsync(request));
    }
    catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).RequireAuthorization();

// Protected Admin-Only Endpoint
app.MapGet("/api/admin/audit-summary", () =>
    Results.Ok(new { message = "Welcome Admin! Confidential claims audit metrics unlocked.", timestampUtc = DateTime.UtcNow }))
    .RequireAuthorization("AdminOnly");

app.MapPost("/api/admin/cache/invalidate", async (IClaimsRepository repo) =>
{
    await repo.InvalidateCatalogCacheAsync();
    return Results.Ok(new { message = "Redis catalog cache invalidated successfully." });
}).RequireAuthorization("AdminOnly");


app.Run();
