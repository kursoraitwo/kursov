using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChildProduct.Shared;

namespace ChildProduct.Client;

public sealed class ApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public sealed class ApiClient : IDisposable
{
    private readonly HttpClient _http = new() { Timeout=TimeSpan.FromSeconds(25) };
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public UserDto? User { get; private set; }
    public string? Token { get; private set; }
    public string BaseUrl => _http.BaseAddress?.ToString() ?? "http://localhost:5080/";

    public ApiClient()
    {
        string url="http://localhost:5080/";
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
        if (!Uri.TryCreate(url.Trim(),UriKind.Absolute,out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || string.IsNullOrWhiteSpace(uri.Host)) throw new ApiException(0,"Укажите корректный HTTP/HTTPS адрес сервера.");
        _http.BaseAddress=new Uri(uri.AbsoluteUri.TrimEnd('/')+"/");
    }

    public void SetSession(LoginResponse session)
    {
        Token=session.Token; User=session.User; _http.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",session.Token);
    }

    public void ClearSession() { Token=null; User=null; _http.DefaultRequestHeaders.Authorization=null; }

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
        using var request=new HttpRequestMessage(method,path.TrimStart('/'));
        if (body is not null) request.Content=JsonContent.Create(body,options:Json);
        HttpResponseMessage response;
        try { response=await _http.SendAsync(request); }
        catch (TaskCanceledException) { throw new ApiException(0,"Сервер не ответил вовремя. Проверьте адрес и доступность сервера."); }
        catch (HttpRequestException ex) { throw new ApiException(0,$"Не удалось подключиться к серверу. Проверьте адрес и сеть. {ex.Message}"); }
        if (response.IsSuccessStatusCode) return response;
        string message=await Error(response);
        int status=(int)response.StatusCode;
        response.Dispose();
        throw new ApiException(status,message);
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0) return default!;
        string raw=await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(raw)) return default!;
        try { return JsonSerializer.Deserialize<T>(raw,Json) ?? throw new ApiException(0,"Сервер вернул пустой ответ."); }
        catch (JsonException) { throw new ApiException(0,"Сервер вернул некорректный JSON."); }
    }

    private static async Task<string> Error(HttpResponseMessage response)
    {
        string fallback=response.StatusCode switch { HttpStatusCode.Unauthorized => "Требуется вход в систему.",HttpStatusCode.Forbidden => "Недостаточно прав для действия.",HttpStatusCode.NotFound => "Запись не найдена.",_ => $"Ошибка сервера ({(int)response.StatusCode})." };
        try
        {
            string raw=await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            using JsonDocument document=JsonDocument.Parse(raw);
            JsonElement root=document.RootElement;
            string? detail=root.TryGetProperty("detail",out JsonElement d) ? d.GetString() : root.TryGetProperty("message",out JsonElement m) ? m.GetString() : null;
            if (root.TryGetProperty("errors",out JsonElement errors) && errors.ValueKind==JsonValueKind.Object)
            {
                var messages=errors.EnumerateObject().SelectMany(e => e.Value.ValueKind==JsonValueKind.Array ? e.Value.EnumerateArray().Select(x=>x.GetString()).Where(x=>!string.IsNullOrWhiteSpace(x)) : []).ToArray();
                if (messages.Length>0) return (detail ?? fallback)+Environment.NewLine+string.Join(Environment.NewLine,messages);
            }
            return detail ?? fallback;
        }
        catch (JsonException) { return fallback; }
    }

    public void Dispose() => _http.Dispose();
}
