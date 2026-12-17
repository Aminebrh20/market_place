using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Services;

namespace market_place.Forms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtLogin = Ui.TextBox(320);
        private readonly TextBox txtPassword = Ui.TextBox(320, true);
        private readonly Label lblCapsLock = Ui.Label("Verr. Maj est activé : attention aux majuscules.", Ui.SmallFont, Ui.Accent);

        public LoginForm()
        {
            Ui.ApplyForm(this, "Marketplace - Connexion", 760, 460);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Ui.Surface;

            // ----- Panneau de gauche : la marque
            var brand = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Ui.Primary };
            brand.Paint += (s, e) =>
            {
                using (var b = new SolidBrush(Ui.Accent)) e.Graphics.FillRectangle(b, brand.Width - 5, 0, 5, brand.Height);
            };
            var logo = Ui.Label("Marketplace", new Font("Segoe UI Semibold", 24F), Color.White);
            logo.Location = new Point(30, 60);
            var tagline = Ui.Label("Achetez et vendez de tout,\npartout au Maroc.", Ui.SubtitleFont, Color.FromArgb(191, 219, 254));
            tagline.Location = new Point(33, 110);
            var perks = Ui.Label(
                "✓  Des annonces avec photos\n\n" +
                "✓  Casablanca, Rabat, Marrakech, Fès…\n\n" +
                "✓  Discutez directement avec le vendeur\n\n" +
                "✓  Suivi de vos achats et de vos ventes",
                Ui.BaseFont, Color.White);
            perks.Location = new Point(33, 200);
            brand.Controls.AddRange(new Control[] { logo, tagline, perks });

            // ----- Formulaire
            var form = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Surface, Padding = new Padding(44, 40, 40, 20) };
            var title = Ui.Label("Connexion", Ui.TitleFont, Ui.TextColor);
            title.Location = new Point(40, 36);
            var subtitle = Ui.Label("Heureux de vous revoir !", Ui.BaseFont, Ui.Muted);
            subtitle.Location = new Point(42, 76);

            var lblLogin = Ui.Label("Nom d'utilisateur ou e-mail", Ui.BoldFont);
            lblLogin.Location = new Point(42, 118);
            txtLogin.Location = new Point(45, 144);

            var lblPassword = Ui.Label("Mot de passe", Ui.BoldFont);
            lblPassword.Location = new Point(42, 186);
            txtPassword.Location = new Point(45, 212);

            lblCapsLock.Location = new Point(42, 246);
            lblCapsLock.Visible = false;

            var caseHint = Ui.Label("Majuscules et minuscules sont prises en compte.",
                Ui.SmallFont, Ui.Muted);
            caseHint.MaximumSize = new Size(340, 0);
            caseHint.Location = new Point(42, 268);

            var btnLogin = Ui.Button("Se connecter", true);
            btnLogin.AutoSize = false;
            btnLogin.Size = new Size(320, 42);
            btnLogin.Location = new Point(45, 312);
            btnLogin.Click += OnLogin;

            var register = new LinkLabel
            {
                Text = "Pas encore de compte ? Créer un compte",
                AutoSize = true,
                Font = Ui.BaseFont,
                LinkColor = Ui.Primary,
                ActiveLinkColor = Ui.PrimaryDark,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Location = new Point(42, 370)
            };
            register.LinkArea = new LinkArea(register.Text.IndexOf("Créer"), "Créer un compte".Length);
            register.LinkClicked += (s, e) => OnRegister();

            var btnQuit = new Button { DialogResult = DialogResult.Cancel, Size = new Size(1, 1), Location = new Point(-10, -10) };

            form.Controls.AddRange(new Control[]
            {
                title, subtitle, lblLogin, txtLogin, lblPassword, txtPassword,
                lblCapsLock, caseHint, btnLogin, register, btnQuit
            });

            Controls.Add(form);
            Controls.Add(brand);

            AcceptButton = btnLogin;
            CancelButton = btnQuit;

            txtPassword.KeyUp += (s, e) => UpdateCapsLock();
            txtLogin.KeyUp += (s, e) => UpdateCapsLock();
            txtPassword.Enter += (s, e) => UpdateCapsLock();
            Shown += (s, e) => txtLogin.Focus();
        }

        private void UpdateCapsLock()
        {
            lblCapsLock.Visible = Control.IsKeyLocked(Keys.CapsLock);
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

        private void OnRegister()
        {
            using (var f = new RegisterForm())
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    DialogResult = DialogResult.OK;   // inscrit = connecté
            }
        }
    }
}
