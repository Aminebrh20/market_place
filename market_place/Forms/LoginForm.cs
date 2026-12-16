using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Services;

namespace market_place.Forms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtLogin = Ui.TextBox(280);
        private readonly TextBox txtPassword = Ui.TextBox(280, true);

        public LoginForm()
        {
            Ui.ApplyDialog(this, "Marketplace - Connexion", 440, 330);
            StartPosition = FormStartPosition.CenterScreen;

            var header = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Ui.Primary };
            var title = Ui.Label("Marketplace", Ui.TitleFont, Color.White);
            title.Location = new Point(24, 14);
            var subtitle = Ui.Label("Achetez et vendez de tout, simplement.", Ui.BaseFont, Color.FromArgb(204, 251, 241));
            subtitle.Location = new Point(26, 46);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            var grid = Ui.FieldGrid();
            grid.Location = new Point(20, 100);
            Ui.AddField(grid, "Utilisateur ou e-mail", txtLogin);
            Ui.AddField(grid, "Mot de passe", txtPassword);

            var btnLogin = Ui.Button("Se connecter", true);
            btnLogin.Click += OnLogin;
            var btnRegister = Ui.Button("Créer un compte");
            btnRegister.Click += OnRegister;
            var btnQuit = Ui.Button("Quitter");
            btnQuit.Click += (s, e) => { DialogResult = DialogResult.Cancel; };

            Controls.Add(grid);
            Controls.Add(Ui.ButtonBar(btnLogin, btnRegister, btnQuit));
            Controls.Add(header);

            AcceptButton = btnLogin;
            CancelButton = btnQuit;
        }

        private void OnLogin(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                AuthService.Login(txtLogin.Text, txtPassword.Text);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Ui.Error(ex);
                txtPassword.SelectAll();
                txtPassword.Focus();
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void OnRegister(object sender, EventArgs e)
        {
            using (var f = new RegisterForm())
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    DialogResult = DialogResult.OK;   // inscrit = connecté
            }
        }
    }
}
