using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MathSMOCalc
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public class SmoResultItem
        {
            public string Name { get; set; }
            public string Code { get; set; }
            public double Value { get; set; }
        }

        public MainWindow()
        {
            InitializeComponent();
        }

       

        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            LambdaTb.Text = "1";
            MuTb.Text = "2";
            TObscTb.Text = "0";
            if (ChanCountTb != null) ChanCountTb.Text = "2";
            if (QueueLengthTb != null) QueueLengthTb.Text = "1";
            if (QueueListCountTb != null) QueueListCountTb.Text = "0";
            ResultsDg.ItemsSource = null;
        }

        private void CalcBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double lambdaInput = double.Parse(LambdaTb.Text);
                double muInput = double.Parse(MuTb.Text);
                double tObscInput = double.Parse(TObscTb.Text);

                int n = (ModelCb.SelectedIndex >= 3) ? int.Parse(ChanCountTb.Text) : 1;

                int m = 0;
                if (ModelCb.SelectedIndex == 1 || ModelCb.SelectedIndex == 4)
                    m = int.Parse(QueueLengthTb.Text);
                else if (ModelCb.SelectedIndex == 2 || ModelCb.SelectedIndex == 5)
                    m = int.Parse(QueueListCountTb.Text);

                if (n <= 0) throw new Exception("Количество каналов n должно быть > 0");
                if (m < 0) throw new Exception("Параметр m не может быть отрицательным");

                if (muInput <= 0 && tObscInput > 0)
                {
                    muInput = 1.0 / tObscInput;
                    MuTb.Text = muInput.ToString("F4");
                }
                else if (muInput > 0 && tObscInput <= 0)
                {
                    tObscInput = 1.0 / muInput;
                    TObscTb.Text = tObscInput.ToString("F4"); 
                }

                if (lambdaInput <= 0 || muInput <= 0)
                {
                    throw new Exception("Интенсивности потоков должны быть больше нуля!");
                }

                double lambda = ConvertToPerMinute(lambdaInput, LambdaUnitCb.SelectedIndex);
                double mu = ConvertToPerMinute(muInput, MuUnitCb.SelectedIndex);
                double rho = lambda / mu;

                List<SmoResultItem> results = new List<SmoResultItem>
                {
                    new SmoResultItem { Name = "Интенсивность нагрузки", Code = "ρ", Value = rho }
                };

                double p0 = 0, pOtk = 0, q = 0, a = 0;
                double lOch = 0, lSmo = 0, wOch = 0, wSmo = 0, kZan = 0;

                switch (ModelCb.SelectedIndex)
                {
                    case 0:
                        p0 = 1.0 / (1.0 + rho);
                        pOtk = rho / (1.0 + rho);
                        q = 1.0 - pOtk;
                        a = lambda * q;                       
                        results.Add(new SmoResultItem { Name = "Вероятность свободного состояния СМО", Code = "P0", Value = p0 });
                        results.Add(new SmoResultItem { Name = "Вероятность отказа в обслуживании", Code = "Pотк", Value = pOtk });
                        results.Add(new SmoResultItem { Name = "Относительная пропускная способность", Code = "Q", Value = q });
                        results.Add(new SmoResultItem { Name = "Абсолютная пропускная способность", Code = "A", Value = a });
                        break;

                    case 1:
                        if (Math.Abs(rho - 1.0) < 0.0001)
                        {
                            p0 = 1.0 / (m + 2.0);
                            pOtk = p0;
                            lOch = m * (m + 1.0) / (2.0 * (m + 2.0));
                        }
                        else
                        {
                            p0 = (1.0 - rho) / (1.0 - Math.Pow(rho, m + 2));
                            pOtk = Math.Pow(rho, m + 1) * p0;
                            lOch = (Math.Pow(rho, 2) * (1.0 - Math.Pow(rho, m) * (m - m * rho + 1.0))) / Math.Pow(1.0 - rho, 2) * p0;
                        }
                        q = 1.0 - pOtk;
                        a = lambda * q;
                        kZan = 1.0 - p0;
                        lSmo = lOch + kZan;
                        wOch = lOch / lambda;
                        wSmo = lSmo / lambda;

                        results.Add(new SmoResultItem { Name = "Вероятность свободного состояния СМО", Code = "P0", Value = p0 });
                        results.Add(new SmoResultItem { Name = "Вероятность отказа в обслуживании", Code = "Pотк", Value = pOtk });
                        results.Add(new SmoResultItem { Name = "Относительная пропускная способность", Code = "Q", Value = q });
                        results.Add(new SmoResultItem { Name = "Абсолютная пропускная способность", Code = "A", Value = a });
                        results.Add(new SmoResultItem { Name = "Интенсивность нагрузки канала", Code = "Lобсл", Value = kZan });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в очереди", Code = "Lоч", Value = lOch });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в системе", Code = "Lсист", Value = lSmo });
                        break;

                    case 2:
                        if (rho >= 1.0) throw new Exception("Очередь уходит в бесконечность (ρ >= 1). Стационарный режим невозможен.");
                        p0 = 1.0 - rho;
                        lSmo = rho / (1.0 - rho);
                        lOch = Math.Pow(rho, 2) / (1.0 - rho);
                        wSmo = 1.0 / (mu - lambda);
                        wOch = rho / (mu - lambda);
                        kZan = rho;

                        results.Add(new SmoResultItem { Name = "Вероятность свободного состояния СМО", Code = "P0", Value = p0 });
                        results.Add(new SmoResultItem { Name = "Интенсивность нагрузки канала", Code = "Lобсл", Value = kZan });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в очереди", Code = "Lоч", Value = lOch });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в системе", Code = "Lсист", Value = lSmo });
                        results.Add(new SmoResultItem { Name = "Среднее время ожидания заявки в очереди", Code = "Tоч", Value = wOch });
                        results.Add(new SmoResultItem { Name = "Среднее время пребывания заявки в СМО", Code = "Tсист", Value = wSmo });

                        if (m > 0)
                        {
                            double pM = Math.Pow(rho, m + 1) * p0;
                            results.Add(new SmoResultItem { Name = $"Вероятность ровно {m} заявок в очереди", Code = $"P(оч={m})", Value = pM });
                        }
                        break;

                    case 3:
                        double sum3 = 1.0;
                        double term3 = 1.0;
                        for (int i = 1; i <= n; i++)
                        {
                            term3 *= (rho / i);
                            sum3 += term3;
                        }
                        p0 = 1.0 / sum3;
                        pOtk = term3 * p0;
                        q = 1.0 - pOtk;
                        a = lambda * q;
                        kZan = a / mu;

                        results.Add(new SmoResultItem { Name = "Вероятность свободного состояния СМО", Code = "P0", Value = p0 });
                        results.Add(new SmoResultItem { Name = "Вероятность отказа в обслуживании", Code = "Pотк", Value = pOtk });
                        results.Add(new SmoResultItem { Name = "Относительная пропускная способность", Code = "Q", Value = q });
                        results.Add(new SmoResultItem { Name = "Абсолютная пропускная способность", Code = "A", Value = a });
                        results.Add(new SmoResultItem { Name = "Среднее число занятых каналов", Code = "Kзан", Value = kZan });
                        break;

                    case 4:
                        double sum4 = 1.0;
                        double term4 = 1.0;
                        for (int i = 1; i <= n; i++)
                        {
                            term4 *= (rho / i);
                            sum4 += term4;
                        }
                        double queueSum = 0;
                        double chi = rho / n;
                        for (int i = 1; i <= m; i++)
                        {
                            queueSum += Math.Pow(chi, i);
                        }
                        sum4 += term4 * queueSum;
                        p0 = 1.0 / sum4;
                        pOtk = term4 * Math.Pow(chi, m) * p0;
                        q = 1.0 - pOtk;
                        a = lambda * q;
                        if (Math.Abs(chi - 1.0) < 0.0001)
                            lOch = term4 * (m * (m + 1.0) / 2.0) * p0;
                        else
                            lOch = (term4 * chi * (1.0 - Math.Pow(chi, m) * (m + 1.0 - m * chi))) / Math.Pow(1.0 - chi, 2) * p0;
                        kZan = a / mu;
                        lSmo = lOch + kZan;
                        wOch = lOch / lambda;
                        wSmo = lSmo / lambda;

                        results.Add(new SmoResultItem { Name = "Вероятность свободного состояния СМО", Code = "P0", Value = p0 });
                        results.Add(new SmoResultItem { Name = "Вероятность отказа в обслуживании", Code = "Pотк", Value = pOtk });
                        results.Add(new SmoResultItem { Name = "Относительная пропускная способность", Code = "Q", Value = q });
                        results.Add(new SmoResultItem { Name = "Абсолютная пропускная способность", Code = "A", Value = a });
                        results.Add(new SmoResultItem { Name = "Среднее число занятых каналов", Code = "Kзан", Value = kZan });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в очереди", Code = "Lоч", Value = lOch });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в системе", Code = "Lсист", Value = lSmo });
                        results.Add(new SmoResultItem { Name = "Среднее время ожидания заявки в очереди", Code = "Tоч", Value = wOch });
                        results.Add(new SmoResultItem { Name = "Среднее время пребывания заявки в СМО", Code = "Tсист", Value = wSmo });
                        break;

                    case 5:
                        double chi5 = rho / n;
                        if (chi5 >= 1.0) throw new Exception("Очередь уходит в бесконечность (ρ/n >= 1). Стационарный режим невозможен.");
                        double sum5 = 1.0;
                        double term5 = 1.0;
                        for (int i = 1; i <= n; i++)
                        {
                            term5 *= (rho / i);
                            sum5 += term5;
                        }
                        sum5 += (term5 * (chi5 / (1.0 - chi5)));
                        p0 = 1.0 / sum5;
                        lOch = (term5 * chi5) / Math.Pow(1.0 - chi5, 2) * p0;
                        kZan = rho;
                        lSmo = lOch + kZan;
                        wOch = lOch / lambda;
                        wSmo = lSmo / lambda;
                        results.Add(new SmoResultItem { Name = "Вероятность свободного состояния СМО", Code = "P0", Value = p0 });
                        results.Add(new SmoResultItem { Name = "Среднее число занятых каналов", Code = "Kзан", Value = kZan });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в очереди", Code = "Lоч", Value = lOch });
                        results.Add(new SmoResultItem { Name = "Среднее число заявок в системе", Code = "Lсист", Value = lSmo });
                        results.Add(new SmoResultItem { Name = "Среднее время ожидания заявки в очереди", Code = "Tоч", Value = wOch });
                        results.Add(new SmoResultItem { Name = "Среднее время пребывания заявки в СМО", Code = "Tсист", Value = wSmo });
                        if (m > 0)
                        {
                            double pNplusM = term5 * Math.Pow(chi5, m) * p0;
                            results.Add(new SmoResultItem { Name = $"Вероятность ровно {m} заявок в очереди", Code = $"P(оч={m})", Value = pNplusM });
                        }
                        break;
                }
                ResultsDg.ItemsSource = results;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка расчета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
 
        private double ConvertToPerMinute(double val, int unitIndex)
        {
            switch (unitIndex)
            {
                case 0: return val;        
                case 1: return val / 60.0;   
                case 2: return val / 1440.0; 
                default: return val;
            }
        }
        private void ExcelBtn_Click(object sender, RoutedEventArgs e)
        {
            if (ResultsDg.ItemsSource == null)
            {
                MessageBox.Show("Нет данных для выгрузки! Сначала выполните расчет.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Книга Excel (*.xlsx)|*.xlsx",
                    FileName = $"Расчет_СМО_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
                    Title = "Сохранение отчета СМО"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("Результаты расчета СМО");

                        worksheet.Cell("A1").Value = "Отчет по расчету характеристик СМО";
                        worksheet.Cell("A1").Style.Font.Bold = true;
                        worksheet.Cell("A1").Style.Font.FontSize = 16;
                        worksheet.Range("A1:C1").Row(1).Merge();

                        worksheet.Cell("A2").Value = $"Выбранная модель: {ModelCb.SelectionBoxItem?.ToString()}";
                        worksheet.Cell("A3").Value = $"Дата расчета: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
                        worksheet.Cell("A3").Style.Font.Italic = true;

                        worksheet.Cell(5, 1).Value = "Параметр";
                        worksheet.Cell(5, 2).Value = "Обозначение";
                        worksheet.Cell(5, 3).Value = "Значение";

                        var headerRange = worksheet.Range("A5:C5");
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE1F5FE"); // Светло-голубой
                        headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                        var items = ResultsDg.ItemsSource as IEnumerable<SmoResultItem>;
                        int currentRow = 6;

                        if (items != null)
                        {
                            foreach (var item in items)
                            {
                                worksheet.Cell(currentRow, 1).Value = item.Name;
                                worksheet.Cell(currentRow, 2).Value = item.Code;

                                worksheet.Cell(currentRow, 3).Value = item.Value;
                                worksheet.Cell(currentRow, 3).Style.NumberFormat.Format = "0.0000";

                                worksheet.Range(currentRow, 1, currentRow, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                worksheet.Range(currentRow, 1, currentRow, 3).Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                                currentRow++;
                            }
                        }

                        worksheet.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Данные успешно выгружены в Excel!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (IOException ex)
            {
                MessageBox.Show($"Не удалось сохранить файл. Возможно, он открыт в другой программе (например, в самом Excel).\nОшибка: {ex.Message}", "Ошибка доступа", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при генерации Excel: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
