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

        private readonly DataGridView gridBrowse = Ui.Grid();
        private readonly DataGridView gridMine = Ui.Grid();
        private readonly DataGridView gridPurchases = Ui.Grid();
        private readonly DataGridView gridSales = Ui.Grid();
        private readonly DataGridView gridMessages = Ui.Grid();
        private readonly ComboBox cboOrderStatus = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };

        public MainForm()
        {
            var user = AuthService.CurrentUser;
            Ui.ApplyForm(this, "Marketplace - " + user.UserName, 1100, 680);
            MinimumSize = new Size(900, 560);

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
            var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Ui.Primary };
            var title = Ui.Label("Marketplace", Ui.TitleFont, Color.White);
            title.Location = new Point(18, 14);
            header.Controls.Add(title);

            var right = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 12, 12, 0),
                BackColor = Ui.Primary
            };
            var hello = Ui.Label("Bonjour, " + user.DisplayName, null, Color.White);
            hello.Margin = new Padding(4, 10, 12, 4);
            var btnSell = Ui.Button("+ Vendre un article");
            btnSell.ForeColor = Ui.Primary;
            btnSell.Font = new Font("Segoe UI Semibold", 10F);
            btnSell.Click += (s, e) => NewListing();
            var btnProfile = Ui.Button("Mon profil");
            btnProfile.Click += (s, e) =>
            {
                using (var f = new ProfileForm()) f.ShowDialog(this);
                hello.Text = "Bonjour, " + AuthService.CurrentUser.DisplayName;
            };
            var btnLogout = Ui.Button("Déconnexion");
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
                Padding = new Padding(6),
                BackColor = Color.White,
                WrapContents = true
            };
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

            filters.Controls.AddRange(new Control[]
            {
                Ui.Label("Rechercher"), txtSearch, cboCategory,
                Ui.Label("Prix"), txtMin, Ui.Label("à"), txtMax,
                Ui.Label("Ville"), txtCity, cboSort, btnSearch, btnReset, lblCount
            });

            var btnView = Ui.Button("Voir l'annonce", true);
            btnView.Click += (s, e) => OpenSelectedListing(gridBrowse);
            gridBrowse.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenSelectedListing(gridBrowse); };

            tabBrowse.Controls.Add(gridBrowse);
            tabBrowse.Controls.Add(filters);
            tabBrowse.Controls.Add(Ui.ButtonBar(btnView));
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
                Ui.Bind(gridBrowse, result.Select(l => new
                {
                    l.Id,
                    Titre = l.Title,
                    Catégorie = l.CategoryName,
                    Prix = l.Price,
                    Quantité = l.Quantity,
                    État = l.Condition,
                    Ville = l.City ?? l.SellerCity,
                    Vendeur = l.SellerName,
                    Publiée = l.CreatedAt
                }).ToList());
                lblCount.Text = result.Count + " annonce(s)";
            }
            catch (Exception ex) { Ui.Error(ex); }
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
            if (id == null) return;
            try
            {
                using (var f = new ListingDetailsForm(id.Value))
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
