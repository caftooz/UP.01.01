using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using ShoeShop.Helpers;
using ShoeShop.Models;
using ShoeShop.Services;

namespace ShoeShop.Windows
{
    public partial class OrderEditWindow : Window
    {
        private readonly int? orderId;
        private readonly ObservableCollection<ItemLine> lines;

        public OrderEditWindow(int? id)
        {
            if (!SessionService.CanManageOrders)
                throw new UnauthorizedAccessException("Недостаточно прав.");
            InitializeComponent();
            orderId = id;
            MaxHeight = SystemParameters.WorkArea.Height;
            Title = id.HasValue ? "Редактирование заказа" : "Добавление заказа";
            DeleteButton.Visibility = id.HasValue ? Visibility.Visible : Visibility.Collapsed;
            IdLabel.Visibility = id.HasValue ? Visibility.Visible : Visibility.Collapsed;
            IdTextBox.Visibility = id.HasValue ? Visibility.Visible : Visibility.Collapsed;
            IdRow.Height = id.HasValue ? GridLength.Auto : new GridLength(0);
            using (var db = new ShoeShopEntities())
            {
                var order = id.HasValue ? db.Orders.Find(id.Value) : new Order { OrderDate = DateTime.Today, DeliveryDate = DateTime.Today };
                if (order == null)
                    throw new InvalidOperationException("Заказ не найден.");
                PersonComboBox.ItemsSource = db.People.OrderBy(x => x.FullName).ToList();
                AddressComboBox.ItemsSource = db.PickupPoints.OrderBy(x => x.Address).ToList();
                StatusComboBox.ItemsSource = db.Statuses.OrderBy(x => x.Name).ToList();
                IdTextBox.Text = order.Id.ToString();
                PersonComboBox.SelectedValue = order.PersonId;
                AddressComboBox.SelectedValue = order.PickupPointId;
                StatusComboBox.SelectedValue = order.StatusId;
                OrderDatePicker.SelectedDate = order.OrderDate;
                DeliveryDatePicker.SelectedDate = order.DeliveryDate;
                CodeTextBox.Text = order.PickupCode.ToString();
                var articles = db.Products.ToDictionary(x => x.Id, x => x.Article);
                var existing = id.HasValue ? db.OrderItems.Where(x => x.OrderId == order.Id).ToList()
                    : new System.Collections.Generic.List<OrderItem>();
                var existingIds = existing.Select(x => x.StockId).ToList();
                StockColumn.ItemsSource = db.Stocks.ToList()
                    .Where(x => x.Size.HasValue || existingIds.Contains(x.Id))
                    .OrderBy(x => articles[x.ProductId]).ThenBy(x => x.Size)
                    .Select(x => new StockOption
                    {
                        Id = x.Id,
                        Label = articles[x.ProductId] + " — " + (x.Size.HasValue ? "размер " + x.Size.Value : "размер не указан")
                    }).ToList();
                lines = new ObservableCollection<ItemLine>(existing.Select(x => new ItemLine { StockId = x.StockId, Quantity = x.Quantity }));
                ItemsGrid.ItemsSource = lines;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e) => Dialogs.Run(Save);

        private void Save()
        {
            if (!SessionService.CanManageOrders)
                return;
            FormFields.CommitGrid(ItemsGrid);
            var person = FormFields.Selected(PersonComboBox);
            var address = FormFields.Selected(AddressComboBox);
            var status = FormFields.Selected(StatusComboBox);
            var date = OrderDatePicker.SelectedDate;
            var delivery = DeliveryDatePicker.SelectedDate;
            if (!date.HasValue || !delivery.HasValue)
                throw new InvalidOperationException("Укажите дату заказа и дату выдачи.");
            if (delivery.Value < date.Value)
                throw new InvalidOperationException("Дата выдачи не может быть раньше даты заказа.");
            if (!int.TryParse(CodeTextBox.Text, out int code) || code <= 0)
                throw new InvalidOperationException("Код должен быть положительным числом.");
            using (var db = new ShoeShopEntities())
            {
                var order = orderId.HasValue ? db.Orders.Find(orderId.Value) : new Order();
                if (order == null)
                    throw new InvalidOperationException("Заказ больше не существует.");
                var validIds = db.Stocks.Where(x => x.Size.HasValue).Select(x => x.Id).ToList();
                if (lines.Count == 0 || lines.Any(x => !x.StockId.HasValue ||
                    !validIds.Contains(x.StockId.Value) || x.Quantity <= 0) ||
                    lines.GroupBy(x => x.StockId).Any(g => g.Count() > 1))
                    throw new InvalidOperationException("Выберите существующий размер для каждой позиции, укажите положительное количество. Одинаковые артикул и размер не должны повторяться.");
                using (var tx = db.Database.BeginTransaction())
                {
                    order.PersonId = person;
                    order.PickupPointId = address;
                    order.StatusId = status;
                    order.OrderDate = date;
                    order.DeliveryDate = delivery.Value;
                    order.PickupCode = code;
                    if (!orderId.HasValue)
                        db.Orders.Add(order);
                    db.SaveChanges();
                    db.OrderItems.RemoveRange(db.OrderItems.Where(x => x.OrderId == order.Id).ToList());
                    db.SaveChanges();
                    foreach (var line in lines)
                        db.OrderItems.Add(new OrderItem { OrderId = order.Id, StockId = line.StockId.Value, Quantity = line.Quantity });
                    db.SaveChanges();
                    tx.Commit();
                }
            }
            DialogResult = true;
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.Run(() =>
            {
                if (!SessionService.CanManageOrders || !orderId.HasValue)
                    return;
                using (var db = new ShoeShopEntities())
                {
                    var order = db.Orders.Find(orderId.Value);
                    if (order == null)
                        throw new InvalidOperationException("Заказ не найден.");
                    if (!Dialogs.Confirm("Удалить заказ №" + order.Id + "?"))
                        return;
                    using (var tx = db.Database.BeginTransaction())
                    {
                        db.OrderItems.RemoveRange(db.OrderItems.Where(x => x.OrderId == order.Id).ToList());
                        db.Orders.Remove(order);
                        db.SaveChanges();
                        tx.Commit();
                    }
                }
                DialogResult = true;
            });
        }
    }
}
