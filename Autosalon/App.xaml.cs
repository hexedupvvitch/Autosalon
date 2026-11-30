using System.Windows;

namespace Autosalon
{
    public partial class App : Application
    {
        // Текущий авторизованный пользователь
        public static Staff CurrentUser { get; set; }

        // Хелпер для проверки: админ?
        public static bool IsAdmin => CurrentUser?.Roles?.code == "Admin";
    }
}