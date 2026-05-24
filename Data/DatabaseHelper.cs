using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Configuration;
using PhoneShop.Models;

namespace PhoneShop.Data
{
    public partial class DatabaseHelper
    {
        private static readonly string _connStr =
            WebConfigurationManager.ConnectionStrings["PhoneShopDB"].ConnectionString;

        // ── Tạo connection (dùng chung) ──────────────────────────────
        private static SqlConnection Conn() => new SqlConnection(_connStr);

        // ═══════════════════════════════════════════════════════════
        // PRODUCT
        // ═══════════════════════════════════════════════════════════

        public static PagedResult<Product> GetProductsPaged(
            int pageNumber, int pageSize,
            string searchTerm = null, int? productType = null)
        {
            var result = new PagedResult<Product>
            {
                Items      = new List<Product>(),
                PageNumber = pageNumber,
                PageSize   = pageSize,
                SearchTerm = searchTerm,
                FilterType = productType
            };

            using (var conn = Conn())
            using (var cmd  = new SqlCommand("sp_GetProductsPaged", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@PageNumber",  pageNumber);
                cmd.Parameters.AddWithValue("@PageSize",    pageSize);
                cmd.Parameters.AddWithValue("@SearchTerm",
                    string.IsNullOrEmpty(searchTerm) ? (object)DBNull.Value : searchTerm);
                cmd.Parameters.AddWithValue("@ProductType",
                    productType.HasValue ? (object)productType.Value : DBNull.Value);

                var total = new SqlParameter("@TotalRecords", SqlDbType.Int)
                    { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(total);

                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) result.Items.Add(MapProduct(r));

                result.TotalRecords = (int)total.Value;
            }
            return result;
        }

        public static Product GetProductByID(int id)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"SELECT p.*, pt.TypeName
                  FROM   Product p
                  LEFT JOIN ProductType pt ON p.ProductType = pt.ProductTypeID
                  WHERE  p.ProductID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    if (r.Read()) return MapProduct(r);
            }
            return null;
        }

        public static int InsertProduct(Product p)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"INSERT INTO Product
                      (ProductName,PathImage,ProductType,Quantity,Unit,Price,Description,CreateDate,UpdateDate)
                  OUTPUT INSERTED.ProductID
                  VALUES(@name,@img,@type,@qty,@unit,@price,@desc,GETDATE(),GETDATE())", conn))
            {
                AddProductParams(cmd, p);
                conn.Open();
                return (int)cmd.ExecuteScalar();
            }
        }

        public static bool UpdateProduct(Product p)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"UPDATE Product
                  SET ProductName=@name, PathImage=@img, ProductType=@type,
                      Quantity=@qty, Unit=@unit, Price=@price,
                      Description=@desc, UpdateDate=GETDATE()
                  WHERE ProductID=@id", conn))
            {
                AddProductParams(cmd, p);
                cmd.Parameters.AddWithValue("@id", p.ProductID);
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public static bool DeleteProduct(int id)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand("DELETE FROM Product WHERE ProductID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // FIX: transaction + parameterized — không SQL Injection
        public static bool DeleteMultipleProducts(List<int> ids)
        {
            if (ids == null || ids.Count == 0) return false;
            using (var conn = Conn())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var id in ids)
                        using (var cmd = new SqlCommand(
                            "DELETE FROM Product WHERE ProductID=@id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                        tran.Commit();
                        return true;
                    }
                    catch { tran.Rollback(); throw; }
                }
            }
        }

        public static int CopyProduct(int id)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"INSERT INTO Product
                      (ProductName,PathImage,ProductType,Quantity,Unit,Price,Description,CreateDate,UpdateDate)
                  OUTPUT INSERTED.ProductID
                  SELECT ProductName + N' (Copy)', PathImage, ProductType,
                         Quantity, Unit, Price, Description, GETDATE(), GETDATE()
                  FROM   Product WHERE ProductID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();
                var r = cmd.ExecuteScalar();
                return r != null ? (int)r : 0;
            }
        }

        // FIX: CASE WHEN tránh tồn kho âm
        public static void DecreaseProductQuantity(int productId, int amount)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"UPDATE Product
                  SET    Quantity = CASE WHEN Quantity - @amount < 0 THEN 0
                                         ELSE Quantity - @amount END
                  WHERE  ProductID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id",     productId);
                cmd.Parameters.AddWithValue("@amount", amount);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ═══════════════════════════════════════════════════════════
        // PRODUCT TYPE
        // ═══════════════════════════════════════════════════════════

        public static List<ProductType> GetAllProductTypes()
        {
            var list = new List<ProductType>();
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                "SELECT ProductTypeID, TypeName, Description FROM ProductType ORDER BY TypeName", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new ProductType
                        {
                            ProductTypeID = (int)r["ProductTypeID"],
                            TypeName      = r["TypeName"].ToString(),
                            Description   = r["Description"]?.ToString()
                        });
            }
            return list;
        }

        // ═══════════════════════════════════════════════════════════
        // USER / AUTH
        // ═══════════════════════════════════════════════════════════

        public static User GetUserByCredentials(string username, string passwordHash)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                "SELECT * FROM Users WHERE Username=@u AND Password=@p", conn))
            {
                cmd.Parameters.AddWithValue("@u", username);
                cmd.Parameters.AddWithValue("@p", passwordHash);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    if (r.Read()) return MapUser(r);
            }
            return null;
        }

        public static bool UsernameExists(string username)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                "SELECT COUNT(1) FROM Users WHERE Username=@u", conn))
            {
                cmd.Parameters.AddWithValue("@u", username);
                conn.Open();
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        // FIX: thêm N prefix cho N'User' — đúng NVARCHAR collation
        public static bool RegisterUser(User u)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"INSERT INTO Users(Username,Password,FullName,Email,Phone,Role,CreateDate)
                  VALUES(@u,@p,@fn,@em,@ph,N'User',GETDATE())", conn))
            {
                cmd.Parameters.AddWithValue("@u",  u.Username);
                cmd.Parameters.AddWithValue("@p",  u.Password);
                cmd.Parameters.AddWithValue("@fn", (object)(u.FullName ?? "") );
                cmd.Parameters.AddWithValue("@em", (object)(u.Email    ?? "") );
                cmd.Parameters.AddWithValue("@ph", (object)(u.Phone    ?? "") );
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ═══════════════════════════════════════════════════════════
        // PRIVATE HELPERS
        // ═══════════════════════════════════════════════════════════

        private static Product MapProduct(IDataReader r) => new Product
        {
            ProductID   = (int)r["ProductID"],
            ProductName = r["ProductName"].ToString(),
            PathImage   = r["PathImage"]?.ToString(),
            ProductType = r["ProductType"] == DBNull.Value ? (int?)null : (int)r["ProductType"],
            TypeName    = r.HasColumn("TypeName") ? r["TypeName"]?.ToString() : null,
            Quantity    = (int)r["Quantity"],
            Unit        = r["Unit"]?.ToString(),
            Price       = (decimal)r["Price"],
            Description = r["Description"]?.ToString(),
            CreateDate  = (DateTime)r["CreateDate"],
            UpdateDate  = (DateTime)r["UpdateDate"]
        };

        private static User MapUser(IDataReader r) => new User
        {
            UserID   = (int)r["UserID"],
            Username = r["Username"].ToString(),
            FullName = r["FullName"]?.ToString(),
            Email    = r["Email"]?.ToString(),
            Phone    = r["Phone"]?.ToString(),
            Role     = r["Role"].ToString()
        };

        private static void AddProductParams(SqlCommand cmd, Product p)
        {
            cmd.Parameters.AddWithValue("@name",  p.ProductName);
            cmd.Parameters.AddWithValue("@img",   (object)p.PathImage    ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@type",  p.ProductType.HasValue ? (object)p.ProductType.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@qty",   p.Quantity);
            cmd.Parameters.AddWithValue("@unit",  (object)p.Unit         ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@price", p.Price);
            cmd.Parameters.AddWithValue("@desc",  (object)p.Description  ?? DBNull.Value);
        }

        // FIX: Import Excel — insert nhiều sản phẩm trong 1 transaction
        public static void InsertProductsBulk(List<Product> products)
        {
            if (products == null || products.Count == 0) return;
            using (var conn = Conn())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var p in products)
                        using (var cmd = new SqlCommand(
                            @"INSERT INTO Product
                                  (ProductName,PathImage,ProductType,Quantity,Unit,Price,Description,CreateDate,UpdateDate)
                              VALUES(@name,@img,@type,@qty,@unit,@price,@desc,GETDATE(),GETDATE())", conn, tran))
                        {
                            AddProductParams(cmd, p);
                            cmd.ExecuteNonQuery();
                        }
                        tran.Commit();
                    }
                    catch { tran.Rollback(); throw; }
                }
            }
        }
    }

    public static class DataReaderExtensions
    {
        public static bool HasColumn(this IDataReader r, string col)
        {
            for (int i = 0; i < r.FieldCount; i++)
                if (r.GetName(i).Equals(col, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
