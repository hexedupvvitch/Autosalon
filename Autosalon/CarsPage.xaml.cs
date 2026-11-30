using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Autosalon
{
    public partial class CarsPage : Page
    {
        public class CarCardVM
        {
            public int VehicleId { get; set; }
            public string BrandName { get; set; }
            public string ModelName { get; set; }
            public string BodyType { get; set; }
            public string TrimName { get; set; }
            public string Color { get; set; }
            public decimal Price { get; set; }
            public string StatusText { get; set; }
            public string StatusColor { get; set; } // Цвет бейджа
            public string ImageUrl { get; set; }

            // Новые поля для карточки
            public int ProductionYear { get; set; }
            public string EngineInfo { get; set; }
            public string TransmissionInfo { get; set; }
            public int Mileage { get; set; }

            public Visibility IsAdminVisibility => App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        List<CarCardVM> AllCars = new List<CarCardVM>();

        public CarsPage()
        {
            InitializeComponent();
            LoadBrands();
            LoadData();

            // Автообновление при возврате на страницу
            Loaded += (s, e) =>
            {
                LoadData();
                if (BtnAddCar != null)
                    BtnAddCar.Visibility = App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            };
        }

        private void LoadBrands()
        {
            var context = AutosalonProEntities1.GetContext();
            var brands = context.Manufacturers.Select(m => new { m.manufacturer_id, m.name }).ToList();

            var comboList = new List<dynamic>();
            comboList.Add(new { manufacturer_id = 0, name = "Все марки" });
            foreach (var b in brands) comboList.Add(b);

            ComboBrand.ItemsSource = comboList;
            ComboBrand.DisplayMemberPath = "name";
            ComboBrand.SelectedValuePath = "manufacturer_id";
            ComboBrand.SelectedIndex = 0;
        }

        private void LoadData()
        {
            var context = AutosalonProEntities1.GetContext();

            var vehicles = context.Vehicles
                .Include("Trims.CarModels.Manufacturers")
                .Where(v => v.status != "Sold")
                .ToList();

            AllCars.Clear();
            foreach (var v in vehicles)
            {
                if (v.Trims == null || v.Trims.CarModels == null || v.Trims.CarModels.Manufacturers == null)
                    continue;

                string statusText = "";
                string statusColor = "#6BA4A4";
                switch (v.status)
                {
                    case "InStock": statusText = "В наличии"; statusColor = "#27AE60"; break; // Зеленый
                    case "Showroom": statusText = "Шоу-рум"; statusColor = "#8E44AD"; break; // Фиолетовый
                    case "InTransit": statusText = "В пути"; statusColor = "#F39C12"; break; // Оранжевый
                    case "TestDrive": statusText = "Тест-драйв"; statusColor = "#3498DB"; break; // Синий
                    case "Service": statusText = "В сервисе"; statusColor = "#E74C3C"; break; // Красный
                    default: statusText = v.status; break;
                }

                string imgUrl = !string.IsNullOrEmpty(v.image_path)
                    ? v.image_path
                    : GetCarImage(v.Trims.CarModels.Manufacturers.name, v.Trims.CarModels.name, v.color);

                string engineStr = $"{v.Trims.engine_volume} л • {v.Trims.engine_type}";

                AllCars.Add(new CarCardVM
                {
                    VehicleId = v.vehicle_id,
                    BrandName = v.Trims.CarModels.Manufacturers.name,
                    ModelName = v.Trims.CarModels.name,
                    BodyType = v.Trims.CarModels.body_type,
                    TrimName = v.Trims.name,
                    Color = v.color,
                    Price = v.sale_price ?? v.Trims.price,
                    StatusText = statusText,
                    StatusColor = statusColor,
                    ImageUrl = imgUrl,
                    ProductionYear = v.production_year,
                    EngineInfo = engineStr,
                    TransmissionInfo = v.Trims.transmission,
                    Mileage = v.mileage
                });
            }

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (CarsListView == null) return;

            var filtered = AllCars.AsEnumerable();

            if (ComboBrand.SelectedValue != null && ComboBrand.SelectedValue is int && (int)ComboBrand.SelectedValue > 0)
            {
                int brandId = (int)ComboBrand.SelectedValue;
                var context = AutosalonProEntities1.GetContext();
                var brandObj = context.Manufacturers.Find(brandId);
                if (brandObj != null)
                {
                    string brandName = brandObj.name;
                    filtered = filtered.Where(c => c.BrandName == brandName);
                }
            }

            // Умный поиск по тексту
            if (!string.IsNullOrWhiteSpace(TBoxSearch.Text))
            {
                string search = TBoxSearch.Text.ToLower().Trim();
                filtered = filtered.Where(c =>
                    (c.BrandName ?? "").ToLower().Contains(search) ||
                    (c.ModelName ?? "").ToLower().Contains(search) ||
                    (c.BodyType ?? "").ToLower().Contains(search) ||
                    (c.Color ?? "").ToLower().Contains(search) ||
                    (c.TrimName ?? "").ToLower().Contains(search) ||
                    (c.EngineInfo ?? "").ToLower().Contains(search) ||      // Ищет по "2.5 л • Бензин"
                    (c.TransmissionInfo ?? "").ToLower().Contains(search) || // Ищет по "АКПП" или "МКПП"
                    (c.ProductionYear.ToString().Contains(search))           // Ищет по году (например, "2024")
                );
            }

            // Сортировка
            if (ComboSort.SelectedIndex == 1)
                filtered = filtered.OrderBy(c => c.Price);
            else if (ComboSort.SelectedIndex == 2)
                filtered = filtered.OrderByDescending(c => c.Price);

            CarsListView.ItemsSource = filtered.ToList();
        }

        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void ComboBrand_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void ComboSort_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void CarsListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (CarsListView.SelectedItem is CarCardVM car)
            {
                NavigationService.Navigate(new CarDetailsPage(car.VehicleId));
            }
        }

        private void BtnAddCar_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AddEditCarPage(null));
        }

        private void BtnEditCar_Click(object sender, RoutedEventArgs e)
        {
            int vehicleId = (int)((Button)sender).Tag;
            var context = AutosalonProEntities1.GetContext();
            var vehicle = context.Vehicles.Find(vehicleId);
            NavigationService.Navigate(new AddEditCarPage(vehicle));
        }

        private void BtnDeleteCar_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Удалить автомобиль? Это действие необратимо.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    int vehicleId = (int)((Button)sender).Tag;
                    var context = AutosalonProEntities1.GetContext();
                    var vehicle = context.Vehicles.Find(vehicleId);
                    if (vehicle != null)
                    {
                        context.Vehicles.Remove(vehicle);
                        context.SaveChanges();
                        LoadData(); // Обновляем список на месте
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления (возможно, машина участвует в сделке): " + ex.Message);
                }
            }
        }

        private string GetCarImage(string brand, string model, string color)
        {
            string b = brand.ToLower().Replace(" ", "_").Replace("-", "_");
            string m = model.ToLower().Replace(" ", "_").Replace("-", "_");
            if (b == "mazda" && m == "mazda6") m = "mazda6";
            if (b == "mazda" && (m == "cx_5" || m == "cx5")) m = "cx_5";

            string colorEn = "";
            if (color.Contains("Белый")) colorEn = "belyy";
            else if (color.Contains("Черный")) colorEn = "chernyy";
            else if (color.Contains("Красный")) colorEn = "krasnyy";
            else if (color.Contains("Синий")) colorEn = "siniy";
            else if (color.Contains("Серый") || color.Contains("Серебристый"))
            {
                string p1 = "/Images/" + b + "_" + m + "_seryy.jpg";
                string p2 = "/Images/" + b + "_" + m + "_serebristyy.jpg";
                try { if (Application.GetResourceStream(new Uri(p1, UriKind.Relative)) != null) return p1; } catch { }
                try { if (Application.GetResourceStream(new Uri(p2, UriKind.Relative)) != null) return p2; } catch { }
            }
            else if (color.Contains("Зеленый")) colorEn = "zelenyy";
            else if (color.Contains("Оранжевый")) colorEn = "oranzhevyy";
            else if (color.Contains("Коричневый")) colorEn = "korichnevyy";

            string colorPath = "/Images/" + b + "_" + m + "_" + colorEn + ".jpg";
            try { if (Application.GetResourceStream(new Uri(colorPath, UriKind.Relative)) != null) return colorPath; } catch { }

            string noColorPath = "/Images/" + b + "_" + m + ".jpg";
            try { if (Application.GetResourceStream(new Uri(noColorPath, UriKind.Relative)) != null) return noColorPath; } catch { }

            return "/Images/no_photo.jpg";
        }
    }
}