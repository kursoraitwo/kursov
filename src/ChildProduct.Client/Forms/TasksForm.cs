using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class TasksForm : CrudForm<TaskDto>
{
    public TasksForm(ApiClient api) : base(api,"Задачи")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.ProductManager); ConfigureActions();
        Column("Id","№",45); Column("Title","Задача",170); Column("ProductName","Продукт",110); Column("InitiativeTitle","Инициатива",130); Column("AssigneeName","Исполнитель",120); Column("Status","Статус",105); Column("PriorityName","Приоритет",85); Column("DueDate","Срок",95);
        Filter("Продукт",t=>t.ProductId,t=>t.ProductName); Filter("Статус",t=>t.Status,t=>Statuses.Label(t.Status),Lookups.Statuses(Statuses.Task));
        Action("Изменить статус",async item=>await ChangeStatus(item),visible:Ui.HasRole(api,Roles.Head));
    }
    protected override async Task<IReadOnlyList<TaskDto>> FetchAsync() => await Api.Get<List<TaskDto>>("api/tasks");
    protected override long Id(TaskDto item) => item.Id;
    protected override string SearchText(TaskDto item) => $"{item.Title} {item.Description} {item.ProductName} {item.AssigneeName} {item.InitiativeTitle} {item.PriorityName} {item.Priority} {item.Status} {Statuses.Label(item.Status)}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(TaskDto? item)
    {
        Option[] users=Lookups.WithCurrent(await Lookups.Assignees(Api),item?.AssigneeId,item?.AssigneeName);
        Option[] components=Lookups.WithCurrent(await Lookups.Components(Api),item?.ComponentId,item?.ComponentName);
        Option[] initiatives=Lookups.WithCurrent(await Lookups.Initiatives(Api),item?.InitiativeId,item?.InitiativeTitle);
        return [EditorField.Combo("productId","Продукт",await Lookups.Products(Api),item?.ProductId,true),EditorField.Combo("initiativeId","Инициатива",Lookups.Optional(initiatives),item?.InitiativeId),EditorField.Combo("componentId","Компонент",Lookups.Optional(components),item?.ComponentId),EditorField.Text("title","Название",item?.Title,true,250),EditorField.Multi("description","Описание",item?.Description,4000),EditorField.Combo("assigneeId","Исполнитель",Lookups.Optional(users),item?.AssigneeId),EditorField.Combo("status","Статус",Lookups.Statuses(Statuses.Task),item?.Status ?? "New",true),EditorField.Combo("priority","Приоритет",await Lookups.Dictionary(Api,DictionaryCodes.Priority,item?.Priority),item?.Priority,true),EditorField.Date("dueDate","Срок",item?.DueDate)];
    }
    protected override async Task SaveAsync(TaskDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<TaskDto>("api/tasks",values); else await Api.Put<TaskDto>($"api/tasks/{item.Id}",values); }
    protected override Task DeleteAsync(TaskDto item) => Api.Delete($"api/tasks/{item.Id}");
    protected override string DeleteMessage(TaskDto item) => $"Удалить задачу «{item.Title}»?";
    private async Task ChangeStatus(TaskDto item)
    {
        using var dialog=new EditorDialog("Статус задачи",[EditorField.Combo("status","Статус",Lookups.Statuses(Statuses.Task),item.Status,true)]);
        if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        await Api.Patch<object>($"api/tasks/{item.Id}/status",dialog.Values); await RefreshData();
    }
}
