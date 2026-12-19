namespace ShoeShop.Models
{
    public class OrderRow
    {
        public int Id { get; set; }
        public string Client { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public string OrderDate { get; set; }
        public string DeliveryDate { get; set; }
        public int Code { get; set; }
        public string Items { get; set; }
        public string Articles { get; set; }
        public string Heading => "Артикул заказа: " + Articles;
        public string Number => "Заказ №" + Id;
        public string StatusText => "Статус заказа: " + Status;
        public string AddressText => "Адрес пункта выдачи: " + Address;
        public string OrderDateText => "Дата заказа: " + OrderDate;
        public string ClientText => "Клиент: " + Client + " | Код получения: " + Code;
    }
}
