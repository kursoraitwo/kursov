using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed partial class SqlRepository
{
    private const string ClientProductSelect="SELECT cp.ClientProductId,cp.ClientId,c.LastName+N' '+c.FirstName AS ClientName,c.ClientType,c.BirthDate AS ClientBirth,cp.ComponentId,comp.Name AS ComponentName,COALESCE(s.ServiceCategory,N'Other') AS ServiceCategory,s.ServiceCode,s.SettingsJson,cp.StartDate,cp.EndDate,cp.Status,cp.ServiceStatus,cp.CreatedByUserId,u.FullName AS CreatedByName,cp.CreatedAt,cp.UpdatedAt,d.DepositDetailId,d.DepositName,d.Currency,d.InitialAmount,d.InterestRate,d.TermMonths AS DepositTermMonths,d.ReplenishmentAllowed,d.CapitalizationPeriod,d.RepresentativeClientId AS DepositRepresentativeId,dr.LastName+N' '+dr.FirstName AS DepositRepresentativeName,d.OpenedByUserId,du.FullName AS OpenedByName,cd.CardDetailId,cd.CardType,cd.PaymentSystem,cd.CardholderClientId,holder.LastName+N' '+holder.FirstName AS CardholderName,cd.RelatedChildClientId,child.LastName+N' '+child.FirstName AS RelatedChildName,child.BirthDate AS RelatedChildBirth,cd.RelatedParentClientId,parent.LastName+N' '+parent.FirstName AS RelatedParentName,cd.ExpirationDate,cd.TermMonths AS CardTermMonths,i.InsuranceDetailId,i.InsuranceProgram,i.RepresentativeClientId AS InsuranceRepresentativeId,ir.LastName+N' '+ir.FirstName AS InsuranceRepresentativeName,i.CoverageAmount,i.InsurancePremium,i.StartDate AS InsuranceStart,i.EndDate AS InsuranceEnd,g.GiftIssuanceId,g.GiftId,g.GiftName,g.AgeCategory,g.GiftDate,g.IssuedByUserId,gu.FullName AS IssuedByName,g.Status AS GiftStatus,g.CreatedAt AS GiftCreated,g.UpdatedAt AS GiftUpdated FROM dbo.ClientProducts cp JOIN dbo.Clients c ON c.ClientId=cp.ClientId JOIN dbo.Components comp ON comp.Id=cp.ComponentId LEFT JOIN dbo.ComponentServiceSettings s ON s.ComponentId=comp.Id LEFT JOIN dbo.Users u ON u.Id=cp.CreatedByUserId LEFT JOIN dbo.DepositDetails d ON d.ClientProductId=cp.ClientProductId LEFT JOIN dbo.Clients dr ON dr.ClientId=d.RepresentativeClientId LEFT JOIN dbo.Users du ON du.Id=d.OpenedByUserId LEFT JOIN dbo.CardDetails cd ON cd.ClientProductId=cp.ClientProductId LEFT JOIN dbo.Clients holder ON holder.ClientId=cd.CardholderClientId LEFT JOIN dbo.Clients child ON child.ClientId=cd.RelatedChildClientId LEFT JOIN dbo.Clients parent ON parent.ClientId=cd.RelatedParentClientId LEFT JOIN dbo.InsuranceDetails i ON i.ClientProductId=cp.ClientProductId LEFT JOIN dbo.Clients ir ON ir.ClientId=i.RepresentativeClientId LEFT JOIN dbo.GiftIssuances g ON g.ClientProductId=cp.ClientProductId LEFT JOIN dbo.Users gu ON gu.Id=g.IssuedByUserId";

    private static ClientProductDto MapClientProduct(SqlDataReader r)
    {
        var p=new ClientProductDto { ClientProductId=I(r,"ClientProductId"),ClientId=I(r,"ClientId"),ClientName=S(r,"ClientName"),ClientType=ClientCodes.Type(S(r,"ClientType")),ComponentId=I(r,"ComponentId"),ComponentName=S(r,"ComponentName"),ServiceCategory=ClientCodes.Category(S(r,"ServiceCategory")),ServiceCode=NS(r,"ServiceCode"),StartDate=D(r,"StartDate"),EndDate=NDate(r,"EndDate"),Status=ClientCodes.Status(S(r,"Status")),ServiceStatus=NS(r,"ServiceStatus") is { } status ? ClientCodes.Status(status) : null,CreatedByUserId=NI(r,"CreatedByUserId"),CreatedByName=NS(r,"CreatedByName"),CreatedAt=DT(r,"CreatedAt"),UpdatedAt=DT(r,"UpdatedAt") };
        if (p.ServiceCategory==ClientCodes.Deposit || p.ServiceCategory==ClientCodes.Insurance) if (NDate(r,"ClientBirth") is { } birth && NS(r,"SettingsJson") is { } json) { var options=ParseServiceOptions(json); if (ClientValidation.AgeWarning(birth,p.StartDate,options) is { } warning) p.Warnings.Add(warning); }
        if (NI(r,"DepositDetailId") is { } depositId) p.Deposit=new() { DepositDetailId=depositId,ClientProductId=p.ClientProductId,DepositName=S(r,"DepositName"),Currency=S(r,"Currency"),InitialAmount=r.GetDecimal(r.GetOrdinal("InitialAmount")),InterestRate=r.GetDecimal(r.GetOrdinal("InterestRate")),TermMonths=I(r,"DepositTermMonths"),ReplenishmentAllowed=B(r,"ReplenishmentAllowed"),CapitalizationPeriod=ClientCodes.CapitalizationCode(S(r,"CapitalizationPeriod")),RepresentativeClientId=NI(r,"DepositRepresentativeId"),RepresentativeName=NS(r,"DepositRepresentativeName"),OpenedByUserId=NI(r,"OpenedByUserId"),OpenedByName=NS(r,"OpenedByName") };
        if (NI(r,"CardDetailId") is { } cardId)
        {
            p.Card=new() { CardDetailId=cardId,ClientProductId=p.ClientProductId,CardType=ClientCodes.CardType(S(r,"CardType")),PaymentSystem=S(r,"PaymentSystem"),CardholderClientId=I(r,"CardholderClientId"),CardholderName=S(r,"CardholderName"),RelatedChildClientId=I(r,"RelatedChildClientId"),RelatedChildName=S(r,"RelatedChildName"),RelatedParentClientId=NI(r,"RelatedParentClientId"),RelatedParentName=NS(r,"RelatedParentName"),ExpirationDate=D(r,"ExpirationDate"),TermMonths=NI(r,"CardTermMonths") };
            if (NDate(r,"RelatedChildBirth") is { } birth && NS(r,"SettingsJson") is { } json) { var options=ParseServiceOptions(json); if (ClientValidation.CardAgeWarning(birth,p.StartDate,options) is { } warning) p.Warnings.Add(warning); }
        }
        if (NI(r,"InsuranceDetailId") is { } insuranceId) p.Insurance=new() { InsuranceDetailId=insuranceId,ClientProductId=p.ClientProductId,InsuranceProgram=S(r,"InsuranceProgram"),RepresentativeClientId=I(r,"InsuranceRepresentativeId"),RepresentativeName=S(r,"InsuranceRepresentativeName"),CoverageAmount=r.GetDecimal(r.GetOrdinal("CoverageAmount")),InsurancePremium=r.GetDecimal(r.GetOrdinal("InsurancePremium")),StartDate=D(r,"InsuranceStart"),EndDate=D(r,"InsuranceEnd") };
        if (NI(r,"GiftIssuanceId") is { } giftId) p.Gift=new() { GiftIssuanceId=giftId,ClientId=p.ClientId,ClientName=p.ClientName,ClientProductId=p.ClientProductId,GiftId=I(r,"GiftId"),GiftName=S(r,"GiftName"),AgeCategory=S(r,"AgeCategory"),GiftDate=NDate(r,"GiftDate"),IssuedByUserId=NI(r,"IssuedByUserId"),IssuedByName=NS(r,"IssuedByName"),Status=ClientCodes.Status(S(r,"GiftStatus")),CreatedAt=DT(r,"GiftCreated"),UpdatedAt=DT(r,"GiftUpdated") };
        return p;
    }

    public Task<IReadOnlyList<ClientProductDto>> ClientProducts(int? clientId,int? componentId,string? status,string? category,string? search,CancellationToken ct)
    {
        string? normalizedStatus=string.IsNullOrWhiteSpace(status) ? null : ClientCodes.Status(status), normalizedCategory=string.IsNullOrWhiteSpace(category) ? null : ClientCodes.Category(category);
        if (normalizedStatus is not null && !ClientCodes.ConnectionStatuses.Contains(normalizedStatus)) throw new DomainException(400,"Недопустимый статус подключения.");
        if (normalizedCategory is not null && !ClientCodes.Categories.Contains(normalizedCategory)) throw new DomainException(400,"Недопустимая категория услуги.");
        return Query(ClientProductSelect+" WHERE (@Client IS NULL OR cp.ClientId=@Client OR cd.RelatedChildClientId=@Client OR cd.RelatedParentClientId=@Client OR d.RepresentativeClientId=@Client OR i.RepresentativeClientId=@Client) AND (@Component IS NULL OR cp.ComponentId=@Component) AND (@Status IS NULL OR cp.Status=@Status OR (@Status=N'Active' AND cp.Status=N'Активен') OR (@Status=N'Suspended' AND cp.Status=N'Приостановлен') OR (@Status=N'Completed' AND cp.Status=N'Завершён')) AND (@Category IS NULL OR COALESCE(s.ServiceCategory,N'Other')=@Category) AND (@Search IS NULL OR CHARINDEX(@Search,comp.Name)>0 OR CHARINDEX(@Search,c.LastName)>0 OR CHARINDEX(@Search,c.FirstName)>0) ORDER BY cp.StartDate DESC,cp.ClientProductId DESC",MapClientProduct,ct,("@Client",clientId),("@Component",componentId),("@Status",normalizedStatus),("@Category",normalizedCategory),("@Search",search));
    }

    public Task<ClientProductDto?> ClientProduct(int id,CancellationToken ct) => One(ClientProductSelect+" WHERE cp.ClientProductId=@Id",MapClientProduct,ct,("@Id",id));

    public async Task<int> CreateClientProduct(ClientProductSave m,int actor,CancellationToken ct)
    {
        if (m.ClientId<=0 || m.ComponentId<=0) throw new DomainException(400,"Укажите клиента и компонент.");
        return await Write(async (c,tx) =>
        {
            var component=await One(c,tx,ComponentSelect+" WHERE c.Id=@Id",MapComponent,ct,("@Id",m.ComponentId)) ?? throw DomainException.NotFound("Компонент");
            var service=await RequireComponentService(c,tx,m.ComponentId,ct);
            NormalizeProduct(m,service,component.Name); DomainException.Validate(ClientValidation.Product(m,service.ServiceCategory));
            await ValidateProductReferences(c,tx,m,component,service,ct);
            int id=await Insert(c,tx,"INSERT dbo.ClientProducts(ClientId,ComponentId,StartDate,EndDate,Status,ServiceStatus,CreatedByUserId) VALUES(@Client,@Component,@Start,@End,@Status,@ServiceStatus,@Actor)",ct,("@Client",m.ClientId),("@Component",m.ComponentId),("@Start",m.StartDate),("@End",m.EndDate),("@Status",m.Status),("@ServiceStatus",m.ServiceStatus),("@Actor",actor));
            await SaveProductDetails(c,tx,id,m,service.ServiceCategory,actor,ct);
            await Audit(c,tx,actor,"ClientProductCreated","ClientProducts",id.ToString(),new { ClientId=m.ClientId,ComponentId=m.ComponentId,Status=m.Status,ServiceStatus=m.ServiceStatus },ct); return id;
        },ct);
    }

    public async Task UpdateClientProduct(int id,ClientProductSave m,int actor,CancellationToken ct)
    {
        if (m.ClientId<=0 || m.ComponentId<=0) throw new DomainException(400,"Укажите клиента и компонент.");
        await Write(async (c,tx) =>
        {
            var old=await One(c,tx,"SELECT ClientId,ComponentId,Status,ServiceStatus FROM dbo.ClientProducts WITH (UPDLOCK,HOLDLOCK) WHERE ClientProductId=@Id",r=>new ClientProductDto { ClientId=I(r,"ClientId"),ComponentId=I(r,"ComponentId"),Status=ClientCodes.Status(S(r,"Status")),ServiceStatus=NS(r,"ServiceStatus") },ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Подключение");
            if (old.ClientId!=m.ClientId || old.ComponentId!=m.ComponentId) throw DomainException.Conflict("Клиента и компонент существующего подключения изменить нельзя; создайте новую запись.");
            var component=await One(c,tx,ComponentSelect+" WHERE c.Id=@Id",MapComponent,ct,("@Id",m.ComponentId)) ?? throw DomainException.NotFound("Компонент");
            var service=await RequireComponentService(c,tx,m.ComponentId,ct);
            if (string.IsNullOrWhiteSpace(m.Status)) m.Status=old.Status; if (string.IsNullOrWhiteSpace(m.ServiceStatus)) m.ServiceStatus=old.ServiceStatus;
            NormalizeProduct(m,service,component.Name); DomainException.Validate(ClientValidation.Product(m,service.ServiceCategory));
            await ValidateProductReferences(c,tx,m,component,service,ct,false);
            await Execute(c,tx,"UPDATE dbo.ClientProducts SET StartDate=@Start,EndDate=@End,Status=@Status,ServiceStatus=@ServiceStatus,UpdatedAt=SYSUTCDATETIME() WHERE ClientProductId=@Id",ct,("@Id",id),("@Start",m.StartDate),("@End",m.EndDate),("@Status",m.Status),("@ServiceStatus",m.ServiceStatus));
            await SaveProductDetails(c,tx,id,m,service.ServiceCategory,actor,ct);
            await Audit(c,tx,actor,"ClientProductUpdated","ClientProducts",id.ToString(),new { Status=m.Status,ServiceStatus=m.ServiceStatus },ct); return true;
        },ct);
    }

    public async Task UpdateClientProductStatus(int id,ClientProductStatusRequest m,int actor,CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            var old=await One(c,tx,"SELECT cp.Status,cp.ServiceStatus,cp.StartDate,cp.EndDate,s.ServiceCategory FROM dbo.ClientProducts cp WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Components c ON c.Id=cp.ComponentId LEFT JOIN dbo.ComponentServiceSettings s ON s.ComponentId=c.Id WHERE cp.ClientProductId=@Id",r=>new { Status=ClientCodes.Status(S(r,"Status")),ServiceStatus=NS(r,"ServiceStatus"),Start=D(r,"StartDate"),End=NDate(r,"EndDate"),Category=ClientCodes.Category(NS(r,"ServiceCategory") ?? ClientCodes.Other) },ct,("@Id",id));
            if (old is null) throw DomainException.NotFound("Подключение");
            if (old.Category==ClientCodes.Gift) throw DomainException.Conflict("Статус подарка изменяется в разделе «Подарки».");
            DomainException.Validate(ClientValidation.ProductStatus(m,old.Category));
            string? serviceStatus=string.IsNullOrWhiteSpace(m.ServiceStatus) ? null : ClientCodes.Status(m.ServiceStatus);
            string general=serviceStatus is not null ? ClientCodes.GeneralStatus(serviceStatus,old.Category) : string.IsNullOrWhiteSpace(m.Status) ? old.Status : ClientCodes.Status(m.Status);
            if (serviceStatus is null && !string.IsNullOrWhiteSpace(m.Status)) serviceStatus=old.Category==ClientCodes.Other ? general : GeneralToService(old.Category,general,old.ServiceStatus);
            DateOnly? end=m.EndDate ?? old.End; if (end is { } d && d<old.Start) throw DomainException.Conflict("Дата окончания не может быть раньше даты подключения.");
            if (end is null && general==ClientCodes.Completed) end=DateOnly.FromDateTime(DateTime.UtcNow);
            await Execute(c,tx,"UPDATE dbo.ClientProducts SET Status=@Status,ServiceStatus=@ServiceStatus,EndDate=@End,UpdatedAt=SYSUTCDATETIME() WHERE ClientProductId=@Id",ct,("@Id",id),("@Status",general),("@ServiceStatus",serviceStatus ?? old.ServiceStatus),("@End",end));
            await Audit(c,tx,actor,"ClientProductStatusChanged","ClientProducts",id.ToString(),new { PreviousStatus=old.Status,Status=general,PreviousServiceStatus=old.ServiceStatus,ServiceStatus=serviceStatus ?? old.ServiceStatus },ct); return true;
        },ct);
    }

    public Task<IReadOnlyList<ClientProductHistoryDto>> ClientProductHistory(int id,CancellationToken ct) => Query("SELECT a.Id,a.Action,a.Details,a.CreatedAt,u.FullName AS ActorName FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.Id=a.UserId WHERE (a.Entity=N'ClientProducts' AND a.EntityId=@EntityId) OR (a.Entity=N'GiftIssuances' AND a.EntityId IN (SELECT CONVERT(nvarchar(80),g.GiftIssuanceId) FROM dbo.GiftIssuances g WHERE g.ClientProductId=@Id)) ORDER BY a.CreatedAt DESC,a.Id DESC",r=>new ClientProductHistoryDto { Id=L(r,"Id"),Action=S(r,"Action"),ActionName=AuditLabels.Action(S(r,"Action")),Details=S(r,"Details"),ActorName=NS(r,"ActorName"),CreatedAt=DT(r,"CreatedAt") },ct,("@EntityId",id.ToString()),("@Id",id));

    private static async Task ValidateProductReferences(SqlConnection c,SqlTransaction tx,ClientProductSave m,ComponentDto component,ComponentServiceSettingsDto service,CancellationToken ct,bool requireActive=true)
    {
        ClientDto client=await RequireClient(c,tx,m.ClientId,ct);
        if (requireActive && client.Status!=ClientCodes.Active) throw DomainException.Conflict("Нельзя подключить услугу неактивному клиенту.");
        if (requireActive && component.Status!="Active") throw DomainException.Conflict("Компонент недоступен для нового подключения.");
        if (!component.ProductName.Equals("Детский",StringComparison.OrdinalIgnoreCase)) throw DomainException.Conflict("Подключение доступно только для компонентов продукта «Детский».");
        if (service.ServiceCategory==ClientCodes.Gift) throw DomainException.Conflict("Подарки оформляются в разделе «Подарки».");
        if ((service.ServiceCategory!=ClientCodes.Deposit && m.Deposit is not null) || (service.ServiceCategory!=ClientCodes.Card && m.Card is not null) || (service.ServiceCategory!=ClientCodes.Insurance && m.Insurance is not null)) throw DomainException.Conflict("Сведения услуги не соответствуют категории компонента.");
        if (m.StartDate<client.BirthDate) throw DomainException.Conflict("Дата подключения не может быть раньше даты рождения клиента.");
        if (service.ServiceCategory==ClientCodes.Deposit && m.Deposit is { } deposit)
        {
            if (client.ClientType!=ClientCodes.Child) throw DomainException.Conflict("Вклад оформляется на ребёнка.");
            if (service.Options.Currency is { } currency && !deposit.Currency.Equals(currency,StringComparison.OrdinalIgnoreCase)) throw DomainException.Conflict($"Для этого компонента допустима валюта {currency}.");
            if (service.Options.MinAmount is { } min && deposit.InitialAmount<min) throw DomainException.Conflict($"Минимальная сумма для этого компонента: {min}.");
            if (deposit.RepresentativeClientId is { } representative && representative!=m.ClientId) { var rep=await RequireClient(c,tx,representative,ct); if (rep.ClientType!=ClientCodes.Parent) throw DomainException.Conflict("Лицо, оформившее вклад, должно быть ребёнком или связанным родителем."); await EnsureClientRelationship(c,tx,m.ClientId,representative,ct); }
        }
        if (service.ServiceCategory==ClientCodes.Card && m.Card is { } card)
        {
            var child=await RequireClient(c,tx,card.RelatedChildClientId,ct); var holder=await RequireClient(c,tx,card.CardholderClientId,ct);
            if (child.ClientType!=ClientCodes.Child) throw DomainException.Conflict("Связанный ребёнок должен иметь тип «Ребёнок».");
            if (m.StartDate<child.BirthDate) throw DomainException.Conflict("Дата оформления карточки не может быть раньше даты рождения ребёнка.");
            if (service.Options.CardType is { } expected && card.CardType!=expected) throw DomainException.Conflict("Тип карточки не соответствует выбранному компоненту.");
            if (card.CardType==ClientCodes.Representative)
            {
                if (holder.ClientType!=ClientCodes.Parent || holder.ClientId!=m.ClientId) throw DomainException.Conflict("Карточка представителя оформляется на родителя, выбранного в подключении.");
                if (card.RelatedParentClientId is not null && card.RelatedParentClientId!=holder.ClientId) throw DomainException.Conflict("Связанный представитель должен совпадать с держателем карточки.");
                await EnsureClientRelationship(c,tx,child.ClientId,holder.ClientId,ct,true);
            }
            else
            {
                if (holder.ClientType!=ClientCodes.Child || holder.ClientId!=child.ClientId || m.ClientId!=child.ClientId) throw DomainException.Conflict("Детская карточка оформляется на выбранного ребёнка.");
                if (card.CardType==ClientCodes.ChildAdditional && card.RelatedParentClientId is null) throw DomainException.Conflict("Для дополнительной детской карточки выберите связанного представителя.");
                if (card.RelatedParentClientId is { } parentId) { var parent=await RequireClient(c,tx,parentId,ct); if (parent.ClientType!=ClientCodes.Parent) throw DomainException.Conflict("Связанный представитель должен иметь тип «Родитель»."); await EnsureClientRelationship(c,tx,child.ClientId,parentId,ct); }
            }
        }
        if (service.ServiceCategory==ClientCodes.Insurance && m.Insurance is { } insurance)
        {
            if (client.ClientType!=ClientCodes.Child) throw DomainException.Conflict("Страхование оформляется на ребёнка.");
            var representative=await RequireClient(c,tx,insurance.RepresentativeClientId,ct);
            if (representative.ClientType!=ClientCodes.Parent) throw DomainException.Conflict("Законный представитель должен иметь тип «Родитель».");
            await EnsureClientRelationship(c,tx,m.ClientId,representative.ClientId,ct,true);
            if (service.Options.InsuranceOptions.Count>0 && !service.Options.InsuranceOptions.Any(o=>o.CoverageAmount==insurance.CoverageAmount)) throw DomainException.Conflict("Выберите сумму защиты из настроек компонента.");
        }
    }

    private static async Task SaveProductDetails(SqlConnection c,SqlTransaction tx,int id,ClientProductSave m,string category,int actor,CancellationToken ct)
    {
        if (category==ClientCodes.Deposit && m.Deposit is { } d)
        {
            await Execute(c,tx,"IF EXISTS (SELECT 1 FROM dbo.DepositDetails WHERE ClientProductId=@Id) UPDATE dbo.DepositDetails SET DepositName=@Name,Currency=@Currency,InitialAmount=@Amount,InterestRate=@Rate,TermMonths=@Term,ReplenishmentAllowed=@Replenish,CapitalizationPeriod=@Capitalization,RepresentativeClientId=@Representative WHERE ClientProductId=@Id ELSE INSERT dbo.DepositDetails(ClientProductId,DepositName,Currency,InitialAmount,InterestRate,TermMonths,ReplenishmentAllowed,CapitalizationPeriod,RepresentativeClientId,OpenedByUserId) VALUES(@Id,@Name,@Currency,@Amount,@Rate,@Term,@Replenish,@Capitalization,@Representative,@Actor)",ct,("@Id",id),("@Name",d.DepositName.Trim()),("@Currency",d.Currency),("@Amount",d.InitialAmount),("@Rate",d.InterestRate),("@Term",d.TermMonths),("@Replenish",d.ReplenishmentAllowed),("@Capitalization",d.CapitalizationPeriod),("@Representative",d.RepresentativeClientId),("@Actor",actor));
        }
        if (category==ClientCodes.Card && m.Card is { } card)
        {
            await Execute(c,tx,"IF EXISTS (SELECT 1 FROM dbo.CardDetails WHERE ClientProductId=@Id) UPDATE dbo.CardDetails SET CardType=@Type,PaymentSystem=@Payment,CardholderClientId=@Holder,RelatedChildClientId=@Child,RelatedParentClientId=@Parent,ExpirationDate=@Expiration,TermMonths=@Term WHERE ClientProductId=@Id ELSE INSERT dbo.CardDetails(ClientProductId,CardType,PaymentSystem,CardholderClientId,RelatedChildClientId,RelatedParentClientId,ExpirationDate,TermMonths) VALUES(@Id,@Type,@Payment,@Holder,@Child,@Parent,@Expiration,@Term)",ct,("@Id",id),("@Type",card.CardType),("@Payment",card.PaymentSystem.Trim()),("@Holder",card.CardholderClientId),("@Child",card.RelatedChildClientId),("@Parent",card.RelatedParentClientId),("@Expiration",card.ExpirationDate),("@Term",card.TermMonths));
        }
        if (category==ClientCodes.Insurance && m.Insurance is { } insurance)
        {
            await Execute(c,tx,"IF EXISTS (SELECT 1 FROM dbo.InsuranceDetails WHERE ClientProductId=@Id) UPDATE dbo.InsuranceDetails SET InsuranceProgram=@Name,RepresentativeClientId=@Representative,CoverageAmount=@Coverage,InsurancePremium=@Premium,StartDate=@Start,EndDate=@End WHERE ClientProductId=@Id ELSE INSERT dbo.InsuranceDetails(ClientProductId,InsuranceProgram,RepresentativeClientId,CoverageAmount,InsurancePremium,StartDate,EndDate) VALUES(@Id,@Name,@Representative,@Coverage,@Premium,@Start,@End)",ct,("@Id",id),("@Name",insurance.InsuranceProgram.Trim()),("@Representative",insurance.RepresentativeClientId),("@Coverage",insurance.CoverageAmount),("@Premium",insurance.InsurancePremium),("@Start",insurance.StartDate),("@End",insurance.EndDate));
        }
    }

    private static void NormalizeProduct(ClientProductSave m,ComponentServiceSettingsDto service,string componentName)
    {
        m.Status=ClientCodes.Status(m.Status); if (string.IsNullOrWhiteSpace(m.Status)) m.Status=ClientCodes.Active;
        m.ServiceStatus=string.IsNullOrWhiteSpace(m.ServiceStatus) ? (service.ServiceCategory==ClientCodes.Other ? m.Status : ClientCodes.DefaultServiceStatus(service.ServiceCategory)) : ClientCodes.Status(m.ServiceStatus);
        if (service.ServiceCategory!=ClientCodes.Other) m.Status=ClientCodes.GeneralStatus(m.ServiceStatus,service.ServiceCategory);
        if (m.StartDate==default) m.StartDate=DateOnly.FromDateTime(DateTime.UtcNow);
        if (m.Deposit is { } d)
        {
            d.DepositName=string.IsNullOrWhiteSpace(d.DepositName) ? ClientCodes.ServiceName(service.ServiceCategory,service.ServiceCode,componentName) : d.DepositName.Trim(); d.Currency=string.IsNullOrWhiteSpace(d.Currency) ? service.Options.Currency ?? "" : d.Currency.Trim().ToUpperInvariant(); d.CapitalizationPeriod=string.IsNullOrWhiteSpace(d.CapitalizationPeriod) ? service.Options.CapitalizationPeriod ?? "Monthly" : ClientCodes.CapitalizationCode(d.CapitalizationPeriod); if (d.TermMonths==0 && service.Options.DefaultTermMonths is { } term) d.TermMonths=term;
            if (m.EndDate is null && d.TermMonths>0) m.EndDate=AddMonths(m.StartDate,d.TermMonths);
            if (d.InitialAmount==0 && service.Options.MinAmount is { } minimum) d.InitialAmount=minimum;
            if (d.InterestRate==0 && service.Options.DefaultInterestRate is { } rate) d.InterestRate=rate;
        }
        if (m.Card is { } card)
        {
            card.CardType=string.IsNullOrWhiteSpace(card.CardType) ? service.Options.CardType ?? "" : ClientCodes.CardType(card.CardType); card.PaymentSystem=card.PaymentSystem?.Trim() ?? "";
            if (card.CardholderClientId==0) card.CardholderClientId=m.ClientId;
            if (card.RelatedChildClientId==0 && card.CardType!=ClientCodes.Representative) card.RelatedChildClientId=m.ClientId;
            if (card.RelatedParentClientId is null && card.CardType==ClientCodes.Representative) card.RelatedParentClientId=m.ClientId;
            if (card.TermMonths is null) card.TermMonths=service.Options.DefaultTermMonths;
            if (card.ExpirationDate==default && card.TermMonths is { } term) card.ExpirationDate=AddMonths(m.StartDate,term);
            if (m.EndDate is null) m.EndDate=card.ExpirationDate==default ? null : card.ExpirationDate;
        }
        if (m.Insurance is { } insurance)
        {
            insurance.InsuranceProgram=string.IsNullOrWhiteSpace(insurance.InsuranceProgram) ? ClientCodes.ServiceName(service.ServiceCategory,service.ServiceCode,componentName) : insurance.InsuranceProgram.Trim(); if (insurance.StartDate==default) insurance.StartDate=m.StartDate;
            if (insurance.EndDate==default && service.Options.DefaultTermMonths is { } term) insurance.EndDate=AddMonths(insurance.StartDate,term);
            if (insurance.InsurancePremium==0 && service.Options.InsuranceOptions.FirstOrDefault(o=>o.CoverageAmount==insurance.CoverageAmount) is { } option) insurance.InsurancePremium=option.Premium;
            if (m.EndDate is null) m.EndDate=insurance.EndDate==default ? null : insurance.EndDate;
        }
    }

    private static DateOnly AddMonths(DateOnly date,int months) { try { return date.AddMonths(months); } catch (ArgumentOutOfRangeException) { throw new DomainException(400,"Срок приводит к некорректной дате окончания."); } }
    private static string? GeneralToService(string category,string general,string? current) => general switch { ClientCodes.Completed => category switch { ClientCodes.Deposit or ClientCodes.Card=>ClientCodes.Closed,ClientCodes.Insurance=>ClientCodes.Completed,_=>current },ClientCodes.Suspended when category==ClientCodes.Deposit=>ClientCodes.Suspended,ClientCodes.Active => category switch { ClientCodes.Deposit or ClientCodes.Card or ClientCodes.Insurance=>ClientCodes.Active,_=>current },_=>current };

    private static ComponentServiceOptions ParseServiceOptions(string json) { try { var options=System.Text.Json.JsonSerializer.Deserialize<ComponentServiceOptions>(json,ClientJson) ?? new(); options.InsuranceOptions ??= []; return options; } catch (System.Text.Json.JsonException) { return new(); } }

    private static async Task EnsureClientRelationship(SqlConnection c,SqlTransaction tx,int child,int parent,CancellationToken ct,bool legalOnly)
    {
        if (await Scalar(c,tx,"SELECT COUNT(*) FROM dbo.ClientRelationships WHERE ChildClientId=@Child AND ParentClientId=@Parent AND (@Legal=0 OR IsLegalRepresentative=1)",ct,("@Child",child),("@Parent",parent),("@Legal",legalOnly)) is not int n || n==0) throw DomainException.Conflict(legalOnly ? "Указанный родитель не является законным представителем ребёнка." : "Указанный представитель не связан с выбранным ребёнком.");
    }
}
