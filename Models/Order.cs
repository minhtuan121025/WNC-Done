using System;
using System.Collections.Generic;

namespace PhoneShop.Models
{
    [Serializable]
    public class Order
    {
        public int OrderID { get; set; }
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
        public DateTime CreateDate { get; set; }
        public List<OrderDetailItem> Details { get; set; }
    }

    public class OrderDetailItem
    {
        public int OrderDetailID { get; set; }
        public int OrderID { get; set; }
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public string PathImage { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal SubTotal => Price * Quantity;
    }
}
