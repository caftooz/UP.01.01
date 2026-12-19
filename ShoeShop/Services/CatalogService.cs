using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using ShoeShop.Helpers;
using ShoeShop.Models;

namespace ShoeShop.Services
{
    public static class CatalogService
    {
        public static List<ProductRow> LoadProducts()
        {
            using (var db = new ShoeShopEntities())
            {
                var stocks = db.Stocks.AsNoTracking().Where(s => s.Size.HasValue).ToList().ToLookup(x => x.ProductId);
                var categories = db.Categories.ToDictionary(x => x.Id, x => x.Name);
                var manufacturers = db.Manufacturers.ToDictionary(x => x.Id, x => x.Name);
                var suppliers = db.Suppliers.ToDictionary(x => x.Id, x => x.Name);
                var units = db.Units.ToDictionary(x => x.Id, x => x.Name);
                return db.Products.AsNoTracking().ToList().Select(p => new ProductRow
                {
                    Product = p,
                    Category = categories[p.CategoryId],
                    Manufacturer = manufacturers[p.ManufacturerId],
                    Supplier = suppliers[p.SupplierId],
                    Unit = units[p.UnitId],
                    Quantity = stocks[p.Id].Sum(s => s.Quantity),
                    Sizes = string.Join(", ", stocks[p.Id].OrderBy(s => s.Size).Select(s => s.Size + ": " + s.Quantity)),
                    Photo = ImageFiles.LoadPhoto(p.Photo)
                }).ToList();
            }
        }

        public static List<KeyValuePair<int, string>> LoadSuppliers()
        {
            using (var db = new ShoeShopEntities())
            {
                var result = new List<KeyValuePair<int, string>> { new KeyValuePair<int, string>(0, "Все поставщики") };
                result.AddRange(db.Suppliers.OrderBy(x => x.Name).ToList()
                    .Select(x => new KeyValuePair<int, string>(x.Id, x.Name)));
                return result;
            }
        }
    }
}
