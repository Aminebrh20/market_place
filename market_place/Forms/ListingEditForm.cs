using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Data;
using market_place.Models;
using market_place.Services;

namespace market_place.Forms
{
    /// <summary>Création ou modification d'une annonce.</summary>
    public class ListingEditForm : Form
    {
        private readonly ListingRepository listings = new ListingRepository();
        private readonly Listing listing;
        private byte[] imageData;

        private readonly TextBox txtTitle = Ui.TextBox(320);
        private readonly ComboBox cboCategory = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown numPrice = new NumericUpDown { Width = 150, Maximum = 100000000, DecimalPlaces = 2, ThousandsSeparator = true };
        private readonly NumericUpDown numQty = new NumericUpDown { Width = 150, Minimum = 0, Maximum = 100000, Value = 1 };
        private readonly ComboBox cboCondition = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox txtCity = Ui.TextBox(320);
        private readonly TextBox txtDescription = new TextBox { Width = 320, Height = 120, Multiline = true, ScrollBars = ScrollBars.Vertical };
        private readonly PictureBox picture = new PictureBox
        {
            Size = new Size(260, 220),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White
        };

        /// <param name="existing">null pour une nouvelle annonce.</param>
        public ListingEditForm(Listing existing = null)
        {
            listing = existing;
            Ui.ApplyDialog(this, existing == null ? "Vendre un article" : "Modifier l'annonce", 780, 470);

            var title = Ui.Label(existing == null ? "Nouvelle annonce" : "Modifier : " + existing.Title, Ui.SubtitleFont, Ui.Primary);
            title.Location = new Point(20, 14);

            cboCategory.DataSource = new CategoryRepository().GetAll();
            cboCategory.DisplayMember = "Name";
            cboCategory.ValueMember = "Id";
            cboCondition.Items.AddRange(new object[] { "Neuf", "Comme neuf", "Occasion" });
            cboCondition.SelectedIndex = 2;
            txtCity.Text = AuthService.CurrentUser.City;

            var grid = Ui.FieldGrid();
            grid.Location = new Point(20, 50);
            Ui.AddField(grid, "Titre *", txtTitle);
            Ui.AddField(grid, "Catégorie *", cboCategory);
            Ui.AddField(grid, "Prix (DH) *", numPrice);
            Ui.AddField(grid, "Quantité *", numQty);
            Ui.AddField(grid, "État", cboCondition);
            Ui.AddField(grid, "Ville", txtCity);
            Ui.AddField(grid, "Description", txtDescription);

            picture.Location = new Point(490, 56);
            var btnImage = Ui.Button("Choisir une photo…");
            btnImage.Location = new Point(490, 285);
            btnImage.Click += OnChooseImage;
            var btnRemoveImage = Ui.Button("Retirer");
            btnRemoveImage.Location = new Point(650, 285);
            btnRemoveImage.Click += (s, e) => { imageData = null; picture.Image = null; };

            var btnSave = Ui.Button(existing == null ? "Publier l'annonce" : "Enregistrer", true);
            btnSave.Click += OnSave;
            var btnCancel = Ui.Button("Annuler");
            btnCancel.DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[] { title, grid, picture, btnImage, btnRemoveImage });
            Controls.Add(Ui.ButtonBar(btnSave, btnCancel));
            CancelButton = btnCancel;

            if (existing != null) Load += (s, e) => LoadExisting(existing);
        }

        private void LoadExisting(Listing l)
        {
            txtTitle.Text = l.Title;
            cboCategory.SelectedValue = l.CategoryId;
            numPrice.Value = Math.Min(numPrice.Maximum, l.Price);
            numQty.Value = Math.Min(numQty.Maximum, l.Quantity);
            cboCondition.SelectedItem = l.Condition;
            txtCity.Text = l.City;
            txtDescription.Text = l.Description;
            imageData = l.Image;
            picture.Image = Ui.ImageFromBytes(imageData);
        }

        private void OnChooseImage(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif", Title = "Choisir une photo" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    imageData = Ui.LoadAndShrinkImage(dlg.FileName);
                    picture.Image = Ui.ImageFromBytes(imageData);
                }
                catch (Exception ex) { Ui.Error(new Exception("Image illisible : " + ex.Message)); }
            }
        }

        private void OnSave(object sender, EventArgs e)
        {
            try
            {
                string titleText = txtTitle.Text.Trim();
                if (titleText.Length < 3) throw new ArgumentException("Le titre doit contenir au moins 3 caractères.");
                if (titleText.Length > 120) throw new ArgumentException("Le titre est trop long (120 caractères max).");
                if (cboCategory.SelectedValue == null) throw new ArgumentException("Choisissez une catégorie.");
                if (numPrice.Value <= 0) throw new ArgumentException("Indiquez un prix supérieur à 0.");
                if (listing == null && numQty.Value < 1) throw new ArgumentException("La quantité doit être d'au moins 1.");

                var l = listing ?? new Listing { SellerId = AuthService.CurrentUser.Id };
                l.Title = titleText;
                l.CategoryId = (int)cboCategory.SelectedValue;
                l.Price = numPrice.Value;
                l.Quantity = (int)numQty.Value;
                l.Condition = (string)cboCondition.SelectedItem ?? "Occasion";
                l.City = string.IsNullOrWhiteSpace(txtCity.Text) ? null : txtCity.Text.Trim();
                l.Description = string.IsNullOrWhiteSpace(txtDescription.Text) ? null : txtDescription.Text.Trim();
                l.Image = imageData;

                if (listing == null) listings.Create(l);
                else listings.Update(l);

                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { Ui.Error(ex); }
        }
    }
}
