using ChildProduct.Shared;

namespace ChildProduct.Server.Security;

public sealed class DomainException(int status, string message, Dictionary<string, string[]>? errors = null) : Exception(message)
{
    public int Status { get; } = status;
    public Dictionary<string, string[]>? Errors { get; } = errors;
    public static DomainException NotFound(string entity = "Запись") => new(404, $"{entity}: запись не найдена.");
    public static DomainException Conflict(string message) => new(409, message);
    public static void Validate(ValidationResult result)
    {
        if (!result.IsValid) throw new DomainException(400, "Проверьте введённые данные.", result.Errors);
    }
}
