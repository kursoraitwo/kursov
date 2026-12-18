namespace ChildProduct.Shared;

public sealed class ClientDto
{
    public int ClientId { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string FullName => $"{LastName} {FirstName}".Trim();
    public DateOnly BirthDate { get; set; }
    public string ClientType { get; set; } = ClientCodes.Child;
    public string ClientTypeName => ClientCodes.TypeLabel(ClientType);
    public string? Phone { get; set; }
    public string Status { get; set; } = ClientCodes.Active;
    public string StatusName => ClientCodes.StatusLabel(Status);
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ClientSave
{
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public DateOnly BirthDate { get; set; }
    public string ClientType { get; set; } = "";
    public string? Phone { get; set; }
    public string Status { get; set; } = ClientCodes.Active;
}

public sealed class ClientStatusRequest { public string Status { get; set; } = ""; }

public sealed class ClientRelationshipDto
{
    public int RelationshipId { get; set; }
    public int ChildClientId { get; set; }
    public string ChildName { get; set; } = "";
    public int ParentClientId { get; set; }
    public string ParentName { get; set; } = "";
    public string RelationshipType { get; set; } = "";
    public string RelationshipTypeName => ClientCodes.RelationshipLabel(RelationshipType);
    public bool IsLegalRepresentative { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class ClientRelationshipSave
{
    public int ChildClientId { get; set; }
    public int ParentClientId { get; set; }
    public string RelationshipType { get; set; } = "";
    public bool IsLegalRepresentative { get; set; }
}

public sealed class ClientProductDto
{
    public int ClientProductId { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string ClientType { get; set; } = "";
    public int ComponentId { get; set; }
    public string ComponentName { get; set; } = "";
    public string ServiceCategory { get; set; } = ClientCodes.Other;
    public string ServiceCategoryName => ClientCodes.CategoryLabel(ServiceCategory);
    public string? ServiceCode { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Status { get; set; } = ClientCodes.Active;
    public string StatusName => ClientCodes.StatusLabel(Status);
    public string? ServiceStatus { get; set; }
    public string ServiceStatusName => string.IsNullOrWhiteSpace(ServiceStatus) ? StatusName : ClientCodes.StatusLabel(ServiceStatus,ServiceCategory);
    public int? CreatedByUserId { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DepositDetailDto? Deposit { get; set; }
    public CardDetailDto? Card { get; set; }
    public InsuranceDetailDto? Insurance { get; set; }
    public GiftIssuanceDto? Gift { get; set; }
    public List<string> Warnings { get; set; } = [];
}

public sealed class ClientProductSave
{
    public int ClientId { get; set; }
    public int ComponentId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Status { get; set; } = "";
    public string? ServiceStatus { get; set; }
    public DepositSave? Deposit { get; set; }
    public CardSave? Card { get; set; }
    public InsuranceSave? Insurance { get; set; }
}

public sealed class ClientProductStatusRequest
{
    public string? Status { get; set; }
    public string? ServiceStatus { get; set; }
    public DateOnly? EndDate { get; set; }
}

public sealed class ClientProductHistoryDto
{
    public long Id { get; set; }
    public string Action { get; set; } = "";
    public string ActionName { get; set; } = "";
    public string Details { get; set; } = "";
    public string? ActorName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class DepositDetailDto
{
    public int DepositDetailId { get; set; }
    public int ClientProductId { get; set; }
    public string DepositName { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal InitialAmount { get; set; }
    public decimal InterestRate { get; set; }
    public int TermMonths { get; set; }
    public bool ReplenishmentAllowed { get; set; }
    public string CapitalizationPeriod { get; set; } = "Monthly";
    public string CapitalizationName => ClientCodes.CapitalizationLabel(CapitalizationPeriod);
    public int? RepresentativeClientId { get; set; }
    public string? RepresentativeName { get; set; }
    public int? OpenedByUserId { get; set; }
    public string? OpenedByName { get; set; }
}

public sealed class DepositSave
{
    public string DepositName { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal InitialAmount { get; set; }
    public decimal InterestRate { get; set; }
    public int TermMonths { get; set; }
    public bool ReplenishmentAllowed { get; set; }
    public string CapitalizationPeriod { get; set; } = "";
    public int? RepresentativeClientId { get; set; }
}

public sealed class CardDetailDto
{
    public int CardDetailId { get; set; }
    public int ClientProductId { get; set; }
    public string CardType { get; set; } = "";
    public string CardTypeName => ClientCodes.CardTypeLabel(CardType);
    public string PaymentSystem { get; set; } = "";
    public int CardholderClientId { get; set; }
    public string CardholderName { get; set; } = "";
    public int RelatedChildClientId { get; set; }
    public string RelatedChildName { get; set; } = "";
    public int? RelatedParentClientId { get; set; }
    public string? RelatedParentName { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public int? TermMonths { get; set; }
}

public sealed class CardSave
{
    public string CardType { get; set; } = "";
    public string PaymentSystem { get; set; } = "";
    public int CardholderClientId { get; set; }
    public int RelatedChildClientId { get; set; }
    public int? RelatedParentClientId { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public int? TermMonths { get; set; }
}

public sealed class InsuranceDetailDto
{
    public int InsuranceDetailId { get; set; }
    public int ClientProductId { get; set; }
    public string InsuranceProgram { get; set; } = "";
    public int RepresentativeClientId { get; set; }
    public string RepresentativeName { get; set; } = "";
    public decimal CoverageAmount { get; set; }
    public decimal InsurancePremium { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}

public sealed class InsuranceSave
{
    public string InsuranceProgram { get; set; } = "";
    public int RepresentativeClientId { get; set; }
    public decimal CoverageAmount { get; set; }
    public decimal InsurancePremium { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}

public sealed class ComponentServiceSettingsDto
{
    public int ComponentId { get; set; }
    public string ComponentName { get; set; } = "";
    public string ServiceCategory { get; set; } = ClientCodes.Other;
    public string ServiceCategoryName => ClientCodes.CategoryLabel(ServiceCategory);
    public string? ServiceCode { get; set; }
    public string Conditions { get; set; } = "";
    public ComponentServiceOptions Options { get; set; } = new();
}

public sealed class ComponentServiceSettingsSave
{
    public string ServiceCategory { get; set; } = ClientCodes.Other;
    public string? ServiceCode { get; set; }
    public string Conditions { get; set; } = "";
    public ComponentServiceOptions Options { get; set; } = new();
}

public sealed class ComponentServiceOptions
{
    public string? Currency { get; set; }
    public int? DefaultTermMonths { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? DefaultInterestRate { get; set; }
    public bool? ReplenishmentAllowed { get; set; }
    public string? CapitalizationPeriod { get; set; }
    public int? MinAge { get; set; }
    public int? MaxAge { get; set; }
    public string? CardType { get; set; }
    public List<InsuranceOption> InsuranceOptions { get; set; } = [];
}

public sealed class InsuranceOption { public decimal CoverageAmount { get; set; } public decimal Premium { get; set; } }

public sealed class GiftCatalogDto
{
    public int GiftId { get; set; }
    public string Name { get; set; } = "";
    public string AgeCategory { get; set; } = "";
    public int MinAge { get; set; }
    public int MaxAge { get; set; } = 17;
    public bool IsActive { get; set; } = true;
    public string StatusName => IsActive ? "Доступен" : "Недоступен";
}

public sealed class GiftCatalogSave
{
    public string Name { get; set; } = "";
    public string AgeCategory { get; set; } = "";
    public int MinAge { get; set; }
    public int MaxAge { get; set; } = 17;
    public bool IsActive { get; set; } = true;
}

public sealed class GiftIssuanceDto
{
    public int GiftIssuanceId { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public int ClientProductId { get; set; }
    public int GiftId { get; set; }
    public string GiftName { get; set; } = "";
    public string AgeCategory { get; set; } = "";
    public DateOnly? GiftDate { get; set; }
    public int? IssuedByUserId { get; set; }
    public string? IssuedByName { get; set; }
    public string Status { get; set; } = ClientCodes.Assigned;
    public string StatusName => ClientCodes.StatusLabel(Status,ClientCodes.Gift);
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class GiftIssuanceSave
{
    public int ClientId { get; set; }
    public int GiftId { get; set; }
    public string Status { get; set; } = ClientCodes.Assigned;
    public DateOnly? GiftDate { get; set; }
}

public sealed class GiftStatusRequest { public string Status { get; set; } = ""; public DateOnly? GiftDate { get; set; } }

public sealed class ClientReportDto
{
    public int Children { get; set; }
    public int Parents { get; set; }
    public int LinkedParents { get; set; }
    public int Deposits { get; set; }
    public int Cards { get; set; }
    public int InsurancePrograms { get; set; }
    public int ActiveInsurance { get; set; }
    public int GiftChildren { get; set; }
    public int ActiveConnections { get; set; }
    public int CompletedConnections { get; set; }
    public int SuspendedConnections { get; set; }
    public List<ClientServiceReportRow> ChildrenWithServices { get; set; } = [];
    public List<DepositReportRow> DepositsByKind { get; set; } = [];
    public List<CardReportRow> CardsByType { get; set; } = [];
    public List<CardConnectionReportRow> CardConnections { get; set; } = [];
    public List<InsuranceReportRow> ActiveInsuranceRows { get; set; } = [];
    public List<GiftReportRow> GiftRecipients { get; set; } = [];
    public List<ComponentReportRow> Components { get; set; } = [];
}

public sealed class ClientServiceReportRow
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string Services { get; set; } = "";
    public int Connections { get; set; }
    public int Active { get; set; }
    public int Completed { get; set; }
}

public sealed class DepositReportRow { public string DepositName { get; set; } = ""; public string Currency { get; set; } = ""; public int Count { get; set; } }
public sealed class CardReportRow { public string CardType { get; set; } = ""; public string CardTypeName => ClientCodes.CardTypeLabel(CardType); public int Count { get; set; } }
public sealed class ComponentReportRow { public int ComponentId { get; set; } public string ComponentName { get; set; } = ""; public string ServiceCategory { get; set; } = ""; public string ServiceCategoryName => ClientCodes.CategoryLabel(ServiceCategory); public int Total { get; set; } public int Active { get; set; } public int Completed { get; set; } public int Children { get; set; } public int LinkedParents { get; set; } }

public sealed class CardConnectionReportRow { public int ClientId { get; set; } public string ClientName { get; set; } = ""; public string CardType { get; set; } = ""; public string CardTypeName => ClientCodes.CardTypeLabel(CardType); public string? RelatedChildName { get; set; } public string? RelatedParentName { get; set; } public DateOnly ExpirationDate { get; set; } public string Status { get; set; } = ""; public string StatusName => ClientCodes.StatusLabel(Status,ClientCodes.Card); }
public sealed class InsuranceReportRow { public int ClientId { get; set; } public string ClientName { get; set; } = ""; public string Program { get; set; } = ""; public string RepresentativeName { get; set; } = ""; public decimal CoverageAmount { get; set; } public decimal Premium { get; set; } public DateOnly StartDate { get; set; } public DateOnly EndDate { get; set; } }
public sealed class GiftReportRow { public int ClientId { get; set; } public string ClientName { get; set; } = ""; public string GiftName { get; set; } = ""; public string AgeCategory { get; set; } = ""; public DateOnly? GiftDate { get; set; } public string? IssuedByName { get; set; } }
