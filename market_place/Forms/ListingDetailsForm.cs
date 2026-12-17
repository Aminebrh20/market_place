using System;
using System.Drawing;
using System.Windows.Forms;
using market_place.Data;
using market_place.Models;
using market_place.Services;

namespace market_place.Forms
{
    /// <summary>Fiche d'une annonce : photo, détails, achat et contact du vendeur.</summary>
    public class ListingDetailsForm : Form
    {
        private readonly Listing listing;
        private readonly NumericUpDown numQty = new NumericUpDown { Width = 80, Minimum = 1, Value = 1 };
        private readonly TextBox txtAddress = new TextBox { Width = 330, Height = 50, Multiline = true };

        public bool Purchased { get; private set; }

        public ListingDetailsForm(int listingId)
        {
            listing = new ListingRepository().GetById(listingId);
            if (listing == null) throw new InvalidOperationException("Cette annonce n'existe plus.");

            Ui.ApplyDialog(this, listing.Title, 820, 540);
            bool isMine = listing.SellerId == AuthService.CurrentUser.Id;
            bool available = listing.Status == ListingStatus.Active && listing.Quantity > 0;

            var picture = new PictureBox
            {
                Location = new Point(20, 20),
                Size = new Size(380, 320),
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Image = Ui.ImageFromBytes(listing.Image)
            };
            if (picture.Image == null)
            {
                var noImg = Ui.Label("Pas de photo", Ui.SubtitleFont, Ui.Muted);
                noImg.Location = new Point(135, 145);
                picture.Controls.Add(noImg);
            }

            var info = new FlowLayoutPanel
            {
                Location = new Point(420, 14),
                Size = new Size(380, 330),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            var lblTitle = Ui.Label(listing.Title, Ui.TitleFont);
            lblTitle.MaximumSize = new Size(360, 0);
            info.Controls.Add(lblTitle);
            info.Controls.Add(Ui.Label(Ui.Money(listing.Price), Ui.PriceFont, Ui.Accent));
            info.Controls.Add(Ui.Label("Catégorie : " + listing.CategoryName));
            info.Controls.Add(Ui.Label("État : " + listing.Condition));
            info.Controls.Add(Ui.Label("Disponible : " + listing.Quantity + (available ? "" : "  (" + listing.Status + ")")));
            info.Controls.Add(Ui.Label("Ville : " + (listing.City ?? listing.SellerCity ?? "non précisée")));
            info.Controls.Add(Ui.Label("Vendeur : " + listing.SellerName + (isMine ? " (vous)" : "")));
            info.Controls.Add(Ui.Label("Publiée le " + listing.CreatedAt.ToString("dd/MM/yyyy"), null, Ui.Muted));

            var desc = new TextBox
            {
                Location = new Point(20, 352),
                Size = new Size(380, 120),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Text = string.IsNullOrWhiteSpace(listing.Description) ? "(aucune description)" : listing.Description
            };

            var buyBox = new GroupBox { Text = "Acheter", Location = new Point(420, 350), Size = new Size(380, 122) };
            numQty.Maximum = Math.Max(1, listing.Quantity);
            txtAddress.Text = AuthService.CurrentUser.City;
            var qtyLabel = Ui.Label("Quantité"); qtyLabel.Location = new Point(12, 26);
            numQty.Location = new Point(110, 24);
            var addrLabel = Ui.Label("Adresse"); addrLabel.Location = new Point(12, 62);
            txtAddress.Location = new Point(110, 58);
            txtAddress.Width = 255;
            buyBox.Controls.AddRange(new Control[] { qtyLabel, numQty, addrLabel, txtAddress });
            buyBox.Enabled = available && !isMine;

            var btnBuy = Ui.Button("Acheter maintenant", true);
            btnBuy.Enabled = available && !isMine;
            btnBuy.Click += OnBuy;
            var btnContact = Ui.Button("Contacter le vendeur");
            btnContact.Enabled = !isMine;
            btnContact.Click += OnContact;
            var btnClose = Ui.Button("Fermer");
            btnClose.DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[] { picture, info, desc, buyBox });
            Controls.Add(Ui.ButtonBar(btnBuy, btnContact, btnClose));
            CancelButton = btnClose;
        }

        private void OnBuy(object sender, EventArgs e)
        {
            int qty = (int)numQty.Value;
            decimal total = listing.Price * qty;
            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                Ui.Error(new ArgumentException("Indiquez une adresse de livraison."));
                return;
            }
            if (!Ui.Confirm(string.Format("Confirmer l'achat de {0} × « {1} » pour {2} ?", qty, listing.Title, Ui.Money(total))))
                return;

            try
            {
                int orderId = new OrderRepository().PlaceOrder(AuthService.CurrentUser.Id, listing.Id, qty, txtAddress.Text.Trim());
                Purchased = true;
                Ui.Info("Commande n° " + orderId + " enregistrée. Le vendeur va la traiter.\nRetrouvez-la dans l'onglet « Mes achats ».");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void OnContact(object sender, EventArgs e)
        {
            using (var f = new ConversationForm(listing.Id, listing.Title, listing.SellerId, listing.SellerName))
                f.ShowDialog(this);
        }
    }
}
