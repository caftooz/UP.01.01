using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ShoeShop.Models;
using ShoeShop.Services;
using WSUniversalLib;

namespace ShoeShop.Windows
{
    public partial class PurchaseWindow : Window
    {
        private readonly List<ProductRow> products;
        private readonly Calculation calculator = new Calculation();

        public PurchaseWindow(IEnumerable<ProductRow> rows)
        {
            if (!SessionService.CanCalculatePurchase)
                throw new UnauthorizedAccessException("Недостаточно прав.");
            InitializeComponent();
            products = rows.OrderBy(r => r.Product.Article).ToList();
            ProductsBox.Items.Add("Пример из задания");
            foreach (var row in products)
                ProductsBox.Items.Add(row.Product.Article + " — " + row.Product.Name);
            ProductsBox.SelectedIndex = 0;
        }

        private ProductRow SelectedRow => ProductsBox.SelectedIndex > 0
            ? products[ProductsBox.SelectedIndex - 1] : null;

        private void ProductChanged(object sender, SelectionChangedEventArgs e)
        {
            var row = SelectedRow;
            Details.Text = row == null
                ? "Категория 3, поставщик 1\nЦена: 200 ₽, скидка: 10 %"
                : $"Категория: {row.Category} (ID {row.Product.CategoryId})\n" +
                  $"Поставщик: {row.Supplier} (ID {row.Product.SupplierId})\n" +
                  $"Цена: {row.Price}, скидка: {row.Product.Discount} %";
            CountBox.Text = row == null ? "15" : "1";
            Result.Text = string.Empty;
        }

        private void CountChanged(object sender, TextChangedEventArgs e)
        {
            if (Result != null)
                Result.Text = string.Empty;
        }

        private void Calculate_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanCalculatePurchase || ProductsBox.SelectedIndex < 0)
                return;
            if (!int.TryParse(CountBox.Text, out int count) || count <= 0)
            {
                Result.Text = "Введите целое количество пар больше нуля.";
                return;
            }
            var p = SelectedRow?.Product;
            int quantity = p == null
                ? calculator.GetQuantityForOrder(3, 1, count, 200f, 10f)
                : calculator.GetQuantityForOrder(p.CategoryId, p.SupplierId,
                    count, (float)p.Price, p.Discount);
            Result.Text = quantity < 0
                ? "Проверьте категорию, поставщика, цену, скидку и количество."
                : $"Объём закупки: {quantity} усл. ед.";
        }
    }
}
