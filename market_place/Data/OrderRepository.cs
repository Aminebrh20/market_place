using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using market_place.Models;

namespace market_place.Data
{
    public class OrderRepository
    {
        private const string SelectBase =
            @"SELECT o.Id, o.BuyerId, b.UserName AS BuyerName, o.ListingId, l.Title AS ListingTitle,
                     l.SellerId, s.UserName AS SellerName, o.Quantity, o.UnitPrice, o.Total,
                     o.Address, o.Status, o.CreatedAt
              FROM dbo.Orders o
              JOIN dbo.Listings l ON l.Id = o.ListingId
              JOIN dbo.Users b ON b.Id = o.BuyerId
              JOIN dbo.Users s ON s.Id = l.SellerId ";

        /// <summary>
        /// Passe une commande dans une transaction : vérifie le stock, le décrémente,
        /// marque l'annonce « Vendue » quand il tombe à zéro, puis crée la commande.
        /// </summary>
        public int PlaceOrder(int buyerId, int listingId, int quantity, string address)
        {
            if (quantity <= 0) throw new ArgumentException("La quantité doit être positive.");

            using (var cn = Db.Open())
            using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    decimal price;
                    int sellerId, stock;
                    string status;
                    using (var cmd = new SqlCommand(
                        "SELECT SellerId, Price, Quantity, Status FROM dbo.Listings WITH (UPDLOCK) WHERE Id = @id", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", listingId);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Cette annonce n'existe plus.");
                            sellerId = (int)r["SellerId"];
                            price = (decimal)r["Price"];
                            stock = (int)r["Quantity"];
                            status = (string)r["Status"];
                        }
                    }

                    if (sellerId == buyerId) throw new InvalidOperationException("Vous ne pouvez pas acheter votre propre annonce.");
                    if (status != ListingStatus.Active) throw new InvalidOperationException("Cette annonce n'est plus disponible.");
                    if (stock < quantity) throw new InvalidOperationException("Stock insuffisant (" + stock + " disponible(s)).");

                    using (var cmd = new SqlCommand(
                        @"UPDATE dbo.Listings
                          SET Quantity = Quantity - @q,
                              Status = CASE WHEN Quantity - @q = 0 THEN @sold ELSE Status END
                          WHERE Id = @id", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@q", quantity);
                        cmd.Parameters.AddWithValue("@sold", ListingStatus.Sold);
                        cmd.Parameters.AddWithValue("@id", listingId);
                        cmd.ExecuteNonQuery();
                    }

                    int orderId;
                    using (var cmd = new SqlCommand(
                        @"INSERT INTO dbo.Orders (BuyerId, ListingId, Quantity, UnitPrice, Address, Status)
                          OUTPUT INSERTED.Id VALUES (@b, @l, @q, @p, @a, @st)", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@b", buyerId);
                        cmd.Parameters.AddWithValue("@l", listingId);
                        cmd.Parameters.AddWithValue("@q", quantity);
                        cmd.Parameters.AddWithValue("@p", price);
                        cmd.Parameters.AddWithValue("@a", (object)address ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@st", OrderStatus.Pending);
                        orderId = (int)cmd.ExecuteScalar();
                    }

                    tx.Commit();
                    return orderId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public List<Order> GetPurchases(int buyerId)
        {
            return Query(SelectBase + "WHERE o.BuyerId = @u ORDER BY o.CreatedAt DESC", Db.P("@u", buyerId));
        }

        public List<Order> GetSales(int sellerId)
        {
            return Query(SelectBase + "WHERE l.SellerId = @u ORDER BY o.CreatedAt DESC", Db.P("@u", sellerId));
        }

        /// <summary>Le vendeur change le statut (Expédiée, Livrée…).</summary>
        public void UpdateStatusAsSeller(int orderId, int sellerId, string status)
        {
            Db.Execute(
                @"UPDATE o SET o.Status = @st
                  FROM dbo.Orders o JOIN dbo.Listings l ON l.Id = o.ListingId
                  WHERE o.Id = @id AND l.SellerId = @s AND o.Status <> @cancelled",
                Db.P("@st", status), Db.P("@id", orderId), Db.P("@s", sellerId),
                Db.P("@cancelled", OrderStatus.Cancelled));
        }

        /// <summary>L'acheteur annule une commande encore en attente ; le stock est rendu.</summary>
        public bool CancelAsBuyer(int orderId, int buyerId)
        {
            object r = Db.Scalar(
                @"SET XACT_ABORT ON;
                  BEGIN TRAN;
                  DECLARE @lid INT, @q INT;
                  SELECT @lid = ListingId, @q = Quantity FROM dbo.Orders WITH (UPDLOCK)
                  WHERE Id = @id AND BuyerId = @b AND Status = @pending;
                  IF @lid IS NULL BEGIN ROLLBACK; SELECT 0; RETURN; END
                  UPDATE dbo.Orders SET Status = @cancelled WHERE Id = @id;
                  UPDATE dbo.Listings SET Quantity = Quantity + @q,
                         Status = CASE WHEN Status = @sold THEN @active ELSE Status END
                  WHERE Id = @lid;
                  COMMIT;
                  SELECT 1;",
                Db.P("@id", orderId), Db.P("@b", buyerId), Db.P("@pending", OrderStatus.Pending),
                Db.P("@cancelled", OrderStatus.Cancelled), Db.P("@sold", ListingStatus.Sold),
                Db.P("@active", ListingStatus.Active));
            return r != null && Convert.ToInt32(r) == 1;
        }

        private static List<Order> Query(string sql, params SqlParameter[] ps)
        {
            var list = new List<Order>();
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn, sql, ps))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new Order
                    {
                        Id = (int)r["Id"],
                        BuyerId = (int)r["BuyerId"],
                        BuyerName = (string)r["BuyerName"],
                        ListingId = (int)r["ListingId"],
                        ListingTitle = (string)r["ListingTitle"],
                        SellerId = (int)r["SellerId"],
                        SellerName = (string)r["SellerName"],
                        Quantity = (int)r["Quantity"],
                        UnitPrice = (decimal)r["UnitPrice"],
                        Total = (decimal)r["Total"],
                        Address = Db.Str(r, "Address"),
                        Status = (string)r["Status"],
                        CreatedAt = (DateTime)r["CreatedAt"]
                    });
                }
            }
            return list;
        }
    }
}
