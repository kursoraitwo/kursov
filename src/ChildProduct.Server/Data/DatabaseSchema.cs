namespace ChildProduct.Server.Data;

public static class DatabaseSchema
{
    public static IReadOnlyList<string> RequiredTables { get; } = Array.AsReadOnly(new[] { "Roles","Users","Products","DictionaryItems","Components","Initiatives","Tasks","Risks","KPI","KPIValues","Documents","AuditLogs","Clients","ClientRelationships","ClientProducts","DepositDetails","CardDetails","InsuranceDetails","ComponentServiceSettings","GiftCatalog","GiftIssuances" });

    public static IReadOnlyList<string> MissingTables(IEnumerable<string> existing)
    {
        var names=new HashSet<string>(existing,StringComparer.OrdinalIgnoreCase);
        return RequiredTables.Where(name=>!names.Contains(name)).ToArray();
    }
}
