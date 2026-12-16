using System.Collections.Generic;
using market_place.Models;

namespace market_place.Data
{
    public class CategoryRepository
    {
        public List<Category> GetAll()
        {
            var list = new List<Category>();
            using (var cn = Db.Open())
            using (var cmd = Db.Command(cn, "SELECT Id, Name FROM dbo.Categories ORDER BY Name"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    list.Add(new Category { Id = (int)r["Id"], Name = (string)r["Name"] });
            return list;
        }
    }
}
