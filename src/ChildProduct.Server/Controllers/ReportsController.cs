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
    [HttpGet("clients")]
    public async Task<ActionResult<ClientReportDto>> Clients(CancellationToken ct) { var report=await repository.ClientReport(ct); await repository.Log(Actor,"ReportGenerated","Reports",null,new { Report="Clients" },ct); return Ok(report); }

    [HttpGet("clients/export")]
    public async Task<IActionResult> ExportClients(CancellationToken ct) { var report=await repository.ClientReport(ct); await repository.Log(Actor,"ReportExported","Reports",null,new { Report="Clients" },ct); return File(ClientCsv(report),"text/csv; charset=utf-8",$"child-clients-report-{DateTime.UtcNow:yyyyMMdd}.csv"); }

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

    public static byte[] ClientCsv(ClientReportDto report)
    {
        var text=new StringBuilder(); text.AppendLine("Раздел;Показатель;Значение");
        Row("Клиенты","Дети",report.Children); Row("Клиенты","Родители",report.Parents); Row("Клиенты","Связанные родители",report.LinkedParents); Row("Клиенты","Дети с услугами",report.ChildrenWithServices.Count); Row("Услуги","Вклады",report.Deposits); Row("Услуги","Карточки",report.Cards); Row("Услуги","Страхование",report.InsurancePrograms); Row("Услуги","Активное страхование",report.ActiveInsurance); Row("Услуги","Дети, получившие подарки",report.GiftChildren); Row("Подключения","Активные",report.ActiveConnections); Row("Подключения","Завершённые",report.CompletedConnections); Row("Подключения","Приостановленные",report.SuspendedConnections);
        text.AppendLine(); text.AppendLine("Ребёнок;Услуги;Подключения;Активные;Завершённые"); foreach (var r in report.ChildrenWithServices) text.AppendLine(string.Join(';',Cell(r.ClientName),Cell(r.Services),Cell(r.Connections),Cell(r.Active),Cell(r.Completed)));
        text.AppendLine(); text.AppendLine("Вклад;Валюта;Количество"); foreach (var r in report.DepositsByKind) text.AppendLine(string.Join(';',Cell(r.DepositName),Cell(r.Currency),Cell(r.Count)));
        text.AppendLine(); text.AppendLine("Тип карточки;Количество"); foreach (var r in report.CardsByType) text.AppendLine(string.Join(';',Cell(r.CardTypeName),Cell(r.Count)));
        text.AppendLine(); text.AppendLine("Карточка;Держатель;Ребёнок;Представитель;Срок действия;Статус"); foreach (var r in report.CardConnections) text.AppendLine(string.Join(';',Cell(r.CardTypeName),Cell(r.ClientName),Cell(r.RelatedChildName),Cell(r.RelatedParentName),Cell(r.ExpirationDate.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)),Cell(r.StatusName)));
        text.AppendLine(); text.AppendLine("Ребёнок;Страхование;Представитель;Защита;Стоимость;Начало;Окончание"); foreach (var r in report.ActiveInsuranceRows) text.AppendLine(string.Join(';',Cell(r.ClientName),Cell(r.Program),Cell(r.RepresentativeName),Cell(r.CoverageAmount),Cell(r.Premium),Cell(r.StartDate.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)),Cell(r.EndDate.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))));
        text.AppendLine(); text.AppendLine("Ребёнок;Подарок;Категория;Дата выдачи;Сотрудник"); foreach (var r in report.GiftRecipients) text.AppendLine(string.Join(';',Cell(r.ClientName),Cell(r.GiftName),Cell(r.AgeCategory),Cell(r.GiftDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)),Cell(r.IssuedByName)));
        text.AppendLine(); text.AppendLine("Компонент;Категория;Дети;Связанные родители;Всего;Активные;Завершённые"); foreach (var r in report.Components) text.AppendLine(string.Join(';',Cell(r.ComponentName),Cell(r.ServiceCategoryName),Cell(r.Children),Cell(r.LinkedParents),Cell(r.Total),Cell(r.Active),Cell(r.Completed)));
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
