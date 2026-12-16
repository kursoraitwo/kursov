using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class AuditLogsForm : CrudForm<AuditDto>
{
    public AuditLogsForm(ApiClient api) : base(api,"Журнал действий")
    {
        Column("Id","№",55); Column("CreatedAt","Время (локальное)",145); Column("Login","Логин",100); Column("UserName","Пользователь",130); Column("Action","Действие",180); Column("Entity","Объект",130); Column("EntityId","№ объекта",100); Column("Details","Детали",250);
        Filter("Действие",a=>a.Action,a=>AuditLabels.Action(a.Action),width:230); Filter("Объект",a=>a.Entity,a=>AuditLabels.Entity(a.Entity),width:170);
        ConfigureActions();
    }
    protected override async Task<IReadOnlyList<AuditDto>> FetchAsync() => await Api.Get<List<AuditDto>>("api/audit");
    protected override long Id(AuditDto item) => item.Id;
    protected override string SearchText(AuditDto item) => $"{item.Login} {item.UserName} {item.Action} {AuditLabels.Action(item.Action)} {item.Entity} {AuditLabels.Entity(item.Entity)} {item.EntityId} {item.Details} {AuditLabels.Details(item.Details)}";
    protected override string? FormatCell(string property,object value,AuditDto item) => property switch { "Action" => AuditLabels.Action(item.Action), "Entity" => AuditLabels.Entity(item.Entity), "Details" => AuditLabels.Details(item.Details), _ => null };
}
