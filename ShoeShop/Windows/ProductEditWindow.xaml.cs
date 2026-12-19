using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using ShoeShop.Helpers;
using ShoeShop.Models;
using ShoeShop.Services;

namespace ShoeShop.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? productId;
        private readonly ObservableCollection<SizeLine> lines;
        private string pendingPhoto;

        public ProductEditWindow(int? id)
        {
            if (!SessionService.CanManageProducts)
                throw new UnauthorizedAccessException("Недостаточно прав.");
            InitializeComponent();
            productId = id;
            MaxHeight = SystemParameters.WorkArea.Height;
            Title = id.HasValue ? "Редактирование товара" : "Добавление товара";
            IdPanel.Visibility = DeleteButton.Visibility = id.HasValue ? Visibility.Visible : Visibility.Collapsed;
            using (var db = new ShoeShopEntities())
            {
                var p = id.HasValue ? db.Products.Find(id.Value) : new Product();
                if (p == null)
                    throw new InvalidOperationException("Товар не найден.");
                CategoryComboBox.ItemsSource = db.Categories.OrderBy(x => x.Name).ToList();
                ManufacturerComboBox.ItemsSource = db.Manufacturers.OrderBy(x => x.Name).ToList();
                SupplierComboBox.ItemsSource = db.Suppliers.OrderBy(x => x.Name).ToList();
                UnitComboBox.ItemsSource = db.Units.OrderBy(x => x.Name).ToList();
                IdTextBox.Text = p.Id.ToString();
                ArticleTextBox.Text = p.Article;
                NameTextBox.Text = p.Name;
                CategoryComboBox.SelectedValue = p.CategoryId;
                ManufacturerComboBox.SelectedValue = p.ManufacturerId;
                SupplierComboBox.SelectedValue = p.SupplierId;
                UnitComboBox.SelectedValue = p.UnitId;
                PriceTextBox.Text = p.Price.ToString("F2");
                DiscountTextBox.Text = p.Discount.ToString();
                SizeRangeTextBox.Text = p.SizeRange;
                DescriptionTextBox.Text = p.Description;
                ProductImage.Source = ImageFiles.LoadPhoto(p.Photo);
                lines = new ObservableCollection<SizeLine>(id.HasValue
                    ? db.Stocks.Where(x => x.ProductId == p.Id && x.Size.HasValue).ToList().Select(x => new SizeLine { Size = x.Size.Value, Quantity = x.Quantity })
                    : Enumerable.Empty<SizeLine>());
                StockGrid.ItemsSource = lines;
            }
        }

        private void SelectPhoto_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.Run(() =>
            {
                var picker = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp" };
                if (picker.ShowDialog(this) != true)
                    return;
                ProductImage.Source = ImageFiles.LoadFile(picker.FileName);
                pendingPhoto = picker.FileName;
            });
        }

        private void Save_Click(object sender, RoutedEventArgs e) => Dialogs.Run(Save);

        private void Save()
        {
            if (!SessionService.CanManageProducts)
                return;
            FormFields.CommitGrid(StockGrid);
            var article = FormFields.Required(ArticleTextBox, 40);
            var name = FormFields.Required(NameTextBox, 150);
            var range = FormFields.Required(SizeRangeTextBox, 30);
            var description = FormFields.Required(DescriptionTextBox, 1000);
            var category = FormFields.Selected(CategoryComboBox);
            var manufacturer = FormFields.Selected(ManufacturerComboBox);
            var supplier = FormFields.Selected(SupplierComboBox);
            var unit = FormFields.Selected(UnitComboBox);
            if (!decimal.TryParse(PriceTextBox.Text, out decimal price) || price < 0 ||
                price > 9999999999.99m || decimal.Round(price, 2) != price)
                throw new InvalidOperationException("Цена должна быть неотрицательной, до двух знаков после запятой.");
            if (!int.TryParse(DiscountTextBox.Text, out int discount) || discount < 0 || discount > 100)
                throw new InvalidOperationException("Скидка от 0 до 100.");
            if (lines.Any(x => x.Size <= 0 || x.Quantity < 0) || lines.GroupBy(x => x.Size).Any(g => g.Count() > 1))
                throw new InvalidOperationException("Размеры должны быть положительными и уникальными, остаток — неотрицательным.");
            using (var db = new ShoeShopEntities())
            {
                var p = productId.HasValue ? db.Products.Find(productId.Value) : new Product();
                if (p == null)
                    throw new InvalidOperationException("Товар больше не существует.");
                var existingId = p.Id;
                if (db.Products.Any(x => x.Article == article && x.Id != existingId))
                    throw new InvalidOperationException("Артикул уже существует.");
                string oldPhoto = p.Photo;
                string newPhoto = pendingPhoto == null ? null : ImageFiles.SavePhoto(pendingPhoto);
                try
                {
                    using (var tx = db.Database.BeginTransaction())
                    {
                        p.Article = article;
                        p.Name = name;
                        p.CategoryId = category;
                        p.ManufacturerId = manufacturer;
                        p.SupplierId = supplier;
                        p.UnitId = unit;
                        p.Price = price;
                        p.Discount = discount;
                        p.SizeRange = range;
                        p.Description = description;
                        if (newPhoto != null)
                            p.Photo = newPhoto;
                        if (!productId.HasValue)
                            db.Products.Add(p);
                        db.SaveChanges();
                        // Сохраняем ID существующих размеров: на них могут ссылаться заказы.
                        var stocks = db.Stocks.Where(x => x.ProductId == p.Id && x.Size.HasValue).ToList();
                        foreach (var stock in stocks)
                        {
                            var line = lines.FirstOrDefault(x => x.Size == stock.Size.Value);
                            if (line != null)
                                stock.Quantity = line.Quantity;
                            else
                            {
                                if (db.OrderItems.Any(x => x.StockId == stock.Id))
                                    throw new InvalidOperationException("Размер " + stock.Size + " присутствует в заказе. Установите остаток 0 вместо удаления.");
                                db.Stocks.Remove(stock);
                            }
                        }
                        foreach (var line in lines.Where(x => !stocks.Any(s => s.Size == x.Size)))
                            db.Stocks.Add(new Stock { ProductId = p.Id, Size = line.Size, Quantity = line.Quantity });
                        db.SaveChanges();
                        tx.Commit();
                    }
                }
                catch
                {
                    if (newPhoto != null)
                        Dialogs.Run(() => ImageFiles.DeletePhoto(newPhoto));
                    throw;
                }
                // Не удаляем фотографию, если она используется другим товаром.
                if (newPhoto != null && !string.IsNullOrWhiteSpace(oldPhoto))
                    Dialogs.Run(() =>
                    {
                        if (!db.Products.Any(x => x.Photo == oldPhoto))
                            ImageFiles.DeletePhoto(oldPhoto);
                    });
            }
            DialogResult = true;
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            Dialogs.Run(() =>
            {
                if (!SessionService.CanManageProducts || !productId.HasValue)
                    return;
                using (var db = new ShoeShopEntities())
                {
                    var p = db.Products.Find(productId.Value);
                    if (p == null)
                        throw new InvalidOperationException("Товар не найден.");
                    if (db.OrderItems.Any(x => db.Stocks.Any(s => s.Id == x.StockId && s.ProductId == p.Id)))
                    {
                        Dialogs.Warn("Товар присутствует в заказе. Удаление запрещено.");
                        return;
                    }
                    if (!Dialogs.Confirm("Удалить товар " + p.Name + "?"))
                        return;
                    var photo = p.Photo;
                    using (var tx = db.Database.BeginTransaction())
                    {
                        db.Stocks.RemoveRange(db.Stocks.Where(x => x.ProductId == p.Id).ToList());
                        db.Products.Remove(p);
                        db.SaveChanges();
                        tx.Commit();
                    }
                    Dialogs.Run(() =>
                    {
                        if (!db.Products.Any(x => x.Photo == photo))
                            ImageFiles.DeletePhoto(photo);
                    });
                }
                DialogResult = true;
            });
        }
    }
}
