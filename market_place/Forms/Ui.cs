using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace market_place.Forms
{
    /// <summary>Couleurs, polices et petits constructeurs de contrôles partagés par toutes les fenêtres.</summary>
    public static class Ui
    {
        // Palette inspirée du Maroc : bleu Majorelle, terre cuite et sable.
        public static readonly Color Primary = Color.FromArgb(30, 64, 175);       // bleu Majorelle
        public static readonly Color PrimaryDark = Color.FromArgb(23, 37, 84);
        public static readonly Color PrimaryLight = Color.FromArgb(219, 234, 254);
        public static readonly Color Accent = Color.FromArgb(194, 65, 12);        // terre cuite (prix)
        public static readonly Color Sand = Color.FromArgb(254, 243, 199);
        public static readonly Color Background = Color.FromArgb(244, 246, 250);
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color TextColor = Color.FromArgb(15, 23, 42);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);

        public static readonly Font BaseFont = new Font("Segoe UI", 10F);
        public static readonly Font SmallFont = new Font("Segoe UI", 9F);
        public static readonly Font BoldFont = new Font("Segoe UI Semibold", 10F);
        public static readonly Font TitleFont = new Font("Segoe UI Semibold", 18F);
        public static readonly Font SubtitleFont = new Font("Segoe UI Semibold", 12F);
        public static readonly Font CardTitleFont = new Font("Segoe UI Semibold", 10.5F);
        public static readonly Font CardPriceFont = new Font("Segoe UI", 13F, FontStyle.Bold);
        public static readonly Font PriceFont = new Font("Segoe UI", 20F, FontStyle.Bold);

        public static void ApplyForm(Form f, string title, int width, int height)
        {
            f.Text = title;
            f.Font = BaseFont;
            f.BackColor = Background;
            f.StartPosition = FormStartPosition.CenterScreen;
            f.ClientSize = new Size(width, height);
            f.AutoScaleMode = AutoScaleMode.Dpi;
        }

        public static void ApplyDialog(Form f, string title, int width, int height)
        {
            ApplyForm(f, title, width, height);
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
        }

        public static Button Button(string text, bool primary = false)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 36),
                Padding = new Padding(14, 4, 14, 4),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5),
                Font = primary ? BoldFont : BaseFont,
                BackColor = primary ? Primary : Surface,
                ForeColor = primary ? Color.White : TextColor,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.MouseOverBackColor = primary ? PrimaryDark : Color.FromArgb(241, 245, 249);
            b.FlatAppearance.MouseDownBackColor = primary ? PrimaryDark : Border;
            return b;
        }

        /// <summary>Bouton clair posé sur un bandeau de couleur (en-têtes).</summary>
        public static Button HeaderButton(string text, bool highlighted = false)
        {
            var b = Button(text);
            b.BackColor = highlighted ? Color.White : Primary;
            b.ForeColor = highlighted ? Primary : Color.White;
            b.Font = highlighted ? BoldFont : BaseFont;
            b.FlatAppearance.BorderSize = highlighted ? 0 : 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(96, 165, 250);
            b.FlatAppearance.MouseOverBackColor = highlighted ? Sand : PrimaryDark;
            b.FlatAppearance.MouseDownBackColor = highlighted ? Sand : PrimaryDark;
            return b;
        }

        public static Label Label(string text, Font font = null, Color? color = null)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = font ?? BaseFont,
                ForeColor = color ?? TextColor,
                BackColor = Color.Transparent,
                Margin = new Padding(4, 8, 4, 4)
            };
        }

        public static TextBox TextBox(int width = 260, bool password = false)
        {
            return new TextBox
            {
                Width = width,
                UseSystemPasswordChar = password,
                Margin = new Padding(4, 5, 4, 5),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        /// <summary>Grille « libellé : champ » sur deux colonnes.</summary>
        public static TableLayoutPanel FieldGrid()
        {
            var t = new TableLayoutPanel
            {
                ColumnCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 6, 0, 6)
            };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        public static void AddField(TableLayoutPanel grid, string label, Control field)
        {
            int row = grid.RowCount++;
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var l = Label(label);
            l.Anchor = AnchorStyles.Left;
            grid.Controls.Add(l, 0, row);
            grid.Controls.Add(field, 1, row);
        }

        public static FlowLayoutPanel ButtonBar(params Control[] buttons)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Padding = new Padding(10, 8, 10, 8),
                BackColor = Surface
            };
            p.Paint += (s, e) => e.Graphics.DrawLine(new Pen(Border), 0, 0, p.Width, 0);
            p.Controls.AddRange(buttons);
            return p;
        }

        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                GridColor = Border
            };
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(241, 245, 249);
            g.ColumnHeadersDefaultCellStyle.Font = BoldFont;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 10, 8, 10);
            g.DefaultCellStyle.Font = BaseFont;
            g.DefaultCellStyle.ForeColor = TextColor;
            g.DefaultCellStyle.SelectionBackColor = PrimaryLight;
            g.DefaultCellStyle.SelectionForeColor = TextColor;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
            g.RowTemplate.Height = 38;
            return g;
        }

        /// <summary>Affiche une liste dans la grille ; la colonne « Id » est masquée.</summary>
        public static void Bind(DataGridView grid, IList data)
        {
            grid.DataSource = null;
            grid.DataSource = data;
            foreach (DataGridViewColumn c in grid.Columns)
            {
                if (c.Name == "Id" || c.Name.EndsWith("Id")) c.Visible = false;
                if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "N2";
                if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
            }
        }

        public static int? SelectedId(DataGridView grid, string column = "Id")
        {
            if (grid.CurrentRow == null || !grid.Columns.Contains(column)) return null;
            object v = grid.CurrentRow.Cells[column].Value;
            return v == null ? (int?)null : Convert.ToInt32(v);
        }

        public static string Money(decimal amount)
        {
            // Prix ronds sans décimales (« 6 200 DH »), sinon deux décimales.
            return amount.ToString(amount == decimal.Truncate(amount) ? "N0" : "N2") + " DH";
        }

        public static void Error(Exception ex)
        {
            string msg = ex is System.Data.SqlClient.SqlException
                ? "Erreur de base de données :\n" + ex.Message
                : ex.Message;
            MessageBox.Show(msg, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void Info(string msg)
        {
            MessageBox.Show(msg, "Marketplace", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static bool Confirm(string msg)
        {
            return MessageBox.Show(msg, "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        /// <summary>Onglets dessinés à plat, l'onglet actif est souligné en bleu.</summary>
        public static void StyleTabs(TabControl tabs)
        {
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.ItemSize = new Size(150, 40);
            tabs.DrawItem += (s, e) =>
            {
                var page = tabs.TabPages[e.Index];
                bool selected = e.Index == tabs.SelectedIndex;
                var g = e.Graphics;
                g.FillRectangle(new SolidBrush(Surface), e.Bounds);
                if (selected)
                    g.FillRectangle(new SolidBrush(Primary), e.Bounds.Left + 8, e.Bounds.Bottom - 3, e.Bounds.Width - 16, 3);
                TextRenderer.DrawText(g, page.Text, selected ? BoldFont : BaseFont, e.Bounds,
                    selected ? Primary : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            foreach (TabPage p in tabs.TabPages) p.BackColor = Background;
            tabs.ControlAdded += (s, e) => { var p = e.Control as TabPage; if (p != null) p.BackColor = Background; };
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // ---------- Images ----------

        public static Image ImageFromBytes(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            using (var ms = new MemoryStream(data))
            using (var img = Image.FromStream(ms))
                return new Bitmap(img);   // copie : le flux peut être fermé
        }

        /// <summary>
        /// Vignette de taille fixe qui remplit tout le cadre (l'image est recadrée au centre),
        /// comme les photos d'annonces sur les sites de petites annonces.
        /// </summary>
        public static Bitmap CoverThumbnail(byte[] data, int width, int height)
        {
            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(241, 245, 249));
                Image src = null;
                try { src = ImageFromBytes(data); } catch (ArgumentException) { src = null; }
                if (src == null)
                {
                    TextRenderer.DrawText(g, "Pas de photo", SubtitleFont, new Rectangle(0, 0, width, height), Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    return bmp;
                }
                using (src)
                {
                    double scale = Math.Max((double)width / src.Width, (double)height / src.Height);
                    int w = (int)Math.Ceiling(src.Width * scale), h = (int)Math.Ceiling(src.Height * scale);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(src, (width - w) / 2, (height - h) / 2, w, h);
                }
            }
            return bmp;
        }

        /// <summary>Charge une image depuis un fichier, la réduit (max 1000 px) et la convertit en JPEG.</summary>
        public static byte[] LoadAndShrinkImage(string path, int maxSide = 1000)
        {
            using (var src = Image.FromFile(path))
            {
                double ratio = Math.Min(1.0, (double)maxSide / Math.Max(src.Width, src.Height));
                int w = Math.Max(1, (int)(src.Width * ratio));
                int h = Math.Max(1, (int)(src.Height * ratio));
                using (var bmp = new Bitmap(w, h))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.Clear(Color.White);
                        g.DrawImage(src, 0, 0, w, h);
                    }
                    using (var ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Jpeg);
                        return ms.ToArray();
                    }
                }
            }
        }
    }
}
