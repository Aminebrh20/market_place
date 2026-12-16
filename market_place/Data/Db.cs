using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace market_place.Data
{
    /// <summary>Petites aides ADO.NET autour de SqlConnection.</summary>
    public static class Db
    {
        public static string ConnectionString
        {
            get
            {
                var cs = ConfigurationManager.ConnectionStrings["MarketPlaceDb"];
                if (cs == null)
                    throw new InvalidOperationException("Chaîne de connexion 'MarketPlaceDb' introuvable dans App.config.");
                return cs.ConnectionString;
            }
        }

        public static SqlConnection Open()
        {
            var cn = new SqlConnection(ConnectionString);
            cn.Open();
            return cn;
        }

        public static SqlCommand Command(SqlConnection cn, string sql, params SqlParameter[] parameters)
        {
            var cmd = new SqlCommand(sql, cn);
            if (parameters != null) cmd.Parameters.AddRange(parameters);
            return cmd;
        }

        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static SqlParameter Image(string name, byte[] value)
        {
            return new SqlParameter(name, SqlDbType.VarBinary, -1) { Value = (object)value ?? DBNull.Value };
        }

        public static int Execute(string sql, params SqlParameter[] parameters)
        {
            using (var cn = Open())
            using (var cmd = Command(cn, sql, parameters))
                return cmd.ExecuteNonQuery();
        }

        public static object Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var cn = Open())
            using (var cmd = Command(cn, sql, parameters))
                return cmd.ExecuteScalar();
        }

        // Lecture typée tolérante aux NULL
        public static string Str(IDataRecord r, string col)
        {
            var v = r[col];
            return v == DBNull.Value ? null : (string)v;
        }

        public static byte[] Bytes(IDataRecord r, string col)
        {
            var v = r[col];
            return v == DBNull.Value ? null : (byte[])v;
        }
    }
}
