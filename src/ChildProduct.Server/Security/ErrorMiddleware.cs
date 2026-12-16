using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Security;

public sealed class ErrorMiddleware(RequestDelegate next, ILogger<ErrorMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try { await next(context); }
        catch (DomainException ex) { await Write(context, ex.Status, ex.Message, ex.Errors); }
        catch (SqlException ex)
        {
            var errors=ex.Errors.Cast<SqlError>().Select(error=>(error.Number,error.Message)).ToArray();
            if (errors.Length==0) errors=[(ex.Number,ex.Message)];
            if (errors.Any(error=>error.Number is 2601 or 2627)) { await Write(context,409,"Запись с таким уникальным значением уже существует."); return; }
            if (errors.Any(error=>error.Number is 51001 or 51002 or 51003 or 51004)) { var moduleError=errors.First(error=>error.Number is 51001 or 51002 or 51003 or 51004); var detail=moduleError.Number switch { 51001=>"Связь допускается только между ребёнком и родителем; клиент не может быть связан с самим собой.",51002=>"Нельзя изменить тип клиента, у которого есть связи.",51003=>"Дата рождения не может быть в будущем.",_=>"Дата выдачи подарка не может быть в будущем." }; await Write(context,409,detail); return; }
            if (errors.Any(error=>error.Number==547)) { await Write(context,409,"Операция запрещена: запись связана с другими данными."); return; }
            logger.LogError(ex,"Ошибка SQL Server (код {SqlNumber})",ex.Number);
            var (code,message)=SqlDiagnostics.Describe(errors);
            await Write(context,503,message,code:code);
        }
        catch (Exception ex) when (ex is InvalidOperationException && ex.Message.Contains("connection string", StringComparison.OrdinalIgnoreCase)) { logger.LogError(ex, "Строка подключения не настроена"); await Write(context, 503, "Строка подключения к базе данных не настроена.",code:"database_configuration_missing"); }
        catch (Exception ex) { logger.LogError(ex, "Неожиданная ошибка"); await Write(context, 500, "Внутренняя ошибка сервера."); }
    }

    private static async Task Write(HttpContext context, int status, string detail, Dictionary<string, string[]>? errors = null, string? code = null)
    {
        if (context.Response.HasStarted) return;
        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json; charset=utf-8";
        var problem = new ProblemDetails { Status = status, Title = status switch { 400 => "Ошибка валидации", 401 => "Требуется авторизация", 403 => "Доступ запрещён", 404 => "Не найдено", 409 => "Конфликт", 503 => "Сервис недоступен", _ => "Ошибка" }, Detail = detail };
        if (errors is not null) problem.Extensions["errors"] = errors;
        if (code is not null) problem.Extensions["code"] = code;
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}
