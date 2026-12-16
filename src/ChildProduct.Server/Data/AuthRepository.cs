using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed class UserRecord
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public int RoleId { get; set; }
    public string RoleCode { get; set; } = "";
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; }
    public byte[] Hash { get; set; } = [];
    public byte[] Salt { get; set; } = [];
    public int Iterations { get; set; }
    public Guid SecurityStamp { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public UserDto ToDto() => new() { Id=Id,Login=Login,FullName=FullName,RoleId=RoleId,RoleCode=RoleCode,RoleName=RoleName,IsActive=IsActive,CreatedAt=CreatedAt,UpdatedAt=UpdatedAt };
}

public sealed partial class SqlRepository
{
    private const string UserSelect = "SELECT u.Id,u.Login,u.FullName,u.RoleId,r.Code AS RoleCode,r.Name AS RoleName,u.IsActive,u.PasswordHash,u.PasswordSalt,u.PasswordIterations,u.SecurityStamp,u.CreatedAt,u.UpdatedAt FROM dbo.Users u JOIN dbo.Roles r ON r.Id=u.RoleId";

    private static UserRecord MapUser(SqlDataReader r) => new() { Id=I(r,"Id"),Login=S(r,"Login"),FullName=S(r,"FullName"),RoleId=I(r,"RoleId"),RoleCode=S(r,"RoleCode"),RoleName=S(r,"RoleName"),IsActive=B(r,"IsActive"),Hash=Bytes(r,"PasswordHash"),Salt=Bytes(r,"PasswordSalt"),Iterations=I(r,"PasswordIterations"),SecurityStamp=r.GetGuid(r.GetOrdinal("SecurityStamp")),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };

    public Task<UserRecord?> GetUserByLogin(string login, CancellationToken ct) => One(UserSelect + " WHERE u.Login=@Login", MapUser, ct, ("@Login",login));
    public Task<UserRecord?> GetUserById(int id, CancellationToken ct) => One(UserSelect + " WHERE u.Id=@Id", MapUser, ct, ("@Id",id));

    public async Task<IReadOnlyList<UserDto>> Users(string? search, bool? active, CancellationToken ct)
    {
        var users = await Query(UserSelect + " WHERE (@Search IS NULL OR CHARINDEX(@Search,u.Login)>0 OR CHARINDEX(@Search,u.FullName)>0) AND (@Active IS NULL OR u.IsActive=@Active) ORDER BY u.FullName", MapUser, ct, ("@Search",search),("@Active",active));
        return users.Select(u => u.ToDto()).ToArray();
    }

    public async Task<IReadOnlyList<UserDto>> Assignees(CancellationToken ct)
    {
        var users = await Query(UserSelect + " WHERE u.IsActive=1 ORDER BY u.FullName", MapUser, ct);
        return users.Select(u => u.ToDto()).ToArray();
    }

    public Task<IReadOnlyList<RoleDto>> Roles(CancellationToken ct) => Query("SELECT Id,Code,Name FROM dbo.Roles ORDER BY Id", r => new RoleDto { Id=I(r,"Id"),Code=S(r,"Code"),Name=S(r,"Name") }, ct);
    public Task<RoleDto?> Role(int id, CancellationToken ct) => One("SELECT Id,Code,Name FROM dbo.Roles WHERE Id=@Id",r => new RoleDto { Id=I(r,"Id"),Code=S(r,"Code"),Name=S(r,"Name") },ct,("@Id",id));

    public async Task UpdateRole(int id, RoleSave model, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Role(model));
        await Write(async (c,tx) =>
        {
            RoleDto? role=await One(c,tx,"SELECT Id,Code,Name FROM dbo.Roles WHERE Id=@Id",r => new RoleDto { Id=I(r,"Id"),Code=S(r,"Code"),Name=S(r,"Name") },ct,("@Id",id));
            if (role is null) throw DomainException.NotFound("Роль");
            await Execute(c,tx,"UPDATE dbo.Roles SET Name=@Name WHERE Id=@Id",ct,("@Id",id),("@Name",model.Name.Trim()));
            await Audit(c,tx,actor,"RoleUpdated","Roles",id.ToString(),new { role.Code,PreviousName=role.Name,Name=model.Name.Trim() },ct);
            return true;
        },ct);
    }

    public async Task<int> Register(RegisterRequest model, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Register(model));
        PasswordMaterial password = PasswordHasher.Create(model.Password);
        return await Write(async (c,tx) =>
        {
            if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.Users WHERE Login=@Login",ct,("@Login",model.Login)) is int count && count > 0) throw DomainException.Conflict("Пользователь с таким логином уже существует.");
            int id = await Insert(c,tx,"INSERT dbo.Users(Login,FullName,RoleId,PasswordHash,PasswordSalt,PasswordIterations,IsActive) VALUES(@Login,@Name,4,@Hash,@Salt,@Iterations,0)",ct,("@Login",model.Login.Trim()),("@Name",model.FullName.Trim()),("@Hash",password.Hash),("@Salt",password.Salt),("@Iterations",password.Iterations));
            await Audit(c,tx,id,"UserRegistered","Users",id.ToString(),new { model.Login, Role="Analyst", IsActive=false },ct);
            return id;
        },ct);
    }

    public async Task<int> CreateUser(UserSave model, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.User(model,true));
        PasswordMaterial password = PasswordHasher.Create(model.Password!);
        return await Write(async (c,tx) =>
        {
            if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.Users WHERE Login=@Login",ct,("@Login",model.Login)) is int count && count > 0) throw DomainException.Conflict("Пользователь с таким логином уже существует.");
            int id = await Insert(c,tx,"INSERT dbo.Users(Login,FullName,RoleId,PasswordHash,PasswordSalt,PasswordIterations,IsActive) VALUES(@Login,@Name,@Role,@Hash,@Salt,@Iterations,@Active)",ct,("@Login",model.Login.Trim()),("@Name",model.FullName.Trim()),("@Role",model.RoleId),("@Hash",password.Hash),("@Salt",password.Salt),("@Iterations",password.Iterations),("@Active",model.IsActive));
            await Audit(c,tx,actor,"UserCreated","Users",id.ToString(),new { model.Login, model.RoleId, model.IsActive },ct);
            return id;
        },ct);
    }

    public async Task UpdateUser(int id, UserSave model, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.User(model,false));
        PasswordMaterial? password = string.IsNullOrEmpty(model.Password) ? null : PasswordHasher.Create(model.Password);
        await Write(async (c,tx) =>
        {
            UserRecord? current = await One(c,tx,UserSelect + " WHERE u.Id=@Id",MapUser,ct,("@Id",id));
            if (current is null) throw DomainException.NotFound("Пользователь");
            if (current.IsActive && current.RoleId == 1 && (model.RoleId != 1 || !model.IsActive)) await EnsureNotLastAdmin(c,tx,id,ct);
            int changed = await Execute(c,tx,"UPDATE dbo.Users SET Login=@Login,FullName=@Name,RoleId=@Role,IsActive=@Active,UpdatedAt=SYSUTCDATETIME(),PasswordHash=COALESCE(@Hash,PasswordHash),PasswordSalt=COALESCE(@Salt,PasswordSalt),PasswordIterations=COALESCE(@Iterations,PasswordIterations),SecurityStamp=CASE WHEN @Hash IS NOT NULL THEN NEWID() ELSE SecurityStamp END WHERE Id=@Id",ct,("@Id",id),("@Login",model.Login.Trim()),("@Name",model.FullName.Trim()),("@Role",model.RoleId),("@Active",model.IsActive),("@Hash",password?.Hash),("@Salt",password?.Salt),("@Iterations",password?.Iterations));
            if (changed == 0) throw DomainException.NotFound("Пользователь");
            await Audit(c,tx,actor,"UserUpdated","Users",id.ToString(),new { model.Login, model.RoleId, model.IsActive, PasswordReset=password is not null },ct);
            return true;
        },ct);
    }

    public async Task DeactivateUser(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            UserRecord? current = await One(c,tx,UserSelect + " WHERE u.Id=@Id",MapUser,ct,("@Id",id));
            if (current is null) throw DomainException.NotFound("Пользователь");
            if (current.IsActive && current.RoleId == 1) await EnsureNotLastAdmin(c,tx,id,ct);
            if (id == actor) throw DomainException.Conflict("Нельзя деактивировать собственную активную учётную запись.");
            await Execute(c,tx,"UPDATE dbo.Users SET IsActive=0,SecurityStamp=NEWID(),UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"UserDeactivated","Users",id.ToString(),new { current.Login },ct);
            return true;
        },ct);
    }

    private static async Task EnsureNotLastAdmin(SqlConnection c, SqlTransaction tx, int id, CancellationToken ct)
    {
        object? value = await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE RoleId=1 AND IsActive=1 AND Id<>@Id",ct,("@Id",id));
        if (value is int count && count == 0) throw DomainException.Conflict("Нельзя деактивировать или понизить последнего активного администратора.");
    }

    public async Task ChangePassword(int id, ChangePasswordRequest model, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.ChangePassword(model));
        UserRecord? current = await GetUserById(id,ct);
        if (current is null || !PasswordHasher.Verify(model.OldPassword,current.Hash,current.Salt,current.Iterations)) throw new DomainException(400,"Неверный текущий пароль.");
        PasswordMaterial password = PasswordHasher.Create(model.NewPassword);
        await Write(async (c,tx) =>
        {
            await Execute(c,tx,"UPDATE dbo.Users SET PasswordHash=@Hash,PasswordSalt=@Salt,PasswordIterations=@Iterations,SecurityStamp=NEWID(),UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Hash",password.Hash),("@Salt",password.Salt),("@Iterations",password.Iterations));
            await Audit(c,tx,id,"PasswordChanged","Users",id.ToString(),null,ct);
            return true;
        },ct);
    }

    public async Task Logout(int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            await Execute(c,tx,"UPDATE dbo.Users SET SecurityStamp=NEWID(),UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",actor));
            await Audit(c,tx,actor,"Logout","Auth",actor.ToString(),null,ct);
            return true;
        },ct);
    }

    public async Task Log(int? actor, string action, string entity, string? id, object? details, CancellationToken ct)
    {
        await using SqlConnection c = await Open(ct);
        await Audit(c,null,actor,action,entity,id,details,ct);
    }
}
