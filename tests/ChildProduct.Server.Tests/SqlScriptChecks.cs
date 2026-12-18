using System.Text.RegularExpressions;
using ChildProduct.Server.Data;

internal static class SqlScriptChecks
{
    private static readonly Regex Insert=new(@"\bINSERT(?:\s+INTO)?\s+(?:dbo\.)?(?<table>@?\w+)\s*\(",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    private static readonly Regex Values=new(@"\G\s*VALUES\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    public static void Run(Action<string,bool> check)
    {
        string folder=Path.Combine(AppContext.BaseDirectory,"Database");
        string schema=File.ReadAllText(Path.Combine(folder,"01_CreateDatabase.sql"));
        string seed=File.ReadAllText(Path.Combine(folder,"02_SeedData.sql"));
        string verify=File.ReadAllText(Path.Combine(folder,"03_Verify.sql"));
        string clients=File.ReadAllText(Path.Combine(folder,"AddClientsModule.sql"));
        string extra=File.ReadAllText(Path.Combine(folder,"04_AdditionalDemoData.sql"));
        check("SQL: дополнительные задачи учитывают правила сравнения логинов",extra.Contains("u.Login COLLATE DATABASE_DEFAULT=t.Login COLLATE DATABASE_DEFAULT",StringComparison.Ordinal));
        foreach (var (name,sql) in new[] { ("01_CreateDatabase.sql",schema),("02_SeedData.sql",seed),("03_Verify.sql",verify),("AddClientsModule.sql",clients) })
        {
            var (statements,issues)=Analyze(sql);
            check($"SQL: {name}, столбцы INSERT соответствуют VALUES",statements>0 && issues.Count==0);
        }

        check("SQL: схема создаёт все 12 таблиц",DatabaseSchema.RequiredTables.Take(12).All(table=>schema.Contains("CREATE TABLE dbo."+table+" (",StringComparison.OrdinalIgnoreCase)));
        var indexes=Regex.Matches(schema,@"(?im)^[ \t]*EXEC\(N'CREATE INDEX (?<name>IX_\w+) ON dbo\.(?<table>\w+)\([^\r\n]+\)'\);");
        int guarded=Regex.Matches(schema,@"(?im)IF NOT EXISTS \(SELECT 1 FROM sys\.indexes[^\r\n]+\)\s*\r?\n[ \t]*EXEC\(N'CREATE INDEX").Count;
        check("SQL: 16 индексов создаются динамически и только при отсутствии",indexes.Count==16 && indexes.Cast<Match>().Select(match=>match.Groups["name"].Value).Distinct(StringComparer.OrdinalIgnoreCase).Count()==16 && guarded==16);
        check("SQL: нет прямых CREATE INDEX для повторного запуска",!Regex.IsMatch(schema,@"(?im)^[ \t]*CREATE INDEX "));
        check("SQL: 03_Verify проверяет все 16 базовых индексов",verify.Contains("MissingIndex",StringComparison.Ordinal) && indexes.Cast<Match>().All(match=>verify.Contains("N'"+match.Groups["name"].Value+"'",StringComparison.Ordinal)));
        var moduleIndexes=Regex.Matches(clients,@"(?im)EXEC\(N'CREATE (?:UNIQUE )?INDEX (?<name>(?:IX_|UQ_)\w+) ON dbo\.(?<table>\w+)");
        var verifiedIndexes=Regex.Matches(verify,@"\(N'(?<table>\w+)',N'(?<name>(?:IX_|UQ_)\w+)'\)");
        check("SQL: 03_Verify проверяет все 26 индексов",moduleIndexes.Count==10 && verifiedIndexes.Count==26 && moduleIndexes.Cast<Match>().All(match=>verifiedIndexes.Cast<Match>().Any(v=>v.Groups["name"].Value==match.Groups["name"].Value && v.Groups["table"].Value==match.Groups["table"].Value)));
        check("SQL: 03_Verify показывает пустые таблицы и нарушения целостности",new[] { "EmptyTable","MissingDemoData","DemoFixture","DataIntegrityIssues","ExpectedMinimum","ExpectedTables","ExpectedIndexes","История подключений фикстур" }.All(name=>verify.Contains(name,StringComparison.Ordinal)));
        check("SQL: 03_Verify задаёт минимумы для всех 21 таблиц",DatabaseSchema.RequiredTables.All(table=>Regex.IsMatch(verify,$@"\(N'{Regex.Escape(table)}',\d+\)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)));
        var dictionary=new[] { ("ComponentType","Card","Банковская карта",1),("ComponentType","Account","Счёт",2),("ComponentType","Service","Сервис",3),("ComponentType","Digital","Цифровой канал",4),("Priority","Low","Низкий",1),("Priority","Medium","Средний",2),("Priority","High","Высокий",3),("RiskLevel","Low","Низкий",1),("RiskLevel","Medium","Средний",2),("RiskLevel","High","Высокий",3),("KpiUnit","Count","Количество",1),("KpiUnit","Percent","Процент",2),("KpiUnit","Currency","Денежная сумма",3) };
        check("SQL: все 13 обязательных справочных значений заданы",dictionary.All(item=>HasDictionary(schema,item.Item1,item.Item2,item.Item3,item.Item4)) && seed.Contains("N'Service'",StringComparison.Ordinal) && seed.Contains("N'Digital'",StringComparison.Ordinal));
        check("SQL: Service и Digital содержат отдельные код и название",HasDictionary(schema,"ComponentType","Service","Сервис",3) && HasDictionary(schema,"ComponentType","Digital","Цифровой канал",4));
        check("SQL: проверка обнаруживает пропущенное значение",Analyze("INSERT dbo.Test(A,B) VALUES(1);").Issues.Count==1);
        check("SQL: 03_Verify показывает отсутствующие справочники",verify.Contains("MissingDictionaryCode",StringComparison.Ordinal));
        check("SQL: модуль создаёт девять таблиц",DatabaseSchema.RequiredTables.Skip(12).All(table=>clients.Contains("CREATE TABLE dbo."+table+" (",StringComparison.OrdinalIgnoreCase)));
        check("SQL: модуль не удаляет базу и данные",!Regex.IsMatch(clients,@"(?i)\b(DROP\s+(DATABASE|TABLE)|TRUNCATE|DELETE\s+FROM)\b"));
        check("SQL: модуль сохраняет семь компонентов",new[] { "Накопительный вклад «Растём вместе»","Накопительный вклад «На будущее»","Платёжная карточка законного представителя","Дополнительная детская платёжная карточка","Основная детская платёжная карточка","Страхование «С заботой о детях»","Программа подарков для юных клиентов" }.All(name=>clients.Contains(name,StringComparison.Ordinal)));
        check("SQL: связи и компоненты имеют FK и защиту",clients.Contains("FK_ClientProducts_Component FOREIGN KEY REFERENCES dbo.Components(Id)") && clients.Contains("CK_ClientRelationships_Self") && clients.Contains("TR_ClientRelationships_Types"));
        check("SQL: будущие даты защищены триггерами",clients.Contains("TR_Clients_BirthDate") && clients.Contains("TR_GiftIssuances_Date") && clients.Contains("SYSUTCDATETIME()"));
        check("SQL: демонстрационные клиенты и услуги включены по умолчанию",clients.Contains("DECLARE @SeedDemoClients bit=1;",StringComparison.Ordinal));
        check("SQL: фикстуры заполняют все 21 таблиц",DatabaseSchema.RequiredTables.All(table=>new[] { schema,seed,clients }.Any(sql=>Regex.IsMatch(sql,$@"\bINSERT\s+(?:INTO\s+)?dbo\.{Regex.Escape(table)}\s*\(",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))));
        check("SQL: базовый seed не удаляет и не перезаписывает данные",!Regex.IsMatch(seed,@"(?i)\b(DROP\s+(DATABASE|TABLE)|TRUNCATE|DELETE\s+FROM|UPDATE\s+dbo\.Users)\b"));
        check("SQL: демо-клиенты защищены от дубликатов",clients.Contains("c.LastName=d.LastName AND c.FirstName=d.FirstName AND c.ClientType=d.ClientType",StringComparison.Ordinal) && clients.Contains("r.ChildClientId=d.ChildClientId AND r.ParentClientId=d.ParentClientId",StringComparison.Ordinal));
        check("SQL: демо-услуги и детали не дублируются",clients.Contains("cp.ClientId=d.ClientId AND cp.ComponentId=d.ComponentId AND cp.StartDate=d.StartDate",StringComparison.Ordinal) && new[] { "DepositDetails","CardDetails","InsuranceDetails","GiftIssuances" }.All(table=>clients.Contains("FROM dbo."+table+" x WHERE x.ClientProductId=p.ClientProductId",StringComparison.Ordinal)));
        check("SQL: демо-фикстуры содержат 13 подключений и все категории",FixtureCount(clients,"DemoProducts")==13 && new[] { "GrowAlex","FutureAlex","GrowOlga","CardMaria","CardAlex","CardOlga","InsuranceAlex","InsuranceNina","GiftEgor","GiftAlex","GiftNina","GiftOlga","ControlAlex" }.All(key=>clients.Contains("N'"+key+"'",StringComparison.Ordinal)));
        check("SQL: демо-клиенты, связи и детали имеют ожидаемые объёмы",FixtureCount(clients,"DemoClients")==8 && Regex.Matches(clients,@"\(@(?:Alex|Olga|Egor|Nina),@(?:Maria|Ivan|Anna|Pavel),N'(?:Mother|Father|Guardian|OtherRepresentative)',[01]\)").Count==6 && FixtureCount(clients,"DemoDeposits")==3 && FixtureCount(clients,"DemoCards")==3 && FixtureCount(clients,"DemoInsurance")==2);
        check("SQL: демо-подарки имеют назначения и выдачи",FixtureCount(clients,"DemoGifts")==4 && new[] { "Копилка","Ростомер","Портативное зарядное устройство","Учебный набор" }.All(name=>clients.Contains("N'"+name+"'",StringComparison.Ordinal)) && new[] { "Available","Assigned","Issued" }.All(status=>clients.Contains("N'"+status+"'",StringComparison.Ordinal)));
        check("SQL: демо-история и неактивный клиент сохраняются",new[] { "ClientCreated","ClientRelationshipCreated","ClientProductCreated","ClientProductStatusChanged","ClientGiftAssigned","ClientGiftIssued","ClientStatusChanged" }.All(action=>clients.Contains("N'"+action+"'",StringComparison.Ordinal)) && clients.Contains("IF EXISTS (SELECT 1 FROM @InsertedDemoClients WHERE ClientId=@Nina)",StringComparison.Ordinal));
        check("SQL: модуль не содержит повторённого хвоста",Regex.Matches(clients,@"(?m)^COMMIT TRANSACTION;").Count==2 && Regex.Matches(clients,@"(?m)^SELECT t\.name AS ClientModuleTable").Count==1);
        RepositoryJoins(check);
    }

    private static void RepositoryJoins(Action<string,bool> check)
    {
        string folder=Path.Combine(AppContext.BaseDirectory,"RepositorySources");
        var expected=new Dictionary<string,(string Category,string Field)[]>
        {
            ["CatalogRepository.cs"]=[("ComponentType","c.Type")],
            ["WorkflowRepository.cs"]=[("Priority","i.Priority"),("Priority","t.Priority"),("RiskLevel","r.Level")],
            ["KpiRepository.cs"]=[("KpiUnit","k.Unit")],
            ["ReportRepository.cs"]=[("KpiUnit","k.Unit")]
        };
        var join=new Regex(@"\bLEFT\s+JOIN\s+dbo\.DictionaryItems\s+d\s+ON\s+d\.Category\s*=\s*N'(?<category>\w+)'\s+AND\s+d\.Code\s*(?<collation>COLLATE\s+DATABASE_DEFAULT)?\s*=\s*(?<field>\w+\.\w+)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        int total=0;
        foreach (var (file,fields) in expected)
        {
            string source=File.ReadAllText(Path.Combine(folder,file));
            var matches=join.Matches(source).Cast<Match>().ToArray();
            total+=matches.Length;
            bool safe=matches.Length==fields.Length && fields.All(field=>matches.Any(match=>match.Groups["category"].Value==field.Category && match.Groups["field"].Value==field.Field && match.Groups["collation"].Success) && Regex.IsMatch(source,$@"COALESCE\s*\(\s*d\.Name\s*,\s*{Regex.Escape(field.Field)}\s*\)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
            check($"SQL: {file}, сравнение кодов справочников с DATABASE_DEFAULT",safe);
        }
        int dictionaryJoins=Directory.GetFiles(folder,"*.cs").Sum(file=>Regex.Matches(File.ReadAllText(file),@"\bJOIN\s+dbo\.DictionaryItems\s+d\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant).Count);
        check("SQL: все 6 соединений справочников проверены без пропусков",total==6 && dictionaryJoins==6);
    }

    private static bool HasDictionary(string sql,string category,string code,string name,int sort) => Regex.IsMatch(sql,$@"VALUES\s*\(\s*N'{Regex.Escape(category)}'\s*,\s*N'{Regex.Escape(code)}'\s*,\s*N'{Regex.Escape(name)}'\s*,\s*{sort}\s*\)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    private static int FixtureCount(string sql,string table)
    {
        var match=Regex.Match(sql,$@"INSERT\s+@{Regex.Escape(table)}\s*\([^\r\n]+\)\s+VALUES(?<rows>.*?);",RegexOptions.Singleline|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        return match.Success ? Regex.Matches(match.Groups["rows"].Value,@"\(\s*N'[^']+'").Count : 0;
    }

    private static (int Statements,List<string> Issues) Analyze(string sql)
    {
        int statements=0; var issues=new List<string>();
        foreach (Match match in Insert.Matches(sql))
        {
            if (!Group(sql,match.Index+match.Length-1,out string columns,out int next)) continue;
            Match values=Values.Match(sql,next);
            if (!values.Success) continue;
            int position=SkipWhitespace(sql,values.Index+values.Length);
            if (position>=sql.Length || sql[position]!='(') continue;
            statements++;
            int expected=Split(columns).Count;
            while (position<sql.Length && sql[position]=='(')
            {
                if (!Group(sql,position,out string row,out position)) { issues.Add(match.Groups["table"].Value+": незакрытый VALUES"); break; }
                int actual=Split(row).Count;
                if (actual!=expected) issues.Add($"{match.Groups["table"].Value}: {expected} columns, {actual} values");
                position=SkipWhitespace(sql,position);
                if (position>=sql.Length || sql[position]!=',') break;
                position=SkipWhitespace(sql,position+1);
            }
        }
        return (statements,issues);
    }

    private static int SkipWhitespace(string text,int position)
    {
        while (position<text.Length && char.IsWhiteSpace(text[position])) position++;
        return position;
    }

    private static bool Group(string text,int open,out string content,out int next)
    {
        int depth=0; bool quoted=false;
        for (int i=open;i<text.Length;i++)
        {
            char c=text[i];
            if (c=='\'')
            {
                if (quoted && i+1<text.Length && text[i+1]=='\'') { i++; continue; }
                quoted=!quoted;
            }
            else if (!quoted)
            {
                if (c=='(') depth++;
                else if (c==')' && --depth==0) { content=text[(open+1)..i]; next=i+1; return true; }
            }
        }
        content=""; next=text.Length; return false;
    }

    private static List<string> Split(string text)
    {
        var items=new List<string>(); int depth=0,start=0; bool quoted=false;
        for (int i=0;i<text.Length;i++)
        {
            char c=text[i];
            if (c=='\'')
            {
                if (quoted && i+1<text.Length && text[i+1]=='\'') { i++; continue; }
                quoted=!quoted;
            }
            else if (!quoted)
            {
                if (c=='(') depth++;
                else if (c==')') depth--;
                else if (c==',' && depth==0) { items.Add(text[start..i]); start=i+1; }
            }
        }
        items.Add(text[start..]); return items;
    }
}
