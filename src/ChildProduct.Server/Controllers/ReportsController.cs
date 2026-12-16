using System.Globalization;
using System.Text;
using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChildProduct.Server.Controllers;

[Authorize(Roles=Roles.Reports)]
public sealed class ReportsController(SqlRepository repository) : ApiController
{
    [HttpGet("summary")]
    public async Task<ActionResult<ReportSummary>> Summary([FromQuery] int? productId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        CheckOptionalId(productId); (DateOnly f,DateOnly t)=Range(from,to); ReportSummary report=await repository.Report(productId,f,t,ct); await repository.Log(Actor,"ReportGenerated","Reports",productId?.ToString(),new { From=f,To=t },ct); return Ok(report);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] int? productId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        CheckOptionalId(productId); (DateOnly f,DateOnly t)=Range(from,to); ReportSummary report=await repository.Report(productId,f,t,ct); await repository.Log(Actor,"ReportExported","Reports",productId?.ToString(),new { From=f,To=t },ct); return File(Csv(report),"text/csv; charset=utf-8",$"child-product-report-{f:yyyyMMdd}-{t:yyyyMMdd}.csv");
    }

    private static (DateOnly,DateOnly) Range(DateOnly? from, DateOnly? to)
    {
        DateOnly now=DateOnly.FromDateTime(DateTime.UtcNow), f=from ?? new DateOnly(now.Year,now.Month,1), t=to ?? now;
        DomainException.Validate(ModelValidation.Report(f,t)); return (f,t);
    }

    public static byte[] Csv(ReportSummary report)
    {
        var text=new StringBuilder();
        text.AppendLine("Раздел;Показатель;Значение");
        Row("Отчёт","Продукт",report.ProductName); Row("Отчёт","Начало",report.From.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)); Row("Отчёт","Конец",report.To.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
        Row("Инициативы","Всего",report.InitiativesTotal); Row("Инициативы","Утверждено",report.InitiativesApproved); Row("Инициативы","Отклонено",report.InitiativesRejected); Row("Инициативы","На согласовании",report.InitiativesPending);
        Row("Задачи","Всего",report.TasksTotal); Row("Задачи","Выполнено",report.TasksDone); Row("Задачи","Просрочено",report.TasksOverdue); Row("Задачи","Выполнение, %",report.TaskCompletionPercent);
        Row("Риски","Открыто",report.RisksOpen);
        text.AppendLine(); text.AppendLine("KPI;Период;Единица;Направление;План;Факт;Отклонение;Достижение, %");
        foreach (ReportKpi k in report.Kpis) text.AppendLine(string.Join(';',Cell(k.Name),Cell(k.PeriodStart.ToString("yyyy-MM",CultureInfo.InvariantCulture)),Cell(k.Unit),Cell(Statuses.Label(k.Direction)),Cell(k.PlanValue),Cell(k.ActualValue),Cell(k.Variance),Cell(k.AchievementPercent)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text.ToString())).ToArray();
        void Row(string section,string label,object? value) => text.AppendLine($"{Cell(section)};{Cell(label)};{Cell(value)}");
    }

    private static string Cell(object? value)
    {
        if (value is null) return "";
        string text=value switch { decimal d => d.ToString("0.####",CultureInfo.InvariantCulture), IFormattable f => f.ToString(null,CultureInfo.InvariantCulture) ?? "", _ => value.ToString() ?? "" };
        if (value is string && text.Length>0 && (text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n')) text="'"+text;
        return text.IndexOfAny([';','"','\r','\n'])>=0 ? "\""+text.Replace("\"","\"\"")+"\"" : text;
    }
}
