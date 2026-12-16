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
            "@Product" or "@Component" or "@Initiative" or "@Assignee" or "@Owner" or "@Actor" or "@User" or "@Kpi" or "@Role" or "@Iterations" or "@Client" or "@Child" or "@Parent" or "@Representative" or "@Holder" or "@Gift" or "@ClientProduct" or "@Term" or "@Min" or "@Max" => Null(name,SqlDbType.Int),
            "@Active" or "@Legal" or "@Replenish" => Null(name,SqlDbType.Bit),
            "@Search" or "@Settings" => Null(name,SqlDbType.NVarChar,-1),
            "@Status" or "@Type" or "@ServiceStatus" or "@Currency" or "@Capitalization" => Null(name,SqlDbType.NVarChar,32),
            "@Category" => Null(name,SqlDbType.NVarChar,40),
            "@Code" => Null(name,SqlDbType.NVarChar,64),
            "@Phone" => Null(name,SqlDbType.NVarChar,30),
            "@Last" or "@First" => Null(name,SqlDbType.NVarChar,100),
            "@Name" or "@Payment" or "@AgeCategory" => Null(name,SqlDbType.NVarChar,200),
            "@Conditions" => Null(name,SqlDbType.NVarChar,2000),
            "@EntityId" or "@Id" => Null(name,SqlDbType.NVarChar,80), // Nullable audit entity ID; lookup IDs are non-null and inferred as int.
            "@Due" or "@Period" or "@From" or "@To" or "@Start" or "@End" or "@Birth" or "@Expiration" or "@GiftDate" => Null(name,SqlDbType.Date),
            "@Amount" or "@Coverage" or "@Premium" => new SqlParameter(name,SqlDbType.Decimal) { Precision=18,Scale=2,Value=DBNull.Value },
            "@Rate" => new SqlParameter(name,SqlDbType.Decimal) { Precision=9,Scale=4,Value=DBNull.Value },
            "@Hash" => Null(name,SqlDbType.VarBinary,32),
            "@Salt" => Null(name,SqlDbType.VarBinary,16),
            _ => new SqlParameter(name,DBNull.Value)
        };
    }

    private static SqlParameter Null(string name,SqlDbType type,int size=0) => new(name,type,size) { Value=DBNull.Value };
}
