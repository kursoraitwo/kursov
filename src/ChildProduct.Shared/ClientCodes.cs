namespace ChildProduct.Shared;

public static class ClientCodes
{
    public const string Child="Child", Parent="Parent";
    public const string Active="Active", Inactive="Inactive", Suspended="Suspended", Completed="Completed";
    public const string Other="Other", Deposit="Deposit", Card="Card", Insurance="Insurance", Gift="Gift";
    public const string Representative="Representative", ChildAdditional="ChildAdditional", ChildMain="ChildMain";
    public const string Prepared="Prepared", Open="Open", Closed="Closed", Blocked="Blocked", Expired="Expired", Canceled="Canceled", Available="Available", Assigned="Assigned", Issued="Issued";
    public static readonly string[] ClientTypes=[Child,Parent];
    public static readonly string[] ClientStatuses=[Active,Inactive];
    public static readonly string[] Relationships=["Mother","Father","Guardian","OtherRepresentative"];
    public static readonly string[] ConnectionStatuses=[Active,Suspended,Completed];
    public static readonly string[] Categories=[Other,Deposit,Card,Insurance,Gift];
    public static readonly string[] CardTypes=[Representative,ChildAdditional,ChildMain];
    public static readonly string[] DepositStatuses=[Prepared,Open,Active,Closed,Suspended];
    public static readonly string[] CardStatuses=[Prepared,Active,Blocked,Expired,Closed];
    public static readonly string[] InsuranceStatuses=[Prepared,Active,Completed,Canceled];
    public static readonly string[] GiftStatuses=[Available,Assigned,Issued];
    public static readonly string[] Capitalization=["Monthly","Quarterly","Annually","None","AtMaturity"];

    public static string Type(string? value) => Normalize(value,[(Child,"Ребёнок"),(Parent,"Родитель"),(Parent,"Законный представитель")]);
    public static string Status(string? value) => Normalize(value,[(Active,"Активный"),(Active,"Активен"),(Active,"Активна"),(Active,"Действует"),(Inactive,"Неактивный"),(Inactive,"Неактивен"),(Inactive,"Неактивна"),(Suspended,"Приостановлен"),(Suspended,"Приостановлена"),(Suspended,"Приостановлено"),(Completed,"Завершён"),(Completed,"Завершен"),(Completed,"Завершена"),(Completed,"Завершено"),(Prepared,"Подготовлен"),(Prepared,"Подготовлена"),(Prepared,"Подготовлено"),(Open,"Открыт"),(Open,"Открыта"),(Closed,"Закрыт"),(Closed,"Закрыта"),(Blocked,"Заблокирована"),(Blocked,"Заблокирован"),(Expired,"Истекла"),(Expired,"Истёкла"),(Canceled,"Отменено"),(Canceled,"Отменён"),(Available,"Доступен"),(Available,"Доступна"),(Assigned,"Назначен"),(Assigned,"Назначена"),(Issued,"Выдан"),(Issued,"Выдана")]);
    public static string Relationship(string? value) => Normalize(value,[("Mother","Мать"),("Father","Отец"),("Guardian","Опекун"),("OtherRepresentative","Другой представитель")]);
    public static string Category(string? value) => Normalize(value,[(Other,"Другое"),(Deposit,"Вклад"),(Deposit,"Накопительный вклад"),(Card,"Карточка"),(Card,"Платёжная карточка"),(Insurance,"Страхование"),(Gift,"Подарок"),(Gift,"Подарки")]);
    public static string CardType(string? value) => Normalize(value,[(Representative,"Карточка представителя"),(Representative,"Карточка законного представителя"),(ChildAdditional,"Дополнительная детская"),(ChildAdditional,"Дополнительная детская карточка"),(ChildMain,"Основная детская"),(ChildMain,"Основная детская карточка")]);
    public static string CapitalizationCode(string? value) => Normalize(value,[("Monthly","Ежемесячно"),("Quarterly","Ежеквартально"),("Annually","Ежегодно"),("None","Без капитализации"),("AtMaturity","В конце срока")]);

    public static string TypeLabel(string? value) => Type(value) switch { Child=>"Ребёнок",Parent=>"Родитель",_=>value ?? "" };
    public static string RelationshipLabel(string? value) => Relationship(value) switch { "Mother"=>"Мать","Father"=>"Отец","Guardian"=>"Опекун","OtherRepresentative"=>"Другой представитель",_=>value ?? "" };
    public static string CategoryLabel(string? value) => Category(value) switch { Other=>"Другое",Deposit=>"Вклад",Card=>"Платёжная карточка",Insurance=>"Страхование",Gift=>"Подарки",_=>value ?? "" };
    public static string CardTypeLabel(string? value) => CardType(value) switch { Representative=>"Карточка законного представителя",ChildAdditional=>"Дополнительная детская карточка",ChildMain=>"Основная детская карточка",_=>value ?? "" };
    public static string CapitalizationLabel(string? value) => CapitalizationCode(value) switch { "Monthly"=>"Ежемесячно","Quarterly"=>"Ежеквартально","Annually"=>"Ежегодно","None"=>"Без капитализации","AtMaturity"=>"В конце срока",_=>value ?? "" };
    public static string StatusLabel(string? value,string? category=null)
    {
        string code=Status(value);
        if (code==Active) return category switch { Card=>"Активна",Insurance=>"Действует",_=>"Активен" };
        if (code==Prepared) return category switch { Card=>"Подготовлена",Insurance=>"Подготовлено",_=>"Подготовлен" };
        if (code==Closed) return category==Card ? "Закрыта" : "Закрыт";
        if (code==Completed) return category==Insurance ? "Завершено" : "Завершён";
        return code switch { Inactive=>"Неактивный",Suspended=>"Приостановлен",Open=>"Открыт",Blocked=>"Заблокирована",Expired=>"Истекла",Canceled=>"Отменено",Available=>"Доступен",Assigned=>"Назначен",Issued=>"Выдан",_=>value ?? "" };
    }

    public static string ServiceName(string? category,string? code,string componentName) => (category,code) switch { (Deposit,"DepositGrow")=>"Растём вместе",(Deposit,"DepositFuture")=>"На будущее",(Insurance,"InsuranceChild")=>"С заботой о детях",_=>componentName };

    public static string[] ServiceStatuses(string? category) => Category(category) switch { Deposit=>DepositStatuses,Card=>CardStatuses,Insurance=>InsuranceStatuses,Gift=>GiftStatuses,_=>ConnectionStatuses };
    public static string GeneralStatus(string? serviceStatus,string? category) => Status(serviceStatus) switch
    {
        Suspended=>Suspended,
        Closed or Expired or Completed or Canceled or Issued=>Completed,
        _=>Active
    };
    public static string DefaultServiceStatus(string? category) => Category(category) switch { Deposit=>Prepared,Card=>Prepared,Insurance=>Prepared,Gift=>Assigned,_=>Active };

    private static string Normalize(string? value,(string Code,string Label)[] aliases)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        string text=value.Trim();
        foreach ((string code,string label) in aliases) if (text.Equals(code,StringComparison.OrdinalIgnoreCase) || text.Equals(label,StringComparison.OrdinalIgnoreCase)) return code;
        return text;
    }
}
