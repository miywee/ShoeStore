using System;
using System.Linq;
using System.Windows;
using ShoeStore.Core;
using ShoeStore.Views;

namespace ShoeStore
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                ShopContext.EnsureDatabase();
                using (var db = new ShopContext())
                {
                    db.Products.Count();
                }
                Info.Text = "";
            }
            catch (Exception ex)
            {
                Info.Text = "База недоступна. Проверьте LocalDB и App.config.";
                MessageBox.Show(
                    ex.GetBaseException().Message,
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SignIn(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Login.Text) || string.IsNullOrEmpty(Password.Password))
            {
                Info.Text = "Введите логин и пароль.";
                return;
            }
            try
            {
                using (var db = new ShopContext())
                {
                    var user = db.Users.FirstOrDefault(u => u.Login == Login.Text.Trim());
                    if (user == null || user.Password != Password.Password)
                    {
                        Info.Text = "Неверный логин или пароль.";
                        return;
                    }
                    OpenCatalog(user);
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void Guest(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenCatalog(new AppUser
                {
                    ID_Role = 0,
                    Name = "Гость"
                });
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void OpenCatalog(AppUser user)
        {
            var win = new ProductsWindow(user)
            {
                Owner = this
            };
            Hide();
            try
            {
                win.ShowDialog();
            }
            finally
            {
                Password.Clear();
                Info.Text = "";
                Show();
            }
        }

        private void ShowError(Exception ex)
        {
            MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
