using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Autosalon
{
    public partial class SalesPage : Page
    {
        public class DealVM
        {
            public int DealId { get; set; }
            public DateTime DealDate { get; set; }
            public string ClientName { get; set; }
            public string StaffName { get; set; }
            public decimal TotalAmount { get; set; }
            public string PaymentType { get; set; }
            public string DealStatus { get; set; }
        }

        public SalesPage()
        {
            InitializeComponent();
            LoadSales();
            Loaded += (s, e) => LoadSales(); 
        }

        private void LoadSales()
        {
            var context = AutosalonProEntities1.GetContext();
            var deals = context.Deals.Include("Clients").Include("Staff").ToList();
            var result = new List<DealVM>();

            foreach (var d in deals)
            {
                string clientName = "";
                if (d.Clients != null)
                {
                    if (d.Clients.client_type == "Юрлицо") clientName = d.Clients.company_name;
                    else clientName = (d.Clients.last_name ?? "") + " " + (d.Clients.first_name ?? "");
                }

                string staffName = "";
                if (d.Staff != null) staffName = d.Staff.last_name + " " + d.Staff.first_name;

                result.Add(new DealVM
                {
                    DealId = d.deal_id,
                    DealDate = d.deal_date,
                    ClientName = clientName.Trim(),
                    StaffName = staffName.Trim(),
                    TotalAmount = d.total_amount,
                    PaymentType = d.payment_type,
                    DealStatus = d.deal_status
                });
            }
            SalesDataGrid.ItemsSource = result;
        }

        private void SellBtn_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new SellPage());
    }
}