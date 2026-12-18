using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ChildProduct.Client;
using ChildProduct.Shared;

internal static class ClientChecks
{
    public static async Task Run(Action<string,bool> check)
    {
        var handler=new FakeHandler();
        using var api=new ApiClient(handler);
        api.SetBaseUrl("http://localhost:5080/");
        await api.Get<List<ComponentDto>>("api/components");
        api.SetBaseUrl("http://localhost:5080/");
        await api.Get<List<ComponentDto>>("api/components");
        check("Клиент: повторная установка того же адреса после запроса",handler.Requests.Count==2);

        var first=await api.Post<LoginResponse>("api/auth/login",new LoginRequest { Login="first",Password="password" });
        api.SetSession(first);
        await api.Get<List<ComponentDto>>("api/components");
        check("Клиент: первый пользователь и токен",api.User?.Login=="first" && handler.Requests[^1].Authorization=="Bearer token-first");

        await api.NoContent(HttpMethod.Post,"api/auth/logout");
        check("Клиент: выход отправляет токен текущего пользователя",handler.Requests[^1].Authorization=="Bearer token-first");
        api.ClearSession();
        await api.Get<List<ComponentDto>>("api/components");
        check("Клиент: после выхода токен удалён",api.User is null && api.Token is null && handler.Requests[^1].Authorization is null);

        api.SetBaseUrl("http://localhost:5080/");
        var second=await api.Post<LoginResponse>("api/auth/login",new LoginRequest { Login="second",Password="password" });
        api.SetSession(second);
        await api.Get<List<ComponentDto>>("api/components");
        check("Клиент: второй вход после выхода без исключения",api.User?.Login=="second" && handler.Requests[^1].Authorization=="Bearer token-second");
        check("Клиент: вход не отправляет старый токен",handler.Requests.Where(r=>r.Path=="/api/auth/login").All(r=>r.Authorization is null));

        bool invalidSession=false;
        try { api.SetSession(new LoginResponse()); } catch (ApiException) { invalidSession=true; }
        check("Клиент: некорректная сессия не заменяет текущую",invalidSession && api.User?.Login=="second");

        api.SetBaseUrl("http://other.test/prefix");
        await api.Get<List<ComponentDto>>("/api/components?test=1");
        check("Клиент: новый адрес после запросов",api.BaseUrl=="http://other.test/prefix/" && handler.Requests[^1].Url=="http://other.test/prefix/api/components?test=1");
        check("Клиент: смена адреса не передаёт токен другому серверу",api.Token is null && handler.Requests[^1].Authorization is null);

        bool invalid=false;
        try { api.SetBaseUrl("http://other.test/prefix?key=value"); } catch (ApiException) { invalid=true; }
        check("Клиент: неверный адрес не меняет текущий",invalid && api.BaseUrl=="http://other.test/prefix/");

        api.SetBaseUrl("http://failure.test/");
        ApiException? failure=null;
        try { await api.Get<List<ComponentDto>>("api/components"); } catch (ApiException ex) { failure=ex; }
        check("Клиент: SQL-ошибка из API сохраняет сообщение и код",failure?.Status==503 && failure.Code=="database_schema_missing" && failure.Message.Contains("dbo.Components"));

        api.SetBaseUrl("http://network.test/");
        ApiException? network=null;
        try { await api.Get<List<ComponentDto>>("api/components"); } catch (ApiException ex) { network=ex; }
        check("Клиент: сетевое сообщение по-русски, исходная ошибка сохранена",network?.Message=="Не удалось подключиться к серверу. Проверьте адрес и сеть." && network.InnerException?.Message=="English network details");

        string ClientSource(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"ClientSources",file));
        string loginForm=ClientSource("LoginForm.cs");
        check("Клиент: подсказка README убрана из окна входа",!loginForm.Contains("README.md",StringComparison.Ordinal) && !loginForm.Contains("DockStyle.Bottom",StringComparison.Ordinal));
        check("Клиент: состояние подключения показывается на кнопке",loginForm.Contains("_enter.Text=\"Подключение…\"",StringComparison.Ordinal) && loginForm.Contains("_enter.Text=\"Войти\"",StringComparison.Ordinal));
        check("Клиент: категории справочников отображаются по-русски",DictionaryCodes.Label("ComponentType")=="Тип компонента" && DictionaryCodes.Label("Priority")=="Приоритет" && DictionaryCodes.Label("RiskLevel")=="Уровень риска" && DictionaryCodes.Label("KpiUnit")=="Единица KPI" && ClientSource("CrudForm.cs").Contains("FormatCell(property,e.Value,item)",StringComparison.Ordinal) && ClientSource("DictionariesForm.cs").Contains("DictionaryCodes.Label(item.Category)",StringComparison.Ordinal) && ClientSource("DictionariesForm.cs").Contains("DictionaryCodes.DisplayCode(item.Category,item.Code)",StringComparison.Ordinal));
        check("Клиент: известные коды справочников сохраняют системное значение",DictionaryCodes.DisplayCode("ComponentType","Card")=="Банковская карта (Card)" && DictionaryCodes.DisplayCode("Priority","High")=="Высокий (High)" && DictionaryCodes.DisplayCode("RiskLevel","Low")=="Низкий (Low)" && DictionaryCodes.DisplayCode("KpiUnit","Percent")=="Процент (Percent)");
        check("Клиент: пользовательские коды не переводятся",DictionaryCodes.DisplayCode("ComponentType","CustomCode")=="CustomCode" && DictionaryCodes.CodeLabel("Priority","Card")=="Card");
        check("Клиент: роли и статусы переводятся без изменения кодов",Roles.DisplayCode("ProductManager")=="Менеджер продукта (ProductManager)" && Roles.DisplayCode("CustomRole")=="CustomRole" && Statuses.Label("Active")=="Активен" && Statuses.Label("inprogress")=="В работе" && Statuses.Label("HigherIsBetter")=="Больше — лучше" && ClientSource("RolesForm.cs").Contains("Roles.DisplayCode(item.Code)",StringComparison.Ordinal));
        check("Клиент: действия и объекты журнала переводятся",AuditLabels.Action("LoginSuccess")=="Успешный вход" && AuditLabels.Action("Logout")=="Выход" && AuditLabels.Action("Seed")=="Создание демо-данных" && AuditLabels.Action("InitiativeSubmitted")=="Отправка на согласование" && AuditLabels.Action("ReportGenerated")=="Формирование отчёта" && AuditLabels.Entity("Auth")=="Авторизация" && AuditLabels.Entity("Database")=="База данных" && AuditLabels.Entity("KPIValues")=="Значения KPI" && ClientSource("AuditLogsForm.cs").Contains("AuditLabels.Action(item.Action)",StringComparison.Ordinal) && ClientSource("AuditLogsForm.cs").Contains("AuditLabels.Entity(item.Entity)",StringComparison.Ordinal) && ClientSource("AuditLogsForm.cs").Contains("AuditLabels.Details(item.Details)",StringComparison.Ordinal));
        check("Клиент: неизвестные события журнала сохраняются",AuditLabels.Action("CustomAction")=="CustomAction" && AuditLabels.Entity("CustomEntity")=="CustomEntity");
        check("Клиент: детали журнала показывают русские поля и сохраняют логин",AuditLabels.Details("{\"login\":\"admin\"}")=="Логин: admin" && AuditLabels.Details("{\"status\":\"Pending\",\"isActive\":false}")=="Статус: На согласовании; Активен: Нет");
        check("Клиент: детали журнала переводят справочники и даты",AuditLabels.Details("{\"category\":\"ComponentType\",\"code\":\"Digital\",\"period\":\"2026-12-01\"}")=="Категория: Тип компонента; Код: Цифровой канал; Период: 01.12.2026");
        check("Клиент: текстовые и некорректные детали журнала не теряются",AuditLabels.Details("Созданы демонстрационные данные.")=="Созданы демонстрационные данные." && AuditLabels.Details("{invalid")=="{invalid" && AuditLabels.Details(null)=="");
    }

    private sealed record Request(string Url,string Path,string? Authorization);

    private sealed class FakeHandler : HttpMessageHandler
    {
        public List<Request> Requests { get; }=[];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            string url=request.RequestUri!.AbsoluteUri;
            string path=request.RequestUri.AbsolutePath;
            Requests.Add(new(url,path,request.Headers.Authorization?.ToString()));
            if (path.EndsWith("/api/auth/login",StringComparison.Ordinal))
            {
                using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                string login=body.RootElement.GetProperty("login").GetString()!;
                return Json(new LoginResponse { Token="token-"+login,User=new UserDto { Login=login } });
            }
            if (path.EndsWith("/api/auth/logout",StringComparison.Ordinal)) return new HttpResponseMessage(HttpStatusCode.NoContent);
            if (request.RequestUri.Host=="network.test") throw new HttpRequestException("English network details");
            if (request.RequestUri.Host=="failure.test") return Json(new { detail="В базе данных отсутствует таблица dbo.Components.",code="database_schema_missing" },HttpStatusCode.ServiceUnavailable);
            if (path.EndsWith("/api/components",StringComparison.Ordinal)) return Json(new[] { new ComponentDto { Id=1,Name="Компонент" } });
            return Json(new { ok=true });
        }

        private static HttpResponseMessage Json<T>(T body,HttpStatusCode status=HttpStatusCode.OK) => new(status) { Content=JsonContent.Create(body) };
    }
}
