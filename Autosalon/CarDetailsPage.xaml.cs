using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Autosalon
{
    public partial class CarDetailsPage : Page
    {
        private int _vehicleId;

        public CarDetailsPage(int vehicleId)
        {
            InitializeComponent();
            _vehicleId = vehicleId;
            LoadData();
        }

        private void LoadData()
        {
            var context = AutosalonProEntities1.GetContext();

            var v = context.Vehicles
                .Include("Trims.CarModels.Manufacturers")
                .FirstOrDefault(x => x.vehicle_id == _vehicleId);

            if (v == null || v.Trims == null || v.Trims.CarModels == null)
            {
                MessageBox.Show("Автомобиль не найден.");
                return;
            }

            var model = v.Trims.CarModels;
            var trim = v.Trims;
            var brand = model.Manufacturers;

            TxtTitle.Text = $"{brand.name} {model.name}";
            TxtSubtitle.Text = $"{model.body_type} • {model.production_years ?? "—"} • " +
                               $"{trim.engine_type} {trim.engine_volume} AT • " +
                               $"{trim.engine_power_hp ?? 0} л.с. • " +
                               $"{trim.drive_type} привод • {trim.transmission}";

            TxtPrice.Text = $"{trim.price:N0} ₽";
            TxtStatus.Text = StatusToText(v.status);

            ImgCar.Source = new System.Windows.Media.Imaging.BitmapImage(
                new Uri(GetCarImage(brand.name, model.name, v.color), UriKind.Relative));

            FillGrid(GridGeneral, new (string, string)[]
            {
                ("Страна марки", GetCountryName(context, brand.country_id)),
                ("Класс автомобиля", model.@class ?? "—"),
                ("Количество дверей", model.doors_count?.ToString() ?? "—"),
                ("Количество мест", model.seats_count?.ToString() ?? "—"),
                ("Расположение руля", model.steering_position ?? "—"),
            });

            FillGrid(GridDimensions, new (string, string)[]
            {
                ("Длина", model.length_mm.HasValue ? $"{model.length_mm} мм" : "—"),
                ("Ширина", model.width_mm.HasValue ? $"{model.width_mm} мм" : "—"),
                ("Высота", model.height_mm.HasValue ? $"{model.height_mm} мм" : "—"),
                ("Колёсная база", model.wheelbase_mm.HasValue ? $"{model.wheelbase_mm} мм" : "—"),
                ("Клиренс", model.clearance_mm.HasValue ? $"{model.clearance_mm} мм" : "—"),
                ("Ширина передней колеи", model.front_track_mm.HasValue ? $"{model.front_track_mm} мм" : "—"),
                ("Ширина задней колеи", model.rear_track_mm.HasValue ? $"{model.rear_track_mm} мм" : "—"),
                ("Размер колёс", model.tire_size ?? "—"),
                ("Размеры дисков", model.wheel_size ?? "—"),
            });

            FillGrid(GridMass, new (string, string)[]
            {
                ("Объём багажника мин/макс",
                    (model.trunk_min_l.HasValue && model.trunk_max_l.HasValue)
                        ? $"{model.trunk_min_l}/{model.trunk_max_l} л" : "—"),
                ("Объём топливного бака", model.fuel_tank_l.HasValue ? $"{model.fuel_tank_l} л" : "—"),
                ("Снаряженная масса", model.curb_weight_kg.HasValue ? $"{model.curb_weight_kg} кг" : "—"),
                ("Полная масса", model.gross_weight_kg.HasValue ? $"{model.gross_weight_kg} кг" : "—"),
            });

            FillGrid(GridTransmission, new (string, string)[]
            {
                ("Коробка передач", trim.transmission ?? "—"),
                ("Количество передач", trim.transmission_gears?.ToString() ?? "—"),
                ("Тип привода", trim.drive_type ?? "—"),
            });

            FillGrid(GridSuspension, new (string, string)[]
            {
                ("Тип передней подвески", model.front_suspension ?? "—"),
                ("Тип задней подвески", model.rear_suspension ?? "—"),
                ("Передние тормоза", model.front_brakes ?? "—"),
                ("Задние тормоза", model.rear_brakes ?? "—"),
            });

            FillGrid(GridPerformance, new (string, string)[]
            {
                ("Максимальная скорость", trim.max_speed_kmh.HasValue ? $"{trim.max_speed_kmh} км/ч" : "—"),
                ("Разгон до 100 км/ч", trim.acceleration_0_100.HasValue ? $"{trim.acceleration_0_100} с" : "—"),
                ("Расход топлива, город/трасса/смешанный",
                    (trim.fuel_city_l.HasValue || trim.fuel_highway_l.HasValue || trim.fuel_combined_l.HasValue)
                        ? $"{trim.fuel_city_l ?? 0}/{trim.fuel_highway_l ?? 0}/{trim.fuel_combined_l ?? 0} л/100 км"
                        : "—"),
                ("Марка топлива", trim.fuel_grade ?? "—"),
                ("Экологический класс", trim.eco_class ?? "—"),
                ("Выбросы CO2", trim.co2_emissions.HasValue ? $"{trim.co2_emissions} г/км" : "—"),
            });

            FillGrid(GridEngine, new (string, string)[]
            {
                ("Тип двигателя", $"{trim.engine_type}ный"),
                ("Расположение двигателя", trim.engine_placement ?? "—"),
                ("Объём двигателя", $"{(int)(trim.engine_volume * 1000)} см³"),
                ("Тип наддува", trim.engine_aspiration ?? "—"),
                ("Максимальная мощность", trim.engine_power_hp.HasValue
                    ? $"{trim.engine_power_hp} л.с. ({trim.engine_power_kw} кВт)" : "—"),
                ("Максимальный крутящий момент", trim.engine_torque_nm.HasValue
                    ? $"{trim.engine_torque_nm} Н·м {trim.torque_rpm}" : "—"),
                ("Расположение цилиндров", trim.engine_cylinder_layout ?? "—"),
                ("Количество цилиндров", trim.engine_cylinders?.ToString() ?? "—"),
                ("Число клапанов на цилиндр", trim.engine_valves?.ToString() ?? "—"),
                ("Система питания двигателя", trim.engine_fuel_system ?? "—"),
                ("Степень сжатия", trim.engine_compression_ratio?.ToString() ?? "—"),
                ("Диаметр цилиндра и ход поршня", trim.engine_bore_stroke ?? "—"),
                ("Код двигателя", trim.engine_code ?? "—"),
                ("ГРМ", trim.engine_timing ?? "—"),
            });
        }

        private void FillGrid(Grid grid, (string Label, string Value)[] items)
        {
            grid.Children.Clear();
            grid.RowDefinitions.Clear();

            for (int i = 0; i < items.Length; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var label = new TextBlock
                {
                    Text = items[i].Label,
                    Style = (Style)FindResource("SpecLabel")
                };
                Grid.SetRow(label, i);
                Grid.SetColumn(label, 0);

                var value = new TextBlock
                {
                    Text = items[i].Value,
                    Style = (Style)FindResource("SpecValue")
                };
                Grid.SetRow(value, i);
                Grid.SetColumn(value, 1);

                grid.Children.Add(label);
                grid.Children.Add(value);
            }

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        }

        private string GetCountryName(AutosalonProEntities1 context, int countryId)
        {
            var c = context.Countries.Find(countryId);
            return c?.name ?? "—";
        }

        private string StatusToText(string status)
        {
            switch (status)
            {
                case "InStock": return "В наличии";
                case "Showroom": return "В шоу-руме";
                case "InTransit": return "В пути";
                case "TestDrive": return "На тест-драйве";
                case "Service": return "В сервисе";
                case "Sold": return "Продан";
                default: return status;
            }
        }

        private string GetCarImage(string brand, string model, string color)
        {
            string b = brand.ToLower().Replace(" ", "_").Replace("-", "_");
            string m = model.ToLower().Replace(" ", "_").Replace("-", "_");

            if (b == "mazda" && m == "mazda6") m = "mazda6";
            if (b == "mazda" && (m == "cx_5" || m == "cx5")) m = "cx_5";
            if (m == "3_series") m = "3_series";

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

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}