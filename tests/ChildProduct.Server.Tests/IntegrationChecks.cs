using System.Text.Json;
using ChildProduct.Client;
using ChildProduct.Shared;

internal static class IntegrationChecks
{
    private static readonly (string Login,string Password,string Role)[] Accounts=[("admin","Admin123!",Roles.Admin),("head","Head123!",Roles.Head),("manager","Manager123!",Roles.ProductManager),("analyst","Analyst123!",Roles.Analyst)];

    public static async Task Run(string baseUrl,bool expectDemoData)
    {
        using var api=new ApiClient();
        api.SetBaseUrl(baseUrl);
        var health=await api.Get<JsonElement>("api/health");
        Require(health.GetProperty("status").GetString()=="ok","API health");
        await Status(api,401,"api/products");

        foreach (var account in Accounts)
        {
            api.SetBaseUrl(baseUrl);
            var session=await api.Post<LoginResponse>("api/auth/login",new LoginRequest { Login=account.Login,Password=Password(account.Login,account.Password) });
            Require(session.User.RoleCode==account.Role,$"Роль {account.Login}");
            api.SetSession(session);
            Console.WriteLine($"PASS SQL/API: вход {account.Login} ({account.Role})");

            if (account.Role==Roles.Admin)
            {
                var database=await api.Get<JsonElement>("api/health/database");
                Require(database.GetProperty("status").GetString()=="ok","Схема SQL: 12 таблиц");
                await api.Get<List<UserDto>>("api/users");
                await api.Get<List<RoleDto>>("api/roles");
                await api.Get<List<AuditDto>>("api/audit");
            }
            if (account.Role is Roles.Head or Roles.ProductManager) await api.Get<List<UserDto>>("api/users/assignees");

            var products=await api.Get<List<ProductDto>>("api/products");
            var components=await api.Get<List<ComponentDto>>("api/components");
            var initiatives=await api.Get<List<InitiativeDto>>("api/initiatives");
            var tasks=await api.Get<List<TaskDto>>("api/tasks");
            var risks=await api.Get<List<RiskDto>>("api/risks");
            var kpis=await api.Get<List<KpiDto>>("api/kpi");
            var documents=await api.Get<List<DocumentDto>>("api/documents");
            var dictionaries=await api.Get<List<DictionaryItemDto>>("api/dictionaries");
            if (expectDemoData)
            {
                Require(products.Any(p=>p.Name=="Детский"),"Демо-продукт Детский");
                Require(components.Count>=4 && initiatives.Count>=4 && tasks.Count>=4 && risks.Count>=2 && kpis.Count>=3 && documents.Count>=1,"Демонстрационные данные таблиц");
                Require(dictionaries.Count>=13 && dictionaries.Any(d=>d.Category==DictionaryCodes.ComponentType && d.Code=="Service") && dictionaries.Any(d=>d.Category==DictionaryCodes.ComponentType && d.Code=="Digital"),"Обязательные справочники, включая Service и Digital");
            }

            if (products.FirstOrDefault() is { } product)
            {
                await api.Get<List<ComponentDto>>($"api/components?productId={product.Id}");
                await api.Get<List<InitiativeDto>>($"api/initiatives?productId={product.Id}");
                await api.Get<List<TaskDto>>($"api/tasks?productId={product.Id}");
                await api.Get<List<RiskDto>>($"api/risks?productId={product.Id}");
                await api.Get<List<KpiDto>>($"api/kpi?productId={product.Id}");
                await api.Get<List<DocumentDto>>($"api/documents?productId={product.Id}");
            }
            if ((kpis.FirstOrDefault(k=>k.Name=="Новые клиенты") ?? kpis.FirstOrDefault()) is { } kpi)
            {
                var values=await api.Get<List<KpiValueDto>>($"api/kpi/{kpi.Id}/values");
                if (expectDemoData && kpi.Name=="Новые клиенты") Require(values.Count>=3,"Демонстрационные значения KPI");
            }
            if (account.Role is Roles.Head or Roles.ProductManager or Roles.Analyst) await api.Get<ReportSummary>("api/reports/summary");
            Console.WriteLine($"PASS SQL/API: таблицы и фильтры ({account.Login})");

            await api.NoContent(HttpMethod.Post,"api/auth/logout");
            api.ClearSession();
            if (account.Role==Roles.Admin)
            {
                api.SetSession(session);
                await Status(api,401,"api/products");
                api.ClearSession();
            }
        }

        api.SetBaseUrl(baseUrl);
        var again=await api.Post<LoginResponse>("api/auth/login",new LoginRequest { Login="admin",Password=Password("admin",Accounts[0].Password) });
        api.SetSession(again);
        await api.Get<List<ProductDto>>("api/products");
        await api.NoContent(HttpMethod.Post,"api/auth/logout");
        api.ClearSession();
        Console.WriteLine("PASS SQL/API: повторный вход после выхода других пользователей");
    }

    private static string Password(string login,string fallback) => Environment.GetEnvironmentVariable("CHILDPRODUCT_"+login.ToUpperInvariant()+"_PASSWORD") ?? fallback;

    private static void Require(bool condition,string name)
    {
        if (!condition) throw new Exception("Интеграционная проверка не пройдена: "+name);
    }

    private static async Task Status(ApiClient api,int expected,string path)
    {
        try { await api.Get<JsonElement>(path); }
        catch (ApiException ex) when (ex.Status==expected) { return; }
        throw new Exception($"Ожидался HTTP {expected} для {path}.");
    }
}
