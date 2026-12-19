using System;

namespace ShoeShop
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int StockId { get; set; }
        public int Quantity { get; set; }
    }
}
