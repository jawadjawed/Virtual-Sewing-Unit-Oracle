// Data/Sap/HanaDecimalTypeHandler.cs
using Dapper;
using Sap.Data.Hana;
using System.Data;

namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
{
    public class HanaDecimalTypeHandler : SqlMapper.TypeHandler<decimal>
    {
        public override decimal Parse(object value)
        {
            if (value == null || value is DBNull) return 0m;
            if (value is HanaDecimal hd) return Convert.ToDecimal(hd.ToString());
            return Convert.ToDecimal(value);
        }

        public override void SetValue(IDbDataParameter parameter, decimal value)
        {
            parameter.Value = value;
        }
    }

    public class NullableHanaDecimalTypeHandler : SqlMapper.TypeHandler<decimal?>
    {
        public override decimal? Parse(object value)
        {
            if (value == null || value is DBNull) return null;
            if (value is HanaDecimal hd) return Convert.ToDecimal(hd.ToString());
            return Convert.ToDecimal(value);
        }

        public override void SetValue(IDbDataParameter parameter, decimal? value)
        {
            parameter.Value = (object)value ?? DBNull.Value;
        }
    }
}