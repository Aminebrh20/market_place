using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text;
using market_place.Models;

namespace market_place.Data
{
    public class ListingRepository
    {
        // {0} : rien, ou ", l.Image" quand on a besoin des photos (fiche, cartes de l'onglet Acheter).
        private const string SelectBase =
            @"SELECT l.Id, l.SellerId, COALESCE(u.FullName, u.UserName) AS SellerName, u.City AS SellerCity,
                     l.CategoryId, c.Name AS CategoryName, l.Title, l.Description, l.Price,
                     l.Quantity, l.Condition, l.City, l.Status, l.CreatedAt {0}
              FROM dbo.Listings l
              JOIN dbo.Users u ON u.Id = l.SellerId
              JOIN dbo.Categories c ON c.Id = l.CategoryId ";

        public List<Listing> Search(ListingSearch s)
        {
            // Avec les photos : l'onglet « Acheter » affiche une vignette par annonce.
            var sql = new StringBuilder(string.Format(SelectBase, ", l.Image"));
            sql.Append("WHERE l.Status = @status AND l.Quantity > 0 ");
            var ps = new List<SqlParameter> { Db.P("@status", ListingStatus.Active) };

            if (!string.IsNullOrWhiteSpace(s.Text))
            {
                sql.Append("AND (l.Title LIKE @text OR l.Description LIKE @text) ");
                ps.Add(Db.P("@text", "%" + s.Text.Trim() + "%"));
            }
            if (s.CategoryId.HasValue)
            {
                sql.Append("AND l.CategoryId = @cat ");
                ps.Add(Db.P("@cat", s.CategoryId.Value));
            }
            if (s.MinPrice.HasValue)
            {
                sql.Append("AND l.Price >= @min ");
                ps.Add(Db.P("@min", s.MinPrice.Value));
            }
            if (s.MaxPrice.HasValue)
            {
                sql.Append("AND l.Price <= @max ");
                ps.Add(Db.P("@max", s.MaxPrice.Value));
            }
            if (!string.IsNullOrWhiteSpace(s.City))
            {
                sql.Append("AND l.City LIKE @city ");
                ps.Add(Db.P("@city", "%" + s.City.Trim() + "%"));
            }
            if (s.ExcludeSellerId.HasValue)
            {
                sql.Append("AND l.SellerId <> @me ");
                ps.Add(Db.P("@me", s.ExcludeSellerId.Value));
            }

            switch (s.SortBy)
            {
                case "price_asc": sql.Append("ORDER BY l.Price ASC, l.CreatedAt DESC"); break;
                case "price_desc": sql.Append("ORDER BY l.Price DESC, l.CreatedAt DESC"); break;
                default: sql.Append("ORDER BY l.CreatedAt DESC"); break;
            }

            return Query(sql.ToString(), true, ps.ToArray());
        }

        public List<Listing> GetBySeller(int sellerId)
        {
            return Query(string.Format(SelectBase, "") +
                "WHERE l.SellerId = @s ORDER BY l.CreatedAt DESC", false, Db.P("@s", sellerId));
        }

        public Listing GetById(int id)
        {
            var list = Query(string.Format(SelectBase, ", l.Image") + "WHERE l.Id = @id", true, Db.P("@id", id));
            return list.Count > 0 ? list[0] : null;
        }

        public int Create(Listing l)
        {
            return (int)Db.Scalar(
                @"INSERT INTO dbo.Listings (SellerId, CategoryId, Title, Description, Price, Quantity, Condition, City, Image, Status)
                  OUTPUT INSERTED.Id
                  VALUES (@seller, @cat, @title, @desc, @price, @qty, @cond, @city, @img, @status)",
                Db.P("@seller", l.SellerId), Db.P("@cat", l.CategoryId), Db.P("@title", l.Title),
                Db.P("@desc", l.Description), Db.P("@price", l.Price), Db.P("@qty", l.Quantity),
                Db.P("@cond", l.Condition), Db.P("@city", l.City), Db.Image("@img", l.Image),
                Db.P("@status", ListingStatus.Active));
        }

        /// <summary>Met à jour une annonce ; seul son vendeur peut le faire.</summary>
        public void Update(Listing l)
        {
            int n = Db.Execute(
                @"UPDATE dbo.Listings SET CategoryId = @cat, Title = @title, Description = @desc, Price = @price,
                         Quantity = @qty, Condition = @cond, City = @city, Image = @img,
                         Status = CASE WHEN Status = @sold AND @qty > 0 THEN @active ELSE Status END
                  WHERE Id = @id AND SellerId = @seller",
                Db.P("@cat", l.CategoryId), Db.P("@title", l.Title), Db.P("@desc", l.Description),
                Db.P("@price", l.Price), Db.P("@qty", l.Quantity), Db.P("@cond", l.Condition),
                Db.P("@city", l.City), Db.Image("@img", l.Image), Db.P("@id", l.Id), Db.P("@seller", l.SellerId),
                Db.P("@sold", ListingStatus.Sold), Db.P("@active", ListingStatus.Active));
            if (n == 0) throw new InvalidOperationException("Annonce introuvable ou vous n'en êtes pas le vendeur.");
        }

        public void SetStatus(int listingId, int sellerId, string status)
        {
            Db.Execute("UPDATE dbo.Listings SET Status = @st WHERE Id = @id AND SellerId = @s",
                Db.P("@st", status), Db.P("@id", listingId), Db.P("@s", sellerId));
        }

        /// <summary>
        /// Supprime l'annonce si elle n'a ni commande ni message ; sinon elle est seulement retirée
        /// (pour garder l'historique). Renvoie true si elle a été réellement supprimée.
        /// </summary>
        public bool DeleteOrWithdraw(int listingId, int sellerId)
        {
            object r = Db.Scalar(
                @"IF EXISTS (SELECT 1 FROM dbo.Orders WHERE ListingId = @id)
                     OR EXISTS (SELECT 1 FROM dbo.Messages WHERE ListingId = @id)
                  BEGIN
                      UPDATE dbo.Listings SET Status = @withdrawn WHERE Id = @id AND SellerId = @s;
                      SELECT 0;
                  END
                  ELSE
                  BEGIN
                      DELETE FROM dbo.Listings WHERE Id = @id AND SellerId = @s;
                      SELECT 1;
                  END",
                Db.P("@id", listingId), Db.P("@s", sellerId), Db.P("@withdrawn", ListingStatus.Withdrawn));
            return Convert.ToInt32(r) == 1;
        }

        private static List<Listing> Query(string sql, bool withImage, params SqlParameter[] ps)
        {
            var list = new List<Listing>();
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn, sql, ps))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new Listing
                    {
                        Id = (int)r["Id"],
                        SellerId = (int)r["SellerId"],
                        SellerName = (string)r["SellerName"],
                        SellerCity = Db.Str(r, "SellerCity"),
                        CategoryId = (int)r["CategoryId"],
                        CategoryName = (string)r["CategoryName"],
                        Title = (string)r["Title"],
                        Description = Db.Str(r, "Description"),
                        Price = (decimal)r["Price"],
                        Quantity = (int)r["Quantity"],
                        Condition = (string)r["Condition"],
                        City = Db.Str(r, "City"),
                        Status = (string)r["Status"],
                        CreatedAt = (DateTime)r["CreatedAt"],
                        Image = withImage ? Db.Bytes(r, "Image") : null
                    });
                }
            }
            return list;
        }
    }
}
