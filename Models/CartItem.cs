using System;

namespace PhoneShop.Models
{
    [Serializable]
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public string PathImage { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string TypeName { get; set; }
        public decimal SubTotal => Price * Quantity;
    }
}
