using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class RolesForm : CrudForm<RoleDto>
{
    public RolesForm(ApiClient api) : base(api,"Роли")
    {
        CanEdit=Ui.HasRole(api,Roles.Admin); ConfigureActions();
        Column("Id","№",45); Column("Code","Системный код",240); Column("Name","Отображаемое название",230);
    }
    protected override async Task<IReadOnlyList<RoleDto>> FetchAsync() => await Api.Get<List<RoleDto>>("api/roles");
    protected override long Id(RoleDto item) => item.Id;
    protected override string SearchText(RoleDto item) => $"{item.Code} {Roles.Label(item.Code)} {item.Name}";
    protected override string? FormatCell(string property,object value,RoleDto item) => property=="Code" ? Roles.DisplayCode(item.Code) : null;
    protected override Task<IReadOnlyList<EditorField>> FieldsAsync(RoleDto? item) => Task.FromResult<IReadOnlyList<EditorField>>([EditorField.Text("name","Отображаемое название",item?.Name,true,100)]);
    protected override async Task SaveAsync(RoleDto? item,Dictionary<string,object?> values) { if (item is not null) await Api.Put<RoleDto>($"api/roles/{item.Id}",values); }
}
