using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private const string InitiativeSelect = "SELECT i.Id,i.ProductId,p.Name AS ProductName,i.ComponentId,c.Name AS ComponentName,i.Title,i.Description,i.Priority,COALESCE(d.Name,i.Priority) AS PriorityName,i.Status,i.ProposedBy,u.FullName AS ProposedByName,i.ApprovedBy,h.FullName AS ApprovedByName,i.DecisionAt,i.DecisionComment,i.CreatedAt,i.UpdatedAt FROM dbo.Initiatives i JOIN dbo.Products p ON p.Id=i.ProductId LEFT JOIN dbo.Components c ON c.Id=i.ComponentId JOIN dbo.Users u ON u.Id=i.ProposedBy LEFT JOIN dbo.Users h ON h.Id=i.ApprovedBy LEFT JOIN dbo.DictionaryItems d ON d.Category=N'Priority' AND d.Code COLLATE DATABASE_DEFAULT=i.Priority";
    private const string TaskSelect = "SELECT t.Id,t.ProductId,p.Name AS ProductName,t.InitiativeId,i.Title AS InitiativeTitle,t.ComponentId,c.Name AS ComponentName,t.Title,t.Description,t.AssigneeId,a.FullName AS AssigneeName,t.CreatedBy,u.FullName AS CreatedByName,t.Status,t.Priority,COALESCE(d.Name,t.Priority) AS PriorityName,t.DueDate,t.CreatedAt,t.UpdatedAt FROM dbo.Tasks t JOIN dbo.Products p ON p.Id=t.ProductId LEFT JOIN dbo.Initiatives i ON i.Id=t.InitiativeId LEFT JOIN dbo.Components c ON c.Id=t.ComponentId LEFT JOIN dbo.Users a ON a.Id=t.AssigneeId JOIN dbo.Users u ON u.Id=t.CreatedBy LEFT JOIN dbo.DictionaryItems d ON d.Category=N'Priority' AND d.Code COLLATE DATABASE_DEFAULT=t.Priority";
    private const string RiskSelect = "SELECT r.Id,r.ProductId,p.Name AS ProductName,r.InitiativeId,i.Title AS InitiativeTitle,r.Title,r.Description,r.Level,COALESCE(d.Name,r.Level) AS LevelName,r.Probability,r.Impact,r.Mitigation,r.OwnerId,o.FullName AS OwnerName,r.Status,r.CreatedBy,u.FullName AS CreatedByName,r.CreatedAt,r.UpdatedAt FROM dbo.Risks r JOIN dbo.Products p ON p.Id=r.ProductId LEFT JOIN dbo.Initiatives i ON i.Id=r.InitiativeId LEFT JOIN dbo.Users o ON o.Id=r.OwnerId JOIN dbo.Users u ON u.Id=r.CreatedBy LEFT JOIN dbo.DictionaryItems d ON d.Category=N'RiskLevel' AND d.Code COLLATE DATABASE_DEFAULT=r.Level";

    private static InitiativeDto MapInitiative(SqlDataReader r) => new() { Id=I(r,"Id"),ProductId=I(r,"ProductId"),ProductName=S(r,"ProductName"),ComponentId=NI(r,"ComponentId"),ComponentName=NS(r,"ComponentName"),Title=S(r,"Title"),Description=S(r,"Description"),Priority=S(r,"Priority"),PriorityName=S(r,"PriorityName"),Status=S(r,"Status"),ProposedBy=I(r,"ProposedBy"),ProposedByName=S(r,"ProposedByName"),ApprovedBy=NI(r,"ApprovedBy"),ApprovedByName=NS(r,"ApprovedByName"),DecisionAt=NDT(r,"DecisionAt"),DecisionComment=S(r,"DecisionComment"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
    private static TaskDto MapTask(SqlDataReader r) => new() { Id=I(r,"Id"),ProductId=I(r,"ProductId"),ProductName=S(r,"ProductName"),InitiativeId=NI(r,"InitiativeId"),InitiativeTitle=NS(r,"InitiativeTitle"),ComponentId=NI(r,"ComponentId"),ComponentName=NS(r,"ComponentName"),Title=S(r,"Title"),Description=S(r,"Description"),AssigneeId=NI(r,"AssigneeId"),AssigneeName=NS(r,"AssigneeName"),CreatedBy=I(r,"CreatedBy"),CreatedByName=S(r,"CreatedByName"),Status=S(r,"Status"),Priority=S(r,"Priority"),PriorityName=S(r,"PriorityName"),DueDate=NDate(r,"DueDate"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
    private static RiskDto MapRisk(SqlDataReader r) => new() { Id=I(r,"Id"),ProductId=I(r,"ProductId"),ProductName=S(r,"ProductName"),InitiativeId=NI(r,"InitiativeId"),InitiativeTitle=NS(r,"InitiativeTitle"),Title=S(r,"Title"),Description=S(r,"Description"),Level=S(r,"Level"),LevelName=S(r,"LevelName"),Probability=I(r,"Probability"),Impact=I(r,"Impact"),Mitigation=S(r,"Mitigation"),OwnerId=NI(r,"OwnerId"),OwnerName=NS(r,"OwnerName"),Status=S(r,"Status"),CreatedBy=I(r,"CreatedBy"),CreatedByName=S(r,"CreatedByName"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };

    public Task<IReadOnlyList<InitiativeDto>> Initiatives(int? productId, string? status, string? search, CancellationToken ct) => Query(InitiativeSelect + " WHERE (@Product IS NULL OR i.ProductId=@Product) AND (@Status IS NULL OR i.Status=@Status) AND (@Search IS NULL OR CHARINDEX(@Search,i.Title)>0 OR CHARINDEX(@Search,i.Description)>0) ORDER BY i.CreatedAt DESC,i.Id DESC",MapInitiative,ct,("@Product",productId),("@Status",status),("@Search",search));
    public Task<InitiativeDto?> Initiative(int id, CancellationToken ct) => One(InitiativeSelect + " WHERE i.Id=@Id",MapInitiative,ct,("@Id",id));

    public async Task<int> CreateInitiative(InitiativeSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Initiative(m));
        return await Write(async (c,tx) =>
        {
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureComponent(c,tx,m.ComponentId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.Priority,m.Priority,ct);
            int id = await Insert(c,tx,"INSERT dbo.Initiatives(ProductId,ComponentId,Title,Description,Priority,Status,ProposedBy) VALUES(@Product,@Component,@Title,@Description,@Priority,N'Draft',@Actor)",ct,("@Product",m.ProductId),("@Component",m.ComponentId),("@Title",m.Title.Trim()),("@Description",m.Description ?? ""),("@Priority",m.Priority),("@Actor",actor));
            await Audit(c,tx,actor,"InitiativeCreated","Initiatives",id.ToString(),new { m.Title,m.ProductId,Status="Draft" },ct);
            return id;
        },ct);
    }

    public async Task UpdateInitiative(int id, InitiativeSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Initiative(m));
        await Write(async (c,tx) =>
        {
            InitiativeDto? old = await One(c,tx,InitiativeSelect + " WHERE i.Id=@Id",MapInitiative,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Инициатива");
            if (old.Status is not ("Draft" or "Rejected")) throw DomainException.Conflict("Редактирование доступно для черновика или отклонённой инициативы. Отзовите инициативу с согласования, если нужно внести изменения.");
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureComponent(c,tx,m.ComponentId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.Priority,m.Priority,ct,old.Priority);
            if (old.ProductId != m.ProductId) await EnsureNoInitiativeChildren(c,tx,id,ct);
            await Execute(c,tx,"UPDATE dbo.Initiatives SET ProductId=@Product,ComponentId=@Component,Title=@Title,Description=@Description,Priority=@Priority,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Product",m.ProductId),("@Component",m.ComponentId),("@Title",m.Title.Trim()),("@Description",m.Description ?? ""),("@Priority",m.Priority));
            await Audit(c,tx,actor,"InitiativeUpdated","Initiatives",id.ToString(),new { m.Title,m.ProductId },ct);
            return true;
        },ct);
    }

    private static async Task EnsureNoInitiativeChildren(SqlConnection c, SqlTransaction tx, int id, CancellationToken ct)
    {
        object? value = await Scalar(c,tx,"SELECT (SELECT COUNT(*) FROM dbo.Tasks WHERE InitiativeId=@Id)+(SELECT COUNT(*) FROM dbo.Risks WHERE InitiativeId=@Id)+(SELECT COUNT(*) FROM dbo.Documents WHERE InitiativeId=@Id)",ct,("@Id",id));
        if (value is int n && n > 0) throw DomainException.Conflict("Нельзя перенести инициативу с привязанными данными в другой продукт.");
    }

    public async Task DeleteInitiative(int id, int actor, bool admin, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            var old = await One(c,tx,"SELECT Status FROM dbo.Initiatives WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id",r => S(r,"Status"),ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Инициатива");
            if (old == "Approved" && !admin) throw new DomainException(403,"Удаление утверждённой инициативы доступно только администратору.");
            await Execute(c,tx,"DELETE dbo.Initiatives WHERE Id=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"InitiativeDeleted","Initiatives",id.ToString(),new { PreviousStatus=old, AdminOverride=admin && old=="Approved" },ct);
            return true;
        },ct);
    }

    public async Task SubmitInitiative(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            var old = await One(c,tx,"SELECT Status FROM dbo.Initiatives WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id",r => S(r,"Status"),ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Инициатива");
            if (old is not ("Draft" or "Rejected")) throw DomainException.Conflict("На согласование можно отправить черновик или отклонённую инициативу.");
            await Execute(c,tx,"UPDATE dbo.Initiatives SET Status=N'Pending',ApprovedBy=NULL,DecisionAt=NULL,DecisionComment=N'',UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"InitiativeSubmitted","Initiatives",id.ToString(),new { PreviousStatus=old,Status="Pending" },ct);
            return true;
        },ct);
    }

    public async Task WithdrawInitiative(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            var old = await One(c,tx,"SELECT Status FROM dbo.Initiatives WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id",r => S(r,"Status"),ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Инициатива");
            if (old != "Pending") throw DomainException.Conflict("Отозвать можно только инициативу на согласовании.");
            await Execute(c,tx,"UPDATE dbo.Initiatives SET Status=N'Draft',ApprovedBy=NULL,DecisionAt=NULL,DecisionComment=N'',UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id));
            await Audit(c,tx,actor,"InitiativeWithdrawn","Initiatives",id.ToString(),new { PreviousStatus=old,Status="Draft" },ct);
            return true;
        },ct);
    }

    public async Task DecideInitiative(int id, DecisionRequest m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Decision(m));
        await Write(async (c,tx) =>
        {
            var old = await One(c,tx,"SELECT Status FROM dbo.Initiatives WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id",r => S(r,"Status"),ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Инициатива");
            if (old != "Pending") throw DomainException.Conflict("Решение можно принять только по инициативе на согласовании.");
            await Execute(c,tx,"UPDATE dbo.Initiatives SET Status=@Status,ApprovedBy=@Actor,DecisionAt=SYSUTCDATETIME(),DecisionComment=@Comment,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Status",m.Decision),("@Actor",actor),("@Comment",m.Comment ?? ""));
            await Audit(c,tx,actor,"InitiativeDecision","Initiatives",id.ToString(),new { Decision=m.Decision,m.Comment },ct);
            return true;
        },ct);
    }

    public Task<IReadOnlyList<TaskDto>> Tasks(int? productId, string? status, string? search, CancellationToken ct, int? assignee = null) => Query(TaskSelect + " WHERE (@Assignee IS NULL OR t.AssigneeId=@Assignee) AND (@Product IS NULL OR t.ProductId=@Product) AND (@Status IS NULL OR t.Status=@Status) AND (@Search IS NULL OR CHARINDEX(@Search,t.Title)>0 OR CHARINDEX(@Search,t.Description)>0) ORDER BY CASE WHEN t.DueDate IS NULL THEN 1 ELSE 0 END,t.DueDate,t.Id DESC",MapTask,ct,("@Product",productId),("@Status",status),("@Search",search),("@Assignee",assignee));
    public Task<TaskDto?> Task(int id, CancellationToken ct, int? assignee = null) => One(TaskSelect + " WHERE t.Id=@Id AND (@Assignee IS NULL OR t.AssigneeId=@Assignee)",MapTask,ct,("@Id",id),("@Assignee",assignee));

    public async Task<int> CreateTask(TaskSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Task(m));
        return await Write(async (c,tx) =>
        {
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureComponent(c,tx,m.ComponentId,m.ProductId,ct); await EnsureInitiative(c,tx,m.InitiativeId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.Priority,m.Priority,ct); await EnsureUser(c,tx,m.AssigneeId,ct);
            int id = await Insert(c,tx,"INSERT dbo.Tasks(ProductId,InitiativeId,ComponentId,Title,Description,AssigneeId,CreatedBy,Status,Priority,DueDate) VALUES(@Product,@Initiative,@Component,@Title,@Description,@Assignee,@Actor,@Status,@Priority,@Due)",ct,("@Product",m.ProductId),("@Initiative",m.InitiativeId),("@Component",m.ComponentId),("@Title",m.Title.Trim()),("@Description",m.Description ?? ""),("@Assignee",m.AssigneeId),("@Actor",actor),("@Status",m.Status),("@Priority",m.Priority),("@Due",m.DueDate));
            await Audit(c,tx,actor,"TaskCreated","Tasks",id.ToString(),new { m.Title,m.Status,m.AssigneeId },ct);
            return id;
        },ct);
    }

    public async Task UpdateTask(int id, TaskSave m, int actor, CancellationToken ct, bool admin = false)
    {
        DomainException.Validate(ModelValidation.Task(m));
        await Write(async (c,tx) =>
        {
            TaskDto? old = await One(c,tx,TaskSelect.Replace("FROM dbo.Tasks t ","FROM dbo.Tasks t WITH (UPDLOCK,HOLDLOCK) ") + " WHERE t.Id=@Id AND (@Admin=1 OR t.AssigneeId=@Actor)",MapTask,ct,("@Id",id),("@Admin",admin),("@Actor",actor));
            if (old is null) throw DomainException.NotFound("Задача");
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureComponent(c,tx,m.ComponentId,m.ProductId,ct); await EnsureInitiative(c,tx,m.InitiativeId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.Priority,m.Priority,ct,old.Priority); await EnsureUser(c,tx,m.AssigneeId,ct,old.AssigneeId);
            await Execute(c,tx,"UPDATE dbo.Tasks SET ProductId=@Product,InitiativeId=@Initiative,ComponentId=@Component,Title=@Title,Description=@Description,AssigneeId=@Assignee,Status=@Status,Priority=@Priority,DueDate=@Due,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Product",m.ProductId),("@Initiative",m.InitiativeId),("@Component",m.ComponentId),("@Title",m.Title.Trim()),("@Description",m.Description ?? ""),("@Assignee",m.AssigneeId),("@Status",m.Status),("@Priority",m.Priority),("@Due",m.DueDate));
            await Audit(c,tx,actor,"TaskUpdated","Tasks",id.ToString(),new { m.Title,m.Status,m.AssigneeId },ct);
            return true;
        },ct);
    }

    public async Task UpdateTaskStatus(int id, TaskStatusRequest m, int actor, CancellationToken ct, bool admin = false)
    {
        DomainException.Validate(ModelValidation.TaskStatus(m));
        await Write(async (c,tx) =>
        {
            var old = await One(c,tx,"SELECT Status FROM dbo.Tasks WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id AND (@Admin=1 OR AssigneeId=@Actor)",r => S(r,"Status"),ct,("@Id",id),("@Admin",admin),("@Actor",actor));
            if (old is null) throw DomainException.NotFound("Задача");
            await Execute(c,tx,"UPDATE dbo.Tasks SET Status=@Status,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Status",m.Status));
            await Audit(c,tx,actor,"TaskStatusChanged","Tasks",id.ToString(),new { PreviousStatus=old,m.Status },ct);
            return true;
        },ct);
    }

    public async Task DeleteTask(int id, int actor, CancellationToken ct, bool admin = false)
    {
        await Write(async (c,tx) =>
        {
            if (await Execute(c,tx,"DELETE dbo.Tasks WHERE Id=@Id AND (@Admin=1 OR AssigneeId=@Actor)",ct,("@Id",id),("@Admin",admin),("@Actor",actor)) == 0) throw DomainException.NotFound("Задача");
            await Audit(c,tx,actor,"TaskDeleted","Tasks",id.ToString(),null,ct);
            return true;
        },ct);
    }

    public Task<IReadOnlyList<RiskDto>> Risks(int? productId, string? status, string? search, CancellationToken ct) => Query(RiskSelect + " WHERE (@Product IS NULL OR r.ProductId=@Product) AND (@Status IS NULL OR r.Status=@Status) AND (@Search IS NULL OR CHARINDEX(@Search,r.Title)>0 OR CHARINDEX(@Search,r.Description)>0) ORDER BY r.CreatedAt DESC,r.Id DESC",MapRisk,ct,("@Product",productId),("@Status",status),("@Search",search));
    public Task<RiskDto?> Risk(int id, CancellationToken ct) => One(RiskSelect + " WHERE r.Id=@Id",MapRisk,ct,("@Id",id));

    public async Task<int> CreateRisk(RiskSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Risk(m));
        return await Write(async (c,tx) =>
        {
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureInitiative(c,tx,m.InitiativeId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.RiskLevel,m.Level,ct); await EnsureUser(c,tx,m.OwnerId,ct);
            int id = await Insert(c,tx,"INSERT dbo.Risks(ProductId,InitiativeId,Title,Description,Level,Probability,Impact,Mitigation,OwnerId,Status,CreatedBy) VALUES(@Product,@Initiative,@Title,@Description,@Level,@Probability,@Impact,@Mitigation,@Owner,@Status,@Actor)",ct,("@Product",m.ProductId),("@Initiative",m.InitiativeId),("@Title",m.Title.Trim()),("@Description",m.Description ?? ""),("@Level",m.Level),("@Probability",m.Probability),("@Impact",m.Impact),("@Mitigation",m.Mitigation ?? ""),("@Owner",m.OwnerId),("@Status",m.Status),("@Actor",actor));
            await Audit(c,tx,actor,"RiskCreated","Risks",id.ToString(),new { m.Title,m.Status,m.Level },ct);
            return id;
        },ct);
    }

    public async Task UpdateRisk(int id, RiskSave m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Risk(m));
        await Write(async (c,tx) =>
        {
            RiskDto? old = await One(c,tx,RiskSelect + " WHERE r.Id=@Id",MapRisk,ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Риск");
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureInitiative(c,tx,m.InitiativeId,m.ProductId,ct); await EnsureDictionary(c,tx,DictionaryCodes.RiskLevel,m.Level,ct,old.Level); await EnsureUser(c,tx,m.OwnerId,ct,old.OwnerId);
            await Execute(c,tx,"UPDATE dbo.Risks SET ProductId=@Product,InitiativeId=@Initiative,Title=@Title,Description=@Description,Level=@Level,Probability=@Probability,Impact=@Impact,Mitigation=@Mitigation,OwnerId=@Owner,Status=@Status,UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id",ct,("@Id",id),("@Product",m.ProductId),("@Initiative",m.InitiativeId),("@Title",m.Title.Trim()),("@Description",m.Description ?? ""),("@Level",m.Level),("@Probability",m.Probability),("@Impact",m.Impact),("@Mitigation",m.Mitigation ?? ""),("@Owner",m.OwnerId),("@Status",m.Status));
            await Audit(c,tx,actor,"RiskUpdated","Risks",id.ToString(),new { m.Title,m.Status,m.Level },ct);
            return true;
        },ct);
    }

    public async Task DeleteRisk(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            if (await Execute(c,tx,"DELETE dbo.Risks WHERE Id=@Id",ct,("@Id",id)) == 0) throw DomainException.NotFound("Риск");
            await Audit(c,tx,actor,"RiskDeleted","Risks",id.ToString(),null,ct);
            return true;
        },ct);
    }
}
