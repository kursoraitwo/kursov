using System.Text.RegularExpressions;

namespace ChildProduct.Shared;

public sealed class ValidationResult
{
    public Dictionary<string, string[]> Errors { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsValid => Errors.Count == 0;
    public void Add(string field, string message) => Errors[field] = [message];
    public void Required(string field, string? value, int max = 200)
    {
        if (string.IsNullOrWhiteSpace(value)) Add(field, "Поле обязательно.");
        else if (value.Trim().Length > max) Add(field, $"Не более {max} символов.");
    }
    public void Max(string field, string? value, int max)
    {
        if (value?.Length > max) Add(field, $"Не более {max} символов.");
    }
    public void OneOf(string field, string? value, IEnumerable<string> values)
    {
        if (string.IsNullOrWhiteSpace(value) || !values.Contains(value, StringComparer.Ordinal)) Add(field, "Недопустимое значение.");
    }
    public void Positive(string field, int value)
    {
        if (value <= 0) Add(field, "Выберите значение.");
    }
    public void OptionalPositive(string field, int? value)
    {
        if (value is <= 0) Add(field, "Выберите существующее значение.");
    }
    public void Password(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 8 || value.Length > 128) Add(field, "Пароль: от 8 до 128 символов.");
    }
    public void Login(string value)
    {
        Required(nameof(Login), value, 64);
        if (string.IsNullOrEmpty(value) || value.Length < 3 || !Regex.IsMatch(value, @"^[A-Za-z0-9_.@-]+$")) Add(nameof(Login), "Логин: от 3 до 64 латинских букв, цифр, . _ @ -.");
    }
    public void Number(string field, decimal? value)
    {
        if (value is < 0 || value is > 99999999999999.9999m) Add(field, "Число должно быть от 0 до 99999999999999.9999.");
        if (value is { } number && decimal.Round(number, 4) != number) Add(field, "Не более 4 знаков после запятой.");
    }
}

public static class ModelValidation
{
    public static ValidationResult Login(LoginRequest m) { var v = new ValidationResult(); v.Login(m.Login); if (string.IsNullOrWhiteSpace(m.Password) || m.Password.Length > 128) v.Add(nameof(m.Password), "Введите пароль (не более 128 символов)."); return v; }
    public static ValidationResult Register(RegisterRequest m) { var v = new ValidationResult(); v.Login(m.Login); v.Required(nameof(m.FullName), m.FullName, 200); v.Password(nameof(m.Password), m.Password); return v; }
    public static ValidationResult ChangePassword(ChangePasswordRequest m) { var v = new ValidationResult(); if (string.IsNullOrWhiteSpace(m.OldPassword) || m.OldPassword.Length > 128) v.Add(nameof(m.OldPassword), "Введите текущий пароль."); v.Password(nameof(m.NewPassword), m.NewPassword); return v; }
    public static ValidationResult User(UserSave m, bool create) { var v = new ValidationResult(); v.Login(m.Login); v.Required(nameof(m.FullName), m.FullName, 200); if (m.RoleId is < 1 or > 4) v.Add(nameof(m.RoleId), "Выберите роль."); if (create || !string.IsNullOrEmpty(m.Password)) v.Password(nameof(m.Password), m.Password); return v; }
    public static ValidationResult Role(RoleSave m) { var v = new ValidationResult(); v.Required(nameof(m.Name),m.Name,100); return v; }
    public static ValidationResult Product(ProductSave m) { var v = new ValidationResult(); v.Required(nameof(m.Name), m.Name, 200); v.Max(nameof(m.Description), m.Description, 2000); v.Max(nameof(m.TargetAudience), m.TargetAudience, 500); v.OneOf(nameof(m.Status), m.Status, Statuses.Product); v.OptionalPositive(nameof(m.OwnerId), m.OwnerId); return v; }
    public static ValidationResult Component(ComponentSave m) { var v = new ValidationResult(); v.Positive(nameof(m.ProductId), m.ProductId); v.Required(nameof(m.Name), m.Name, 200); v.Required(nameof(m.Type), m.Type, 64); v.Max(nameof(m.Description), m.Description, 2000); v.OneOf(nameof(m.Status), m.Status, Statuses.Component); return v; }
    public static ValidationResult Initiative(InitiativeSave m) { var v = new ValidationResult(); v.Positive(nameof(m.ProductId), m.ProductId); v.OptionalPositive(nameof(m.ComponentId), m.ComponentId); v.Required(nameof(m.Title), m.Title, 250); v.Required(nameof(m.Priority), m.Priority, 64); v.Max(nameof(m.Description), m.Description, 4000); return v; }
    public static ValidationResult Decision(DecisionRequest m) { var v = new ValidationResult(); v.OneOf(nameof(m.Decision), m.Decision, Statuses.Decisions); v.Max(nameof(m.Comment), m.Comment, 2000); if (m.Decision == "Rejected") v.Required(nameof(m.Comment), m.Comment, 2000); return v; }
    public static ValidationResult Task(TaskSave m) { var v = new ValidationResult(); v.Positive(nameof(m.ProductId), m.ProductId); v.OptionalPositive(nameof(m.InitiativeId), m.InitiativeId); v.OptionalPositive(nameof(m.ComponentId), m.ComponentId); v.OptionalPositive(nameof(m.AssigneeId), m.AssigneeId); v.Required(nameof(m.Title), m.Title, 250); v.Required(nameof(m.Priority), m.Priority, 64); v.Max(nameof(m.Description), m.Description, 4000); v.OneOf(nameof(m.Status), m.Status, Statuses.Task); return v; }
    public static ValidationResult TaskStatus(TaskStatusRequest m) { var v = new ValidationResult(); v.OneOf(nameof(m.Status), m.Status, Statuses.Task); return v; }
    public static ValidationResult Risk(RiskSave m) { var v = new ValidationResult(); v.Positive(nameof(m.ProductId), m.ProductId); v.OptionalPositive(nameof(m.InitiativeId), m.InitiativeId); v.OptionalPositive(nameof(m.OwnerId), m.OwnerId); v.Required(nameof(m.Title), m.Title, 250); v.Required(nameof(m.Level), m.Level, 64); v.Max(nameof(m.Description), m.Description, 4000); v.Max(nameof(m.Mitigation), m.Mitigation, 4000); v.OneOf(nameof(m.Status), m.Status, Statuses.Risk); if (m.Probability is < 1 or > 5) v.Add(nameof(m.Probability), "От 1 до 5."); if (m.Impact is < 1 or > 5) v.Add(nameof(m.Impact), "От 1 до 5."); return v; }
    public static ValidationResult Kpi(KpiSave m) { var v = new ValidationResult(); v.Positive(nameof(m.ProductId), m.ProductId); v.OptionalPositive(nameof(m.ComponentId), m.ComponentId); v.Required(nameof(m.Name), m.Name, 200); v.Required(nameof(m.Unit), m.Unit, 64); v.Max(nameof(m.Description), m.Description, 2000); v.OneOf(nameof(m.Direction), m.Direction, Statuses.Direction); return v; }
    public static ValidationResult KpiValue(KpiValueSave m) { var v = new ValidationResult(); if (m.PeriodStart == default || m.PeriodStart.Year < 2000 || m.PeriodStart.Year > 2100) v.Add(nameof(m.PeriodStart), "Период: от 2000 до 2100 года."); if (m.PlanValue is null && m.ActualValue is null) v.Add(nameof(m.PlanValue), "Введите план или факт."); v.Number(nameof(m.PlanValue), m.PlanValue); v.Number(nameof(m.ActualValue), m.ActualValue); v.Max(nameof(m.Comment), m.Comment, 2000); return v; }
    public static ValidationResult Dictionary(DictionarySave m) { var v = new ValidationResult(); v.OneOf(nameof(m.Category), m.Category, DictionaryCodes.Categories); v.Required(nameof(m.Code), m.Code, 64); if (!string.IsNullOrEmpty(m.Code) && !Regex.IsMatch(m.Code, @"^[A-Za-z0-9_-]+$")) v.Add(nameof(m.Code), "Код: латинские буквы, цифры, _ или -."); v.Required(nameof(m.Name), m.Name, 120); if (m.SortOrder is < 0 or > 10000) v.Add(nameof(m.SortOrder), "От 0 до 10000."); return v; }
    public static ValidationResult Document(DocumentUpload m) { var v = new ValidationResult(); v.Positive(nameof(m.ProductId), m.ProductId); v.OptionalPositive(nameof(m.InitiativeId), m.InitiativeId); v.Required(nameof(m.Title), m.Title, 250); v.Required(nameof(m.FileName), m.FileName, 255); v.Required(nameof(m.ContentType), m.ContentType, 150); if (m.FileName is not null && m.FileName.IndexOfAny(['/', '\\', '\0', '\r', '\n']) >= 0) v.Add(nameof(m.FileName), "Имя файла не должно содержать пути или управляющих символов."); if (string.IsNullOrWhiteSpace(m.ContentBase64) || m.ContentBase64.Length > 14_000_000) v.Add(nameof(m.ContentBase64), "Файл: от 1 байта до 10 МБ."); return v; }
    public static ValidationResult Report(DateOnly from, DateOnly to) { var v = new ValidationResult(); if (from == default || to == default || from > to || from.Year < 2000 || to.Year > 2100) v.Add("From", "Укажите корректный диапазон дат (2000–2100), начало не позже конца."); return v; }
}

public static class KpiCalculations
{
    public static decimal? Achievement(decimal? plan, decimal? actual, string direction)
    {
        if (plan is null || actual is null) return null;
        if (plan == 0 && actual == 0) return 100m;
        if (direction == "HigherIsBetter") return plan == 0 ? null : decimal.Round(actual.Value / plan.Value * 100m, 2);
        return actual == 0 ? null : decimal.Round(plan.Value / actual.Value * 100m, 2);
    }
    public static decimal? Completion(int total, int done) => total == 0 ? null : decimal.Round((decimal)done / total * 100m, 2);
    public static DateOnly Month(DateOnly date) => new(date.Year, date.Month, 1);
}
