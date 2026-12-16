using System.Text.RegularExpressions;
using ChildProduct.Server.Data;

namespace ChildProduct.Server.Security;

public static class SqlDiagnostics
{
    private const string Unavailable="База данных недоступна. Проверьте SQL Server и строку подключения.";
    private const string SchemaScript="Выполните database/01_CreateDatabase.sql и database/AddClientsModule.sql в SSMS и проверьте, что сервер подключается к ChildProductDB.";
    private const string Connection="Не удалось подключиться к SQL Server. Проверьте, запущен ли сервер и служба SQL Server Browser для именованного экземпляра, а также имя экземпляра и сетевые настройки.";

    public static (string Code,string Message) Describe(IEnumerable<(int Number,string Message)> errors)
    {
        var items=errors.ToArray();
        foreach (var error in items)
        {
            var result=Describe(error.Number,error.Message);
            if (result.Code!="database_unavailable") return result;
        }
        return ("database_unavailable",Unavailable);
    }

    public static (string Code,string Message) Describe(int number,string? message=null)
    {
        return number switch
        {
            208 => ("database_schema_missing",Table(message) is { } table ? $"В базе данных отсутствует таблица dbo.{table}. {SchemaScript}" : $"В базе данных отсутствует таблица или объект схемы. {SchemaScript}"),
            207 => ("database_schema_mismatch",$"Структура таблицы не соответствует приложению (отсутствует столбец). {SchemaScript}"),
            468 => ("database_collation_conflict","Конфликт правил сравнения текста в SQL Server (код 468). Получите последнюю версию приложения и перезапустите API. Удалять базу не нужно; проверьте сравнение кодов справочников в запросах (COLLATE DATABASE_DEFAULT)."),
            4060 or 911 or 916 => ("database_not_available","База ChildProductDB не найдена или недоступна для текущей учётной записи. Проверьте имя базы и права доступа; при необходимости выполните database/01_CreateDatabase.sql в SSMS."),
            18452 or 18456 => ("database_login_failed","SQL Server отклонил вход. Проверьте учётную запись, Integrated Security и права доступа к ChildProductDB."),
            229 or 262 => ("database_permission_denied",Table(message) is { } table ? $"Недостаточно прав для доступа к dbo.{table}. Проверьте права учётной записи SQL Server в базе ChildProductDB." : "Недостаточно прав для доступа к базе данных. Проверьте права учётной записи SQL Server в базе ChildProductDB."),
            -2 or -1 or 2 or 40 or 53 or 258 or 10060 or 10061 or 11001 => ("database_connection_failed",Connection),
            _ when message is not null && (message.Contains("network-related",StringComparison.OrdinalIgnoreCase) || message.Contains("server was not found",StringComparison.OrdinalIgnoreCase) || message.Contains("timeout expired",StringComparison.OrdinalIgnoreCase) || message.Contains("error: 40",StringComparison.OrdinalIgnoreCase) || message.Contains("error: 53",StringComparison.OrdinalIgnoreCase)) => ("database_connection_failed",Connection),
            _ => ("database_unavailable",Unavailable)
        };
    }

    private static string? Table(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;
        return DatabaseSchema.RequiredTables.FirstOrDefault(table=>Regex.IsMatch(message,$@"\b{Regex.Escape(table)}\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
    }
}
