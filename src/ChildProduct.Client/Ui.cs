using System.Globalization;
using ChildProduct.Shared;

namespace ChildProduct.Client;

public static class Ui
{
    public static void Error(Exception ex) => MessageBox.Show(ex.Message,"Детский",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    public static void Info(string text) => MessageBox.Show(text,"Детский",MessageBoxButtons.OK,MessageBoxIcon.Information);
    public static bool Confirm(string text) => MessageBox.Show(text,"Подтверждение",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;
    public static async Task Run(Func<Task> action) { try { await action(); } catch (Exception ex) when (ex is ApiException or IOException or UnauthorizedAccessException) { Error(ex); } }
    public static string Date(DateOnly? date) => date?.ToString("dd.MM.yyyy",CultureInfo.GetCultureInfo("ru-RU")) ?? "—";
    public static string DateTimeValue(DateTime? date) => date?.ToLocalTime().ToString("dd.MM.yyyy HH:mm",CultureInfo.GetCultureInfo("ru-RU")) ?? "—";
    public static string Number(decimal? value) => value?.ToString("0.####",CultureInfo.GetCultureInfo("ru-RU")) ?? "—";
    public static string Query(string path, params (string Key,object? Value)[] values)
    {
        var parts=values.Where(v=>v.Value is not null && !string.IsNullOrWhiteSpace(v.Value.ToString())).Select(v=>$"{Uri.EscapeDataString(v.Key)}={Uri.EscapeDataString(v.Value is DateOnly d ? d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) : v.Value!.ToString()!)}");
        return path+(parts.Any() ? "?"+string.Join('&',parts) : "");
    }
    public static bool HasRole(ApiClient api, params string[] roles) => api.User is not null && roles.Contains(api.User.RoleCode,StringComparer.Ordinal);
}

public sealed class Option(object? value,string text)
{
    public object? Value { get; }=value;
    public string Text { get; }=text;
    public override string ToString() => Text;
}

public static class Lookups
{
    public static Option[] Statuses(string[] values) => values.Select(v=>new Option(v,ChildProduct.Shared.Statuses.Label(v))).ToArray();
    public static async Task<Option[]> Roles(ApiClient api) => (await api.Get<List<RoleDto>>("api/roles")).Select(r=>new Option(r.Id,r.Name)).ToArray();
    public static async Task<Option[]> Products(ApiClient api) => (await api.Get<List<ProductDto>>("api/products")).Select(p=>new Option(p.Id,p.Name)).ToArray();
    public static async Task<Option[]> Components(ApiClient api,int? productId=null) => (await api.Get<List<ComponentDto>>(Ui.Query("api/components",("productId",productId)))).Select(p=>new Option(p.Id,$"{p.Name} — {p.ProductName}")).ToArray();
    public static async Task<Option[]> Initiatives(ApiClient api,int? productId=null) => (await api.Get<List<InitiativeDto>>(Ui.Query("api/initiatives",("productId",productId)))).Select(p=>new Option(p.Id,$"{p.Title} — {p.ProductName}")).ToArray();
    public static async Task<Option[]> Assignees(ApiClient api) => (await api.Get<List<UserDto>>("api/users/assignees")).Select(p=>new Option(p.Id,$"{p.FullName} ({p.Login})")).ToArray();
    public static async Task<Option[]> Dictionary(ApiClient api,string category,string? current=null)
    {
        var items=await api.Get<List<DictionaryItemDto>>(Ui.Query("api/dictionaries",("category",category)));
        return items.Where(i=>i.IsActive || i.Code==current).Select(i=>new Option(i.Code,i.Name+(i.IsActive ? "" : " (неактивно)"))).ToArray();
    }
    public static Option[] Optional(IEnumerable<Option> options) => [new Option(null,"— не выбрано —"),..options];
    public static Option[] WithCurrent(Option[] options,object? value,string? text)
    {
        if (value is null || options.Any(o=>Equals(o.Value,value))) return options;
        return [..options,new Option(value,text ?? value.ToString() ?? "")];
    }
}
