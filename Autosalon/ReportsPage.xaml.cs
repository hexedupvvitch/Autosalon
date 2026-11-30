using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Autosalon
{
    public partial class ReportsPage : Page
    {
        public class BrandReportVM
        {
            public string BrandName { get; set; }
            public int TotalCars { get; set; }
            public int InStockCount { get; set; }
            public int SoldCount { get; set; }
        }

        public ReportsPage()
        {
            InitializeComponent();
            LoadReport();
            Loaded += (s, e) => LoadReport();
        } // Автообновление

            private void BtnGeneratePdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var context = AutosalonProEntities1.GetContext();

                // 1. Собираем данные для отчёта
                var deals = context.Deals.Include("Clients").Include("Staff").ToList();
                var vehicles = context.Vehicles.Include("Trims.CarModels.Manufacturers").ToList();

                // Общая сумма продаж (только Completed)
                decimal totalSales = deals.Where(d => d.deal_status == "Completed").Sum(d => d.total_amount);
                int totalDeals = deals.Count(d => d.deal_status == "Completed");
                int totalCarsInStock = vehicles.Count(v => v.status == "InStock" || v.status == "Showroom");
                int totalCarsSold = vehicles.Count(v => v.status == "Sold");

                // 2. Создаём PDF
                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                                               $"Отчет_АвтоСалон_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

                Document doc = new Document(PageSize.A4, 30, 30, 30, 30);
                PdfWriter.GetInstance(doc, new FileStream(filePath, FileMode.Create));
                doc.Open();

                // Шрифт с поддержкой кириллицы
                string fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                BaseFont baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                iTextSharp.text.Font titleFont = new iTextSharp.text.Font(baseFont, 20, iTextSharp.text.Font.BOLD);
                iTextSharp.text.Font headerFont = new iTextSharp.text.Font(baseFont, 12, iTextSharp.text.Font.BOLD);
                iTextSharp.text.Font normalFont = new iTextSharp.text.Font(baseFont, 11);
                iTextSharp.text.Font boldFont = new iTextSharp.text.Font(baseFont, 12, iTextSharp.text.Font.BOLD);

                // Заголовок
                Paragraph title = new Paragraph("Полный отчет АвтоСалона", titleFont);
                title.Alignment = Element.ALIGN_CENTER;
                doc.Add(title);
                doc.Add(new Paragraph($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}", normalFont));
                doc.Add(new Paragraph(" "));

                // Блок общей статистики
                doc.Add(new Paragraph("Общая статистика", headerFont));
                doc.Add(new Paragraph($"Общая сумма продаж (Completed): {totalSales:N2} ₽", boldFont));
                doc.Add(new Paragraph($"Количество завершённых сделок: {totalDeals}", normalFont));
                doc.Add(new Paragraph($"Автомобилей в наличии: {totalCarsInStock}", normalFont));
                doc.Add(new Paragraph($"Автомобилей продано: {totalCarsSold}", normalFont));
                doc.Add(new Paragraph(" "));

                // Таблица сделок
                doc.Add(new Paragraph("Список сделок", headerFont));
                PdfPTable table = new PdfPTable(5);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 1f, 2f, 2f, 1.5f, 1.5f });

                // Заголовки таблицы
                string[] headers = { "Код", "Дата", "Клиент", "Сумма", "Статус" };
                foreach (var h in headers)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(h, headerFont));
                    cell.BackgroundColor = new BaseColor(107, 164, 164); // #6BA4A4
                    cell.HorizontalAlignment = Element.ALIGN_CENTER;
                    table.AddCell(cell);
                }

                // Данные
                foreach (var d in deals)
                {
                    string clientName = "";
                    if (d.Clients != null)
                    {
                        if (d.Clients.client_type == "Юрлицо") clientName = d.Clients.company_name;
                        else clientName = (d.Clients.last_name ?? "") + " " + (d.Clients.first_name ?? "");
                    }
                    table.AddCell(new Phrase(d.deal_id.ToString(), normalFont));
                    table.AddCell(new Phrase(d.deal_date.ToString("dd.MM.yyyy"), normalFont));
                    table.AddCell(new Phrase(clientName.Trim(), normalFont));
                    table.AddCell(new Phrase(d.total_amount.ToString("N2"), normalFont));
                    table.AddCell(new Phrase(d.deal_status, normalFont));
                }
                doc.Add(table);

                doc.Close();

                MessageBox.Show($"Отчёт сохранён: {filePath}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                // 3. Автоматически открываем PDF в программе по умолчанию
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при создании отчёта: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadReport()
        {
            var context = AutosalonProEntities1.GetContext();
            var vehicles = context.Vehicles.Include("Trims.CarModels.Manufacturers").ToList();

            var grouped = vehicles
                .Where(v => v.Trims?.CarModels?.Manufacturers != null)
                .GroupBy(v => v.Trims.CarModels.Manufacturers.name)
                .Select(g => new BrandReportVM
                {
                    BrandName = g.Key,
                    TotalCars = g.Count(),
                    InStockCount = g.Count(v => v.status == "InStock" || v.status == "Showroom"),
                    SoldCount = g.Count(v => v.status == "Sold")
                })
                .OrderByDescending(x => x.TotalCars).ToList();

            ReportGrid.ItemsSource = grouped;
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadReport();
    }
}