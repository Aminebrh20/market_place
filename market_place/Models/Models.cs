using System;

namespace market_place.Models
{
    public class User
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string City { get; set; }
        public DateTime CreatedAt { get; set; }

        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(FullName) ? UserName : FullName; }
        }
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public override string ToString() { return Name; }
    }

    public static class ListingStatus
    {
        public const string Active = "Active";
        public const string Sold = "Vendue";
        public const string Withdrawn = "Retirée";
    }

    public static class OrderStatus
    {
        public const string Pending = "En attente";
        public const string Shipped = "Expédiée";
        public const string Delivered = "Livrée";
        public const string Cancelled = "Annulée";

        public static readonly string[] All = { Pending, Shipped, Delivered, Cancelled };
    }

    public class Listing
    {
        public int Id { get; set; }
        public int SellerId { get; set; }
        public string SellerName { get; set; }
        public string SellerCity { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Condition { get; set; }
        public string City { get; set; }
        public byte[] Image { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class Order
    {
        public int Id { get; set; }
        public int BuyerId { get; set; }
        public string BuyerName { get; set; }
        public int ListingId { get; set; }
        public string ListingTitle { get; set; }
        public int SellerId { get; set; }
        public string SellerName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class Message
    {
        public int Id { get; set; }
        public int ListingId { get; set; }
        public int SenderId { get; set; }
        public string SenderName { get; set; }
        public int ReceiverId { get; set; }
        public string Body { get; set; }
        public bool IsRead { get; set; }
        public DateTime SentAt { get; set; }
    }

    /// <summary>Une conversation = une annonce + l'autre utilisateur.</summary>
    public class Conversation
    {
        public int ListingId { get; set; }
        public string ListingTitle { get; set; }
        public int OtherUserId { get; set; }
        public string OtherUserName { get; set; }
        public string LastMessage { get; set; }
        public DateTime LastDate { get; set; }
        public int Unread { get; set; }
    }

    /// <summary>Critères de recherche des annonces.</summary>
    public class ListingSearch
    {
        public string Text { get; set; }
        public int? CategoryId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string City { get; set; }
        public string SortBy { get; set; }   // "recent", "price_asc", "price_desc"
        public int? ExcludeSellerId { get; set; }
    }
}
