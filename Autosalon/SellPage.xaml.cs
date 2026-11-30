using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Autosalon
{
    public partial class SellPage : Page
    {
        public SellPage()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            var context = AutosalonProEntities1.GetContext();

            // 1. Клиенты
            var clients = context.Clients.ToList();
            var clientList = new List<dynamic>();
            foreach (var c in clients)
            {
                string name = c.client_type == "Юрлицо" ? c.company_name : c.last_name + " " + c.first_name;
                clientList.Add(new { client_id = c.client_id, Display = name });
            }
            CmbClient.ItemsSource = clientList;
            CmbClient.DisplayMemberPath = "Display";
            CmbClient.SelectedValuePath = "client_id";
            CmbClient.SelectedIndex = 0;

            // 2. Менеджеры
            var staff = context.Staff
                .Where(s => s.status == "Active" &&
                           (s.position == "Менеджер по продажам" || s.position == "Старший менеджер"))
                .ToList();

            var staffList = new List<dynamic>();
            foreach (var s in staff)
                staffList.Add(new { staff_id = s.staff_id, Display = s.last_name + " " + s.first_name + " (" + s.position + ")" });

            CmbStaff.ItemsSource = staffList;
            CmbStaff.DisplayMemberPath = "Display";
            CmbStaff.SelectedValuePath = "staff_id";
            CmbStaff.SelectedIndex = 0;

            // 3. Автомобили
            var vehicles = context.Vehicles.Include("Trims.CarModels.Manufacturers")
                .Where(v => v.status == "InStock" || v.status == "Showroom").ToList();

            var vehicleList = new List<dynamic>();
            foreach (var v in vehicles)
            {
                if (v.Trims == null || v.Trims.CarModels == null || v.Trims.CarModels.Manufacturers == null) continue;
                string name = v.Trims.CarModels.Manufacturers.name + " " + v.Trims.CarModels.name + " (" + v.vin + ")";

                // Берем цену продажи из машины, если нет — из комплектации
                decimal basePrice = v.sale_price ?? v.Trims.price;

                vehicleList.Add(new { vehicle_id = v.vehicle_id, Display = name, BasePrice = basePrice });
            }
            CmbVehicle.ItemsSource = vehicleList;
            CmbVehicle.DisplayMemberPath = "Display";
            CmbVehicle.SelectedValuePath = "vehicle_id";
            CmbVehicle.SelectedIndex = 0;

            CmbVehicle.SelectionChanged += (s, e) => RecalculatePrice();
            CmbPayment.SelectionChanged += (s, e) => RecalculatePrice();

            RecalculatePrice(); 
        }

        // Метод пересчета цены в зависимости от типа оплаты
        private void RecalculatePrice()
        {
            if (CmbVehicle.SelectedItem == null || CmbPayment.SelectedItem == null) return;

            dynamic selectedVehicle = CmbVehicle.SelectedItem;
            decimal basePrice = (decimal)selectedVehicle.BasePrice;

            string paymentType = (CmbPayment.SelectedItem as ComboBoxItem).Content.ToString();
            decimal finalPrice = basePrice;

            switch (paymentType)
            {
                case "Наличные": finalPrice = basePrice; break; // Базовая цена
                case "Кредит": finalPrice = basePrice * 1.10m; break; // +10%
                case "Рассрочка": finalPrice = basePrice * 1.05m; break; // +5%
                case "Лизинг": finalPrice = basePrice * 0.95m; break; // -5%
            }

            TxtAmount.Text = finalPrice.ToString("F2");
        }

        private void BtnSell_Click(object sender, RoutedEventArgs e)
        {
            if (CmbClient.SelectedValue == null || CmbStaff.SelectedValue == null || CmbVehicle.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента, менеджера и автомобиль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtAmount.Text, out decimal amount) || amount <= 0)
            {
                MessageBox.Show("Сумма сделки должна быть положительным числом!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var context = AutosalonProEntities1.GetContext();
                int vehicleId = (int)CmbVehicle.SelectedValue;
                string payment = (CmbPayment.SelectedItem as ComboBoxItem).Content.ToString();

                var newDeal = new Deals
                {
                    client_id = (int)CmbClient.SelectedValue,
                    staff_id = (int)CmbStaff.SelectedValue,
                    deal_date = DateTime.Now,
                    total_amount = amount,
                    payment_type = payment,
                    deal_status = "Completed"
                };
                context.Deals.Add(newDeal);
                context.SaveChanges();

                var dealItem = new DealItems { deal_id = newDeal.deal_id, vehicle_id = vehicleId, price = amount };
                context.DealItems.Add(dealItem);

                var vehicle = context.Vehicles.Find(vehicleId);
                if (vehicle != null) vehicle.status = "Sold";

                context.SaveChanges();
                MessageBox.Show("Сделка успешно оформлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
    }
}