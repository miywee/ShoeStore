using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ShoeStore.Core;

namespace ShoeStore.Views
{
    public partial class OrdersWindow : Window
    {
        readonly AppUser user;

        public OrdersWindow(AppUser u)
        {
            if (!u.IsStaff)
            {
                throw new UnauthorizedAccessException();
            }
            user = u;
            InitializeComponent();
            Who.Text = u.FullName;
            AdminPanel.Visibility = u.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            Reload();
        }

        private void Reload()
        {
            using (var db = new ShopContext())
            {
                var status = db.Statuses.ToDictionary(x => x.ID, x => x.Name);
                var pickup = db.PickupPoints.ToDictionary(x => x.ID, x => x.Address);
                var customers = db.Users.ToList().ToDictionary(x => x.ID, x => x.FullName);
                var products = db.Products.ToDictionary(x => x.ID);
                var items = db.OrderItems.ToList().ToLookup(x => x.ID_Order);
                var data = db.Orders.AsNoTracking().OrderBy(x => x.ID).ToList().Select(o => new OrderCard
                {
                    Order = o,
                    Status = status[o.ID_Status],
                    Address = pickup[o.ID_PickupPoint],
                    Customer = customers[o.ID_User],
                    Articles = string.Join(", ", items[o.ID].Select(i => products[i.ID_Product].Article)),
                    Items = string.Join("; ", items[o.ID].Select(i => products[i.ID_Product].Name + " × " + i.Quantity))
                }).ToList();
                OrdersList.ItemsSource = data;
                Count.Text = "Всего заказов: " + data.Count;
            }
        }

        private void Back(object s, RoutedEventArgs e)
        {
            Close();
        }

        private void Add(object s, RoutedEventArgs e)
        {
            Open(0);
        }

        private void Edit(object s, RoutedEventArgs e)
        {
            var c = OrdersList.SelectedItem as OrderCard;
            if (c == null)
            {
                Warn("Выберите заказ.");
                return;
            }
            Open(c.Order.ID);
        }

        private void DoubleClick(object s, MouseButtonEventArgs e)
        {
            if (user.IsAdmin && OrdersList.SelectedItem != null)
            {
                Edit(s, e);
            }
        }

        private void Open(int id)
        {
            if (user.IsAdmin)
            {
                Try(() =>
                {
                    if (new OrderEditWindow(id) { Owner = this }.ShowDialog() == true)
                    {
                        Reload();
                    }
                });
            }
        }

        private void Delete(object s, RoutedEventArgs e)
        {
            if (!user.IsAdmin)
            {
                return;
            }
            var c = OrdersList.SelectedItem as OrderCard;
            if (c == null)
            {
                Warn("Выберите заказ.");
                return;
            }
            if (MessageBox.Show(
                "Удалить заказ и его позиции?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }
            Try(() =>
            {
                using (var db = new ShopContext())
                using (var tx = db.Database.BeginTransaction())
                {
                    var o = db.Orders.Find(c.Order.ID);
                    if (o == null)
                    {
                        Reload();
                        return;
                    }
                    db.OrderItems.RemoveRange(db.OrderItems.Where(x => x.ID_Order == o.ID));
                    db.SaveChanges();
                    db.Orders.Remove(o);
                    db.SaveChanges();
                    tx.Commit();
                }
                Reload();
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

        private void Warn(string message)
        {
            MessageBox.Show(message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
