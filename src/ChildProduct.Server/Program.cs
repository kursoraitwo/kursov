using System.Text.Json.Serialization;
using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

string contentRoot = Directory.GetCurrentDirectory();
if (!File.Exists(Path.Combine(contentRoot,"appsettings.json")) && File.Exists(Path.Combine(AppContext.BaseDirectory,"appsettings.json"))) contentRoot=AppContext.BaseDirectory;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args=args,ContentRootPath=contentRoot });
builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState.Where(e => e.Value?.Errors.Count > 0).ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Некорректное значение." : x.ErrorMessage).ToArray());
        return new BadRequestObjectResult(new ProblemDetails { Status=400,Title="Ошибка валидации",Detail="Проверьте введённые данные.",Extensions={ ["errors"]=errors } });
    };
});
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit=15_000_000);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<SqlRepository>();
builder.Services.AddAuthentication("Bearer").AddScheme<AuthenticationSchemeOptions,BearerHandler>("Bearer",_ => { });
builder.Services.AddAuthorization();

var app = builder.Build();
_ = app.Services.GetRequiredService<TokenService>();
if (app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration["Auth:SigningKey"])) app.Logger.LogWarning("Ключ токенов не задан: в Development используется случайный ключ; после перезапуска вход потребуется повторить.");
app.UseMiddleware<ErrorMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/",() => Results.Ok(new { Application="ChildProduct.Server",Health="/api/health" }));
app.MapControllers();
app.Run();
