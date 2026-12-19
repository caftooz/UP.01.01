using System;

namespace ShoeShop
{
    public class Stock
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int? Size { get; set; }
        public int Quantity { get; set; }
    }
}
