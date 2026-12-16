using System.Data;
using Microsoft.Data.SqlClient;

namespace ChildProduct.Server.Data;

internal static class SqlParameters
{
    public static SqlParameter Create(string name,object? value)
    {
        if (value is byte[] bytes) return new SqlParameter(name,SqlDbType.VarBinary,bytes.Length>8000 ? -1 : Math.Max(1,bytes.Length)) { Value=bytes };
        if (value is DateOnly date) return new SqlParameter(name,SqlDbType.Date) { Value=date.ToDateTime(TimeOnly.MinValue) };
        if (name is "@Plan" or "@Actual") return new SqlParameter(name,SqlDbType.Decimal) { Precision=18,Scale=4,Value=value ?? DBNull.Value };
        if (value is not null) return new SqlParameter(name,value);
        return name switch
        {
            "@Product" or "@Component" or "@Initiative" or "@Assignee" or "@Owner" or "@Actor" or "@User" or "@Kpi" or "@Role" or "@Iterations" => Null(name,SqlDbType.Int),
            "@Active" => Null(name,SqlDbType.Bit),
            "@Search" => Null(name,SqlDbType.NVarChar,-1),
            "@Status" => Null(name,SqlDbType.NVarChar,24),
            "@Category" => Null(name,SqlDbType.NVarChar,40),
            "@Code" => Null(name,SqlDbType.NVarChar,64),
            "@Id" => Null(name,SqlDbType.NVarChar,80), // Nullable audit entity ID; lookup IDs are non-null and inferred as int.
            "@Due" or "@Period" or "@From" or "@To" => Null(name,SqlDbType.Date),
            "@Hash" => Null(name,SqlDbType.VarBinary,32),
            "@Salt" => Null(name,SqlDbType.VarBinary,16),
            _ => new SqlParameter(name,DBNull.Value)
        };
    }

    private static SqlParameter Null(string name,SqlDbType type,int size=0) => new(name,type,size) { Value=DBNull.Value };
}
