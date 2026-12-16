using System.Globalization;
using System.Text.Json;

namespace ChildProduct.Shared;

public static class AuditLabels
{
    public static string Action(string action) => action.ToUpperInvariant() switch
    {
        "SEED" => "Создание демо-данных", "LOGINSUCCESS" => "Успешный вход", "LOGINFAILED" => "Неудачный вход", "LOGININACTIVE" => "Вход: учётная запись неактивна", "LOGOUT" => "Выход", "PASSWORDCHANGED" => "Смена пароля",
        "USERREGISTERED" => "Регистрация пользователя", "USERCREATED" => "Создание пользователя", "USERUPDATED" => "Изменение пользователя", "USERDEACTIVATED" => "Деактивация пользователя", "ROLEUPDATED" => "Изменение роли",
        "PRODUCTCREATED" => "Создание продукта", "PRODUCTUPDATED" => "Изменение продукта", "PRODUCTDELETED" => "Удаление продукта",
        "COMPONENTCREATED" => "Создание компонента", "COMPONENTUPDATED" => "Изменение компонента", "COMPONENTDELETED" => "Удаление компонента", "COMPONENTSERVICESETTINGSUPDATED" => "Настройки услуги компонента",
        "CLIENTCREATED" => "Создание клиента", "CLIENTUPDATED" => "Изменение клиента", "CLIENTSTATUSCHANGED" => "Изменение статуса клиента", "CLIENTRELATIONSHIPCREATED" => "Создание связи клиента", "CLIENTRELATIONSHIPDELETED" => "Удаление связи клиента", "CLIENTPRODUCTCREATED" => "Подключение услуги", "CLIENTPRODUCTUPDATED" => "Изменение подключения", "CLIENTPRODUCTSTATUSCHANGED" => "Изменение статуса подключения", "GIFTCATALOGCREATED" => "Создание подарка", "GIFTCATALOGUPDATED" => "Изменение подарка", "CLIENTGIFTASSIGNED" => "Назначение подарка", "CLIENTGIFTISSUED" => "Выдача подарка", "CLIENTGIFTSTATUSCHANGED" => "Изменение статуса подарка",
        "INITIATIVECREATED" => "Создание инициативы", "INITIATIVEUPDATED" => "Изменение инициативы", "INITIATIVEDELETED" => "Удаление инициативы", "INITIATIVESUBMITTED" => "Отправка на согласование", "INITIATIVEWITHDRAWN" => "Отзыв инициативы", "INITIATIVEDECISION" => "Решение по инициативе",
        "TASKCREATED" => "Создание задачи", "TASKUPDATED" => "Изменение задачи", "TASKDELETED" => "Удаление задачи", "TASKSTATUSCHANGED" => "Изменение статуса задачи",
        "RISKCREATED" => "Создание риска", "RISKUPDATED" => "Изменение риска", "RISKDELETED" => "Удаление риска",
        "KPICREATED" => "Создание показателя", "KPIUPDATED" => "Изменение показателя", "KPIDELETED" => "Удаление показателя", "KPIVALUECREATED" => "Добавление значения KPI", "KPIVALUEUPDATED" => "Изменение значения KPI", "KPIVALUEDELETED" => "Удаление значения KPI",
        "DICTIONARYCREATED" => "Создание элемента справочника", "DICTIONARYUPDATED" => "Изменение элемента справочника", "DICTIONARYDELETED" => "Удаление элемента справочника",
        "DOCUMENTUPLOADED" => "Загрузка документа", "DOCUMENTDELETED" => "Удаление документа", "REPORTGENERATED" => "Формирование отчёта", "REPORTEXPORTED" => "Экспорт отчёта", _ => action
    };

    public static string Entity(string entity) => entity.ToUpperInvariant() switch
    {
        "AUTH" => "Авторизация", "DATABASE" => "База данных", "USERS" => "Пользователи", "ROLES" => "Роли", "PRODUCTS" => "Продукты", "COMPONENTS" => "Компоненты", "INITIATIVES" => "Инициативы", "TASKS" => "Задачи", "RISKS" => "Риски", "KPI" => "Показатели KPI", "KPIVALUES" => "Значения KPI", "DICTIONARYITEMS" => "Справочники", "DOCUMENTS" => "Документы", "REPORTS" => "Отчёты", "CLIENTS" => "Клиенты", "CLIENTRELATIONSHIPS" => "Связи клиентов", "CLIENTPRODUCTS" => "Подключения услуг", "GIFTCATALOG" => "Каталог подарков", "GIFTISSUANCES" => "Выдача подарков", _ => entity
    };

    public static string Details(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        try
        {
            using var doc=JsonDocument.Parse(text);
            return doc.RootElement.ValueKind switch
            {
                JsonValueKind.Object => Object(doc.RootElement),
                JsonValueKind.String => doc.RootElement.GetString() ?? "",
                _ => text
            };
        }
        catch (JsonException) { return text; }
    }

    private static string Object(JsonElement item)
    {
        string? category=null;
        foreach (JsonProperty property in item.EnumerateObject())
            if (property.Name.Equals("category",StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind==JsonValueKind.String) { category=property.Value.GetString(); break; }
        return string.Join("; ",item.EnumerateObject().Select(property=>$"{Field(property.Name)}: {Value(property.Name,property.Value,category)}"));
    }

    private static string Field(string name) => name.ToUpperInvariant() switch
    {
        "LOGIN" => "Логин", "ROLE" => "Роль", "CLIENTID" => "№ клиента", "CHILDCLIENTID" => "№ ребёнка", "PARENTCLIENTID" => "№ родителя", "COMPONENTID" => "№ компонента", "GIFTID" => "№ подарка", "GIFTDATE" => "Дата выдачи", "SERVICESTATUS" => "Статус услуги", "PREVIOUSSERVICESTATUS" => "Прежний статус услуги", "SERVICECATEGORY" => "Категория услуги", "SERVICECODE" => "Код услуги", "RELATIONSHIPTYPE" => "Тип связи", "ISLEGALREPRESENTATIVE" => "Законный представитель", "CLIENTTYPE" => "Тип клиента", "ROLEID" => "№ роли", "ISACTIVE" => "Активен", "PASSWORDRESET" => "Пароль сброшен", "CODE" => "Код", "PREVIOUSNAME" => "Прежнее название", "NAME" or "TITLE" => "Название", "STATUS" => "Статус", "PREVIOUSSTATUS" => "Прежний статус", "PRODUCTID" => "№ продукта", "TYPE" => "Тип", "CATEGORY" => "Категория", "ASSIGNEEID" => "№ исполнителя", "PRIORITY" => "Приоритет", "LEVEL" => "Уровень", "DECISION" => "Решение", "COMMENT" => "Комментарий", "ADMINOVERRIDE" => "Действие администратора", "DIRECTION" => "Направление", "CASCADEVALUES" => "Удалены связанные значения", "KPIID" => "№ показателя", "PERIOD" => "Период", "PLANVALUE" => "План", "ACTUALVALUE" => "Факт", "FILENAME" => "Файл", "SIZE" => "Размер, байт", "FROM" => "С", "TO" => "По", _ => name
    };

    private static string StatusLabel(string text) { string label=ClientCodes.StatusLabel(text); return label==text ? Statuses.Label(text) : label; }

    private static string Value(string key,JsonElement value,string? category)
    {
        if (value.ValueKind==JsonValueKind.Null) return "—";
        if (value.ValueKind==JsonValueKind.True) return "Да";
        if (value.ValueKind==JsonValueKind.False) return "Нет";
        if (value.ValueKind==JsonValueKind.Object) return Object(value);
        if (value.ValueKind==JsonValueKind.Array) return string.Join(", ",value.EnumerateArray().Select(element=>Value("",element,null)));
        if (value.ValueKind!=JsonValueKind.String) return value.GetRawText();
        string text=value.GetString() ?? "";
        return key.ToUpperInvariant() switch
        {
            "STATUS" or "PREVIOUSSTATUS" or "SERVICESTATUS" or "PREVIOUSSERVICESTATUS" => StatusLabel(text),
            "CLIENTTYPE" => ClientCodes.TypeLabel(text),
            "RELATIONSHIPTYPE" => ClientCodes.RelationshipLabel(text),
            "SERVICECATEGORY" => ClientCodes.CategoryLabel(text),
            "DECISION" or "DIRECTION" => Statuses.Label(text),
            "ROLE" => Roles.Label(text),
            "CATEGORY" => DictionaryCodes.Label(text),
            "TYPE" => DictionaryCodes.CodeLabel(DictionaryCodes.ComponentType,text),
            "PRIORITY" => DictionaryCodes.CodeLabel(DictionaryCodes.Priority,text),
            "LEVEL" => DictionaryCodes.CodeLabel(DictionaryCodes.RiskLevel,text),
            "CODE" when category is not null => DictionaryCodes.CodeLabel(category,text),
            "CODE" => Roles.Label(text),
            "PERIOD" or "FROM" or "TO" or "GIFTDATE" when DateOnly.TryParseExact(text,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out DateOnly date) => date.ToString("dd.MM.yyyy",CultureInfo.InvariantCulture),
            _ => text
        };
    }
}
