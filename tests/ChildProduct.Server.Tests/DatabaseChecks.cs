using System.Data;
using System.Text.Json;
using ChildProduct.Server.Data;
using ChildProduct.Server.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

internal static class DatabaseChecks
{
    public static async Task Run(Action<string,bool> check)
    {
        check("SQL: NULL-фильтры таблиц имеют тип int",new[] { "@Product","@Component","@Initiative","@Assignee","@Owner","@Kpi" }.All(name=>{ var p=SqlParameters.Create(name,null); return p.SqlDbType==SqlDbType.Int && p.Value==DBNull.Value; }));
        check("SQL: NULL-фильтры поиска и статуса имеют тип nvarchar",SqlParameters.Create("@Search",null).SqlDbType==SqlDbType.NVarChar && SqlParameters.Create("@Status",null).SqlDbType==SqlDbType.NVarChar);
        check("SQL: NULL-фильтр активности имеет тип bit",SqlParameters.Create("@Active",null).SqlDbType==SqlDbType.Bit);
        check("SQL: NULL даты и decimal имеют явные типы",SqlParameters.Create("@Due",null).SqlDbType==SqlDbType.Date && SqlParameters.Create("@Plan",null).SqlDbType==SqlDbType.Decimal && SqlParameters.Create("@Actual",null).Scale==4 && SqlParameters.Create("@Plan",1.25m).Precision==18);
        check("SQL: хеш и соль сохраняют размеры",SqlParameters.Create("@Hash",null).Size==32 && SqlParameters.Create("@Salt",null).Size==16 && SqlParameters.Create("@Iterations",null).SqlDbType==SqlDbType.Int);
        check("SQL: ID записи и ID аудита различаются",SqlParameters.Create("@Id",5).SqlDbType==SqlDbType.Int && SqlParameters.Create("@Id",null).SqlDbType==SqlDbType.NVarChar);

        check("БД: полный список содержит 21 таблицу",DatabaseSchema.RequiredTables.Count==21 && DatabaseSchema.MissingTables(DatabaseSchema.RequiredTables).Count==0);
        check("БД: отсутствующие таблицы определяются без учёта регистра",DatabaseSchema.MissingTables(DatabaseSchema.RequiredTables.Where(name=>name!="Components" && name!="KPIValues").Select(name=>name.ToLowerInvariant())).SequenceEqual(new[] { "Components","KPIValues" }));

        check("БД: модуль клиентов обнаруживается отдельно",DatabaseSchema.MissingTables(DatabaseSchema.RequiredTables.Take(12)).SequenceEqual(new[] { "Clients","ClientRelationships","ClientProducts","DepositDetails","CardDetails","InsuranceDetails","ComponentServiceSettings","GiftCatalog","GiftIssuances" }));
        var missing=SqlDiagnostics.Describe(208,"Invalid object name 'dbo.Components'.");
        check("БД: отсутствующая таблица указана явно",missing.Code=="database_schema_missing" && missing.Message.Contains("dbo.Components") && missing.Message.Contains("01_CreateDatabase.sql"));
        check("БД: отсутствующий столбец отличается от таблицы",SqlDiagnostics.Describe(207,"Invalid column name 'Foo'.").Code=="database_schema_mismatch");
        const string conflict="Cannot resolve the collation conflict between Cyrillic_General_100_CI_AS and Latin1_General_100_CI_AS in the equal to operation. password=secret";
        var collation=SqlDiagnostics.Describe(468,conflict);
        check("БД: конфликт сортировок 468 имеет понятную подсказку",collation.Code=="database_collation_conflict" && collation.Message.Contains("468") && collation.Message.Contains("COLLATE DATABASE_DEFAULT") && collation.Message.Contains("Удалять базу не нужно") && !collation.Message.Contains("secret"));
        check("БД: ошибка 468 находится среди нескольких ошибок",SqlDiagnostics.Describe([(0,"outer"),(468,conflict)]).Code=="database_collation_conflict");
        check("БД: нет прав на таблицу",SqlDiagnostics.Describe(229,"The SELECT permission was denied on the object 'Risks'.").Message.Contains("dbo.Risks"));
        check("БД: ошибки входа и имени базы различаются",SqlDiagnostics.Describe(18456,"Login failed for user").Code=="database_login_failed" && SqlDiagnostics.Describe(4060,"Cannot open database").Code=="database_not_available");
        check("БД: сетевые ошибки распознаются",SqlDiagnostics.Describe(53).Code=="database_connection_failed" && SqlDiagnostics.Describe(0,"A network-related error occurred").Code=="database_connection_failed");
        check("БД: неизвестная ошибка не раскрывает детали",!SqlDiagnostics.Describe(9999,"password=secret; server=private").Message.Contains("secret"));
        check("БД: полезный код находится среди нескольких ошибок",SqlDiagnostics.Describe([(0,"outer"),(208,"Invalid object name 'dbo.KPI'.")]).Code=="database_schema_missing");

        var context=new DefaultHttpContext();
        await using var body=new MemoryStream();
        context.Response.Body=body;
        var middleware=new ErrorMiddleware(_=>throw new InvalidOperationException("ChildProductDB connection string is missing."),NullLogger<ErrorMiddleware>.Instance);
        await middleware.Invoke(context);
        body.Position=0;
        using var response=await JsonDocument.ParseAsync(body);
        check("БД: ошибка конфигурации возвращает 503 и код",context.Response.StatusCode==503 && response.RootElement.GetProperty("code").GetString()=="database_configuration_missing");
    }
}
