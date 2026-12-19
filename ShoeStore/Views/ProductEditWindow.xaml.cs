using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using Microsoft.Win32;
using ShoeStore.Core;

namespace ShoeStore.Views
{
    public partial class ProductEditWindow : Window
    {
        readonly int id;
        readonly List<SizeRow> rows;
        string oldPhoto, source;

        public ProductEditWindow(int productId)
        {
            id = productId;
            InitializeComponent();
            Heading.Text = id == 0 ? "Добавление товара" : "Редактирование товара";
            Title = Heading.Text;
            using (var db = new ShopContext())
            {
                CategoryBox.ItemsSource = db.Categories.ToList();
                TypeBox.ItemsSource = db.Types.ToList();
                ManufacturerBox.ItemsSource = db.Manufacturers.ToList();
                SupplierBox.ItemsSource = db.Suppliers.ToList();
                var p = id == 0 ? new Product
                {
                    Unit = "шт.",
                    Price = 0,
                    Discount = 0
                } : db.Products.Find(id);
                if (p == null)
                {
                    throw new InvalidOperationException("Товар не найден.");
                }
                IDPanel.Visibility = id == 0 ? Visibility.Collapsed : Visibility.Visible;
                IDBox.Text = id.ToString();
                Article.Text = p.Article;
                NameBox.Text = p.Name;
                Description.Text = p.Description;
                Unit.Text = p.Unit;
                Price.Text = p.Price.ToString("0.##");
                Discount.Text = p.Discount.ToString("0.##");
                if (id == 0)
                {
                    CategoryBox.SelectedIndex = TypeBox.SelectedIndex =
                        ManufacturerBox.SelectedIndex = SupplierBox.SelectedIndex = 0;
                }
                else
                {
                    CategoryBox.SelectedValue = p.ID_Category;
                    TypeBox.SelectedValue = p.ID_Type;
                    ManufacturerBox.SelectedValue = p.ID_Manufacturer;
                    SupplierBox.SelectedValue = p.ID_Supplier;
                }
                oldPhoto = p.Picture;
                ShowPhoto(Photos.Resolve(oldPhoto));
                var stock = db.ProductSizes
                    .Where(x => x.ID_Product == id)
                    .ToList()
                    .ToDictionary(x => x.ID_Size, x => x.Quantity ?? 0);
                rows = db.Sizes.OrderBy(x => x.Number).ToList().Select(x => new SizeRow
                {
                    SizeID = x.ID,
                    Number = x.Number,
                    Count = stock.ContainsKey(x.ID) ? stock[x.ID].ToString() : "0"
                }).ToList();
                SizeGrid.ItemsSource = rows;
            }
        }

        private void ShowPhoto(string path)
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.UriSource = new Uri(path, UriKind.Absolute);
            b.EndInit();
            Preview.Source = b;
        }

        private void SelectPhoto(object s, RoutedEventArgs e)
        {
            var d = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp"
            };
            if (d.ShowDialog() != true)
            {
                return;
            }
            try
            {
                ShowPhoto(d.FileName);
                source = d.FileName;
            }
            catch (Exception ex)
            {
                Warn("Не удалось открыть фото: " + ex.Message);
            }
        }

        private bool Number(string s, out decimal value)
        {
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.CurrentCulture, out value)
                || decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private void Save(object s, RoutedEventArgs e)
        {
            SizeGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            SizeGrid.CommitEdit(DataGridEditingUnit.Row, true);
            decimal price, discount;
            if (new[]
            {
                Article.Text,
                NameBox.Text,
                Description.Text,
                Unit.Text
            }.Any(string.IsNullOrWhiteSpace)
                || CategoryBox.SelectedValue == null
                || TypeBox.SelectedValue == null
                || ManufacturerBox.SelectedValue == null
                || SupplierBox.SelectedValue == null)
            {
                Warn("Заполните все обязательные поля.");
                return;
            }
            if (!Number(Price.Text, out price)
                || price < 0
                || price > 9999999999.99m
                || decimal.Round(price, 2) != price)
            {
                Warn("Введите неотрицательную цену с точностью до двух знаков.");
                return;
            }
            if (!Number(Discount.Text, out discount)
                || discount < 0
                || discount > 100
                || decimal.Round(discount, 2) != discount)
            {
                Warn("Скидка должна быть от 0 до 100%.");
                return;
            }
            var quantities = new Dictionary<int, int>();
            foreach (var row in rows)
            {
                int count;
                if (!int.TryParse(row.Count, out count) || count < 0 || count > 999999)
                {
                    Warn("Введите целый неотрицательный остаток для размера " + row.Number + ".");
                    return;
                }
                quantities[row.SizeID] = count;
            }
            string photo = oldPhoto, newPhoto = null;
            bool committed = false;
            try
            {
                using (var db = new ShopContext())
                using (var tx = db.Database.BeginTransaction())
                {
                    string article = Article.Text.Trim();
                    if (db.Products.Any(x => x.Article == article && x.ID != id))
                    {
                        Warn("Такой артикул уже существует.");
                        return;
                    }
                    var p = id == 0 ? new Product() : db.Products.Find(id);
                    if (p == null)
                    {
                        throw new InvalidOperationException("Товар не найден.");
                    }
                    if (source != null)
                    {
                        newPhoto = Photos.Save(source);
                        photo = newPhoto;
                    }
                    p.Article = article;
                    p.Name = NameBox.Text.Trim();
                    p.Description = Description.Text.Trim();
                    p.Unit = Unit.Text.Trim();
                    p.Price = price;
                    p.Discount = discount;
                    p.Picture = photo;
                    p.ID_Category = (int)CategoryBox.SelectedValue;
                    p.ID_Type = (int)TypeBox.SelectedValue;
                    p.ID_Manufacturer = (int)ManufacturerBox.SelectedValue;
                    p.ID_Supplier = (int)SupplierBox.SelectedValue;
                    if (id == 0)
                    {
                        db.Products.Add(p);
                    }
                    db.SaveChanges();
                    var current = db.ProductSizes.Where(x => x.ID_Product == p.ID).ToList().ToDictionary(x => x.ID_Size);
                    foreach (var q in quantities)
                    {
                        if (current.ContainsKey(q.Key))
                        {
                            current[q.Key].Quantity = q.Value;
                        }
                        else if (q.Value > 0)
                        {
                            db.ProductSizes.Add(new ProductSize
                            {
                                ID_Product = p.ID,
                                ID_Size = q.Key,
                                Quantity = q.Value
                            });
                        }
                    }
                    db.SaveChanges();
                    tx.Commit();
                    committed = true;
                }
                if (newPhoto != null && oldPhoto != newPhoto)
                {
                    try
                    {
                        Photos.DeleteIfUnused(oldPhoto);
                    }
                    catch (Exception ex)
                    {
                        Warn("Товар сохранён. Старый файл не удалён: " + ex.Message);
                    }
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                if (!committed && newPhoto != null)
                {
                    try
                    {
                        Photos.DeleteIfUnused(newPhoto);
                    }
                    catch
                    {
                    }
                }
                MessageBox.Show(
                    ex.GetBaseException().Message,
                    "Ошибка сохранения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Warn(string msg)
        {
            MessageBox.Show(msg, "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
