using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class AuditLogsForm : CrudForm<AuditDto>
{
    public AuditLogsForm(ApiClient api) : base(api,"Журнал действий")
    {
        Column("Id","ID",55); Column("CreatedAt","Время (локальное)",145); Column("Login","Логин",100); Column("UserName","Пользователь",130); Column("Action","Действие",140); Column("Entity","Объект",100); Column("EntityId","ID объекта",75); Column("Details","Детали",250);
        Filter("Действие",a=>a.Action,a=>a.Action); Filter("Объект",a=>a.Entity,a=>a.Entity);
        ConfigureActions();
    }
    protected override async Task<IReadOnlyList<AuditDto>> FetchAsync() => await Api.Get<List<AuditDto>>("api/audit");
    protected override long Id(AuditDto item) => item.Id;
    protected override string SearchText(AuditDto item) => $"{item.Login} {item.UserName} {item.Action} {item.Entity} {item.EntityId} {item.Details}";
}
