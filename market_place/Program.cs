using System;
using System.Windows.Forms;
using market_place.Data;
using market_place.Forms;

namespace market_place
{
    internal static class Program
    {
        /// <summary>
        /// Point d'entrée principal de l'application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 1. Crée la base et les tables si besoin (script Database\MarketPlaceDb.sql).
            try
            {
                DatabaseInitializer.EnsureCreated();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de préparer la base de données SQL Server.\n\n" + ex.Message +
                    "\n\nVérifiez que SQL Server est démarré et la chaîne de connexion « MarketPlaceDb » dans App.config.",
                    "Marketplace", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 2. Ajoute les vendeurs et annonces de démonstration s'ils n'existent pas encore.
            try
            {
                DemoDataSeeder.EnsureSeeded();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Les annonces de démonstration n'ont pas pu être ajoutées :\n" + ex.Message,
                    "Marketplace", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // 3. Connexion, puis fenêtre principale ; on revient à la connexion après une déconnexion.
            while (true)
            {
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                }

                using (var main = new MainForm())
                {
                    Application.Run(main);
                    if (!main.LoggedOut) return;
                }
            }
        }
    }
}
