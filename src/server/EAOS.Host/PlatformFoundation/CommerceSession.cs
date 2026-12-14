using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed class CommerceSession
{
    private readonly TenantSqlDatabase _sql;
    private readonly SqlConnection _connection;
    private readonly SqlTransaction? _transaction;

    private CommerceSession(TenantSqlDatabase sql, SqlConnection connection, SqlTransaction? transaction)
    {
        _sql = sql;
        _connection = connection;
        _transaction = transaction;
    }

    public static T Read<T>(TenantSqlDatabase sql, string database, Func<CommerceSession, T> work)
    {
        using var connection = sql.OpenTenant(database);
        return work(new CommerceSession(sql, connection, null));
    }

    public static T Transaction<T>(TenantSqlDatabase sql, string database, Func<CommerceSession, T> work)
    {
        using var connection = sql.OpenTenant(database);
        using var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
        try
        {
            var result = work(new CommerceSession(sql, connection, transaction));
            transaction.Commit();
            return result;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
            throw CommerceText.UniqueConflict(exception);
        }
        catch
        {
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
            throw;
        }
    }

    public int Exec(string sql, params SqlParameter[] parameters)
    {
        using var command = Command(sql, parameters);
        return command.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params SqlParameter[] parameters)
    {
        using var command = Command(sql, parameters);
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : value;
    }

    public List<T> Query<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters)
    {
        using var command = Command(sql, parameters);
        using var reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read())
            rows.Add(map(reader));
        return rows;
    }

    private SqlCommand Command(string sql, SqlParameter[] parameters)
    {
        var command = _sql.TenantCommand(_connection, _transaction, sql);
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        return command;
    }
}

internal static class CommerceText
{
    private static readonly Regex SkuPattern = new("^[A-Za-z0-9][A-Za-z0-9._/-]{0,39}$", RegexOptions.CultureInvariant);
    private static readonly Regex KeyPattern = new("^[A-Za-z0-9][A-Za-z0-9-]{7,79}$", RegexOptions.CultureInvariant);
    private static readonly Regex IdPattern = new("^[a-z0-9-]{3,64}$", RegexOptions.CultureInvariant);

    public static string NewId(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8];

    public static string Required(string? value, int min, int max, string code, string message)
    {
        var text = (value ?? "").Trim();
        if (text.Length < min || text.Length > max)
            throw new OnboardingException(400, code, message);
        return text;
    }

    public static string Optional(string? value, int max, string code, string message)
    {
        var text = (value ?? "").Trim();
        if (text.Length > max)
            throw new OnboardingException(400, code, message);
        return text;
    }

    public static string Sku(string? value)
    {
        var sku = Required(value, 1, 40, "invalid-product", "A product code is required.");
        if (!SkuPattern.IsMatch(sku))
            throw new OnboardingException(400, "invalid-product", "Product code uses letters, digits, and . _ / -.");
        return sku;
    }

    public static string IdempotencyKey(string? value)
    {
        var key = (value ?? "").Trim();
        if (!KeyPattern.IsMatch(key))
            throw new OnboardingException(400, "invalid-stock", "A stock posting needs an idempotency key of 8 to 80 letters, digits, or hyphens.");
        return key;
    }

    public static string? Reference(string? value, string code, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var text = value.Trim();
        if (!IdPattern.IsMatch(text))
            throw new OnboardingException(400, code, message);
        return text;
    }

    public static string RequiredId(string? value, string code, string message)
    {
        var id = Reference(value, code, message);
        if (id is null)
            throw new OnboardingException(400, code, message);
        return id;
    }

    public static string Status(string? value)
    {
        var status = string.IsNullOrWhiteSpace(value) ? "active" : value.Trim();
        if (status is not ("active" or "archived"))
            throw new OnboardingException(400, "invalid-status", "Status must be active or archived.");
        return status;
    }

    public static decimal Money(decimal value, string label)
    {
        if (value < 0 || value != decimal.Round(value, 2, MidpointRounding.AwayFromZero))
            throw new OnboardingException(400, "invalid-amount", $"{label} must be zero or more, with at most two decimal places.");
        return value;
    }

    public static decimal? OptionalMoney(decimal? value, string label) => value is null ? null : Money(value.Value, label);

    public static decimal Quantity(decimal value, int precision, bool allowZero)
    {
        if (precision is < 0 or > 4)
            throw new OnboardingException(400, "invalid-unit", "Unit precision must be from 0 to 4.");
        if (value < 0 || (!allowZero && value == 0) || value != decimal.Round(value, precision, MidpointRounding.AwayFromZero) || value != decimal.Round(value, 4, MidpointRounding.AwayFromZero))
            throw new OnboardingException(400, "invalid-quantity", "Quantity does not match the unit precision.");
        return value;
    }

    public static T GuardUnique<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw UniqueConflict(exception);
        }
    }

    public static OnboardingException UniqueConflict(SqlException exception)
    {
        var message = exception.Message;
        if (message.Contains("Product_Sku", StringComparison.Ordinal) || message.Contains("Variant_Sku", StringComparison.Ordinal))
            return new OnboardingException(409, "sku-taken", "That product code is already used in this application.");
        if (message.Contains("Barcode", StringComparison.Ordinal))
            return new OnboardingException(409, "barcode-taken", "That barcode is already used in this application.");
        if (message.Contains("Serial", StringComparison.Ordinal))
            return new OnboardingException(409, "serial-taken", "That serial number is already in stock for this product.");
        if (message.Contains("Unit_Code", StringComparison.Ordinal))
            return new OnboardingException(409, "unit-taken", "That unit code is already used.");
        if (message.Contains("Brand_Name", StringComparison.Ordinal))
            return new OnboardingException(409, "brand-taken", "That brand name is already used.");
        if (message.Contains("Attribute_Name", StringComparison.Ordinal))
            return new OnboardingException(409, "attribute-taken", "That attribute name is already used.");
        if (message.Contains("Location_Code", StringComparison.Ordinal))
            return new OnboardingException(409, "location-taken", "That location code is already used.");
        if (message.Contains("StockPost", StringComparison.Ordinal))
            return new OnboardingException(409, "duplicate-stock", "This stock posting was already submitted.");
        return new OnboardingException(409, "duplicate-value", "That value is already used.");
    }

    public static List<AttributeValueInput> Attributes(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<AttributeValueInput>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string WriteAttributes(IReadOnlyList<AttributeValueInput> attributes) =>
        JsonSerializer.Serialize(attributes, JsonOptions);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static SqlParameter P(string name, object? value) => new(name, value ?? DBNull.Value);
    public static SqlParameter MoneyParam(string name, decimal value) => new(name, SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = value };
    public static SqlParameter QtyParam(string name, decimal value) => new(name, SqlDbType.Decimal) { Precision = 18, Scale = 4, Value = value };

    public static string Text(SqlDataReader reader, int ordinal) => reader.GetString(ordinal);
    public static string? Nullable(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    public static decimal Decimal(SqlDataReader reader, int ordinal) => reader.GetDecimal(ordinal);
    public static int Int(SqlDataReader reader, int ordinal) => reader.GetInt32(ordinal);
    public static bool Bool(SqlDataReader reader, int ordinal) => reader.GetBoolean(ordinal);
    public static DateTimeOffset Time(SqlDataReader reader, int ordinal) => reader.GetFieldValue<DateTimeOffset>(ordinal);

    public static string MoneyText(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}
