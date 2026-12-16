using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class ProductsForm : CrudForm<ProductDto>
{
    public ProductsForm(ApiClient api) : base(api,"Продукт «Детский»")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.ProductManager); ConfigureActions();
        Column("Id","№",45); Column("Name","Название",160); Column("Status","Статус",95); Column("TargetAudience","Целевая аудитория",180); Column("OwnerName","Владелец",130); Column("UpdatedAt","Изменено",115);
        Filter("Статус",p=>p.Status,p=>Statuses.Label(p.Status),Lookups.Statuses(Statuses.Product));
        Action("Документы",item=>{ using var form=new DocumentsForm(Api,item.Id); form.ShowDialog(this); return Task.CompletedTask; });
    }

    protected override async Task<IReadOnlyList<ProductDto>> FetchAsync() => await Api.Get<List<ProductDto>>("api/products");
    protected override long Id(ProductDto item) => item.Id;
    protected override string SearchText(ProductDto item) => $"{item.Name} {item.Description} {item.TargetAudience} {item.OwnerName} {item.Status} {Statuses.Label(item.Status)}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(ProductDto? item)
    {
        Option[] owners=Lookups.WithCurrent(await Lookups.Assignees(Api),item?.OwnerId,item?.OwnerName);
        return [EditorField.Text("name","Название",item?.Name,true,200),EditorField.Multi("description","Описание",item?.Description,2000),EditorField.Text("targetAudience","Целевая аудитория",item?.TargetAudience,maxLength:500),EditorField.Combo("status","Статус",Lookups.Statuses(Statuses.Product),item?.Status ?? "Draft",true),EditorField.Combo("ownerId","Владелец",Lookups.Optional(owners),item?.OwnerId)];
    }
    protected override async Task SaveAsync(ProductDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<ProductDto>("api/products",values); else await Api.Put<ProductDto>($"api/products/{item.Id}",values); }
    protected override Task DeleteAsync(ProductDto item) => Api.Delete($"api/products/{item.Id}");
    protected override string DeleteMessage(ProductDto item) => $"Удалить продукт «{item.Name}»? Продукт с зависимыми данными удалить нельзя.";
}
