using System;
using System.Collections.Generic;
using market_place.Models;

namespace market_place.Data
{
    public class MessageRepository
    {
        public void Send(int listingId, int senderId, int receiverId, string body)
        {
            if (senderId == receiverId) throw new InvalidOperationException("Vous ne pouvez pas vous écrire à vous-même.");
            Db.Execute(
                "INSERT INTO dbo.Messages (ListingId, SenderId, ReceiverId, Body) VALUES (@l, @s, @r, @b)",
                Db.P("@l", listingId), Db.P("@s", senderId), Db.P("@r", receiverId), Db.P("@b", body));
        }

        /// <summary>Messages échangés entre deux utilisateurs à propos d'une annonce.</summary>
        public List<Message> GetThread(int listingId, int userA, int userB)
        {
            var list = new List<Message>();
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn,
                @"SELECT m.Id, m.ListingId, m.SenderId, u.UserName AS SenderName, m.ReceiverId, m.Body, m.IsRead, m.SentAt
                  FROM dbo.Messages m JOIN dbo.Users u ON u.Id = m.SenderId
                  WHERE m.ListingId = @l
                    AND ((m.SenderId = @a AND m.ReceiverId = @b) OR (m.SenderId = @b AND m.ReceiverId = @a))
                  ORDER BY m.SentAt, m.Id",
                Db.P("@l", listingId), Db.P("@a", userA), Db.P("@b", userB)))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new Message
                    {
                        Id = (int)r["Id"],
                        ListingId = (int)r["ListingId"],
                        SenderId = (int)r["SenderId"],
                        SenderName = (string)r["SenderName"],
                        ReceiverId = (int)r["ReceiverId"],
                        Body = (string)r["Body"],
                        IsRead = (bool)r["IsRead"],
                        SentAt = (DateTime)r["SentAt"]
                    });
                }
            }
            return list;
        }

        public void MarkThreadRead(int listingId, int readerId, int otherUserId)
        {
            Db.Execute(
                "UPDATE dbo.Messages SET IsRead = 1 WHERE ListingId = @l AND ReceiverId = @me AND SenderId = @o AND IsRead = 0",
                Db.P("@l", listingId), Db.P("@me", readerId), Db.P("@o", otherUserId));
        }

        public int CountUnread(int userId)
        {
            return (int)Db.Scalar("SELECT COUNT(*) FROM dbo.Messages WHERE ReceiverId = @u AND IsRead = 0", Db.P("@u", userId));
        }

        /// <summary>Liste des conversations de l'utilisateur (une par annonce et par interlocuteur).</summary>
        public List<Conversation> GetConversations(int userId)
        {
            var list = new List<Conversation>();
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn,
                @"WITH conv AS (
                      SELECT m.*, CASE WHEN m.SenderId = @u THEN m.ReceiverId ELSE m.SenderId END AS OtherId
                      FROM dbo.Messages m
                      WHERE m.SenderId = @u OR m.ReceiverId = @u
                  ), ranked AS (
                      SELECT conv.*, ROW_NUMBER() OVER (PARTITION BY ListingId, OtherId ORDER BY SentAt DESC, Id DESC) AS rn,
                             SUM(CASE WHEN ReceiverId = @u AND IsRead = 0 THEN 1 ELSE 0 END)
                                 OVER (PARTITION BY ListingId, OtherId) AS Unread
                      FROM conv
                  )
                  SELECT r.ListingId, l.Title, r.OtherId, u.UserName AS OtherName, r.Body, r.SentAt, r.Unread
                  FROM ranked r
                  JOIN dbo.Listings l ON l.Id = r.ListingId
                  JOIN dbo.Users u ON u.Id = r.OtherId
                  WHERE r.rn = 1
                  ORDER BY r.SentAt DESC",
                Db.P("@u", userId)))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new Conversation
                    {
                        ListingId = (int)r["ListingId"],
                        ListingTitle = (string)r["Title"],
                        OtherUserId = (int)r["OtherId"],
                        OtherUserName = (string)r["OtherName"],
                        LastMessage = (string)r["Body"],
                        LastDate = (DateTime)r["SentAt"],
                        Unread = (int)r["Unread"]
                    });
                }
            }
            return list;
        }
    }
}
