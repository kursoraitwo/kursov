using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    public async Task<ReportSummary> Report(int? productId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Report(from,to));
        await using SqlConnection c = await Open(ct);
        var result = new ReportSummary { ProductId=productId,From=from,To=to };
        if (productId is { } id)
        {
            object? name = await Scalar(c,null,"SELECT Name FROM dbo.Products WHERE Id=@Id",ct,("@Id",id));
            if (name is null or DBNull) throw DomainException.NotFound("Продукт");
            result.ProductName = (string)name;
        }
        await using (SqlCommand cmd = Command(c,null,"SELECT COUNT(*) AS Total,COUNT(CASE WHEN Status=N'Approved' THEN 1 END) AS Approved,COUNT(CASE WHEN Status=N'Rejected' THEN 1 END) AS Rejected,COUNT(CASE WHEN Status=N'Pending' THEN 1 END) AS Pending FROM dbo.Initiatives WHERE (@Product IS NULL OR ProductId=@Product)",("@Product",productId)))
        await using (SqlDataReader r = await cmd.ExecuteReaderAsync(ct))
        {
            if (await r.ReadAsync(ct)) { result.InitiativesTotal=I(r,"Total");result.InitiativesApproved=I(r,"Approved");result.InitiativesRejected=I(r,"Rejected");result.InitiativesPending=I(r,"Pending"); }
        }
        await using (SqlCommand cmd = Command(c,null,"SELECT COUNT(*) AS Total,COUNT(CASE WHEN Status=N'Done' THEN 1 END) AS Done,COUNT(CASE WHEN Status<>N'Done' AND DueDate IS NOT NULL AND DueDate<CONVERT(date,SYSUTCDATETIME()) THEN 1 END) AS Overdue FROM dbo.Tasks WHERE (@Product IS NULL OR ProductId=@Product)",("@Product",productId)))
        await using (SqlDataReader r = await cmd.ExecuteReaderAsync(ct))
        {
            if (await r.ReadAsync(ct)) { result.TasksTotal=I(r,"Total");result.TasksDone=I(r,"Done");result.TasksOverdue=I(r,"Overdue"); }
        }
        result.TaskCompletionPercent=KpiCalculations.Completion(result.TasksTotal,result.TasksDone);
        object? risks = await Scalar(c,null,"SELECT COUNT(*) FROM dbo.Risks WHERE Status<>N'Closed' AND (@Product IS NULL OR ProductId=@Product)",ct,("@Product",productId));
        result.RisksOpen = risks is int riskCount ? riskCount : 0;
        DateOnly first = KpiCalculations.Month(from), last = KpiCalculations.Month(to);
        await using (SqlCommand cmd = Command(c,null,"SELECT k.Id AS KpiId,k.Name,COALESCE(d.Name,k.Unit) AS Unit,k.Direction,v.PeriodStart,v.PlanValue,v.ActualValue FROM dbo.KPI k JOIN dbo.KPIValues v ON v.KpiId=k.Id LEFT JOIN dbo.DictionaryItems d ON d.Category=N'KpiUnit' AND d.Code COLLATE DATABASE_DEFAULT=k.Unit WHERE (@Product IS NULL OR k.ProductId=@Product) AND v.PeriodStart BETWEEN @From AND @To ORDER BY k.Name,v.PeriodStart",("@Product",productId),("@From",first),("@To",last)))
        await using (SqlDataReader r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                decimal? plan=ND(r,"PlanValue"), actual=ND(r,"ActualValue"); string direction=S(r,"Direction");
                result.Kpis.Add(new ReportKpi { KpiId=I(r,"KpiId"),Name=S(r,"Name"),Unit=S(r,"Unit"),Direction=direction,PeriodStart=D(r,"PeriodStart"),PlanValue=plan,ActualValue=actual,Variance=plan is { } p && actual is { } a ? a-p : null,AchievementPercent=KpiCalculations.Achievement(plan,actual,direction) });
            }
        }
        return result;
    }
}
