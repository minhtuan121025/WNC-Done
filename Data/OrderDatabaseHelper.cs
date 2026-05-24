using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using PhoneShop.Models;

namespace PhoneShop.Data
{
    public partial class DatabaseHelper
    {
        // ═══════════════════════════════════════════════════════════
        // ORDER  (Admin + User)
        // ═══════════════════════════════════════════════════════════

        public static List<Order> GetAllOrders(string status = null)
        {
            var list = new List<Order>();
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"SELECT o.*, u.FullName, u.Username, u.Phone, u.Email
                  FROM   Orders o
                  LEFT JOIN Users u ON o.UserID = u.UserID
                  WHERE  (@status IS NULL OR o.Status = @status)
                  ORDER  BY o.CreateDate DESC", conn))
            {
                cmd.Parameters.AddWithValue("@status",
                    string.IsNullOrEmpty(status) ? (object)DBNull.Value : status);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(MapOrder(r));
            }
            return list;
        }

        // FIX: N+1 query → 1 query JOIN lấy luôn details
        public static List<Order> GetOrdersByUser(int userId)
        {
            var orders = new Dictionary<int, Order>();
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"SELECT o.*, u.FullName, u.Username, u.Phone, u.Email,
                         od.OrderDetailID, od.ProductID, od.Quantity, od.Price AS DetailPrice,
                         p.ProductName,    p.PathImage
                  FROM   Orders o
                  LEFT JOIN Users       u  ON o.UserID       = u.UserID
                  LEFT JOIN OrderDetail od ON od.OrderID      = o.OrderID
                  LEFT JOIN Product     p  ON p.ProductID    = od.ProductID
                  WHERE  o.UserID = @uid
                  ORDER  BY o.CreateDate DESC, od.OrderDetailID", conn))
            {
                cmd.Parameters.AddWithValue("@uid", userId);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int oid = (int)r["OrderID"];
                        if (!orders.ContainsKey(oid))
                        {
                            var o = MapOrder(r);
                            o.Details = new List<OrderDetailItem>();
                            orders[oid] = o;
                        }
                        if (r["OrderDetailID"] != DBNull.Value)
                            orders[oid].Details.Add(MapDetail(r));
                    }
                }
            }
            return new List<Order>(orders.Values);
        }

        public static Order GetOrderByID(int orderId)
        {
            Order order = null;
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                @"SELECT o.*, u.FullName, u.Username, u.Phone, u.Email,
                         od.OrderDetailID, od.ProductID, od.Quantity, od.Price AS DetailPrice,
                         p.ProductName,    p.PathImage
                  FROM   Orders o
                  LEFT JOIN Users       u  ON o.UserID    = u.UserID
                  LEFT JOIN OrderDetail od ON od.OrderID   = o.OrderID
                  LEFT JOIN Product     p  ON p.ProductID = od.ProductID
                  WHERE  o.OrderID = @id
                  ORDER  BY od.OrderDetailID", conn))
            {
                cmd.Parameters.AddWithValue("@id", orderId);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (order == null)
                        {
                            order = MapOrder(r);
                            order.Details = new List<OrderDetailItem>();
                        }
                        if (r["OrderDetailID"] != DBNull.Value)
                            order.Details.Add(MapDetail(r));
                    }
                }
            }
            return order;
        }

        public static bool UpdateOrderStatus(int orderId, string status)
        {
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                "UPDATE Orders SET Status=@s WHERE OrderID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@s",  status);
                cmd.Parameters.AddWithValue("@id", orderId);
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public static bool DeleteOrder(int orderId)
        {
            using (var conn = Conn())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        using (var cmd = new SqlCommand(
                            "DELETE FROM OrderDetail WHERE OrderID=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("@id", orderId); cmd.ExecuteNonQuery(); }

                        using (var cmd = new SqlCommand(
                            "DELETE FROM Orders WHERE OrderID=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("@id", orderId); cmd.ExecuteNonQuery(); }

                        tran.Commit();
                        return true;
                    }
                    catch { tran.Rollback(); throw; }
                }
            }
        }

        public static Dictionary<string, int> GetOrderStats()
        {
            var dict = new Dictionary<string, int>();
            using (var conn = Conn())
            using (var cmd = new SqlCommand(
                "SELECT Status, COUNT(1) AS Cnt FROM Orders GROUP BY Status", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        dict[r["Status"].ToString()] = (int)r["Cnt"];
            }
            return dict;
        }

        private static Order MapOrder(IDataReader r) => new Order
        {
            OrderID    = (int)r["OrderID"],
            UserID     = r["UserID"] == DBNull.Value ? 0 : (int)r["UserID"],
            FullName   = r["FullName"]?.ToString(),
            Username   = r["Username"]?.ToString(),
            Phone      = r["Phone"]?.ToString(),
            Email      = r["Email"]?.ToString(),
            TotalPrice = (decimal)r["TotalPrice"],
            Status     = r["Status"]?.ToString(),
            Note       = r["Note"]?.ToString(),
            CreateDate = (DateTime)r["CreateDate"]
        };

        private static OrderDetailItem MapDetail(IDataReader r) => new OrderDetailItem
        {
            OrderDetailID = (int)r["OrderDetailID"],
            OrderID       = (int)r["OrderID"],
            ProductID     = (int)r["ProductID"],
            ProductName   = r["ProductName"]?.ToString(),
            PathImage     = r["PathImage"]?.ToString(),
            Quantity      = (int)r["Quantity"],
            Price         = (decimal)r["DetailPrice"]
        };
    }
}
