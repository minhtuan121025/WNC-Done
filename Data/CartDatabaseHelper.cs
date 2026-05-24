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
        // CART / ORDER CREATION  —  toàn bộ PlaceOrder trong 1 transaction
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// FIX: Tạo đơn + chi tiết + trừ tồn kho trong 1 transaction duy nhất.
        /// Nếu bất kỳ bước nào lỗi → rollback toàn bộ, không có đơn nửa vời.
        /// Trả về OrderID > 0 nếu thành công, 0 nếu thất bại.
        /// </summary>
        public static int CreateOrderFull(
            int userId, decimal totalPrice, string note,
            List<CartItem> items)
        {
            using (var conn = Conn())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Tạo đơn hàng
                        int orderId;
                        using (var cmd = new SqlCommand(
                            @"INSERT INTO Orders(UserID, TotalPrice, Status, Note, CreateDate)
                              OUTPUT INSERTED.OrderID
                              VALUES(@uid, @total, N'Chờ xử lý', @note, GETDATE())", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@uid",   userId);
                            cmd.Parameters.AddWithValue("@total", totalPrice);
                            cmd.Parameters.AddWithValue("@note",
                                string.IsNullOrEmpty(note) ? (object)DBNull.Value : note);
                            orderId = (int)cmd.ExecuteScalar();
                        }

                        // 2. Thêm chi tiết + trừ tồn kho từng sản phẩm
                        foreach (var item in items)
                        {
                            // Insert OrderDetail
                            using (var cmd = new SqlCommand(
                                @"INSERT INTO OrderDetail(OrderID, ProductID, Quantity, Price)
                                  VALUES(@oid, @pid, @qty, @price)", conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@oid",   orderId);
                                cmd.Parameters.AddWithValue("@pid",   item.ProductID);
                                cmd.Parameters.AddWithValue("@qty",   item.Quantity);
                                cmd.Parameters.AddWithValue("@price", item.Price);
                                cmd.ExecuteNonQuery();
                            }

                            // Trừ tồn kho (không âm)
                            using (var cmd = new SqlCommand(
                                @"UPDATE Product
                                  SET    Quantity = CASE WHEN Quantity - @amount < 0
                                                         THEN 0 ELSE Quantity - @amount END
                                  WHERE  ProductID = @pid", conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@pid",    item.ProductID);
                                cmd.Parameters.AddWithValue("@amount", item.Quantity);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();
                        return orderId;
                    }
                    catch
                    {
                        tran.Rollback();
                        return 0;
                    }
                }
            }
        }
    }
}
