using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;
using SmartClaims.Domain.Entities;
using SmartClaims.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace SmartClaims.Infrastructure.Persistence;

public class PostgresClaimsRepository : IClaimsRepository
{
    private readonly string _connectionString;

    public PostgresClaimsRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Database connection string is missing.");
    }

    public Task InvalidateCatalogCacheAsync() => Task.CompletedTask;


    public async Task<IEnumerable<InsurancePolicy>> SearchPoliciesAsync(string? keyword)
    {
        await using var conn = new NpgsqlConnection(_connectionString);

        if (string.IsNullOrWhiteSpace(keyword))
        {
            const string allSql = @"
                SELECT id AS Id, plan_code AS PlanCode, plan_name AS PlanName, category AS Category,
                       sum_insured AS SumInsured, base_annual_premium AS BaseAnnualPremium,
                       waiting_period_months AS WaitingPeriodMonths, copay_percent AS CopayPercent,
                       benefits AS Benefits, exclusions AS Exclusions
                FROM claims_schema.policies ORDER BY id;";
            return await conn.QueryAsync<InsurancePolicy>(allSql);
        }

        const string searchSql = @"
            SELECT id AS Id, plan_code AS PlanCode, plan_name AS PlanName, category AS Category,
                   sum_insured AS SumInsured, base_annual_premium AS BaseAnnualPremium,
                   waiting_period_months AS WaitingPeriodMonths, copay_percent AS CopayPercent,
                   benefits AS Benefits, exclusions AS Exclusions
            FROM claims_schema.policies
            WHERE plan_code ILIKE @Pattern OR plan_name ILIKE @Pattern OR benefits ILIKE @Pattern OR category ILIKE @Pattern
            ORDER BY id;";

        return await conn.QueryAsync<InsurancePolicy>(searchSql, new { Pattern = $"%{keyword.Trim()}%" });
    }

    public async Task<IEnumerable<SettlementRatio>> GetSettlementRatiosAsync(string? category)
    {
        await using var conn = new NpgsqlConnection(_connectionString);

        if (string.IsNullOrWhiteSpace(category))
        {
            const string allSql = @"
                SELECT id AS Id, fiscal_year AS FiscalYear, claim_category AS ClaimCategory,
                       total_claims AS TotalClaims, settled_claims AS SettledClaims,
                       rejected_claims AS RejectedClaims, settlement_ratio AS SettlementRatioPercent,
                       avg_tat_days AS AvgTatDays
                FROM claims_schema.settlement_ratios ORDER BY fiscal_year;";
            return await conn.QueryAsync<SettlementRatio>(allSql);
        }

        const string filterSql = @"
            SELECT id AS Id, fiscal_year AS FiscalYear, claim_category AS ClaimCategory,
                   total_claims AS TotalClaims, settled_claims AS SettledClaims,
                   rejected_claims AS RejectedClaims, settlement_ratio AS SettlementRatioPercent,
                   avg_tat_days AS AvgTatDays
            FROM claims_schema.settlement_ratios
            WHERE LOWER(claim_category) = LOWER(@Category)
            ORDER BY fiscal_year;";

        return await conn.QueryAsync<SettlementRatio>(filterSql, new { Category = category.Trim() });
    }

        public async Task<string?> ValidateUserAndGetRoleAsync(string username, string password)
    {
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        string passwordHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        const string sql = """
            SELECT role 
            FROM claims_schema.users 
            WHERE LOWER(username) = LOWER(@username) AND password_hash = @passwordHash
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("username", username);
        cmd.Parameters.AddWithValue("passwordHash", passwordHash);

        var result = await cmd.ExecuteScalarAsync();
        return result?.ToString();
    }

}
