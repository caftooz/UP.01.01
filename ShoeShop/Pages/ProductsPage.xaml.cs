using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ShoeShop.Helpers;
using ShoeShop.Models;
using ShoeShop.Services;
using ShoeShop.Windows;

namespace ShoeShop.Pages
{
    public partial class ProductsPage : Page
    {
        private List<ProductRow> products = new List<ProductRow>();
        private bool loading;
        private bool editing;

        public ProductsPage()
        {
            InitializeComponent();
            FilterPanel.Visibility = SessionService.CanFilterProducts ? Visibility.Visible : Visibility.Collapsed;
            PurchaseButton.Visibility = SessionService.CanCalculatePurchase ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = SessionService.CanManageProducts ? Visibility.Visible : Visibility.Collapsed;
            Dialogs.Run(() =>
            {
                loading = true;
                try
                {
                    if (SessionService.CanFilterProducts)
                    {
                        SupplierComboBox.ItemsSource = CatalogService.LoadSuppliers();
                        SupplierComboBox.SelectedValue = 0;
                    }
                    products = CatalogService.LoadProducts();
                }
                finally
                {
                    loading = false;
                }
                ApplyFilters();
            });
        }

        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            if (!loading && IsInitialized && ProductList != null && SearchTextBox != null && SortComboBox != null)
                ApplyFilters();
        }

        private void ApplyFilters()
        {
            IEnumerable<ProductRow> query = products;
            if (SessionService.CanFilterProducts)
            {
                var words = SearchTextBox.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                query = query.Where(p => words.All(w => p.SearchText.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0));
                if (SupplierComboBox.SelectedValue is int id && id != 0)
                    query = query.Where(p => p.Product.SupplierId == id);
                if (SortComboBox.SelectedIndex == 1)
                    query = query.OrderBy(p => p.Quantity);
                else if (SortComboBox.SelectedIndex == 2)
                    query = query.OrderByDescending(p => p.Quantity);
            }
            ProductList.ItemsSource = query.ToList();
        }

        private void Purchase_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionService.CanCalculatePurchase)
                return;
            Dialogs.Run(() =>
            {
                var window = new PurchaseWindow(products) { Owner = Window.GetWindow(this) };
                window.ShowDialog();
            });
        }

        private void Add_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

        private void ProductSelected(object sender, SelectionChangedEventArgs e)
        {
            if (!editing && SessionService.CanManageProducts && ProductList.SelectedItem is ProductRow row)
                OpenEditor(row.Product.Id);
        }

        private void OpenEditor(int? id)
        {
            if (!SessionService.CanManageProducts || editing)
                return;
            editing = true;
            try
            {
                Dialogs.Run(() =>
                {
                    var editor = new ProductEditWindow(id) { Owner = Window.GetWindow(this) };
                    if (editor.ShowDialog() == true)
                    {
                        products = CatalogService.LoadProducts();
                        ApplyFilters();
                    }
                });
            }
            finally
            {
                ProductList.SelectedItem = null;
                editing = false;
            }
        }
    }
}
