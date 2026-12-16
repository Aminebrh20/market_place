using System;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace market_place.Data
{
    /// <summary>
    /// Crée la base et les tables au premier lancement en exécutant
    /// Database\MarketPlaceDb.sql (copié à côté de l'exécutable).
    /// Le script est idempotent : il peut être relancé sans risque.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static void EnsureCreated()
        {
            string scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database", "MarketPlaceDb.sql");
            if (!File.Exists(scriptPath))
                throw new FileNotFoundException("Script SQL introuvable : " + scriptPath);

            // On se connecte d'abord à la base master pour pouvoir créer MarketPlaceDb.
            var builder = new SqlConnectionStringBuilder(Db.ConnectionString) { InitialCatalog = "master" };

            string script = File.ReadAllText(scriptPath);
            string[] batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using (var cn = new SqlConnection(builder.ConnectionString))
            {
                cn.Open();
                foreach (string batch in batches)
                {
                    if (string.IsNullOrWhiteSpace(batch)) continue;
                    using (var cmd = new SqlCommand(batch, cn))
                    {
                        cmd.CommandTimeout = 120;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
