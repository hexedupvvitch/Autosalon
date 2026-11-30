using System;
using System.Linq;
using System.Windows;

namespace Autosalon
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = PwdPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                TxtError.Text = "Введите логин и пароль";
                return;
            }

            try
            {
                var context = AutosalonProEntities1.GetContext();
                // Ищем по логину, паролю и активному статусу
                var user = context.Staff
                    .Include("Roles")
                    .FirstOrDefault(s => s.login == login && s.password_plain == password && s.status == "Active");

                if (user == null)
                {
                    TxtError.Text = "Неверный логин или пароль, либо аккаунт заблокирован";
                    return;
                }

                // Сохраняем текущего пользователя глобально
                App.CurrentUser = user;

                // Открываем главное окно
                new MainWindow().Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка БД: " + ex.Message);
            }
        }
    }
}