using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

internal static class ClientProductEditor
{
    internal static async Task<ClientProductSave?> Open(Form owner,ApiClient api,int? fixedClient,ClientProductDto? current,string? category=null)
    {
        int clientId=current?.ClientId ?? fixedClient ?? 0, componentId=current?.ComponentId ?? 0;
        if (current is null)
        {
            var components=(await api.Get<List<ComponentDto>>("api/components?status=Active")).Where(c=>c.ProductName=="Детский").ToArray();
            var services=await api.Get<List<ComponentServiceSettingsDto>>("api/components/service-settings");
            Option[] options=components.Where(c=>{ string serviceCategory=services.FirstOrDefault(s=>s.ComponentId==c.Id)?.ServiceCategory ?? ClientCodes.Other; return serviceCategory!=ClientCodes.Gift && (category is null || serviceCategory==category); }).Select(c=>new Option(c.Id,c.Name)).ToArray();
            var fields=new List<EditorField>();
            if (fixedClient is null) fields.Add(EditorField.Combo("clientId","Клиент",await ClientUi.Clients(api,activeOnly:true),null,true));
            fields.Add(EditorField.Combo("componentId","Компонент продукта «Детский»",options,null,true));
            using var select=new EditorDialog("Подключение услуги",fields);
            if (select.ShowDialog(owner)!=DialogResult.OK) return null;
            if (fixedClient is null) clientId=ClientUi.Int(select.Values,"clientId");
            componentId=ClientUi.Int(select.Values,"componentId");
        }
        var settings=await api.Get<ComponentServiceSettingsDto>($"api/components/{componentId}/service-settings");
        if (settings.ServiceCategory==ClientCodes.Gift) { Ui.Info("Подарки назначаются и выдаются в разделе «Подарки»."); return null; }
        var client=await api.Get<ClientDto>($"api/clients/{clientId}");
        if (current is null && client.Status!=ClientCodes.Active) { Ui.Info("Нельзя подключить услугу неактивному клиенту."); return null; }
        if (client.ClientType==ClientCodes.Parent && (settings.ServiceCategory is ClientCodes.Deposit or ClientCodes.Insurance || settings.ServiceCategory==ClientCodes.Card && settings.Options.CardType is ClientCodes.ChildAdditional or ClientCodes.ChildMain)) { Ui.Info("Эта услуга оформляется на ребёнка. Для родителя доступна карточка представителя."); return null; }
        if (client.ClientType==ClientCodes.Child && settings.ServiceCategory==ClientCodes.Card && settings.Options.CardType==ClientCodes.Representative) { Ui.Info("Карточка представителя оформляется на родителя, связанного с ребёнком."); return null; }
        var fields2=new List<EditorField> { EditorField.Date("startDate","Дата подключения",current?.StartDate ?? DateOnly.FromDateTime(DateTime.UtcNow),true),EditorField.Date("endDate","Дата окончания",current?.EndDate) };
        if (settings.ServiceCategory!=ClientCodes.Other) fields2.Add(EditorField.Combo("serviceStatus","Статус услуги",ClientUi.ServiceStatuses(settings.ServiceCategory),current?.ServiceStatus ?? ClientCodes.DefaultServiceStatus(settings.ServiceCategory),true));
        if (settings.ServiceCategory==ClientCodes.Other) fields2.Add(EditorField.Combo("status","Общий статус",ClientUi.ConnectionStatuses(),current?.Status ?? ClientCodes.Active,true));
        switch (settings.ServiceCategory)
        {
            case ClientCodes.Deposit:
                var d=current?.Deposit;
                fields2.AddRange([EditorField.Text("depositName","Название вклада",d?.DepositName ?? ClientCodes.ServiceName(settings.ServiceCategory,settings.ServiceCode,settings.ComponentName),true,200),EditorField.Combo("currency","Валюта",ClientUi.Currency(),d?.Currency ?? settings.Options.Currency,true),EditorField.Number("amount","Начальная сумма",d?.InitialAmount ?? settings.Options.MinAmount ?? 0,2,0,9999999999999999.99m),EditorField.Number("rate","Ставка, %",d?.InterestRate ?? settings.Options.DefaultInterestRate ?? 0,4,0,100),EditorField.Integer("term","Срок, месяцев",d?.TermMonths ?? settings.Options.DefaultTermMonths ?? 1,1,1200),EditorField.Bool("replenish","Пополнение разрешено",d?.ReplenishmentAllowed ?? settings.Options.ReplenishmentAllowed ?? false),EditorField.Combo("capitalization","Капитализация",ClientUi.Capitalization(),d?.CapitalizationPeriod ?? settings.Options.CapitalizationPeriod ?? "Monthly",true),EditorField.Combo("representative","Лицо, оформившее вклад",Lookups.Optional(ClientUi.WithCurrent(await ClientUi.Clients(api,ClientCodes.Parent),d?.RepresentativeClientId,d?.RepresentativeName)),d?.RepresentativeClientId)]); break;
            case ClientCodes.Card:
                var card=current?.Card;
                string type=card?.CardType ?? settings.Options.CardType ?? ClientCodes.Representative;
                var children=ClientUi.WithCurrent(await ClientUi.Clients(api,ClientCodes.Child),card?.RelatedChildClientId,card?.RelatedChildName);
                var parents=ClientUi.WithCurrent(await ClientUi.Clients(api,ClientCodes.Parent),card?.RelatedParentClientId,card?.RelatedParentName);
                fields2.AddRange([EditorField.Combo("cardType","Тип карточки",settings.Options.CardType is null ? ClientUi.CardTypes() : [new Option(settings.Options.CardType,ClientCodes.CardTypeLabel(settings.Options.CardType))],type,true),EditorField.Text("payment","Платёжная система",card?.PaymentSystem,true,50),EditorField.Combo("relatedChild","Связанный ребёнок",children,type==ClientCodes.Representative ? card?.RelatedChildClientId : clientId,true),EditorField.Combo("relatedParent","Связанный представитель",Lookups.Optional(parents),card?.RelatedParentClientId ?? (type==ClientCodes.Representative ? clientId : null),type==ClientCodes.Representative || type==ClientCodes.ChildAdditional),EditorField.Date("expiration","Срок действия карточки",card?.ExpirationDate),EditorField.Integer("cardTerm","Срок, месяцев",card?.TermMonths ?? settings.Options.DefaultTermMonths ?? 1,1,1200)]); break;
            case ClientCodes.Insurance:
                var insurance=current?.Insurance;
                var reps=ClientUi.WithCurrent(await ClientUi.Clients(api,ClientCodes.Parent),insurance?.RepresentativeClientId,insurance?.RepresentativeName);
                fields2.AddRange([EditorField.Text("insuranceName","Программа",insurance?.InsuranceProgram ?? ClientCodes.ServiceName(settings.ServiceCategory,settings.ServiceCode,settings.ComponentName),true,200),EditorField.Combo("insuranceRep","Законный представитель",reps,insurance?.RepresentativeClientId,true),EditorField.Number("coverage","Сумма защиты",insurance?.CoverageAmount,2,0,9999999999999999.99m),EditorField.Number("premium","Стоимость страхования",insurance?.InsurancePremium,2,0,9999999999999999.99m),EditorField.Date("insuranceStart","Начало страхования",insurance?.StartDate ?? current?.StartDate ?? DateOnly.FromDateTime(DateTime.UtcNow),true),EditorField.Date("insuranceEnd","Окончание страхования",insurance?.EndDate)]); break;
        }
        using var dialog=new EditorDialog(current is null ? "Подключение: "+settings.ComponentName : "Изменение подключения",fields2);
        if (dialog.ShowDialog(owner)!=DialogResult.OK) return null;
        var v=dialog.Values;
        var model=new ClientProductSave { ClientId=clientId,ComponentId=componentId,StartDate=ClientUi.Date(v,"startDate"),EndDate=ClientUi.OptionalDate(v,"endDate"),Status=ClientUi.Str(v,"status"),ServiceStatus=ClientUi.Str(v,"serviceStatus") };
        if (settings.ServiceCategory==ClientCodes.Deposit) model.Deposit=new DepositSave { DepositName=ClientUi.Str(v,"depositName"),Currency=ClientUi.Str(v,"currency"),InitialAmount=ClientUi.Decimal(v,"amount"),InterestRate=ClientUi.Decimal(v,"rate"),TermMonths=ClientUi.Int(v,"term"),ReplenishmentAllowed=ClientUi.Bool(v,"replenish"),CapitalizationPeriod=ClientUi.Str(v,"capitalization"),RepresentativeClientId=ClientUi.OptionalInt(v,"representative") };
        if (settings.ServiceCategory==ClientCodes.Card)
        {
            int childId=ClientUi.Int(v,"relatedChild");
            model.Card=new CardSave { CardType=ClientUi.Str(v,"cardType"),PaymentSystem=ClientUi.Str(v,"payment"),CardholderClientId=clientId,RelatedChildClientId=childId,RelatedParentClientId=ClientUi.OptionalInt(v,"relatedParent"),ExpirationDate=ClientUi.Date(v,"expiration"),TermMonths=ClientUi.Int(v,"cardTerm") };
            var child=await api.Get<ClientDto>($"api/clients/{childId}");
            if (ClientValidation.AgeWarning(child.BirthDate,model.StartDate,settings.Options) is { } warning && !Ui.Confirm(warning+"\nПродолжить учебное оформление?")) return null;
        }
        if (settings.ServiceCategory==ClientCodes.Insurance)
        {
            model.Insurance=new InsuranceSave { InsuranceProgram=ClientUi.Str(v,"insuranceName"),RepresentativeClientId=ClientUi.Int(v,"insuranceRep"),CoverageAmount=ClientUi.Decimal(v,"coverage"),InsurancePremium=ClientUi.Decimal(v,"premium"),StartDate=ClientUi.Date(v,"insuranceStart"),EndDate=ClientUi.Date(v,"insuranceEnd") };
            if (ClientValidation.AgeWarning(client.BirthDate,model.StartDate,settings.Options) is { } warning && !Ui.Confirm(warning+"\nПродолжить учебное оформление?")) return null;
        }
        if (settings.ServiceCategory==ClientCodes.Deposit && ClientValidation.AgeWarning(client.BirthDate,model.StartDate,settings.Options) is { } depositWarning && !Ui.Confirm(depositWarning+"\nПродолжить учебное оформление?")) return null;
        return model;
    }
}
