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
        public static readonly Color Primary = Color.FromArgb(15, 118, 110);      // vert canard
        public static readonly Color PrimaryDark = Color.FromArgb(17, 94, 89);
        public static readonly Color Accent = Color.FromArgb(234, 88, 12);        // orange (prix)
        public static readonly Color Background = Color.FromArgb(248, 250, 252);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);

        public static readonly Font BaseFont = new Font("Segoe UI", 10F);
        public static readonly Font TitleFont = new Font("Segoe UI Semibold", 16F);
        public static readonly Font SubtitleFont = new Font("Segoe UI Semibold", 12F);
        public static readonly Font PriceFont = new Font("Segoe UI", 18F, FontStyle.Bold);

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
                Padding = new Padding(10, 4, 10, 4),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(4),
                BackColor = primary ? Primary : Color.White,
                ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59)
            };
            b.FlatAppearance.BorderColor = primary ? Primary : Border;
            b.FlatAppearance.MouseOverBackColor = primary ? PrimaryDark : Color.FromArgb(241, 245, 249);
            return b;
        }

        public static Label Label(string text, Font font = null, Color? color = null)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = font ?? BaseFont,
                ForeColor = color ?? Color.FromArgb(30, 41, 59),
                Margin = new Padding(4, 8, 4, 4)
            };
        }

        public static TextBox TextBox(int width = 260, bool password = false)
        {
            return new TextBox { Width = width, UseSystemPasswordChar = password, Margin = new Padding(4) };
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
                Padding = new Padding(8),
                BackColor = Color.White
            };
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
            g.ColumnHeadersDefaultCellStyle.BackColor = Primary;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(4);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 251, 241);
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.DefaultCellStyle.Padding = new Padding(2);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            g.RowTemplate.Height = 28;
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
            return amount.ToString("N2") + " DA";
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

        // ---------- Images ----------

        public static Image ImageFromBytes(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            using (var ms = new MemoryStream(data))
            using (var img = Image.FromStream(ms))
                return new Bitmap(img);   // copie : le flux peut être fermé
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
