using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using market_place.Models;

namespace market_place.Forms
{
    /// <summary>
    /// Carte d'annonce pour l'onglet « Acheter » : photo, titre, prix, ville et vendeur.
    /// Tout est dessiné dans OnPaint pour rester léger, même avec beaucoup d'annonces.
    /// </summary>
    public class ListingCard : Control
    {
        public const int CardWidth = 250;
        public const int CardHeight = 318;
        private const int ImageHeight = 170;
        private const int Radius = 10;

        private readonly Listing listing;
        private readonly Bitmap thumbnail;
        private bool hover;

        public int ListingId { get { return listing.Id; } }

        public ListingCard(Listing listing)
        {
            this.listing = listing;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(CardWidth, CardHeight);
            Margin = new Padding(10);
            Cursor = Cursors.Hand;
            BackColor = Ui.Background;
            thumbnail = Ui.CoverThumbnail(listing.Image, CardWidth - 2, ImageHeight);
            listing.Image = null; // l'image complète n'est plus utile : on garde seulement la vignette
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var card = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Ui.RoundedRect(card, Radius))
            {
                g.FillPath(Brushes.White, path);

                // Photo, coins supérieurs arrondis
                var state = g.Save();
                g.SetClip(path);
                g.DrawImage(thumbnail, 1, 1);
                g.Restore(state);

                using (var pen = new Pen(hover ? Ui.Primary : Ui.Border, hover ? 2f : 1f))
                    g.DrawPath(pen, path);
            }

            // Badge « état » sur la photo
            if (!string.IsNullOrEmpty(listing.Condition))
            {
                Size sz = TextRenderer.MeasureText(listing.Condition, Ui.SmallFont);
                var badge = new Rectangle(10, 10, sz.Width + 8, sz.Height + 4);
                using (var path = Ui.RoundedRect(badge, 6))
                using (var brush = new SolidBrush(Color.FromArgb(235, Ui.Sand)))
                    g.FillPath(brush, path);
                TextRenderer.DrawText(g, listing.Condition, Ui.SmallFont, badge, Ui.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            int x = 12, w = Width - 24, y = ImageHeight + 10;

            TextRenderer.DrawText(g, listing.Title, Ui.CardTitleFont, new Rectangle(x, y, w, 42), Ui.TextColor,
                TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            y += 46;

            TextRenderer.DrawText(g, Ui.Money(listing.Price), Ui.CardPriceFont, new Rectangle(x, y, w, 28), Ui.Accent,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            y += 32;

            string place = listing.City ?? listing.SellerCity ?? "Maroc";
            TextRenderer.DrawText(g, place + "  ·  " + listing.CategoryName, Ui.SmallFont, new Rectangle(x, y, w, 20),
                Ui.Muted, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            y += 22;

            TextRenderer.DrawText(g, "Vendeur : " + listing.SellerName, Ui.SmallFont, new Rectangle(x, y, w, 20),
                Ui.Muted, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) thumbnail.Dispose();
            base.Dispose(disposing);
        }
    }
}
