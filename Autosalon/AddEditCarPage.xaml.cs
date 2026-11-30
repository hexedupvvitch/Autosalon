using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Autosalon
{
    public partial class AddEditCarPage : Page
    {
        private Vehicles _currentVehicle;

        public AddEditCarPage(Vehicles selectedVehicle)
        {
            InitializeComponent();
            _currentVehicle = selectedVehicle;

            TxtHeader.Text = _currentVehicle != null ? "Редактирование автомобиля" : "Добавление автомобиля";

            var context = AutosalonProEntities1.GetContext();

            // Загружаем комплектации вместе с годами выпуска модели
            var trims = context.Trims.Include("CarModels.Manufacturers")
                .Select(t => new {
                    t.trim_id,
                    DisplayName = t.CarModels.Manufacturers.name + " " + t.CarModels.name + " (" + t.name + ")",
                    t.CarModels.production_years
                })
                .ToList();

            CmbTrim.ItemsSource = trims;
            CmbTrim.DisplayMemberPath = "DisplayName";
            CmbTrim.SelectedValuePath = "trim_id";

            if (_currentVehicle != null)
            {
                CmbTrim.SelectedValue = _currentVehicle.trim_id;
                TxtVin.Text = _currentVehicle.vin;
                CmbColor.Text = _currentVehicle.color;
                TxtYear.Text = _currentVehicle.production_year.ToString();
                TxtPurchasePrice.Text = _currentVehicle.purchase_price.ToString("F2");
                TxtSalePrice.Text = _currentVehicle.sale_price?.ToString("F2") ?? "";
                TxtImagePath.Text = _currentVehicle.image_path ?? "";

                foreach (ComboBoxItem item in CmbStatus.Items)
                {
                    if (item.Content.ToString() == _currentVehicle.status)
                    {
                        CmbStatus.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                CmbTrim.SelectedIndex = 0;
                TxtYear.Text = DateTime.Now.Year.ToString();
                TxtImagePath.Text = "";
            }
        }

        private void CmbTrim_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbTrim.SelectedValue == null) return;

            var context = AutosalonProEntities1.GetContext();
            int trimId = (int)CmbTrim.SelectedValue;
            var trim = context.Trims.Include("CarModels").FirstOrDefault(x => x.trim_id == trimId);

            if (trim != null)
            {
                // 1. Выводим характеристики двигателя
                TxtInfoVolume.Text = $"{trim.engine_volume} л";
                TxtInfoPower.Text = trim.engine_power_hp.HasValue ? $"{trim.engine_power_hp} л.с." : "—";
                TxtInfoAspiration.Text = string.IsNullOrEmpty(trim.engine_aspiration) ? "—" : trim.engine_aspiration;
                TxtInfoDrive.Text = trim.drive_type;

                // Для новой машины обновляем год и цены при КАЖДОЙ смене комплектации
                if (_currentVehicle == null)
                {
                    // 2. Подтягиваем год выпуска из БД
                    if (!string.IsNullOrEmpty(trim.CarModels?.production_years))
                    {
                        string yearsStr = trim.CarModels.production_years;
                        var years = yearsStr.Split(new[] { '–', '-', '—' }, StringSplitOptions.RemoveEmptyEntries);

                        if (years.Length > 0)
                        {
                            string lastYearStr = years.Last().Trim();
                            if (int.TryParse(lastYearStr, out int parsedYear))
                            {
                                TxtYear.Text = parsedYear.ToString();
                            }
                        }
                    }
                    else
                    {
                        TxtYear.Text = DateTime.Now.Year.ToString();
                    }

                   
                    TxtPurchasePrice.Text = (trim.price * 0.85m).ToString("F2");
                    // Цена продажи = цена комплектации
                    TxtSalePrice.Text = trim.price.ToString("F2");
                }
            }
        }

        private void BtnSelectImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Изображения|*.jpg;*.png;*.jpeg" };
            if (dlg.ShowDialog() == true)
            {
                TxtImagePath.Text = dlg.FileName;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (CmbTrim.SelectedValue == null)
            {
                MessageBox.Show("Выберите комплектацию!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(TxtVin.Text) || TxtVin.Text.Trim().Length != 17)
            {
                MessageBox.Show("VIN-номер должен состоять ровно из 17 символов!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(CmbColor.Text))
            {
                MessageBox.Show("Укажите цвет автомобиля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(TxtYear.Text, out int year) || year < 1990 || year > DateTime.Now.Year + 2)
            {
                MessageBox.Show($"Год выпуска должен быть от 1990 до {DateTime.Now.Year + 2}!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtPurchasePrice.Text, out decimal purchasePrice) || purchasePrice <= 0)
            {
                MessageBox.Show("Закупочная цена должна быть положительным числом!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtSalePrice.Text, out decimal salePrice) || salePrice <= 0)
            {
                MessageBox.Show("Цена продажи должна быть положительным числом!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var context = AutosalonProEntities1.GetContext();
                string vinTrimmed = TxtVin.Text.Trim();

                // Проверка дубликата VIN
                bool isDuplicate = false;
                if (_currentVehicle == null)
                    isDuplicate = context.Vehicles.Any(v => v.vin == vinTrimmed);
                else
                {
                    int currentId = _currentVehicle.vehicle_id;
                    isDuplicate = context.Vehicles.Any(v => v.vin == vinTrimmed && v.vehicle_id != currentId);
                }

                if (isDuplicate)
                {
                    MessageBox.Show("Автомобиль с таким VIN уже есть в базе!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Обработка изображения
                string savedImagePath = null;
                if (!string.IsNullOrWhiteSpace(TxtImagePath.Text))
                {
                    if (TxtImagePath.Text.StartsWith("/Images/"))
                    {
                        savedImagePath = TxtImagePath.Text;
                    }
                    else
                    {
                        string fileName = System.IO.Path.GetFileName(TxtImagePath.Text);
                        string destFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                        System.IO.Directory.CreateDirectory(destFolder);
                        string destFile = System.IO.Path.Combine(destFolder, fileName);

                        System.IO.File.Copy(TxtImagePath.Text, destFile, true);
                        savedImagePath = "/Images/" + fileName;
                    }
                }

                string status = (CmbStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "InStock";

                if (_currentVehicle == null)
                {
                    var newVehicle = new Vehicles
                    {
                        trim_id = (int)CmbTrim.SelectedValue,
                        vin = vinTrimmed,
                        color = CmbColor.Text.Trim(),
                        production_year = year,
                        status = status,
                        purchase_price = purchasePrice,
                        sale_price = salePrice,
                        image_path = savedImagePath,
                        arrival_date = DateTime.Now,
                        mileage = 0
                    };
                    context.Vehicles.Add(newVehicle);
                }
                else
                {
                    var v = context.Vehicles.FirstOrDefault(x => x.vehicle_id == _currentVehicle.vehicle_id);

                    if (v == null)
                    {
                        MessageBox.Show("Автомобиль не найден в БД!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    v.trim_id = (int)CmbTrim.SelectedValue;
                    v.vin = vinTrimmed;
                    v.color = CmbColor.Text.Trim();
                    v.production_year = year;
                    v.status = status;
                    v.purchase_price = purchasePrice;
                    v.sale_price = salePrice;

                    if (savedImagePath != null)
                        v.image_path = savedImagePath;

                    // 3. Принудительно помечаем сущность как измененную (на всякий случай)
                   
                }

                context.SaveChanges();
                MessageBox.Show("Сохранено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                string message = ex.Message;
                if (ex.InnerException != null)
                {
                    message += "\n\nВнутренняя ошибка: " + ex.InnerException.Message;

                    if (ex.InnerException.InnerException != null)
                    {
                        message += "\n\nДетали SQL: " + ex.InnerException.InnerException.Message;
                    }
                }
                MessageBox.Show(message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
    }
}