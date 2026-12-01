using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Viaco.Shared.Tenancy;

public static partial class PostgresRlsHelper
{
    public const string TenantSessionSetting = "app.current_tenant_id";

    public const string SetTenantSessionSql =
        "SELECT set_config('app.current_tenant_id', @tenantId, true);";

    [GeneratedRegex("^[a-zA-Z_][a-zA-Z0-9_]*$")]
    private static partial Regex SafeIdentifierRegex();

    public static string BuildTableRlsSql(string schema, string table)
    {
        if (!SafeIdentifierRegex().IsMatch(schema) || !SafeIdentifierRegex().IsMatch(table))
        {
            throw new ArgumentException("Invalid SQL identifier for RLS policy.");
        }

        var qualified = $"{schema}.{table}";
        var policyName = $"tenant_isolation_{schema}_{table}";

        return $"""
            ALTER TABLE {qualified} ENABLE ROW LEVEL SECURITY;
            ALTER TABLE {qualified} FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS {policyName} ON {qualified};
            CREATE POLICY {policyName} ON {qualified}
                USING (tenant_id = current_setting('{TenantSessionSetting}', true)::uuid)
                WITH CHECK (tenant_id = current_setting('{TenantSessionSetting}', true)::uuid);
            """;
    }
}

public sealed class TenantRlsConnectionInterceptor(ITenantContext tenantContext) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        ApplyTenantSetting(connection);
        base.ConnectionOpened(connection, eventData);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await ApplyTenantSettingAsync(connection, cancellationToken);
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }

    private void ApplyTenantSetting(DbConnection connection)
    {
        if (connection is not NpgsqlConnection npgsqlConnection || !tenantContext.IsAuthenticated)
        {
            return;
        }

        using var cmd = npgsqlConnection.CreateCommand();
        cmd.CommandText = PostgresRlsHelper.SetTenantSessionSql;
        cmd.CommandType = CommandType.Text;
        cmd.Parameters.AddWithValue("tenantId", tenantContext.TenantId.ToString());
        cmd.ExecuteNonQuery();
    }

    private async Task ApplyTenantSettingAsync(DbConnection connection, CancellationToken ct)
    {
        if (connection is not NpgsqlConnection npgsqlConnection || !tenantContext.IsAuthenticated)
        {
            return;
        }

        await using var cmd = npgsqlConnection.CreateCommand();
        cmd.CommandText = PostgresRlsHelper.SetTenantSessionSql;
        cmd.CommandType = CommandType.Text;
        cmd.Parameters.AddWithValue("tenantId", tenantContext.TenantId.ToString());
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
