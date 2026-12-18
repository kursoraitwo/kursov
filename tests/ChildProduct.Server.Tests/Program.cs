using System.Text;
using ChildProduct.Server.Controllers;
using ChildProduct.Server.Security;
using ChildProduct.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

int passed=0;
void Check(string name, bool condition) { if (!condition) throw new Exception(name); passed++; Console.WriteLine("PASS " + name); }
void Throws(string name, Action action) { try { action(); } catch (DomainException) { passed++; Console.WriteLine("PASS " + name); return; } throw new Exception(name); }

PasswordMaterial first=PasswordHasher.Create("Demo123!"); PasswordMaterial second=PasswordHasher.Create("Demo123!");
Check("PBKDF2: длина соли и хеша",first.Salt.Length==16 && first.Hash.Length==32 && first.Iterations==210000);
Check("PBKDF2: соль индивидуальна",!first.Salt.SequenceEqual(second.Salt));
Check("PBKDF2: правильный пароль",PasswordHasher.Verify("Demo123!",first.Hash,first.Salt,first.Iterations));
Check("PBKDF2: неверный пароль",!PasswordHasher.Verify("Wrong123!",first.Hash,first.Salt,first.Iterations));
Check("PBKDF2: отсутствующий пользователь",!PasswordHasher.Verify("Demo123!",null,null,210000));
Check("PBKDF2: некорректная длина",!PasswordHasher.Verify("Demo123!",new byte[2],first.Salt,first.Iterations));

var configuration=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Auth:SigningKey"]="0123456789012345678901234567890123456789",["Auth:LifetimeHours"]="8" }).Build();
var environment=new TestEnvironment(); var tokens=new TokenService(configuration,environment); Guid stamp=Guid.NewGuid();
(string token,DateTime expires)=tokens.Create(7,stamp); TokenIdentity? identity=tokens.Validate(token);
Check("Токен: подпись и идентификатор",identity?.UserId==7 && identity.Stamp==stamp);
Check("Токен: срок действия",expires>DateTime.UtcNow.AddHours(7));
Check("Токен: подмена",tokens.Validate(token+"x") is null);
Check("Токен: пустое значение",tokens.Validate("") is null);
Check("Токен: неверный формат",tokens.Validate("a.b.c") is null);

Check("KPI: больше лучше",KpiCalculations.Achievement(100,120,"HigherIsBetter")==120);
Check("KPI: меньше лучше",KpiCalculations.Achievement(20,10,"LowerIsBetter")==200);
Check("KPI: ноль к нулю",KpiCalculations.Achievement(0,0,"HigherIsBetter")==100);
Check("KPI: деление на ноль",KpiCalculations.Achievement(0,10,"HigherIsBetter") is null);
Check("KPI: отсутствие факта",KpiCalculations.Achievement(100,null,"HigherIsBetter") is null);
Check("KPI: первый день месяца",KpiCalculations.Month(new DateOnly(2026,12,16))==new DateOnly(2026,12,1));
Check("Задачи: процент",KpiCalculations.Completion(4,3)==75);
Check("Задачи: нет задач",KpiCalculations.Completion(0,0) is null);

Check("Валидация: некорректный логин",!ModelValidation.Register(new RegisterRequest { Login="bad login",FullName="Имя",Password="Demo123!" }).IsValid);
Check("Валидация: короткий пароль",!ModelValidation.Register(new RegisterRequest { Login="valid",FullName="Имя",Password="short" }).IsValid);
Check("Валидация: отклонение без причины",!ModelValidation.Decision(new DecisionRequest { Decision="Rejected",Comment="" }).IsValid);
Check("Валидация: утверждение без причины",ModelValidation.Decision(new DecisionRequest { Decision="Approved",Comment="" }).IsValid);
Check("Валидация: KPI без плана и факта",!ModelValidation.KpiValue(new KpiValueSave { PeriodStart=new DateOnly(2026,12,1) }).IsValid);
Check("Валидация: отрицательный KPI",!ModelValidation.KpiValue(new KpiValueSave { PeriodStart=new DateOnly(2026,12,1),PlanValue=-1 }).IsValid);
Check("Валидация: лишняя точность",!ModelValidation.KpiValue(new KpiValueSave { PeriodStart=new DateOnly(2026,12,1),PlanValue=1.12345m }).IsValid);
Check("Валидация: диапазон отчёта",!ModelValidation.Report(new DateOnly(2026,12,2),new DateOnly(2026,12,1)).IsValid);
Check("Валидация: пустое название роли",!ModelValidation.Role(new RoleSave { Name="" }).IsValid);
Check("Валидация: название роли",ModelValidation.Role(new RoleSave { Name="Руководитель отдела" }).IsValid);
Throws("Исключение валидации",()=>DomainException.Validate(ModelValidation.Register(new RegisterRequest())));

var report=new ReportSummary { ProductName="=опасно",From=new DateOnly(2026,12,1),To=new DateOnly(2026,12,31),Kpis=[new ReportKpi { Name="Показатель",PeriodStart=new DateOnly(2026,12,1),Unit="Count",Direction="HigherIsBetter",PlanValue=10,ActualValue=8,Variance=-2,AchievementPercent=80 }] };
byte[] csv=ReportsController.Csv(report); string csvText=Encoding.UTF8.GetString(csv);
Check("CSV: BOM UTF-8",csv.Length>3 && csv[0]==0xEF && csv[1]==0xBB && csv[2]==0xBF);
Check("CSV: защита от формул",csvText.Contains("'=опасно"));
Check("CSV: отрицательное числовое отклонение",csvText.Contains(";-2;80"));

await ClientChecks.Run(Check);
ClientModuleChecks.Run(Check);
await DatabaseChecks.Run(Check);
SqlScriptChecks.Run(Check);
Console.WriteLine($"Всего проверок: {passed}");

if (args.Contains("--integration"))
{
    int index=Array.IndexOf(args,"--url");
    string url=index>=0 && index+1<args.Length ? args[index+1] : "http://localhost:5080/";
    await IntegrationChecks.Run(url,args.Contains("--expect-demo-data"));
    if (args.Contains("--clients")) await ClientIntegrationChecks.Run(url);
}

sealed class TestEnvironment : IWebHostEnvironment
{
    public string EnvironmentName { get; set; }="Development";
    public string ApplicationName { get; set; }="Tests";
    public string WebRootPath { get; set; }="";
    public IFileProvider WebRootFileProvider { get; set; }=new NullFileProvider();
    public string ContentRootPath { get; set; }="";
    public IFileProvider ContentRootFileProvider { get; set; }=new NullFileProvider();
}
