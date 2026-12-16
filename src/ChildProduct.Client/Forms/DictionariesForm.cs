using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class DictionariesForm : CrudForm<DictionaryItemDto>
{
    public DictionariesForm(ApiClient api) : base(api,"Справочники")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.Admin); ConfigureActions();
        Column("Id","ID",45); Column("Category","Категория",130); Column("Code","Код",130); Column("Name","Название",190); Column("SortOrder","Порядок",85); Column("IsActive","Активен",75);
        Filter("Категория",d=>d.Category,d=>DictionaryCodes.Label(d.Category),DictionaryCodes.Categories.Select(c=>new Option(c,DictionaryCodes.Label(c))));
    }
    protected override async Task<IReadOnlyList<DictionaryItemDto>> FetchAsync() => await Api.Get<List<DictionaryItemDto>>("api/dictionaries");
    protected override long Id(DictionaryItemDto item) => item.Id;
    protected override string SearchText(DictionaryItemDto item) => $"{item.Category} {item.Code} {item.Name}";
    protected override Task<IReadOnlyList<EditorField>> FieldsAsync(DictionaryItemDto? item) => Task.FromResult<IReadOnlyList<EditorField>>([EditorField.Combo("category","Категория",DictionaryCodes.Categories.Select(c=>new Option(c,DictionaryCodes.Label(c))),item?.Category ?? DictionaryCodes.ComponentType,true),EditorField.Text("code","Код",item?.Code,true,64),EditorField.Text("name","Название",item?.Name,true,120),EditorField.Integer("sortOrder","Порядок",item?.SortOrder ?? 0,0,10000),EditorField.Bool("isActive","Активен",item?.IsActive ?? true)]);
    protected override async Task SaveAsync(DictionaryItemDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<DictionaryItemDto>("api/dictionaries",values); else await Api.Put<DictionaryItemDto>($"api/dictionaries/{item.Id}",values); }
    protected override Task DeleteAsync(DictionaryItemDto item) => Api.Delete($"api/dictionaries/{item.Id}");
    protected override string DeleteMessage(DictionaryItemDto item) => $"Удалить элемент «{item.Name}»? Используемые элементы удалить нельзя.";
}
