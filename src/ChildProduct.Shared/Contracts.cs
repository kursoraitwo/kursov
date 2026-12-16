namespace ChildProduct.Shared;

public sealed class LoginRequest
{
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class RegisterRequest
{
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class ChangePasswordRequest
{
    public string OldPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}

public sealed class LoginResponse
{
    public string Token { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public UserDto User { get; set; } = new();
}

public sealed class UserDto
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public int RoleId { get; set; }
    public string RoleCode { get; set; } = "";
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class UserSave
{
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Password { get; set; }
}

public sealed class RoleDto
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class RoleSave
{
    public string Name { get; set; } = "";
}

public sealed class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string TargetAudience { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public int? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ProductSave
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string TargetAudience { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public int? OwnerId { get; set; }
}

public sealed class ComponentDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string TypeName { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ComponentSave
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "Active";
}

public sealed class InitiativeDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int? ComponentId { get; set; }
    public string? ComponentName { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Priority { get; set; } = "";
    public string PriorityName { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public int ProposedBy { get; set; }
    public string ProposedByName { get; set; } = "";
    public int? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? DecisionAt { get; set; }
    public string DecisionComment { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class InitiativeSave
{
    public int ProductId { get; set; }
    public int? ComponentId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Priority { get; set; } = "";
}

public sealed class DecisionRequest
{
    public string Decision { get; set; } = "";
    public string Comment { get; set; } = "";
}

public sealed class TaskDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int? InitiativeId { get; set; }
    public string? InitiativeTitle { get; set; }
    public int? ComponentId { get; set; }
    public string? ComponentName { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public string Status { get; set; } = "New";
    public string Priority { get; set; } = "";
    public string PriorityName { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class TaskSave
{
    public int ProductId { get; set; }
    public int? InitiativeId { get; set; }
    public int? ComponentId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int? AssigneeId { get; set; }
    public string Status { get; set; } = "New";
    public string Priority { get; set; } = "";
    public DateOnly? DueDate { get; set; }
}

public sealed class TaskStatusRequest
{
    public string Status { get; set; } = "";
}

public sealed class RiskDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int? InitiativeId { get; set; }
    public string? InitiativeTitle { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Level { get; set; } = "";
    public string LevelName { get; set; } = "";
    public int Probability { get; set; }
    public int Impact { get; set; }
    public string Mitigation { get; set; } = "";
    public int? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public string Status { get; set; } = "Open";
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class RiskSave
{
    public int ProductId { get; set; }
    public int? InitiativeId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Level { get; set; } = "";
    public int Probability { get; set; } = 1;
    public int Impact { get; set; } = 1;
    public string Mitigation { get; set; } = "";
    public int? OwnerId { get; set; }
    public string Status { get; set; } = "Open";
}

public sealed class KpiDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int? ComponentId { get; set; }
    public string? ComponentName { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Unit { get; set; } = "";
    public string UnitName { get; set; } = "";
    public string Direction { get; set; } = "HigherIsBetter";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class KpiSave
{
    public int ProductId { get; set; }
    public int? ComponentId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Direction { get; set; } = "HigherIsBetter";
}

public sealed class KpiValueDto
{
    public int Id { get; set; }
    public int KpiId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public decimal? PlanValue { get; set; }
    public decimal? ActualValue { get; set; }
    public string Comment { get; set; } = "";
    public int UpdatedBy { get; set; }
    public string UpdatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class KpiValueSave
{
    public DateOnly PeriodStart { get; set; }
    public decimal? PlanValue { get; set; }
    public decimal? ActualValue { get; set; }
    public string Comment { get; set; } = "";
}

public sealed class DictionaryItemDto
{
    public int Id { get; set; }
    public string Category { get; set; } = "";
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class DictionarySave
{
    public string Category { get; set; } = "";
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class DocumentDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int? InitiativeId { get; set; }
    public string? InitiativeTitle { get; set; }
    public string Title { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Size { get; set; }
    public int UploadedBy { get; set; }
    public string UploadedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class DocumentUpload
{
    public int ProductId { get; set; }
    public int? InitiativeId { get; set; }
    public string Title { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public string ContentBase64 { get; set; } = "";
}

public sealed class AuditDto
{
    public long Id { get; set; }
    public int? UserId { get; set; }
    public string? UserName { get; set; }
    public string? Login { get; set; }
    public string Action { get; set; } = "";
    public string Entity { get; set; } = "";
    public string? EntityId { get; set; }
    public string Details { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class ReportSummary
{
    public int? ProductId { get; set; }
    public string ProductName { get; set; } = "Все продукты";
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int InitiativesTotal { get; set; }
    public int InitiativesApproved { get; set; }
    public int InitiativesRejected { get; set; }
    public int InitiativesPending { get; set; }
    public int TasksTotal { get; set; }
    public int TasksDone { get; set; }
    public int TasksOverdue { get; set; }
    public decimal? TaskCompletionPercent { get; set; }
    public int RisksOpen { get; set; }
    public List<ReportKpi> Kpis { get; set; } = [];
}

public sealed class ReportKpi
{
    public int KpiId { get; set; }
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Direction { get; set; } = "";
    public DateOnly PeriodStart { get; set; }
    public decimal? PlanValue { get; set; }
    public decimal? ActualValue { get; set; }
    public decimal? Variance { get; set; }
    public decimal? AchievementPercent { get; set; }
}

public sealed class ErrorResponse
{
    public string Message { get; set; } = "";
    public Dictionary<string, string[]>? Errors { get; set; }
}
