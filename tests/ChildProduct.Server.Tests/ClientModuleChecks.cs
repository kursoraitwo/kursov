using ChildProduct.Server.Controllers;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Authorization;

internal static class ClientModuleChecks
{
    public static void Run(Action<string,bool> check)
    {
        var client=new ClientSave { LastName="Демо",FirstName="Ребёнок",BirthDate=new DateOnly(2014,5,10),ClientType=ClientCodes.Child,Status=ClientCodes.Active };
        check("Клиенты: корректная запись",ClientValidation.Client(client).IsValid);
        check("Клиенты: фамилия обязательна",!ClientValidation.Client(new ClientSave { FirstName="Имя",BirthDate=client.BirthDate }).IsValid);
        check("Клиенты: дата рождения не в будущем",!ClientValidation.Client(new ClientSave { LastName="Демо",FirstName="Имя",BirthDate=DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),ClientType=ClientCodes.Child }).IsValid);
        check("Клиенты: тип и статус нормализуются",ClientCodes.Type("Ребёнок")==ClientCodes.Child && ClientCodes.Status("Неактивный")==ClientCodes.Inactive && ClientValidation.Client(new ClientSave { LastName="Демо",FirstName="Имя",BirthDate=client.BirthDate,ClientType="Родитель",Status="Активный" }).IsValid);
        check("Клиенты: неверный телефон",!ClientValidation.Client(new ClientSave { LastName="Демо",FirstName="Имя",BirthDate=client.BirthDate,Phone="abc" }).IsValid);
        check("Связи: самосвязь запрещена",!ClientValidation.Relationship(new ClientRelationshipSave { ChildClientId=1,ParentClientId=1,RelationshipType="Mother" }).IsValid);
        check("Связи: неизвестный тип запрещён",!ClientValidation.Relationship(new ClientRelationshipSave { ChildClientId=1,ParentClientId=2,RelationshipType="Unknown" }).IsValid);
        check("Связи: допустимая связь",ClientValidation.Relationship(new ClientRelationshipSave { ChildClientId=1,ParentClientId=2,RelationshipType="Опекун",IsLegalRepresentative=true }).IsValid);
        var product=new ClientProductSave { ClientId=1,ComponentId=2,StartDate=new DateOnly(2026,1,1),EndDate=new DateOnly(2026,2,1),Status=ClientCodes.Active };
        check("Подключения: корректные даты",ClientValidation.Product(product).IsValid);
        check("Подключения: конец раньше начала",!ClientValidation.Product(new ClientProductSave { ClientId=1,ComponentId=2,StartDate=product.EndDate!.Value,EndDate=product.StartDate,Status=ClientCodes.Active }).IsValid);
        check("Подключения: требуется деталь вклада",!ClientValidation.Product(product,ClientCodes.Deposit).IsValid);
        var deposit=new DepositSave { DepositName="Растём вместе",Currency="BYN",InitialAmount=250,InterestRate=2.5m,TermMonths=60,CapitalizationPeriod="Monthly" };
        check("Вклад: корректные условия",ClientValidation.Deposit(deposit).IsValid);
        check("Вклад: валюты ограничены",!ClientValidation.Deposit(new DepositSave { DepositName="Демо",Currency="USD",TermMonths=12,CapitalizationPeriod="Monthly" }).IsValid);
        check("Вклад: отрицательная сумма запрещена",!ClientValidation.Deposit(new DepositSave { DepositName="Демо",Currency="BYN",InitialAmount=-1,TermMonths=12,CapitalizationPeriod="Monthly" }).IsValid);
        var card=new CardSave { CardType=ClientCodes.ChildAdditional,PaymentSystem="Белкарт",CardholderClientId=1,RelatedChildClientId=1,RelatedParentClientId=2,ExpirationDate=new DateOnly(2028,1,1) };
        check("Карточка: корректные данные без реквизитов",ClientValidation.Card(card).IsValid);
        check("Карточка: возрастное предупреждение",ClientValidation.CardAgeWarning(new DateOnly(2020,1,1),new DateOnly(2026,1,1),new ComponentServiceOptions { MinAge=6,MaxAge=18 }) is null && ClientValidation.CardAgeWarning(new DateOnly(2023,1,1),new DateOnly(2026,1,1),new ComponentServiceOptions { MinAge=6,MaxAge=18 }) is not null);
        check("Карточка: дата до рождения",ClientValidation.AgeWarning(new DateOnly(2020,1,1),new DateOnly(2019,1,1),new ComponentServiceOptions()) is not null);
        check("Страхование: конец раньше начала",!ClientValidation.Insurance(new InsuranceSave { InsuranceProgram="С заботой о детях",RepresentativeClientId=2,CoverageAmount=3000,StartDate=new DateOnly(2026,2,1),EndDate=new DateOnly(2026,1,1) }).IsValid);
        check("Страхование: корректные условия",ClientValidation.Insurance(new InsuranceSave { InsuranceProgram="С заботой о детях",RepresentativeClientId=2,CoverageAmount=3000,InsurancePremium=40.8m,StartDate=new DateOnly(2026,1,1),EndDate=new DateOnly(2027,1,1) }).IsValid);
        check("Подарки: категория обязательна",!ClientValidation.GiftCatalog(new GiftCatalogSave { Name="Демо",AgeCategory="",MinAge=0,MaxAge=17 }).IsValid);
        check("Подарки: возрастной диапазон",!ClientValidation.GiftCatalog(new GiftCatalogSave { Name="Демо",AgeCategory="0–17",MinAge=18,MaxAge=17 }).IsValid);
        check("Подарки: назначение без даты",ClientValidation.Gift(new GiftIssuanceSave { ClientId=1,GiftId=1,Status=ClientCodes.Assigned }).IsValid);
        check("Подарки: выдача требует даты",!ClientValidation.Gift(new GiftIssuanceSave { ClientId=1,GiftId=1,Status=ClientCodes.Issued }).IsValid);
        check("Подарки: будущая выдача запрещена",!ClientValidation.Gift(new GiftIssuanceSave { ClientId=1,GiftId=1,Status=ClientCodes.Issued,GiftDate=DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1) }).IsValid);
        check("Настройки: диапазон возраста",!ClientValidation.Settings(new ComponentServiceSettingsSave { ServiceCategory=ClientCodes.Card,Options=new ComponentServiceOptions { MinAge=18,MaxAge=6 } }).IsValid);
        check("Настройки: валюты и варианты",ClientValidation.Settings(new ComponentServiceSettingsSave { ServiceCategory=ClientCodes.Insurance,Options=new ComponentServiceOptions { InsuranceOptions=[new InsuranceOption { CoverageAmount=3000,Premium=40.8m }] } }).IsValid);
        check("Статусы: закрытие и выдача завершают подключение",ClientCodes.GeneralStatus(ClientCodes.Closed,ClientCodes.Deposit)==ClientCodes.Completed && ClientCodes.GeneralStatus(ClientCodes.Issued,ClientCodes.Gift)==ClientCodes.Completed);
        check("Статусы: блокировка не завершает подключение",ClientCodes.GeneralStatus(ClientCodes.Blocked,ClientCodes.Card)==ClientCodes.Active);
        check("Аудит: действия клиента локализованы",AuditLabels.Action("ClientCreated")=="Создание клиента" && AuditLabels.Action("ClientGiftIssued")=="Выдача подарка" && AuditLabels.Entity("ClientProducts")=="Подключения услуг");
        check("Роли: ровно четыре исходные роли",new[] { Roles.Admin,Roles.Head,Roles.ProductManager,Roles.Analyst }.Distinct().Count()==4 && Roles.Known(Roles.Admin) && !Roles.Known("Child"));
        check("Права: создание клиентов только менеджером",HasRole(typeof(ClientsController),"Create",Roles.ProductManager));
        check("Права: изменение статуса клиента только менеджером",HasRole(typeof(ClientsController),"Status",Roles.ProductManager));
        check("Права: удаление связи только менеджером",HasRole(typeof(ClientRelationshipsController),"Delete",Roles.ProductManager));
        check("Права: услуги доступны руководителю, менеджеру и аналитику",HasRole(typeof(ClientProductsController),null,Roles.ClientServices));
        check("Права: создание услуги только менеджером",HasRole(typeof(ClientProductsController),"Create",Roles.ProductManager));
        check("Права: отчёты клиентов без администратора",HasRole(typeof(ReportsController),null,Roles.Reports));
        var csv=System.Text.Encoding.UTF8.GetString(ReportsController.ClientCsv(new ClientReportDto { ChildrenWithServices=[new ClientServiceReportRow { ClientName="=опасно",Services="Демо" }] }));
        check("Отчёт клиентов: CSV защищён от формул",csv.Contains("'=опасно") && csv.Contains("Связанные родители"));
    }

    private static bool HasRole(Type type,string? method,string roles)
    {
        var attribute=method is null ? type.GetCustomAttributes(typeof(AuthorizeAttribute),true).OfType<AuthorizeAttribute>().FirstOrDefault() : type.GetMethod(method)?.GetCustomAttributes(typeof(AuthorizeAttribute),true).OfType<AuthorizeAttribute>().FirstOrDefault();
        return attribute?.Roles==roles;
    }
}
