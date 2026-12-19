using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ShoeStore.Core;

namespace ShoeStore.Views
{
    public partial class ProductsWindow : Window
    {
        private readonly AppUser user;
        private List<ProductCard> cards = new List<ProductCard>();
        private bool ready;

        public ProductsWindow(AppUser u)
        {
            user = u;
            InitializeComponent();
            Who.Text = u.RoleName + " — " + u.FullName;
            StaffTools.Visibility = u.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            AdminTools.Visibility = u.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            using (var db = new ShopContext())
            {
                var list = db.Suppliers.ToList();
                list.Insert(0, new Supplier
                {
                    ID = 0,
                    Name = "Все поставщики"
                });
                SupplierBox.ItemsSource = list;
            }
            SupplierBox.SelectedIndex = 0;
            SortBox.SelectedIndex = 0;
            ready = true;
            Reload();
        }

        private void Reload()
        {
            using (var db = new ShopContext())
            {
                var categories = db.Categories.ToDictionary(x => x.ID, x => x.Name);
                var suppliers = db.Suppliers.ToDictionary(x => x.ID, x => x.Name);
                var makers = db.Manufacturers.ToDictionary(x => x.ID, x => x.Name);
                var types = db.Types.ToDictionary(x => x.ID, x => x.Name);
                var sizes = db.Sizes.ToDictionary(x => x.ID, x => x.Number);
                var stock = db.ProductSizes.ToList().ToLookup(x => x.ID_Product);
                cards = db.Products.AsNoTracking().ToList().Select(p => new ProductCard
                {
                    Product = p,
                    Category = categories[p.ID_Category],
                    Supplier = suppliers[p.ID_Supplier],
                    Manufacturer = makers[p.ID_Manufacturer],
                    Type = types[p.ID_Type],
                    Stock = stock[p.ID].Sum(x => x.Quantity ?? 0),
                    Sizes = string.Join(", ", stock[p.ID]
                        .Where(x => x.Quantity > 0)
                        .OrderBy(x => sizes[x.ID_Size])
                        .Select(x => sizes[x.ID_Size].ToString("0.#")))
                }).ToList();
            }
            ApplyFilter();
        }

        private void FilterChanged(object s, RoutedEventArgs e)
        {
            if (ready)
            {
                ApplyFilter();
            }
        }

        private void ApplyFilter()
        {
            IEnumerable<ProductCard> q = cards;
            if (user.IsStaff)
            {
                var words = Search.Text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                q = q.Where(p => words.All(w => p.SearchText.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0));
                if (SupplierBox.SelectedValue is int && (int)SupplierBox.SelectedValue != 0)
                {
                    q = q.Where(p => p.Product.ID_Supplier == (int)SupplierBox.SelectedValue);
                }
                if (SortBox.SelectedIndex == 1)
                {
                    q = q.OrderBy(p => p.Stock);
                }
                else if (SortBox.SelectedIndex == 2)
                {
                    q = q.OrderByDescending(p => p.Stock);
                }
            }
            var result = q.ToList();
            Products.ItemsSource = result;
            Count.Text = "Показано товаров: " + result.Count + " из " + cards.Count;
        }

        private void Back(object s, RoutedEventArgs e)
        {
            Close();
        }

        private void Orders(object s, RoutedEventArgs e)
        {
            if (user.IsStaff)
            {
                Try(() => new OrdersWindow(user) { Owner = this }.ShowDialog());
            }
        }

        private void Add(object s, RoutedEventArgs e)
        {
            OpenEditor(0);
        }

        private void Edit(object s, RoutedEventArgs e)
        {
            var card = Products.SelectedItem as ProductCard;
            if (card == null)
            {
                Warn("Выберите товар.");
                return;
            }
            OpenEditor(card.Product.ID);
        }

        private void ProductDoubleClick(object s, MouseButtonEventArgs e)
        {
            if (user.IsAdmin && Products.SelectedItem != null)
            {
                Edit(s, e);
            }
        }

        private void OpenEditor(int id)
        {
            if (!user.IsAdmin)
            {
                return;
            }
            Try(() =>
            {
                if (new ProductEditWindow(id) { Owner = this }.ShowDialog() == true)
                {
                    Reload();
                }
            });
        }

        private void Delete(object s, RoutedEventArgs e)
        {
            if (!user.IsAdmin)
            {
                return;
            }
            var card = Products.SelectedItem as ProductCard;
            if (card == null)
            {
                Warn("Выберите товар.");
                return;
            }
            Try(() =>
            {
                using (var db = new ShopContext())
                using (var tx = db.Database.BeginTransaction())
                {
                    if (db.OrderItems.Any(x => x.ID_Product == card.Product.ID))
                    {
                        Warn("Товар входит в заказ. Удаление невозможно.");
                        return;
                    }
                    if (MessageBox.Show(
                        "Удалить выбранный товар без возможности восстановления?",
                        "Подтверждение",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    {
                        return;
                    }
                    var p = db.Products.Find(card.Product.ID);
                    if (p == null)
                    {
                        Reload();
                        return;
                    }
                    string photo = p.Picture;
                    db.ProductSizes.RemoveRange(db.ProductSizes.Where(x => x.ID_Product == p.ID));
                    db.SaveChanges();
                    db.Products.Remove(p);
                    db.SaveChanges();
                    tx.Commit();
                    Reload();
                    try
                    {
                        Photos.DeleteIfUnused(photo);
                    }
                    catch (Exception ex)
                    {
                        Warn("Товар удалён, но файл фото не удалось удалить: " + ex.Message);
                    }
                }
            });
        }

        private void Try(Action a)
        {
            try
            {
                a();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Warn(string t)
        {
            MessageBox.Show(t, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
