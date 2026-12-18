namespace ChildProduct.Shared;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Head = "Head";
    public const string ProductManager = "ProductManager";
    public const string Analyst = "Analyst";
    public const string ManagerOrHead = ProductManager + "," + Head;
    public const string Reports = ProductManager + "," + Head + "," + Analyst;
    public const string ClientServices = ProductManager + "," + Head + "," + Analyst;

    public static string Label(string role) => role.ToUpperInvariant() switch
    {
        "ADMIN" => "Администратор", "HEAD" => "Руководитель", "PRODUCTMANAGER" => "Менеджер продукта", "ANALYST" => "Аналитик", _ => role
    };
    public static string DisplayCode(string role) => Known(role) ? $"{Label(role)} ({role})" : role;
    public static bool Known(string role) => role.ToUpperInvariant() is "ADMIN" or "HEAD" or "PRODUCTMANAGER" or "ANALYST";
}

public static class Statuses
{
    public static readonly string[] Product = ["Draft", "Active", "Archived"];
    public static readonly string[] Component = ["Draft", "Active", "Archived"];
    public static readonly string[] Initiative = ["Draft", "Pending", "Approved", "Rejected"];
    public static readonly string[] Task = ["New", "InProgress", "Done", "Blocked"];
    public static readonly string[] Risk = ["Open", "InProgress", "Closed"];
    public static readonly string[] Direction = ["HigherIsBetter", "LowerIsBetter"];
    public static readonly string[] Decisions = ["Approved", "Rejected"];

    public static string Label(string status) => status.ToUpperInvariant() switch
    {
        "DRAFT" => "Черновик", "ACTIVE" => "Активен", "ARCHIVED" => "Архив",
        "PENDING" => "На согласовании", "APPROVED" => "Утверждена", "REJECTED" => "Отклонена",
        "NEW" => "Новая", "INPROGRESS" => "В работе", "DONE" => "Выполнена", "BLOCKED" => "Заблокирована",
        "OPEN" => "Открыт", "CLOSED" => "Закрыт", "HIGHERISBETTER" => "Больше — лучше", "LOWERISBETTER" => "Меньше — лучше", _ => status
    };
}

public static class DictionaryCodes
{
    public const string ComponentType = "ComponentType";
    public const string Priority = "Priority";
    public const string RiskLevel = "RiskLevel";
    public const string KpiUnit = "KpiUnit";
    public static readonly string[] Categories = [ComponentType, Priority, RiskLevel, KpiUnit];
    public static string Label(string value) => value.ToUpperInvariant() switch
    {
        "COMPONENTTYPE" => "Тип компонента", "PRIORITY" => "Приоритет", "RISKLEVEL" => "Уровень риска", "KPIUNIT" => "Единица KPI", _ => value
    };

    public static string CodeLabel(string category,string code) => (category.ToUpperInvariant(),code.ToUpperInvariant()) switch
    {
        ("COMPONENTTYPE","CARD") => "Банковская карта", ("COMPONENTTYPE","ACCOUNT") => "Счёт", ("COMPONENTTYPE","SERVICE") => "Сервис", ("COMPONENTTYPE","DIGITAL") => "Цифровой канал",
        ("PRIORITY" or "RISKLEVEL","LOW") => "Низкий", ("PRIORITY" or "RISKLEVEL","MEDIUM") => "Средний", ("PRIORITY" or "RISKLEVEL","HIGH") => "Высокий",
        ("KPIUNIT","COUNT") => "Количество", ("KPIUNIT","PERCENT") => "Процент", ("KPIUNIT","CURRENCY") => "Денежная сумма", _ => code
    };

    public static string DisplayCode(string category,string code)
    {
        string label=CodeLabel(category,code);
        return label==code ? code : $"{label} ({code})";
    }
}
