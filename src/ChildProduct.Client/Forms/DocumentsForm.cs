using ChildProduct.Shared;

namespace ChildProduct.Client.Forms;

public sealed class DocumentsForm : CrudForm<DocumentDto>
{
    private readonly int _productId;
    public DocumentsForm(ApiClient api,int productId) : base(api,"Документы продукта")
    {
        _productId=productId; CanCreate=CanDelete=Ui.HasRole(api,Roles.ProductManager); CanEdit=false; ConfigureActions();
        Column("Id","ID",45); Column("Title","Название",190); Column("FileName","Файл",180); Column("Size","Размер, байт",105); Column("InitiativeTitle","Инициатива",140); Column("UploadedByName","Загрузил",130); Column("CreatedAt","Дата",130);
        Action("Скачать",async item=>await Download(item));
    }
    protected override async Task<IReadOnlyList<DocumentDto>> FetchAsync() => await Api.Get<List<DocumentDto>>(Ui.Query("api/documents",("productId",_productId)));
    protected override long Id(DocumentDto item) => item.Id;
    protected override string SearchText(DocumentDto item) => $"{item.Title} {item.FileName} {item.InitiativeTitle} {item.UploadedByName}";
    protected override async Task<IReadOnlyList<EditorField>> FieldsAsync(DocumentDto? item)
    {
        using var file=new OpenFileDialog { Title="Выберите документ (до 10 МБ)",Filter="Все файлы|*.*" };
        if (file.ShowDialog(this)!=DialogResult.OK) return [];
        var info=new FileInfo(file.FileName); if (info.Length is < 1 or > 10_485_760) { Ui.Info("Размер файла должен быть от 1 байта до 10 МБ."); return []; }
        _filePath=file.FileName;
        return [EditorField.Text("title","Название",Path.GetFileNameWithoutExtension(file.FileName),true,250),EditorField.Combo("initiativeId","Инициатива",Lookups.Optional(await Lookups.Initiatives(Api,_productId)))];
    }
    private string? _filePath;
    protected override async Task SaveAsync(DocumentDto? item,Dictionary<string,object?> values)
    {
        if (_filePath is null) return;
        byte[] content=await File.ReadAllBytesAsync(_filePath);
        var model=new DocumentUpload { ProductId=_productId,InitiativeId=values["initiativeId"] as int?,Title=(string)values["title"]!,FileName=Path.GetFileName(_filePath),ContentBase64=Convert.ToBase64String(content),ContentType=ContentType(_filePath) };
        await Api.Post<DocumentDto>("api/documents",model); _filePath=null;
    }
    protected override Task DeleteAsync(DocumentDto item) => Api.Delete($"api/documents/{item.Id}");
    protected override string DeleteMessage(DocumentDto item) => $"Удалить документ «{item.Title}»?";
    private async Task Download(DocumentDto item)
    {
        using var dialog=new SaveFileDialog { FileName=item.FileName,Title="Сохранить документ" };
        if (dialog.ShowDialog(this)!=DialogResult.OK) return;
        (byte[] bytes, _)=await Api.Download($"api/documents/{item.Id}/download"); await File.WriteAllBytesAsync(dialog.FileName,bytes); Ui.Info("Документ сохранён.");
    }
    private static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch { ".pdf"=>"application/pdf",".docx"=>"application/vnd.openxmlformats-officedocument.wordprocessingml.document",".xlsx"=>"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",".txt"=>"text/plain",".csv"=>"text/csv",".png"=>"image/png",".jpg" or ".jpeg"=>"image/jpeg",_=>"application/octet-stream" };
}
