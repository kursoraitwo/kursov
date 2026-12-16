using System.Data;
using System.Globalization;
using System.Text.Json;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("ChildProductDB") ?? "";

    private async Task<SqlConnection> Open(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_connectionString)) throw new InvalidOperationException("ChildProductDB connection string is missing.");
        var connection = new SqlConnection(_connectionString);
        try { await connection.OpenAsync(ct); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    private async Task<IReadOnlyList<T>> Query<T>(string sql, Func<SqlDataReader,T> map, CancellationToken ct, params (string, object?)[] parameters)
    {
        await using SqlConnection connection = await Open(ct);
        await using SqlCommand command = Command(connection, null, sql, parameters);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(ct);
        var result = new List<T>();
        while (await reader.ReadAsync(ct)) result.Add(map(reader));
        return result;
    }

    private async Task<T?> One<T>(string sql, Func<SqlDataReader,T> map, CancellationToken ct, params (string, object?)[] parameters) where T : class
    {
        await using SqlConnection connection = await Open(ct);
        return await One(connection, null, sql, map, ct, parameters);
    }

    private static async Task<T?> One<T>(SqlConnection connection, SqlTransaction? tx, string sql, Func<SqlDataReader,T> map, CancellationToken ct, params (string, object?)[] parameters) where T : class
    {
        await using SqlCommand command = Command(connection, tx, sql, parameters);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? map(reader) : null;
    }

    private static async Task<int> Execute(SqlConnection connection, SqlTransaction? tx, string sql, CancellationToken ct, params (string, object?)[] parameters)
    {
        await using SqlCommand command = Command(connection, tx, sql, parameters);
        return await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<object?> Scalar(SqlConnection connection, SqlTransaction? tx, string sql, CancellationToken ct, params (string, object?)[] parameters)
    {
        await using SqlCommand command = Command(connection, tx, sql, parameters);
        return await command.ExecuteScalarAsync(ct);
    }

    private static async Task<int> Insert(SqlConnection connection, SqlTransaction tx, string sql, CancellationToken ct, params (string, object?)[] parameters)
    {
        object? value = await Scalar(connection, tx, sql + "; SELECT CAST(SCOPE_IDENTITY() AS int);", ct, parameters);
        return value is null or DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private async Task<T> Write<T>(Func<SqlConnection,SqlTransaction,Task<T>> work, CancellationToken ct)
    {
        await using SqlConnection connection = await Open(ct);
        await using SqlTransaction tx = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        T result = await work(connection, tx);
        await tx.CommitAsync(ct);
        return result;
    }

    private static SqlCommand Command(SqlConnection connection, SqlTransaction? tx, string sql, params (string, object?)[] parameters)
    {
        var command = new SqlCommand(sql, connection, tx) { CommandTimeout = 30 };
        foreach ((string name, object? value) in parameters)
        {
            if (value is byte[] bytes) command.Parameters.Add(name, SqlDbType.VarBinary, bytes.Length > 8000 ? -1 : Math.Max(1, bytes.Length)).Value = bytes;
            else if (value is DateOnly date) command.Parameters.Add(name, SqlDbType.Date).Value = date.ToDateTime(TimeOnly.MinValue);
            else if (value is null && name is "@Hash" or "@Salt") command.Parameters.Add(name, SqlDbType.VarBinary, name == "@Hash" ? 32 : 16).Value = DBNull.Value;
            else if (value is null && name == "@Iterations") command.Parameters.Add(name, SqlDbType.Int).Value = DBNull.Value;
            else if (value is null && name is "@Plan" or "@Actual") command.Parameters.Add(name, SqlDbType.Decimal).Value = DBNull.Value;
            else command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return command;
    }

    private static string S(SqlDataReader r, string name) => r.GetString(r.GetOrdinal(name));
    private static int I(SqlDataReader r, string name) => r.GetInt32(r.GetOrdinal(name));
    private static long L(SqlDataReader r, string name) => r.GetInt64(r.GetOrdinal(name));
    private static bool B(SqlDataReader r, string name) => r.GetBoolean(r.GetOrdinal(name));
    private static string? NS(SqlDataReader r, string name) { int i = r.GetOrdinal(name); return r.IsDBNull(i) ? null : r.GetString(i); }
    private static int? NI(SqlDataReader r, string name) { int i = r.GetOrdinal(name); return r.IsDBNull(i) ? null : r.GetInt32(i); }
    private static decimal? ND(SqlDataReader r, string name) { int i = r.GetOrdinal(name); return r.IsDBNull(i) ? null : r.GetDecimal(i); }
    private static DateOnly D(SqlDataReader r, string name) => DateOnly.FromDateTime(r.GetDateTime(r.GetOrdinal(name)));
    private static DateOnly? NDate(SqlDataReader r, string name) { int i = r.GetOrdinal(name); return r.IsDBNull(i) ? null : DateOnly.FromDateTime(r.GetDateTime(i)); }
    private static DateTime DT(SqlDataReader r, string name) => DateTime.SpecifyKind(r.GetDateTime(r.GetOrdinal(name)), DateTimeKind.Utc);
    private static DateTime? NDT(SqlDataReader r, string name) { int i = r.GetOrdinal(name); return r.IsDBNull(i) ? null : DateTime.SpecifyKind(r.GetDateTime(i), DateTimeKind.Utc); }
    private static byte[] Bytes(SqlDataReader r, string name) => (byte[])r[r.GetOrdinal(name)];

    private static async Task Audit(SqlConnection c, SqlTransaction? tx, int? actor, string action, string entity, string? id, object? details, CancellationToken ct)
    {
        await Execute(c, tx, "INSERT dbo.AuditLogs(UserId,Action,Entity,EntityId,Details) VALUES(@User,@Action,@Entity,@Id,@Details)", ct,
            ("@User",actor),("@Action",action),("@Entity",entity),("@Id",id),("@Details",details is null ? "" : JsonSerializer.Serialize(details, new JsonSerializerOptions(JsonSerializerDefaults.Web))));
    }

    private static async Task EnsureProduct(SqlConnection c, SqlTransaction? tx, int id, CancellationToken ct)
    {
        if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.Products WHERE Id=@Id",ct,("@Id",id)) is not int n || n == 0) throw DomainException.NotFound("Продукт");
    }

    private static async Task EnsureComponent(SqlConnection c, SqlTransaction? tx, int? id, int productId, CancellationToken ct)
    {
        if (id is null) return;
        object? value = await Scalar(c,tx,"SELECT ProductId FROM dbo.Components WHERE Id=@Id",ct,("@Id",id));
        if (value is null or DBNull) throw DomainException.NotFound("Компонент");
        if (Convert.ToInt32(value) != productId) throw DomainException.Conflict("Компонент принадлежит другому продукту.");
    }

    private static async Task EnsureInitiative(SqlConnection c, SqlTransaction? tx, int? id, int productId, CancellationToken ct)
    {
        if (id is null) return;
        object? value = await Scalar(c,tx,"SELECT ProductId FROM dbo.Initiatives WHERE Id=@Id",ct,("@Id",id));
        if (value is null or DBNull) throw DomainException.NotFound("Инициатива");
        if (Convert.ToInt32(value) != productId) throw DomainException.Conflict("Инициатива принадлежит другому продукту.");
    }

    private static async Task EnsureUser(SqlConnection c, SqlTransaction? tx, int? id, CancellationToken ct, int? current = null)
    {
        if (id is null) return;
        object? value = await Scalar(c,tx,"SELECT CASE WHEN IsActive=1 THEN 1 ELSE 0 END FROM dbo.Users WHERE Id=@Id",ct,("@Id",id));
        if (value is null or DBNull) throw DomainException.NotFound("Пользователь");
        if (Convert.ToInt32(value) == 0 && id != current) throw DomainException.Conflict("Пользователь деактивирован.");
    }

    private static async Task EnsureDictionary(SqlConnection c, SqlTransaction? tx, string category, string code, CancellationToken ct, string? current = null)
    {
        object? value = await Scalar(c,tx,"SELECT CASE WHEN IsActive=1 THEN 1 ELSE 0 END FROM dbo.DictionaryItems WHERE Category=@Category AND Code=@Code",ct,("@Category",category),("@Code",code));
        if (value is null or DBNull) throw DomainException.Conflict("Значение отсутствует в справочнике.");
        if (Convert.ToInt32(value) == 0 && !string.Equals(current,code,StringComparison.OrdinalIgnoreCase)) throw DomainException.Conflict("Значение справочника деактивировано.");
    }

    public async Task<bool> DatabaseHealthy(CancellationToken ct)
    {
        await using SqlConnection c = await Open(ct);
        object? value = await Scalar(c,null,"SELECT COUNT(*) FROM sys.tables WHERE name IN (N'Roles',N'Users',N'Products',N'Components',N'Initiatives',N'Tasks',N'KPI',N'KPIValues',N'Documents',N'AuditLogs',N'Risks',N'DictionaryItems')",ct);
        return value is int n && n == 12;
    }
}
