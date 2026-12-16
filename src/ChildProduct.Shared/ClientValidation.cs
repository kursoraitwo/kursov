using System.Text.RegularExpressions;

namespace ChildProduct.Shared;

public static class ClientValidation
{
    public static ValidationResult Client(ClientSave m)
    {
        var v=new ValidationResult(); v.Required(nameof(m.LastName),m.LastName,100); v.Required(nameof(m.FirstName),m.FirstName,100);
        if (m.BirthDate==default || m.BirthDate<new DateOnly(1900,1,1) || m.BirthDate>DateOnly.FromDateTime(DateTime.UtcNow)) v.Add(nameof(m.BirthDate),"Дата рождения должна быть не раньше 01.01.1900 и не позже сегодняшнего дня.");
        if (!ClientCodes.ClientTypes.Contains(ClientCodes.Type(m.ClientType))) v.Add(nameof(m.ClientType),"Выберите «Ребёнок» или «Родитель».");
        if (!ClientCodes.ClientStatuses.Contains(ClientCodes.Status(m.Status))) v.Add(nameof(m.Status),"Выберите «Активный» или «Неактивный».");
        if (m.Phone is not null && (m.Phone.Length>30 || !Regex.IsMatch(m.Phone,@"^[0-9+() .-]*$"))) v.Add(nameof(m.Phone),"Телефон: не более 30 символов, только цифры, +, пробелы, скобки, точка или дефис.");
        return v;
    }

    public static ValidationResult ClientStatus(ClientStatusRequest m)
    {
        var v=new ValidationResult(); if (!ClientCodes.ClientStatuses.Contains(ClientCodes.Status(m.Status))) v.Add(nameof(m.Status),"Выберите «Активный» или «Неактивный»."); return v;
    }

    public static ValidationResult Relationship(ClientRelationshipSave m)
    {
        var v=new ValidationResult(); v.Positive(nameof(m.ChildClientId),m.ChildClientId); v.Positive(nameof(m.ParentClientId),m.ParentClientId);
        if (m.ChildClientId==m.ParentClientId && m.ChildClientId>0) v.Add(nameof(m.ParentClientId),"Клиент не может быть связан с самим собой.");
        if (!ClientCodes.Relationships.Contains(ClientCodes.Relationship(m.RelationshipType))) v.Add(nameof(m.RelationshipType),"Выберите тип связи: мать, отец, опекун или другой представитель.");
        return v;
    }

    public static ValidationResult Product(ClientProductSave m,string? category=null)
    {
        var v=new ValidationResult(); v.Positive(nameof(m.ClientId),m.ClientId); v.Positive(nameof(m.ComponentId),m.ComponentId); Date(v,nameof(m.StartDate),m.StartDate,true);
        Date(v,nameof(m.EndDate),m.EndDate,false);
        if (m.EndDate is { } end && m.StartDate!=default && end<m.StartDate) v.Add(nameof(m.EndDate),"Дата окончания не может быть раньше даты подключения.");
        if (!ClientCodes.ConnectionStatuses.Contains(ClientCodes.Status(m.Status))) v.Add(nameof(m.Status),"Недопустимый статус подключения.");
        if (!string.IsNullOrWhiteSpace(m.ServiceStatus) && !ClientCodes.ServiceStatuses(category).Contains(ClientCodes.Status(m.ServiceStatus))) v.Add(nameof(m.ServiceStatus),"Недопустимый статус услуги.");
        if (category==ClientCodes.Deposit && m.Deposit is null) v.Add(nameof(m.Deposit),"Заполните сведения о вкладе.");
        if (category==ClientCodes.Card && m.Card is null) v.Add(nameof(m.Card),"Заполните сведения о карточке.");
        if (category==ClientCodes.Insurance && m.Insurance is null) v.Add(nameof(m.Insurance),"Заполните сведения о страховании.");
        if (m.Deposit is not null) Merge(v,Deposit(m.Deposit),nameof(m.Deposit));
        if (m.Card is not null) { Merge(v,Card(m.Card),nameof(m.Card)); if (m.Card.ExpirationDate!=default && m.StartDate!=default && m.Card.ExpirationDate<m.StartDate) v.Add("Card.ExpirationDate","Срок действия карточки не может заканчиваться раньше даты оформления."); }
        if (m.Insurance is not null) Merge(v,Insurance(m.Insurance),nameof(m.Insurance));
        return v;
    }

    public static ValidationResult ProductStatus(ClientProductStatusRequest m,string? category)
    {
        var v=new ValidationResult();
        if (string.IsNullOrWhiteSpace(m.Status) && string.IsNullOrWhiteSpace(m.ServiceStatus)) v.Add(nameof(m.Status),"Укажите статус подключения или услуги.");
        if (!string.IsNullOrWhiteSpace(m.Status) && !ClientCodes.ConnectionStatuses.Contains(ClientCodes.Status(m.Status))) v.Add(nameof(m.Status),"Недопустимый статус подключения.");
        if (!string.IsNullOrWhiteSpace(m.ServiceStatus) && !ClientCodes.ServiceStatuses(category).Contains(ClientCodes.Status(m.ServiceStatus))) v.Add(nameof(m.ServiceStatus),"Недопустимый статус услуги.");
        Date(v,nameof(m.EndDate),m.EndDate,false); return v;
    }

    public static ValidationResult Deposit(DepositSave m)
    {
        var v=new ValidationResult(); v.Required(nameof(m.DepositName),m.DepositName,200);
        if (m.Currency is not ("BYN" or "RUB")) v.Add(nameof(m.Currency),"Выберите валюту BYN или RUB.");
        if (m.InitialAmount<0 || m.InitialAmount>9999999999999999.99m || decimal.Round(m.InitialAmount,2)!=m.InitialAmount) v.Add(nameof(m.InitialAmount),"Сумма должна быть неотрицательной, не более 2 знаков после запятой.");
        if (m.InterestRate<0 || m.InterestRate>100 || decimal.Round(m.InterestRate,4)!=m.InterestRate) v.Add(nameof(m.InterestRate),"Ставка: от 0 до 100, не более 4 знаков после запятой.");
        if (m.TermMonths is <1 or >1200) v.Add(nameof(m.TermMonths),"Срок вклада: от 1 до 1200 месяцев.");
        if (!ClientCodes.Capitalization.Contains(ClientCodes.CapitalizationCode(m.CapitalizationPeriod))) v.Add(nameof(m.CapitalizationPeriod),"Выберите периодичность капитализации.");
        v.OptionalPositive(nameof(m.RepresentativeClientId),m.RepresentativeClientId); return v;
    }

    public static ValidationResult Card(CardSave m)
    {
        var v=new ValidationResult();
        if (!ClientCodes.CardTypes.Contains(ClientCodes.CardType(m.CardType))) v.Add(nameof(m.CardType),"Выберите тип карточки.");
        v.Required(nameof(m.PaymentSystem),m.PaymentSystem,50); v.Positive(nameof(m.CardholderClientId),m.CardholderClientId); v.Positive(nameof(m.RelatedChildClientId),m.RelatedChildClientId); v.OptionalPositive(nameof(m.RelatedParentClientId),m.RelatedParentClientId);
        Date(v,nameof(m.ExpirationDate),m.ExpirationDate,true); if (m.TermMonths is <1 or >1200) v.Add(nameof(m.TermMonths),"Срок действия: от 1 до 1200 месяцев."); return v;
    }

    public static ValidationResult Insurance(InsuranceSave m)
    {
        var v=new ValidationResult(); v.Required(nameof(m.InsuranceProgram),m.InsuranceProgram,200); v.Positive(nameof(m.RepresentativeClientId),m.RepresentativeClientId);
        if (m.CoverageAmount<=0 || m.CoverageAmount>9999999999999999.99m || decimal.Round(m.CoverageAmount,2)!=m.CoverageAmount) v.Add(nameof(m.CoverageAmount),"Сумма защиты должна быть положительной, не более 2 знаков после запятой.");
        if (m.InsurancePremium<0 || m.InsurancePremium>9999999999999999.99m || decimal.Round(m.InsurancePremium,2)!=m.InsurancePremium) v.Add(nameof(m.InsurancePremium),"Стоимость должна быть неотрицательной, не более 2 знаков после запятой.");
        Date(v,nameof(m.StartDate),m.StartDate,true); Date(v,nameof(m.EndDate),m.EndDate,true);
        if (m.StartDate!=default && m.EndDate!=default && m.EndDate<m.StartDate) v.Add(nameof(m.EndDate),"Дата окончания страхования не может быть раньше начала."); return v;
    }

    public static ValidationResult Settings(ComponentServiceSettingsSave m)
    {
        var v=new ValidationResult(); if (!ClientCodes.Categories.Contains(ClientCodes.Category(m.ServiceCategory))) v.Add(nameof(m.ServiceCategory),"Недопустимая категория услуги.");
        v.Max(nameof(m.Conditions),m.Conditions,2000);
        if (m.ServiceCode is not null && (m.ServiceCode.Length>64 || !Regex.IsMatch(m.ServiceCode,@"^[A-Za-z0-9_-]+$"))) v.Add(nameof(m.ServiceCode),"Код: латинские буквы, цифры, _ или -, не более 64 символов.");
        var o=m.Options ?? new ComponentServiceOptions(); o.InsuranceOptions ??= [];
        if (o.Currency is not null && o.Currency is not ("BYN" or "RUB")) v.Add("Options.Currency","Выберите BYN или RUB.");
        if (o.DefaultTermMonths is <1 or >1200) v.Add("Options.DefaultTermMonths","Срок: от 1 до 1200 месяцев.");
        if (o.MinAmount is <0 || o.MinAmount is { } min && decimal.Round(min,2)!=min) v.Add("Options.MinAmount","Минимальная сумма не может быть отрицательной, не более 2 знаков.");
        if (o.DefaultInterestRate is <0 or >100 || o.DefaultInterestRate is { } rate && decimal.Round(rate,4)!=rate) v.Add("Options.DefaultInterestRate","Ставка: от 0 до 100, не более 4 знаков.");
        if (o.MinAge is <0 or >120 || o.MaxAge is <0 or >120 || o.MinAge is { } minAge && o.MaxAge is { } maxAge && minAge>maxAge) v.Add("Options.MinAge","Возраст: от 0 до 120, минимум не больше максимума.");
        if (o.CardType is not null && !ClientCodes.CardTypes.Contains(ClientCodes.CardType(o.CardType))) v.Add("Options.CardType","Недопустимый тип карточки.");
        if (o.CapitalizationPeriod is not null && !ClientCodes.Capitalization.Contains(ClientCodes.CapitalizationCode(o.CapitalizationPeriod))) v.Add("Options.CapitalizationPeriod","Недопустимая капитализация.");
        if (o.InsuranceOptions.GroupBy(x=>x.CoverageAmount).Any(g=>g.Count()>1) || o.InsuranceOptions.Any(x=>x.CoverageAmount<=0 || x.Premium<0 || decimal.Round(x.CoverageAmount,2)!=x.CoverageAmount || decimal.Round(x.Premium,2)!=x.Premium)) v.Add("Options.InsuranceOptions","Варианты страхования: положительная уникальная сумма и неотрицательная стоимость, не более 2 знаков.");
        return v;
    }

    public static ValidationResult GiftCatalog(GiftCatalogSave m)
    {
        var v=new ValidationResult(); v.Required(nameof(m.Name),m.Name,200); v.Required(nameof(m.AgeCategory),m.AgeCategory,100);
        if (m.MinAge<0 || m.MaxAge<m.MinAge || m.MaxAge>120) v.Add(nameof(m.MinAge),"Возраст: от 0 до 120, минимум не больше максимума."); return v;
    }

    public static ValidationResult Gift(GiftIssuanceSave m)
    {
        var v=new ValidationResult(); v.Positive(nameof(m.ClientId),m.ClientId); v.Positive(nameof(m.GiftId),m.GiftId);
        if (!ClientCodes.GiftStatuses.Contains(ClientCodes.Status(m.Status))) v.Add(nameof(m.Status),"Недопустимый статус подарка.");
        if (ClientCodes.Status(m.Status)==ClientCodes.Issued) Date(v,nameof(m.GiftDate),m.GiftDate,true); else if (m.GiftDate is not null) v.Add(nameof(m.GiftDate),"Дата выдачи заполняется только при статусе «Выдан».");
        if (m.GiftDate is { } date && date>DateOnly.FromDateTime(DateTime.UtcNow)) v.Add(nameof(m.GiftDate),"Дата выдачи не может быть в будущем."); return v;
    }

    public static ValidationResult GiftStatus(GiftStatusRequest m)
    {
        var v=new ValidationResult(); if (!ClientCodes.GiftStatuses.Contains(ClientCodes.Status(m.Status))) v.Add(nameof(m.Status),"Недопустимый статус подарка.");
        if (ClientCodes.Status(m.Status)==ClientCodes.Issued) Date(v,nameof(m.GiftDate),m.GiftDate,true); else if (m.GiftDate is not null) v.Add(nameof(m.GiftDate),"Дата выдачи заполняется только при статусе «Выдан».");
        if (m.GiftDate is { } date && date>DateOnly.FromDateTime(DateTime.UtcNow)) v.Add(nameof(m.GiftDate),"Дата выдачи не может быть в будущем."); return v;
    }

    public static int Age(DateOnly birth,DateOnly date) { int age=date.Year-birth.Year; if (date<birth.AddYears(age)) age--; return age; }
    public static string? CardAgeWarning(DateOnly birth,DateOnly date,ComponentServiceOptions options) => AgeWarning(birth,date,options);
    public static string? AgeWarning(DateOnly birth,DateOnly date,ComponentServiceOptions options)
    {
        if (date<birth) return "Дата оформления не может быть раньше даты рождения ребёнка.";
        int age=Age(birth,date); if (options.MinAge is { } min && age<min || options.MaxAge is { } max && age>max) return $"Учебное предупреждение: возраст ребёнка на дату оформления — {age}; рекомендуемый диапазон — {options.MinAge?.ToString() ?? "без минимума"}–{options.MaxAge?.ToString() ?? "без максимума"}. Проверьте условия услуги."; return null;
    }

    private static void Date(ValidationResult v,string field,DateOnly? value,bool required)
    {
        if (value is null || value==default) { if (required) v.Add(field,"Укажите корректную дату."); return; }
        if (value.Value<new DateOnly(1900,1,1) || value.Value>new DateOnly(2100,12,31)) v.Add(field,"Дата должна быть в диапазоне 1900–2100.");
    }
    private static void Merge(ValidationResult target,ValidationResult source,string prefix) { foreach (var pair in source.Errors) target.Errors[prefix+"."+pair.Key]=pair.Value; }
}
