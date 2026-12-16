using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

public sealed record DocumentContent(byte[] Content, string ContentType, string FileName);

public sealed partial class SqlRepository
{
    private const string DocumentSelect = "SELECT d.Id,d.ProductId,p.Name AS ProductName,d.InitiativeId,i.Title AS InitiativeTitle,d.Title,d.FileName,d.ContentType,CAST(DATALENGTH(d.Content) AS bigint) AS Size,d.UploadedBy,u.FullName AS UploadedByName,d.CreatedAt FROM dbo.Documents d JOIN dbo.Products p ON p.Id=d.ProductId LEFT JOIN dbo.Initiatives i ON i.Id=d.InitiativeId JOIN dbo.Users u ON u.Id=d.UploadedBy";
    private static DocumentDto MapDocument(SqlDataReader r) => new() { Id=I(r,"Id"),ProductId=I(r,"ProductId"),ProductName=S(r,"ProductName"),InitiativeId=NI(r,"InitiativeId"),InitiativeTitle=NS(r,"InitiativeTitle"),Title=S(r,"Title"),FileName=S(r,"FileName"),ContentType=S(r,"ContentType"),Size=L(r,"Size"),UploadedBy=I(r,"UploadedBy"),UploadedByName=S(r,"UploadedByName"),CreatedAt=DT(r,"CreatedAt") };

    public Task<IReadOnlyList<DocumentDto>> Documents(int? productId, string? search, CancellationToken ct) => Query(DocumentSelect + " WHERE (@Product IS NULL OR d.ProductId=@Product) AND (@Search IS NULL OR CHARINDEX(@Search,d.Title)>0 OR CHARINDEX(@Search,d.FileName)>0) ORDER BY d.CreatedAt DESC,d.Id DESC",MapDocument,ct,("@Product",productId),("@Search",search));
    public Task<DocumentDto?> Document(int id, CancellationToken ct) => One(DocumentSelect + " WHERE d.Id=@Id",MapDocument,ct,("@Id",id));
    public Task<DocumentContent?> DocumentContent(int id, CancellationToken ct) => One("SELECT Content,ContentType,FileName FROM dbo.Documents WHERE Id=@Id",r => new DocumentContent(Bytes(r,"Content"),S(r,"ContentType"),S(r,"FileName")),ct,("@Id",id));

    public async Task<int> UploadDocument(DocumentUpload m, int actor, CancellationToken ct)
    {
        DomainException.Validate(ModelValidation.Document(m));
        byte[] content;
        try { content=Convert.FromBase64String(m.ContentBase64); }
        catch (FormatException) { throw new DomainException(400,"Некорректное содержимое файла (Base64)."); }
        if (content.Length is < 1 or > 10_485_760) throw new DomainException(400,"Файл: от 1 байта до 10 МБ.");
        return await Write(async (c,tx) =>
        {
            await EnsureProduct(c,tx,m.ProductId,ct); await EnsureInitiative(c,tx,m.InitiativeId,m.ProductId,ct);
            int id = await Insert(c,tx,"INSERT dbo.Documents(ProductId,InitiativeId,Title,FileName,ContentType,Content,UploadedBy) VALUES(@Product,@Initiative,@Title,@File,@Type,@Content,@Actor)",ct,("@Product",m.ProductId),("@Initiative",m.InitiativeId),("@Title",m.Title.Trim()),("@File",m.FileName),("@Type",m.ContentType),("@Content",content),("@Actor",actor));
            await Audit(c,tx,actor,"DocumentUploaded","Documents",id.ToString(),new { m.Title,m.FileName,Size=content.Length },ct);
            return id;
        },ct);
    }

    public async Task DeleteDocument(int id, int actor, CancellationToken ct)
    {
        await Write(async (c,tx) =>
        {
            if (await Execute(c,tx,"DELETE dbo.Documents WHERE Id=@Id",ct,("@Id",id)) == 0) throw DomainException.NotFound("Документ");
            await Audit(c,tx,actor,"DocumentDeleted","Documents",id.ToString(),null,ct);
            return true;
        },ct);
    }
}
