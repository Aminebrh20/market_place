using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Services;

namespace market_place.Forms
{
    public class ProfileForm : Form
    {
        private readonly TextBox txtEmail = Ui.TextBox();
        private readonly TextBox txtFullName = Ui.TextBox();
        private readonly TextBox txtPhone = Ui.TextBox();
        private readonly TextBox txtCity = Ui.TextBox();
        private readonly TextBox txtCurrent = Ui.TextBox(260, true);
        private readonly TextBox txtNew = Ui.TextBox(260, true);
        private readonly TextBox txtConfirm = Ui.TextBox(260, true);

        public ProfileForm()
        {
            Ui.ApplyDialog(this, "Mon profil", 480, 520);
            var u = AuthService.CurrentUser;

            var title = Ui.Label("Profil de " + u.UserName, Ui.SubtitleFont, Ui.Primary);
            title.Location = new Point(20, 14);

            txtEmail.Text = u.Email;
            txtFullName.Text = u.FullName;
            txtPhone.Text = u.Phone;
            txtCity.Text = u.City;

            var profile = Ui.FieldGrid();
            profile.Location = new Point(20, 50);
            Ui.AddField(profile, "E-mail", txtEmail);
            Ui.AddField(profile, "Nom complet", txtFullName);
            Ui.AddField(profile, "Téléphone", txtPhone);
            Ui.AddField(profile, "Ville", txtCity);

            var btnSave = Ui.Button("Enregistrer le profil", true);
            btnSave.Location = new Point(24, 215);
            btnSave.Click += OnSaveProfile;

            var pwdTitle = Ui.Label("Changer le mot de passe", Ui.SubtitleFont, Ui.Primary);
            pwdTitle.Location = new Point(20, 270);

            var pwd = Ui.FieldGrid();
            pwd.Location = new Point(20, 300);
            Ui.AddField(pwd, "Mot de passe actuel", txtCurrent);
            Ui.AddField(pwd, "Nouveau", txtNew);
            Ui.AddField(pwd, "Confirmation", txtConfirm);

            var btnPwd = Ui.Button("Changer le mot de passe");
            btnPwd.Location = new Point(24, 420);
            btnPwd.Click += OnChangePassword;

            var btnClose = Ui.Button("Fermer");
            btnClose.DialogResult = DialogResult.OK;

            Controls.AddRange(new Control[] { title, profile, btnSave, pwdTitle, pwd, btnPwd });
            Controls.Add(Ui.ButtonBar(btnClose));
            CancelButton = btnClose;
        }

        private void OnSaveProfile(object sender, EventArgs e)
        {
            try
            {
                AuthService.UpdateProfile(txtEmail.Text, txtFullName.Text, txtPhone.Text, txtCity.Text);
                Ui.Info("Profil enregistré.");
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void OnChangePassword(object sender, EventArgs e)
        {
            try
            {
                AuthService.ChangePassword(txtCurrent.Text, txtNew.Text, txtConfirm.Text);
                txtCurrent.Clear(); txtNew.Clear(); txtConfirm.Clear();
                Ui.Info("Mot de passe modifié.");
            }
            catch (Exception ex) { Ui.Error(ex); }
        }
    }
}
