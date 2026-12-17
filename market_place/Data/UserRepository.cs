using System.Data.SqlClient;
using market_place.Models;

namespace market_place.Data
{
    public class UserRepository
    {
        private const string Columns = "Id, UserName, Email, PasswordHash, FullName, Phone, City, CreatedAt";

        /// <summary>
        /// Recherche exacte, sensible à la casse : « Amine » et « amine » sont deux identifiants différents.
        /// (La collation par défaut de SQL Server ignore la casse, d'où le COLLATE explicite.)
        /// </summary>
        public User GetByLogin(string userNameOrEmail)
        {
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn,
                "SELECT " + Columns + " FROM dbo.Users " +
                "WHERE UserName = @l COLLATE Latin1_General_CS_AS OR Email = @l COLLATE Latin1_General_CS_AS",
                Db.P("@l", userNameOrEmail)))
            using (var r = cmd.ExecuteReader())
                return r.Read() ? Map(r) : null;
        }

        public User GetById(int id)
        {
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn, "SELECT " + Columns + " FROM dbo.Users WHERE Id = @id", Db.P("@id", id)))
            using (var r = cmd.ExecuteReader())
                return r.Read() ? Map(r) : null;
        }

        public bool UserNameExists(string userName, int exceptId = 0)
        {
            return (int)Db.Scalar("SELECT COUNT(*) FROM dbo.Users WHERE UserName = @u AND Id <> @id",
                Db.P("@u", userName), Db.P("@id", exceptId)) > 0;
        }

        public bool EmailExists(string email, int exceptId = 0)
        {
            return (int)Db.Scalar("SELECT COUNT(*) FROM dbo.Users WHERE Email = @e AND Id <> @id",
                Db.P("@e", email), Db.P("@id", exceptId)) > 0;
        }

        public int Create(User u)
        {
            object id = Db.Scalar(
                @"INSERT INTO dbo.Users (UserName, Email, PasswordHash, FullName, Phone, City)
                  OUTPUT INSERTED.Id
                  VALUES (@u, @e, @p, @f, @ph, @c)",
                Db.P("@u", u.UserName), Db.P("@e", u.Email), Db.P("@p", u.PasswordHash),
                Db.P("@f", u.FullName), Db.P("@ph", u.Phone), Db.P("@c", u.City));
            return (int)id;
        }

        public void UpdateProfile(User u)
        {
            Db.Execute(
                @"UPDATE dbo.Users SET Email = @e, FullName = @f, Phone = @ph, City = @c WHERE Id = @id",
                Db.P("@e", u.Email), Db.P("@f", u.FullName), Db.P("@ph", u.Phone),
                Db.P("@c", u.City), Db.P("@id", u.Id));
        }

        public void UpdatePassword(int userId, string passwordHash)
        {
            Db.Execute("UPDATE dbo.Users SET PasswordHash = @p WHERE Id = @id",
                Db.P("@p", passwordHash), Db.P("@id", userId));
        }

        private static User Map(SqlDataReader r)
        {
            return new User
            {
                Id = (int)r["Id"],
                UserName = (string)r["UserName"],
                Email = (string)r["Email"],
                PasswordHash = (string)r["PasswordHash"],
                FullName = Db.Str(r, "FullName"),
                Phone = Db.Str(r, "Phone"),
                City = Db.Str(r, "City"),
                CreatedAt = (System.DateTime)r["CreatedAt"]
            };
        }
    }
}
