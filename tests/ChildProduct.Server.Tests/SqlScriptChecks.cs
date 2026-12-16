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
        foreach (var (name,sql) in new[] { ("01_CreateDatabase.sql",schema),("02_SeedData.sql",seed),("03_Verify.sql",verify) })
        {
            var (statements,issues)=Analyze(sql);
            check($"SQL: {name}, столбцы INSERT соответствуют VALUES",statements>0 && issues.Count==0);
        }

        check("SQL: схема создаёт все 12 таблиц",DatabaseSchema.RequiredTables.All(table=>schema.Contains("CREATE TABLE dbo."+table+" (",StringComparison.OrdinalIgnoreCase)));
        var indexes=Regex.Matches(schema,@"(?im)^[ \t]*EXEC\(N'CREATE INDEX (?<name>IX_\w+) ON dbo\.(?<table>\w+)\([^\r\n]+\)'\);");
        int guarded=Regex.Matches(schema,@"(?im)IF NOT EXISTS \(SELECT 1 FROM sys\.indexes[^\r\n]+\)\s*\r?\n[ \t]*EXEC\(N'CREATE INDEX").Count;
        check("SQL: 16 индексов создаются динамически и только при отсутствии",indexes.Count==16 && indexes.Cast<Match>().Select(match=>match.Groups["name"].Value).Distinct(StringComparer.OrdinalIgnoreCase).Count()==16 && guarded==16);
        check("SQL: нет прямых CREATE INDEX для повторного запуска",!Regex.IsMatch(schema,@"(?im)^[ \t]*CREATE INDEX "));
        check("SQL: 03_Verify проверяет все 16 индексов",verify.Contains("MissingIndex",StringComparison.Ordinal) && indexes.Cast<Match>().All(match=>verify.Contains("N'"+match.Groups["name"].Value+"'",StringComparison.Ordinal)));
        var dictionary=new[] { ("ComponentType","Card","Банковская карта",1),("ComponentType","Account","Счёт",2),("ComponentType","Service","Сервис",3),("ComponentType","Digital","Цифровой канал",4),("Priority","Low","Низкий",1),("Priority","Medium","Средний",2),("Priority","High","Высокий",3),("RiskLevel","Low","Низкий",1),("RiskLevel","Medium","Средний",2),("RiskLevel","High","Высокий",3),("KpiUnit","Count","Количество",1),("KpiUnit","Percent","Процент",2),("KpiUnit","Currency","Денежная сумма",3) };
        check("SQL: все 13 обязательных справочных значений заданы",dictionary.All(item=>HasDictionary(schema,item.Item1,item.Item2,item.Item3,item.Item4)) && seed.Contains("N'Service'",StringComparison.Ordinal) && seed.Contains("N'Digital'",StringComparison.Ordinal));
        check("SQL: Service и Digital содержат отдельные код и название",HasDictionary(schema,"ComponentType","Service","Сервис",3) && HasDictionary(schema,"ComponentType","Digital","Цифровой канал",4));
        check("SQL: проверка обнаруживает пропущенное значение",Analyze("INSERT dbo.Test(A,B) VALUES(1);").Issues.Count==1);
        check("SQL: 03_Verify показывает отсутствующие справочники",verify.Contains("MissingDictionaryCode",StringComparison.Ordinal));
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
