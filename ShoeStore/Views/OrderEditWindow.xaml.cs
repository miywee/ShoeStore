using System;
using System.Linq;
using System.Collections.ObjectModel;
using System.Windows;
using ShoeStore.Core;

namespace ShoeStore.Views
{
    public partial class OrderEditWindow : Window
    {
        readonly int id;
        readonly ObservableCollection<ItemRow> items = new ObservableCollection<ItemRow>();

        public OrderEditWindow(int orderId)
        {
            id = orderId;
            InitializeComponent();
            Heading.Text = id == 0 ? "Добавление заказа" : "Редактирование заказа";
            Title = Heading.Text;
            using (var db = new ShopContext())
            {
                StatusBox.ItemsSource = db.Statuses.ToList();
                PickupBox.ItemsSource = db.PickupPoints.ToList();
                UserBox.ItemsSource = db.Users.ToList();
                var products = db.Products.OrderBy(x => x.Name).ToList();
                ProductBox.ItemsSource = products;
                ProductBox.SelectedIndex = 0;
                var o = id == 0 ? new Order
                {
                    Code = (db.Orders.Select(x => (int?)x.Code).Max() ?? 900) + 1,
                    ID_Status = 2,
                    OrderDate = DateTime.Today,
                    DeliveryDate = DateTime.Today.AddDays(7)
                } : db.Orders.Find(id);
                if (o == null)
                {
                    throw new InvalidOperationException("Заказ не найден.");
                }
                Code.Text = o.Code.ToString();
                StatusBox.SelectedValue = o.ID_Status;
                if (id == 0)
                {
                    PickupBox.SelectedIndex = 0;
                    UserBox.SelectedIndex = 0;
                }
                else
                {
                    PickupBox.SelectedValue = o.ID_PickupPoint;
                    UserBox.SelectedValue = o.ID_User;
                }
                OrderDate.SelectedDate = o.OrderDate;
                DeliveryDate.SelectedDate = o.DeliveryDate;
                foreach (var i in db.OrderItems.Where(x => x.ID_Order == id).ToList())
                {
                    items.Add(new ItemRow
                    {
                        ProductID = i.ID_Product,
                        Name = products.First(p => p.ID == i.ID_Product).Name,
                        Quantity = i.Quantity
                    });
                }
            }
            ItemsGrid.ItemsSource = items;
        }

        private void AddItem(object s, RoutedEventArgs e)
        {
            var p = ProductBox.SelectedItem as Product;
            int n;
            if (p == null || !int.TryParse(Quantity.Text, out n) || n <= 0 || n > 999999)
            {
                Warn("Выберите товар и укажите положительное целое количество.");
                return;
            }
            var existing = items.FirstOrDefault(x => x.ProductID == p.ID);
            if (existing != null)
            {
                if (existing.Quantity > 999999 - n)
                {
                    Warn("Слишком большое количество.");
                    return;
                }
                existing.Quantity += n;
                ItemsGrid.Items.Refresh();
            }
            else
            {
                items.Add(new ItemRow
                {
                    ProductID = p.ID,
                    Name = p.Name,
                    Quantity = n
                });
            }
        }

        private void RemoveItem(object s, RoutedEventArgs e)
        {
            var row = ItemsGrid.SelectedItem as ItemRow;
            if (row == null)
            {
                Warn("Выберите позицию.");
                return;
            }
            items.Remove(row);
        }

        private void Save(object s, RoutedEventArgs e)
        {
            int code;
            if (!int.TryParse(Code.Text, out code)
                || code <= 0
                || StatusBox.SelectedValue == null
                || PickupBox.SelectedValue == null
                || UserBox.SelectedValue == null
                || !OrderDate.SelectedDate.HasValue
                || !DeliveryDate.SelectedDate.HasValue)
            {
                Warn("Заполните все поля, номер заказа должен быть положительным целым.");
                return;
            }
            if (DeliveryDate.SelectedDate.Value < OrderDate.SelectedDate.Value)
            {
                Warn("Дата выдачи не может быть раньше даты заказа.");
                return;
            }
            if (items.Count == 0)
            {
                Warn("Добавьте хотя бы одну позицию заказа.");
                return;
            }
            try
            {
                using (var db = new ShopContext())
                using (var tx = db.Database.BeginTransaction())
                {
                    if (db.Orders.Any(x => x.Code == code && x.ID != id))
                    {
                        Warn("Заказ с таким номером уже есть.");
                        return;
                    }
                    var o = id == 0 ? new Order() : db.Orders.Find(id);
                    if (o == null)
                    {
                        throw new InvalidOperationException("Заказ не найден.");
                    }
                    o.Code = code;
                    o.ID_Status = (int)StatusBox.SelectedValue;
                    o.ID_PickupPoint = (int)PickupBox.SelectedValue;
                    o.ID_User = (int)UserBox.SelectedValue;
                    o.OrderDate = OrderDate.SelectedDate.Value;
                    o.DeliveryDate = DeliveryDate.SelectedDate.Value;
                    if (id == 0)
                    {
                        db.Orders.Add(o);
                    }
                    db.SaveChanges();
                    db.OrderItems.RemoveRange(db.OrderItems.Where(x => x.ID_Order == o.ID));
                    db.SaveChanges();
                    foreach (var i in items)
                    {
                        db.OrderItems.Add(new OrderItem
                        {
                            ID_Order = o.ID,
                            ID_Product = i.ProductID,
                            Quantity = i.Quantity
                        });
                    }
                    db.SaveChanges();
                    tx.Commit();
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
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
