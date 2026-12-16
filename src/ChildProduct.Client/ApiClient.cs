using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChildProduct.Shared;

namespace ChildProduct.Client;

public sealed class ApiException(int status, string message, string? code = null, Exception? inner = null) : Exception(message,inner)
{
    public int Status { get; } = status;
    public string? Code { get; } = code;
}

public sealed class ApiClient : IDisposable
{
    private const string DefaultUrl="http://localhost:5080/";
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private Uri _baseUrl=new(DefaultUrl);
    private Session _session=new(null,null);
    private sealed record Session(UserDto? User,string? Token);
    public UserDto? User => Volatile.Read(ref _session).User;
    public string? Token => Volatile.Read(ref _session).Token;
    public string BaseUrl => Volatile.Read(ref _baseUrl).AbsoluteUri;

    public ApiClient() : this(new HttpClientHandler()) { }

    public ApiClient(HttpMessageHandler handler)
    {
        _http=new HttpClient(handler) { Timeout=TimeSpan.FromSeconds(25) };
        string url=DefaultUrl;
        try
        {
            string path=Path.Combine(AppContext.BaseDirectory,"appsettings.json");
            if (File.Exists(path)) using (JsonDocument doc=JsonDocument.Parse(File.ReadAllText(path))) if (doc.RootElement.TryGetProperty("ApiBaseUrl",out JsonElement value)) url=value.GetString() ?? url;
        }
        catch (Exception ex) when (ex is IOException or JsonException) { }
        SetBaseUrl(url);
    }

    public void SetBaseUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(),UriKind.Absolute,out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)) throw new ApiException(0,"Укажите корректный HTTP/HTTPS адрес сервера без параметров и фрагмента.");
        var normalized=new UriBuilder(uri) { Path=uri.AbsolutePath.TrimEnd('/')+"/" }.Uri;
        if (Volatile.Read(ref _baseUrl)!=normalized) ClearSession();
        Volatile.Write(ref _baseUrl,normalized);
    }

    public void SetSession(LoginResponse session)
    {
        if (string.IsNullOrWhiteSpace(session.Token) || session.User is null) throw new ApiException(0,"Сервер вернул некорректные данные входа.");
        Volatile.Write(ref _session,new(session.User,session.Token));
    }

    public void ClearSession() => Volatile.Write(ref _session,new(null,null));

    public async Task<T> Get<T>(string path)
    {
        using HttpResponseMessage response=await Send(HttpMethod.Get,path,null);
        return await Read<T>(response);
    }

    public async Task<T> Post<T>(string path, object? body = null)
    {
        using HttpResponseMessage response=await Send(HttpMethod.Post,path,body);
        return await Read<T>(response);
    }

    public async Task<T> Put<T>(string path, object body)
    {
        using HttpResponseMessage response=await Send(HttpMethod.Put,path,body);
        return await Read<T>(response);
    }

    public async Task<T> Patch<T>(string path, object body)
    {
        using HttpResponseMessage response=await Send(HttpMethod.Patch,path,body);
        return await Read<T>(response);
    }

    public async Task Delete(string path) { using HttpResponseMessage response=await Send(HttpMethod.Delete,path,null); }
    public async Task NoContent(HttpMethod method,string path,object? body=null) { using HttpResponseMessage response=await Send(method,path,body); }

    public async Task<(byte[] Bytes,string? FileName)> Download(string path)
    {
        using HttpResponseMessage response=await Send(HttpMethod.Get,path,null);
        return (await response.Content.ReadAsByteArrayAsync(),response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method,string path,object? body)
    {
        string relative=path.TrimStart('/');
        if (Uri.TryCreate(relative,UriKind.Absolute,out _)) throw new ApiException(0,"Укажите относительный путь API.");
        // HttpClient.BaseAddress cannot change after its first request; resolve each request from our own URI.
        using var request=new HttpRequestMessage(method,new Uri(Volatile.Read(ref _baseUrl),relative));
        string? token=Volatile.Read(ref _session).Token;
        if (!string.IsNullOrWhiteSpace(token) && relative is not ("api/auth/login" or "api/auth/register")) request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        if (body is not null) request.Content=JsonContent.Create(body,options:Json);
        HttpResponseMessage response;
        try { response=await _http.SendAsync(request); }
        catch (TaskCanceledException) { throw new ApiException(0,"Сервер не ответил вовремя. Проверьте адрес и доступность сервера."); }
        catch (HttpRequestException ex) { throw new ApiException(0,"Не удалось подключиться к серверу. Проверьте адрес и сеть.",inner:ex); }
        if (response.IsSuccessStatusCode) return response;
        var (message,code)=await Error(response);
        int status=(int)response.StatusCode;
        response.Dispose();
        throw new ApiException(status,message,code);
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0) return default!;
        string raw=await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(raw)) return default!;
        try { return JsonSerializer.Deserialize<T>(raw,Json) ?? throw new ApiException(0,"Сервер вернул пустой ответ."); }
        catch (JsonException) { throw new ApiException(0,"Сервер вернул некорректный JSON."); }
    }

    private static async Task<(string Message,string? Code)> Error(HttpResponseMessage response)
    {
        string fallback=response.StatusCode switch { HttpStatusCode.Unauthorized => "Требуется вход в систему.",HttpStatusCode.Forbidden => "Недостаточно прав для действия.",HttpStatusCode.NotFound => "Запись не найдена.",_ => $"Ошибка сервера ({(int)response.StatusCode})." };
        try
        {
            string raw=await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(raw)) return (fallback,null);
            using JsonDocument document=JsonDocument.Parse(raw);
            JsonElement root=document.RootElement;
            if (root.ValueKind!=JsonValueKind.Object) return (fallback,null);
            string? detail=root.TryGetProperty("detail",out JsonElement d) && d.ValueKind==JsonValueKind.String ? d.GetString() : root.TryGetProperty("message",out JsonElement m) && m.ValueKind==JsonValueKind.String ? m.GetString() : null;
            string? code=root.TryGetProperty("code",out JsonElement c) && c.ValueKind==JsonValueKind.String ? c.GetString() : null;
            if (root.TryGetProperty("errors",out JsonElement errors) && errors.ValueKind==JsonValueKind.Object)
            {
                var messages=errors.EnumerateObject().SelectMany(e => e.Value.ValueKind==JsonValueKind.Array ? e.Value.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()).Where(x=>!string.IsNullOrWhiteSpace(x)) : []).ToArray();
                if (messages.Length>0) return ((detail ?? fallback)+Environment.NewLine+string.Join(Environment.NewLine,messages),code);
            }
            return (detail ?? fallback,code);
        }
        catch (JsonException) { return (fallback,null); }
    }

    public void Dispose() => _http.Dispose();
}
