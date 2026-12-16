using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class UsersForm : CrudForm<UserDto>
{
    public UsersForm(ApiClient api) : base(api,"Пользователи и роли")
    {
        CanCreate=CanEdit=CanDelete=Ui.HasRole(api,Roles.Admin); ConfigureActions();
        Column("Id","ID",45); Column("Login","Логин",115); Column("FullName","ФИО",180); Column("RoleName","Роль",150); Column("IsActive","Активен",75); Column("CreatedAt","Создан",130); Column("UpdatedAt","Изменён",130);
        Filter("Роль",u=>u.RoleId,u=>u.RoleName); Filter("Активность",u=>u.IsActive,u=>u.IsActive ? "Да" : "Нет",[new Option(true,"Активен"),new Option(false,"Неактивен")]);
    }
    protected override async Task<IReadOnlyList<UserDto>> FetchAsync() => await Api.Get<List<UserDto>>("api/users");
    protected override long Id(UserDto item) => item.Id;
    protected override string SearchText(UserDto item) => $"{item.Login} {item.FullName} {item.RoleName}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(UserDto? item) => [EditorField.Text("login","Логин",item?.Login,true,64),EditorField.Text("fullName","ФИО",item?.FullName,true,200),EditorField.Combo("roleId","Роль",await Lookups.Roles(Api),item?.RoleId ?? 4,true),EditorField.Bool("isActive","Активен",item?.IsActive ?? true),EditorField.Password("password",item is null ? "Пароль" : "Новый пароль (пусто — не менять)",item is null)];
    protected override async Task SaveAsync(UserDto? item,Dictionary<string,object?> values) { if (item is null) await Api.Post<UserDto>("api/users",values); else await Api.Put<UserDto>($"api/users/{item.Id}",values); }
    protected override Task DeleteAsync(UserDto item) => Api.Delete($"api/users/{item.Id}");
    protected override string DeleteMessage(UserDto item) => $"Деактивировать пользователя «{item.Login}»? История сохранится; запись можно снова активировать.";
    protected override bool CanDeleteItem(UserDto item) => item.IsActive && item.Id!=Api.User?.Id;
}
