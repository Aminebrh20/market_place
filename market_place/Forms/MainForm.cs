using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using market_place.Data;
using market_place.Models;
using market_place.Services;

namespace market_place.Forms
{
    /// <summary>Fenêtre principale : acheter, mes annonces, mes achats, mes ventes, messages.</summary>
    public class MainForm : Form
    {
        private readonly ListingRepository listings = new ListingRepository();
        private readonly OrderRepository orders = new OrderRepository();
        private readonly MessageRepository messages = new MessageRepository();

        /// <summary>true si l'utilisateur s'est déconnecté (on revient à l'écran de connexion).</summary>
        public bool LoggedOut { get; private set; }

        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        private readonly TabPage tabBrowse = new TabPage("Acheter");
        private readonly TabPage tabMine = new TabPage("Mes annonces");
        private readonly TabPage tabPurchases = new TabPage("Mes achats");
        private readonly TabPage tabSales = new TabPage("Mes ventes");
        private readonly TabPage tabMessages = new TabPage("Messages");

        // Recherche
        private readonly TextBox txtSearch = Ui.TextBox(220);
        private readonly ComboBox cboCategory = new ComboBox { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox txtMin = Ui.TextBox(70);
        private readonly TextBox txtMax = Ui.TextBox(70);
        private readonly TextBox txtCity = Ui.TextBox(110);
        private readonly ComboBox cboSort = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label lblCount = Ui.Label("", null, Ui.Muted);

        private readonly FlowLayoutPanel cardsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(14),
            BackColor = Ui.Background
        };
        private readonly DataGridView gridMine = Ui.Grid();
        private readonly DataGridView gridPurchases = Ui.Grid();
        private readonly DataGridView gridSales = Ui.Grid();
        private readonly DataGridView gridMessages = Ui.Grid();
        private readonly ComboBox cboOrderStatus = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };

        public MainForm()
        {
            var user = AuthService.CurrentUser;
            Ui.ApplyForm(this, "Marketplace Maroc - " + user.UserName, 1180, 720);
            MinimumSize = new Size(940, 600);
            Ui.StyleTabs(tabs);

            Controls.Add(tabs);
            Controls.Add(BuildHeader(user));

            BuildBrowseTab();
            BuildMineTab();
            BuildPurchasesTab();
            BuildSalesTab();
            BuildMessagesTab();
            tabs.TabPages.AddRange(new[] { tabBrowse, tabMine, tabPurchases, tabSales, tabMessages });
            tabs.SelectedIndexChanged += (s, e) => RefreshCurrentTab();

            Load += (s, e) => { Search(); UpdateUnreadBadge(); };

            var unreadTimer = new Timer { Interval = 15000 };
            unreadTimer.Tick += (s, e) => UpdateUnreadBadge();
            unreadTimer.Start();
            FormClosed += (s, e) => unreadTimer.Dispose();
        }

        // ------------------------------------------------------------------ En-tête

        private Control BuildHeader(User user)
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Ui.Primary };
            header.Paint += (s, e) =>
            {
                // Liseré terre cuite en bas du bandeau
                using (var b = new SolidBrush(Ui.Accent)) e.Graphics.FillRectangle(b, 0, header.Height - 4, header.Width, 4);
            };
            var title = Ui.Label("Marketplace", Ui.TitleFont, Color.White);
            title.Location = new Point(20, 8);
            var tagline = Ui.Label("Achetez et vendez partout au Maroc", Ui.SmallFont, Color.FromArgb(191, 219, 254));
            tagline.Location = new Point(23, 42);
            header.Controls.Add(title);
            header.Controls.Add(tagline);

            var right = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 14, 14, 0),
                BackColor = Ui.Primary
            };
            var hello = Ui.Label("Bonjour, " + user.DisplayName, Ui.BoldFont, Color.White);
            hello.Margin = new Padding(4, 13, 14, 4);
            var btnSell = Ui.HeaderButton("+ Vendre un article", true);
            btnSell.Click += (s, e) => NewListing();
            var btnProfile = Ui.HeaderButton("Mon profil");
            btnProfile.Click += (s, e) =>
            {
                using (var f = new ProfileForm()) f.ShowDialog(this);
                hello.Text = "Bonjour, " + AuthService.CurrentUser.DisplayName;
            };
            var btnLogout = Ui.HeaderButton("Déconnexion");
            btnLogout.Click += (s, e) =>
            {
                if (!Ui.Confirm("Se déconnecter ?")) return;
                AuthService.Logout();
                LoggedOut = true;
                Close();
            };
            right.Controls.AddRange(new Control[] { hello, btnSell, btnProfile, btnLogout });
            header.Controls.Add(right);
            return header;
        }

        // ------------------------------------------------------------------ Onglet Acheter

        private void BuildBrowseTab()
        {
            var cats = new List<Category> { new Category { Id = 0, Name = "Toutes les catégories" } };
            cats.AddRange(new CategoryRepository().GetAll());
            cboCategory.DataSource = cats;
            cboCategory.DisplayMember = "Name";
            cboCategory.ValueMember = "Id";

            cboSort.Items.AddRange(new object[] { "Plus récentes", "Prix croissant", "Prix décroissant" });
            cboSort.SelectedIndex = 0;

            var filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(12, 10, 12, 10),
                BackColor = Ui.Surface,
                WrapContents = true
            };
            filters.Paint += (s, e) => e.Graphics.DrawLine(new Pen(Ui.Border), 0, filters.Height - 1, filters.Width, filters.Height - 1);
            cboCategory.Font = cboSort.Font = new Font("Segoe UI", 10.5F);
            cboCategory.Margin = cboSort.Margin = new Padding(4, 7, 4, 4);
            var btnSearch = Ui.Button("Rechercher", true);
            btnSearch.Click += (s, e) => Search();
            var btnReset = Ui.Button("Effacer");
            btnReset.Click += (s, e) =>
            {
                txtSearch.Clear(); txtMin.Clear(); txtMax.Clear(); txtCity.Clear();
                cboCategory.SelectedIndex = 0; cboSort.SelectedIndex = 0;
                Search();
            };
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Search(); } };
            cboCategory.SelectionChangeCommitted += (s, e) => Search();
            cboSort.SelectionChangeCommitted += (s, e) => Search();

            lblCount.Margin = new Padding(10, 12, 4, 4);
            filters.Controls.AddRange(new Control[]
            {
                FilterLabel("Rechercher"), txtSearch, cboCategory,
                FilterLabel("Prix (DH)"), txtMin, FilterLabel("à"), txtMax,
                FilterLabel("Ville"), txtCity, cboSort, btnSearch, btnReset, lblCount
            });

            tabBrowse.Controls.Add(cardsPanel);
            tabBrowse.Controls.Add(filters);
        }

        private void Search()
        {
            try
            {
                var s = new ListingSearch
                {
                    Text = txtSearch.Text,
                    CategoryId = (cboCategory.SelectedValue is int && (int)cboCategory.SelectedValue > 0)
                        ? (int?)cboCategory.SelectedValue : null,
                    MinPrice = ParsePrice(txtMin.Text),
                    MaxPrice = ParsePrice(txtMax.Text),
                    City = txtCity.Text,
                    SortBy = cboSort.SelectedIndex == 1 ? "price_asc" : cboSort.SelectedIndex == 2 ? "price_desc" : "recent",
                    ExcludeSellerId = AuthService.CurrentUser.Id
                };
                var result = listings.Search(s);
                ShowCards(result);
                lblCount.Text = result.Count + " annonce(s)";
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private static Label FilterLabel(string text)
        {
            var l = Ui.Label(text, Ui.BoldFont, Ui.Muted);
            l.Margin = new Padding(8, 12, 2, 4);
            return l;
        }

        /// <summary>Remplace les cartes affichées par celles des annonces trouvées.</summary>
        private void ShowCards(List<Listing> result)
        {
            cardsPanel.SuspendLayout();
            var old = cardsPanel.Controls.Cast<Control>().ToList();
            cardsPanel.Controls.Clear();
            foreach (var c in old) c.Dispose();

            if (result.Count == 0)
            {
                var empty = Ui.Label("Aucune annonce ne correspond à votre recherche.", Ui.SubtitleFont, Ui.Muted);
                empty.Margin = new Padding(16);
                cardsPanel.Controls.Add(empty);
            }
            foreach (var l in result)
            {
                var card = new ListingCard(l);
                card.Click += (s, e) => OpenListing(((ListingCard)s).ListingId);
                cardsPanel.Controls.Add(card);
            }
            cardsPanel.ResumeLayout();
        }

        private static decimal? ParsePrice(string s)
        {
            decimal d;
            s = (s ?? "").Trim();
            if (decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out d)) return d;
            if (decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            return null;
        }

        private void OpenSelectedListing(DataGridView grid, string idColumn = "Id")
        {
            int? id = Ui.SelectedId(grid, idColumn);
            if (id != null) OpenListing(id.Value);
        }

        private void OpenListing(int id)
        {
            try
            {
                using (var f = new ListingDetailsForm(id))
                {
                    f.ShowDialog(this);
                    if (f.Purchased) { Search(); }
                }
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        // ------------------------------------------------------------------ Onglet Mes annonces

        private void BuildMineTab()
        {
            var btnNew = Ui.Button("Nouvelle annonce", true);
            btnNew.Click += (s, e) => NewListing();
            var btnEdit = Ui.Button("Modifier");
            btnEdit.Click += (s, e) => EditSelectedListing();
            gridMine.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelectedListing(); };
            var btnToggle = Ui.Button("Retirer / Remettre en vente");
            btnToggle.Click += (s, e) => ToggleSelectedListing();
            var btnDelete = Ui.Button("Supprimer");
            btnDelete.ForeColor = Ui.Danger;
            btnDelete.Click += (s, e) => DeleteSelectedListing();

            tabMine.Controls.Add(gridMine);
            tabMine.Controls.Add(Ui.ButtonBar(btnNew, btnEdit, btnToggle, btnDelete));
        }

        private void LoadMine()
        {
            try
            {
                var list = listings.GetBySeller(AuthService.CurrentUser.Id);
                Ui.Bind(gridMine, list.Select(l => new
                {
                    l.Id,
                    Titre = l.Title,
                    Catégorie = l.CategoryName,
                    Prix = l.Price,
                    Stock = l.Quantity,
                    État = l.Condition,
                    Statut = l.Status,
                    Publiée = l.CreatedAt
                }).ToList());
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void NewListing()
        {
            try
            {
                using (var f = new ListingEditForm())
                {
                    if (f.ShowDialog(this) != DialogResult.OK) return;
                }
                Ui.Info("Votre annonce est en ligne !");
                tabs.SelectedTab = tabMine;
                LoadMine();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void EditSelectedListing()
        {
            int? id = Ui.SelectedId(gridMine);
            if (id == null) return;
            try
            {
                var l = listings.GetById(id.Value);
                if (l == null) { LoadMine(); return; }
                using (var f = new ListingEditForm(l))
                    if (f.ShowDialog(this) == DialogResult.OK) LoadMine();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void ToggleSelectedListing()
        {
            int? id = Ui.SelectedId(gridMine);
            if (id == null) return;
            try
            {
                var l = listings.GetById(id.Value);
                if (l == null) return;
                string newStatus;
                if (l.Status == ListingStatus.Active) newStatus = ListingStatus.Withdrawn;
                else if (l.Quantity > 0) newStatus = ListingStatus.Active;
                else
                {
                    Ui.Info("Le stock est à 0 : modifiez l'annonce pour ajouter de la quantité avant de la remettre en vente.");
                    return;
                }
                listings.SetStatus(l.Id, AuthService.CurrentUser.Id, newStatus);
                LoadMine();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void DeleteSelectedListing()
        {
            int? id = Ui.SelectedId(gridMine);
            if (id == null) return;
            if (!Ui.Confirm("Supprimer cette annonce ?")) return;
            try
            {
                bool deleted = listings.DeleteOrWithdraw(id.Value, AuthService.CurrentUser.Id);
                if (!deleted)
                    Ui.Info("Cette annonce a des commandes ou des messages : elle a été retirée de la vente au lieu d'être supprimée.");
                LoadMine();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        // ------------------------------------------------------------------ Onglet Mes achats

        private void BuildPurchasesTab()
        {
            var btnView = Ui.Button("Voir l'annonce");
            btnView.Click += (s, e) => OpenSelectedListing(gridPurchases, "ListingId");
            var btnContact = Ui.Button("Contacter le vendeur");
            btnContact.Click += (s, e) => ContactFromOrder(gridPurchases, "SellerId", "Vendeur");
            var btnCancel = Ui.Button("Annuler la commande");
            btnCancel.ForeColor = Ui.Danger;
            btnCancel.Click += (s, e) =>
            {
                int? id = Ui.SelectedId(gridPurchases);
                if (id == null || !Ui.Confirm("Annuler cette commande ?")) return;
                try
                {
                    if (!orders.CancelAsBuyer(id.Value, AuthService.CurrentUser.Id))
                        Ui.Info("Seules les commandes « En attente » peuvent être annulées.");
                    LoadPurchases();
                }
                catch (Exception ex) { Ui.Error(ex); }
            };
            tabPurchases.Controls.Add(gridPurchases);
            tabPurchases.Controls.Add(Ui.ButtonBar(btnCancel, btnContact, btnView));
        }

        private void LoadPurchases()
        {
            try
            {
                var list = orders.GetPurchases(AuthService.CurrentUser.Id);
                Ui.Bind(gridPurchases, list.Select(o => new
                {
                    o.Id,
                    o.ListingId,
                    o.SellerId,
                    Commande = "#" + o.Id,
                    Article = o.ListingTitle,
                    Vendeur = o.SellerName,
                    Quantité = o.Quantity,
                    PrixUnitaire = o.UnitPrice,
                    Total = o.Total,
                    Statut = o.Status,
                    Date = o.CreatedAt
                }).ToList());
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        // ------------------------------------------------------------------ Onglet Mes ventes

        private void BuildSalesTab()
        {
            cboOrderStatus.Items.AddRange(OrderStatus.All.Where(s => s != OrderStatus.Pending).Cast<object>().ToArray());
            cboOrderStatus.SelectedIndex = 0;
            var btnUpdate = Ui.Button("Mettre à jour le statut", true);
            btnUpdate.Click += (s, e) =>
            {
                int? id = Ui.SelectedId(gridSales);
                if (id == null) return;
                string status = (string)cboOrderStatus.SelectedItem;
                if (status == OrderStatus.Cancelled &&
                    !Ui.Confirm("Annuler cette commande ? Le stock ne sera pas remis automatiquement ; modifiez l'annonce si besoin."))
                    return;
                try
                {
                    orders.UpdateStatusAsSeller(id.Value, AuthService.CurrentUser.Id, status);
                    LoadSales();
                }
                catch (Exception ex) { Ui.Error(ex); }
            };
            var btnContact = Ui.Button("Contacter l'acheteur");
            btnContact.Click += (s, e) => ContactFromOrder(gridSales, "BuyerId", "Acheteur");

            var bar = Ui.ButtonBar(btnUpdate, cboOrderStatus, Ui.Label("Nouveau statut :"), btnContact);
            tabSales.Controls.Add(gridSales);
            tabSales.Controls.Add(bar);
        }

        private void LoadSales()
        {
            try
            {
                var list = orders.GetSales(AuthService.CurrentUser.Id);
                Ui.Bind(gridSales, list.Select(o => new
                {
                    o.Id,
                    o.ListingId,
                    o.BuyerId,
                    Commande = "#" + o.Id,
                    Article = o.ListingTitle,
                    Acheteur = o.BuyerName,
                    Quantité = o.Quantity,
                    Total = o.Total,
                    Adresse = o.Address,
                    Statut = o.Status,
                    Date = o.CreatedAt
                }).ToList());
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void ContactFromOrder(DataGridView grid, string userIdColumn, string userNameColumn)
        {
            if (grid.CurrentRow == null) return;
            int listingId = Convert.ToInt32(grid.CurrentRow.Cells["ListingId"].Value);
            int otherId = Convert.ToInt32(grid.CurrentRow.Cells[userIdColumn].Value);
            string otherName = Convert.ToString(grid.CurrentRow.Cells[userNameColumn].Value);
            string title = Convert.ToString(grid.CurrentRow.Cells["Article"].Value);
            using (var f = new ConversationForm(listingId, title, otherId, otherName))
                f.ShowDialog(this);
            UpdateUnreadBadge();
        }

        // ------------------------------------------------------------------ Onglet Messages

        private void BuildMessagesTab()
        {
            var btnOpen = Ui.Button("Ouvrir la discussion", true);
            btnOpen.Click += (s, e) => OpenConversation();
            gridMessages.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenConversation(); };
            tabMessages.Controls.Add(gridMessages);
            tabMessages.Controls.Add(Ui.ButtonBar(btnOpen));
        }

        private void LoadMessages()
        {
            try
            {
                var list = messages.GetConversations(AuthService.CurrentUser.Id);
                Ui.Bind(gridMessages, list.Select(c => new
                {
                    c.ListingId,
                    c.OtherUserId,
                    Avec = c.OtherUserName,
                    Annonce = c.ListingTitle,
                    DernierMessage = c.LastMessage,
                    NonLus = c.Unread,
                    Date = c.LastDate
                }).ToList());
                UpdateUnreadBadge();
            }
            catch (Exception ex) { Ui.Error(ex); }
        }

        private void OpenConversation()
        {
            var row = gridMessages.CurrentRow;
            if (row == null) return;
            using (var f = new ConversationForm(
                Convert.ToInt32(row.Cells["ListingId"].Value),
                Convert.ToString(row.Cells["Annonce"].Value),
                Convert.ToInt32(row.Cells["OtherUserId"].Value),
                Convert.ToString(row.Cells["Avec"].Value)))
            {
                f.ShowDialog(this);
            }
            LoadMessages();
        }

        private void UpdateUnreadBadge()
        {
            try
            {
                int n = messages.CountUnread(AuthService.CurrentUser.Id);
                tabMessages.Text = n > 0 ? "Messages (" + n + ")" : "Messages";
            }
            catch
            {
                // badge non critique : on ignore les erreurs réseau ponctuelles
            }
        }

        private void RefreshCurrentTab()
        {
            if (tabs.SelectedTab == tabBrowse) Search();
            else if (tabs.SelectedTab == tabMine) LoadMine();
            else if (tabs.SelectedTab == tabPurchases) LoadPurchases();
            else if (tabs.SelectedTab == tabSales) LoadSales();
            else if (tabs.SelectedTab == tabMessages) LoadMessages();
        }
    }
}
