using ChildProduct.Client;
using ChildProduct.Shared;

internal static class ClientIntegrationChecks
{
    public static async Task Run(string baseUrl)
    {
        using var api=new ApiClient(); api.SetBaseUrl(baseUrl);
        var login=await api.Post<LoginResponse>("api/auth/login",new LoginRequest { Login="manager",Password=Environment.GetEnvironmentVariable("CHILDPRODUCT_MANAGER_PASSWORD") ?? "Manager123!" }); api.SetSession(login);
        string marker="Тест-"+Guid.NewGuid().ToString("N")[..8];
        var child=await api.Post<ClientDto>("api/clients",new ClientSave { LastName=marker,FirstName="Ребёнок",BirthDate=DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-12),ClientType=ClientCodes.Child });
        var parent=await api.Post<ClientDto>("api/clients",new ClientSave { LastName=marker,FirstName="Родитель",BirthDate=DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-40),ClientType=ClientCodes.Parent });
        try
        {
            Require((await api.Get<List<ClientDto>>("api/clients?search="+Uri.EscapeDataString(marker))).Count==2,"поиск клиентов");
            await Expect(400,()=>api.Post<ClientRelationshipDto>("api/clientrelationships",new ClientRelationshipSave { ChildClientId=child.ClientId,ParentClientId=child.ClientId,RelationshipType="Mother" }));
            await Expect(409,()=>api.Post<ClientRelationshipDto>("api/clientrelationships",new ClientRelationshipSave { ChildClientId=parent.ClientId,ParentClientId=child.ClientId,RelationshipType="Mother" }));
            var relationship=await api.Post<ClientRelationshipDto>("api/clientrelationships",new ClientRelationshipSave { ChildClientId=child.ClientId,ParentClientId=parent.ClientId,RelationshipType="Mother",IsLegalRepresentative=true });
            Require((await api.Get<List<ClientRelationshipDto>>($"api/clients/{parent.ClientId}/relationships")).Any(r=>r.RelationshipId==relationship.RelationshipId),"связь видна со стороны родителя");
            var settings=await api.Get<List<ComponentServiceSettingsDto>>("api/components/service-settings");
            var grow=settings.First(s=>s.ServiceCode=="DepositGrow"); var future=settings.First(s=>s.ServiceCode=="DepositFuture"); var representative=settings.First(s=>s.ServiceCode=="CardRepresentative"); var additional=settings.First(s=>s.ServiceCode=="CardChildAdditional"); var insurance=settings.First(s=>s.ServiceCode=="InsuranceChild");
            DateOnly start=DateOnly.FromDateTime(DateTime.UtcNow);
            var deposit=await api.Post<ClientProductDto>("api/clientproducts",new ClientProductSave { ClientId=child.ClientId,ComponentId=grow.ComponentId,StartDate=start,ServiceStatus=ClientCodes.Open,Deposit=new DepositSave { DepositName="Растём вместе",Currency="BYN",InitialAmount=250,InterestRate=2.5m,TermMonths=12,ReplenishmentAllowed=true,CapitalizationPeriod="Monthly",RepresentativeClientId=parent.ClientId } });
            var second=await api.Post<ClientProductDto>("api/clientproducts",new ClientProductSave { ClientId=child.ClientId,ComponentId=future.ComponentId,StartDate=start,ServiceStatus=ClientCodes.Open,Deposit=new DepositSave { DepositName="На будущее",Currency="RUB",InitialAmount=7000,InterestRate=2.5m,TermMonths=12,CapitalizationPeriod="Monthly" } });
            Require(deposit.Deposit?.Currency=="BYN" && second.Deposit?.Currency=="RUB","два вклада в разных валютах");
            await Expect(400,()=>api.Post<ClientProductDto>("api/clientproducts",new ClientProductSave { ClientId=child.ClientId,ComponentId=grow.ComponentId,StartDate=start,EndDate=start.AddDays(-1),Deposit=new DepositSave { DepositName="Растём вместе",Currency="BYN",TermMonths=12,CapitalizationPeriod="Monthly" } }));
            var repCard=await api.Post<ClientProductDto>("api/clientproducts",new ClientProductSave { ClientId=parent.ClientId,ComponentId=representative.ComponentId,StartDate=start,ServiceStatus=ClientCodes.Active,Card=new CardSave { CardType=ClientCodes.Representative,PaymentSystem="Mastercard",CardholderClientId=parent.ClientId,RelatedChildClientId=child.ClientId,RelatedParentClientId=parent.ClientId,ExpirationDate=start.AddYears(1) } });
            var childCard=await api.Post<ClientProductDto>("api/clientproducts",new ClientProductSave { ClientId=child.ClientId,ComponentId=additional.ComponentId,StartDate=start,ServiceStatus=ClientCodes.Active,Card=new CardSave { CardType=ClientCodes.ChildAdditional,PaymentSystem="Белкарт",CardholderClientId=child.ClientId,RelatedChildClientId=child.ClientId,RelatedParentClientId=parent.ClientId,ExpirationDate=start.AddYears(1) } });
            Require(repCard.Card?.RelatedChildClientId==child.ClientId && childCard.Card?.RelatedParentClientId==parent.ClientId,"карточки и связи");
            var insured=await api.Post<ClientProductDto>("api/clientproducts",new ClientProductSave { ClientId=child.ClientId,ComponentId=insurance.ComponentId,StartDate=start,ServiceStatus=ClientCodes.Active,Insurance=new InsuranceSave { InsuranceProgram="С заботой о детях",RepresentativeClientId=parent.ClientId,CoverageAmount=3000,InsurancePremium=40.8m,StartDate=start,EndDate=start.AddYears(1) } });
            var catalog=await api.Get<List<GiftCatalogDto>>("api/gifts/catalog?active=true"); var gift=catalog.First(g=>g.MinAge<=12 && g.MaxAge>=12);
            var assigned=await api.Post<GiftIssuanceDto>("api/gifts/issuances",new GiftIssuanceSave { ClientId=child.ClientId,GiftId=gift.GiftId,Status=ClientCodes.Assigned });
            var issued=await api.Patch<GiftIssuanceDto>($"api/gifts/issuances/{assigned.GiftIssuanceId}/status",new GiftStatusRequest { Status=ClientCodes.Issued,GiftDate=start });
            Require(issued.Status==ClientCodes.Issued && issued.IssuedByUserId==login.User.Id,"подарок и сотрудник выдачи");
            var history=await api.Get<List<ClientProductHistoryDto>>($"api/clientproducts/{assigned.ClientProductId}/history"); Require(history.Any(h=>h.Action=="ClientGiftIssued" || h.Action=="ClientProductStatusChanged"),"история подарка");
            var report=await api.Get<ClientReportDto>("api/reports/clients"); Require(report.ChildrenWithServices.Any(r=>r.ClientId==child.ClientId) && report.Components.Any(r=>r.ComponentId==representative.ComponentId && r.Children>=1 && r.LinkedParents>=1),"отчёт по детям и родителям");
            var linked=await api.Get<List<ClientDto>>($"api/components/{representative.ComponentId}/clients"); Require(linked.Any(c=>c.ClientId==child.ClientId) && linked.Any(c=>c.ClientId==parent.ClientId),"клиенты компонента с обеих сторон");
            await Expect(409,()=>api.Delete($"api/clientrelationships/{relationship.RelationshipId}"));
            foreach (var product in new[] { deposit,second,repCard,childCard,insured }) await api.Patch<ClientProductDto>($"api/clientproducts/{product.ClientProductId}/status",new ClientProductStatusRequest { Status=ClientCodes.Completed,EndDate=start });
            await api.Delete($"api/clientrelationships/{relationship.RelationshipId}");
            Require((await api.Get<List<ClientProductHistoryDto>>($"api/clientproducts/{deposit.ClientProductId}/history")).Count>=2,"история подключения");
            Console.WriteLine("PASS SQL/API: клиенты, связи, вклады, карточки, страхование, подарки, аудит и отчёты");
        }
        finally
        {
            await api.Patch<ClientDto>($"api/clients/{child.ClientId}/status",new ClientStatusRequest { Status=ClientCodes.Inactive });
            await api.Patch<ClientDto>($"api/clients/{parent.ClientId}/status",new ClientStatusRequest { Status=ClientCodes.Inactive });
            await api.NoContent(HttpMethod.Post,"api/auth/logout");
        }
    }

    private static void Require(bool condition,string name) { if (!condition) throw new Exception("Интеграционная проверка клиентов: "+name); }
    private static async Task Expect(int status,Func<Task> action) { try { await action(); } catch (ApiException ex) when (ex.Status==status) { return; } throw new Exception($"Ожидался HTTP {status}."); }
}
