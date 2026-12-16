namespace ChildProduct.Shared;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Head = "Head";
    public const string ProductManager = "ProductManager";
    public const string Analyst = "Analyst";
    public const string ManagerOrHead = ProductManager + "," + Head;
    public const string Reports = ProductManager + "," + Head + "," + Analyst;

    public static string Label(string role) => role switch
    {
        Admin => "Администратор", Head => "Руководитель", ProductManager => "Менеджер продукта", Analyst => "Аналитик", _ => role
    };
    public static bool Known(string role) => role is Admin or Head or ProductManager or Analyst;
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

    public static string Label(string status) => status switch
    {
        "Draft" => "Черновик", "Active" => "Активен", "Archived" => "Архив",
        "Pending" => "На согласовании", "Approved" => "Утверждена", "Rejected" => "Отклонена",
        "New" => "Новая", "InProgress" => "В работе", "Done" => "Выполнена", "Blocked" => "Заблокирована",
        "Open" => "Открыт", "Closed" => "Закрыт", "HigherIsBetter" => "Больше — лучше", "LowerIsBetter" => "Меньше — лучше", _ => status
    };
}

public static class DictionaryCodes
{
    public const string ComponentType = "ComponentType";
    public const string Priority = "Priority";
    public const string RiskLevel = "RiskLevel";
    public const string KpiUnit = "KpiUnit";
    public static readonly string[] Categories = [ComponentType, Priority, RiskLevel, KpiUnit];
    public static string Label(string value) => value switch
    {
        ComponentType => "Тип компонента", Priority => "Приоритет", RiskLevel => "Уровень риска", KpiUnit => "Единица KPI", _ => value
    };
}
