using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Services;

namespace market_place.Forms
{
    public class RegisterForm : Form
    {
        private readonly TextBox txtUser = Ui.TextBox();
        private readonly TextBox txtEmail = Ui.TextBox();
        private readonly TextBox txtPassword = Ui.TextBox(260, true);
        private readonly TextBox txtConfirm = Ui.TextBox(260, true);
        private readonly TextBox txtFullName = Ui.TextBox();
        private readonly TextBox txtPhone = Ui.TextBox();
        private readonly TextBox txtCity = Ui.TextBox();

        public RegisterForm()
        {
            Ui.ApplyDialog(this, "Créer un compte", 500, 510);

            var title = Ui.Label("Créer un compte", Ui.SubtitleFont, Ui.Primary);
            title.Location = new Point(20, 14);

            var grid = Ui.FieldGrid();
            grid.Location = new Point(20, 50);
            Ui.AddField(grid, "Nom d'utilisateur *", txtUser);
            Ui.AddField(grid, "E-mail *", txtEmail);
            Ui.AddField(grid, "Mot de passe *", txtPassword);
            Ui.AddField(grid, "Confirmation *", txtConfirm);
            Ui.AddField(grid, "Nom complet", txtFullName);
            Ui.AddField(grid, "Téléphone", txtPhone);
            Ui.AddField(grid, "Ville", txtCity);

            var hint = Ui.Label("* champs obligatoires - mot de passe : 6 caractères minimum\nL'identifiant et le mot de passe respectent les majuscules.", null, Ui.Muted);
            hint.Location = new Point(24, 380);

            var btnOk = Ui.Button("Créer mon compte", true);
            btnOk.Click += OnRegister;
            var btnCancel = Ui.Button("Annuler");
            btnCancel.DialogResult = DialogResult.Cancel;

            Controls.Add(title);
            Controls.Add(grid);
            Controls.Add(hint);
            Controls.Add(Ui.ButtonBar(btnOk, btnCancel));
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private void OnRegister(object sender, EventArgs e)
        {
            try
            {
                AuthService.Register(txtUser.Text, txtEmail.Text, txtPassword.Text, txtConfirm.Text,
                                     txtFullName.Text, txtPhone.Text, txtCity.Text);
                Ui.Info("Bienvenue " + AuthService.CurrentUser.DisplayName + " ! Votre compte a été créé.");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Ui.Error(ex);
            }
        }
    }
}
