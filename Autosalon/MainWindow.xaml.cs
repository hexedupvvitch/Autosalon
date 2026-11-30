using System;
using System.Windows;

namespace Autosalon
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Выводим имя и роль текущего пользователя
            if (App.CurrentUser != null)
            {
                string roleName = App.CurrentUser.Roles != null ? App.CurrentUser.Roles.name : "Пользователь";
                TxtUserInfo.Text = $"{App.CurrentUser.last_name} {App.CurrentUser.first_name} ({roleName})";
            }

            MainFrame.Navigate(new CarsPage());
        }

        private void BtnCars_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CarsPage());
        private void BtnSales_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new SalesPage());
        private void BtnReports_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ReportsPage());
        private void BtnLogout_Click(object sender, RoutedEventArgs e)
            {
            App.CurrentUser = null;
            new LoginWindow().Show();
            this.Close();
        }
    }
}