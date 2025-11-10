using Cadastral.Commands;
using Cadastral.ViewModels.Base;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Data.SqlClient;
using System.IO;
using System.Data;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.Windows.Forms;
using System.Globalization;
using System.Text;
using System.Windows.Input;
using System.Collections.Generic;

namespace Cadastral.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        private readonly DbManager _dbManager;
        public ICommand BackupDatabaseCommand { get; }
        public ICommand ExportTablesToPdfCommand { get; }
        public ObservableCollection<ExportableTableInfo> ExportableTables { get; set; }

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public SettingsViewModel()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            _dbManager = new DbManager();
            if (_dbManager == null)
            {
                ErrorMessage = "Ошибка инициализации менеджера БД. Функционал страницы может быть ограничен.";
                return;
            }

            ExportableTables = new ObservableCollection<ExportableTableInfo>();
            PopulateExportableTables();

            BackupDatabaseCommand = new RelayCommand(OnBackupDatabase, CanBackupDatabase);
            ExportTablesToPdfCommand = new RelayCommand(OnExportTablesToPdf, CanExportTablesToPdf);

            foreach (var table in ExportableTables)
            {
                table.PropertyChanged += (sender, e) =>
                {
                    if (e.PropertyName == nameof(ExportableTableInfo.IsSelected))
                    {
                        (ExportTablesToPdfCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    }
                };
            }
        }

        private void OnBackupDatabase(object parameter)
        {
            ErrorMessage = null;
            Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Резервные копии SQL Server (*.bak)|*.bak",
                FileName = $"Cadastral_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.bak",
                Title = "Выберите место для сохранения резервной копии"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                string backupPath = saveFileDialog.FileName;
                string dbName = "Cadastral";
                string query = $"BACKUP DATABASE [{dbName}] TO DISK = @BackupPath WITH NOFORMAT, NOINIT, NAME = N'{dbName}-Full Database Backup', SKIP, NOREWIND, NOUNLOAD, STATS = 10";

                try
                {
                    _dbManager.ExecuteNonQuery(query, new SqlParameter("@BackupPath", backupPath));
                    System.Windows.MessageBox.Show($"Резервная копия базы данных успешно создана и сохранена по пути:\n{backupPath}",
                                                    "Резервное копирование завершено", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Не удалось создать резервную копию.\nУбедитесь, что у SQL Server есть права на запись в указанную папку.\n\nСистемная информация: {ex.Message}";
                }
            }
        }

        private void OnExportTablesToPdf(object parameter)
        {
            ErrorMessage = null;
            var selectedTables = ExportableTables.Where(t => t.IsSelected).ToList();
            if (!selectedTables.Any())
            {
                System.Windows.MessageBox.Show("Пожалуйста, выберите хотя бы один отчет или таблицу для экспорта.", "Экспорт невозможен", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf",
                FileName = $"Cadastral_Export_{DateTime.Now:yyyyMMdd_HHmmss}.pdf",
                Title = "Выберите место для сохранения PDF-файла"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                string pdfFilePath = saveFileDialog.FileName;
                Document pdfDoc = new Document(PageSize.A4.Rotate(), 25f, 25f, 30f, 30f);
                PdfWriter writer = null;

                try
                {
                    string fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                    if (!File.Exists(fontPath))
                    {
                        ErrorMessage = $"Ошибка: Файл шрифта '{fontPath}' не найден. Убедитесь, что шрифт Arial установлен в вашей системе.";
                        return;
                    }

                    // ИСПРАВЛЕНИЕ ЗДЕСЬ: BaseFont.NOT_EMBEDDED заменено на false
                    BaseFont bf = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, false);
                    Font headerFont = new Font(bf, 18, Font.BOLD, BaseColor.BLACK);
                    Font subHeaderFont = new Font(bf, 14, Font.BOLD, BaseColor.DARK_GRAY);
                    Font normalFont = new Font(bf, 9, Font.NORMAL, BaseColor.BLACK);
                    Font cellHeaderFont = new Font(bf, 9, Font.BOLD, BaseColor.WHITE);

                    writer = PdfWriter.GetInstance(pdfDoc, new FileStream(pdfFilePath, FileMode.Create));
                    pdfDoc.Open();
                    pdfDoc.Add(new Paragraph(new Phrase("Отчет по кадастровым данным", headerFont)) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 20f });

                    for (int i = 0; i < selectedTables.Count; i++)
                    {
                        var tableInfo = selectedTables[i];
                        if (i > 0)
                        {
                            pdfDoc.NewPage();
                        }

                        if (tableInfo.DisplayName == "Сводный отчет по объектам")
                        {
                            ExportCustomReportToPdf(pdfDoc, subHeaderFont, cellHeaderFont, normalFont);
                        }
                        else if (tableInfo.ViewModelType != null && Activator.CreateInstance(tableInfo.ViewModelType) is ICrudOperations viewModel)
                        {
                            ExportCrudTableToPdf(pdfDoc, viewModel, subHeaderFont, cellHeaderFont, normalFont);
                        }
                    }
                    System.Windows.MessageBox.Show($"Экспорт в PDF успешно завершен.\n\nФайл сохранен по пути:\n{pdfFilePath}",
                                                    "Экспорт завершен", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                catch (IOException ioEx)
                {
                    ErrorMessage = $"Не удалось сохранить файл. Возможно, он уже открыт в другой программе. Закройте файл и попробуйте снова.\n\nСистемная информация: {ioEx.Message}";
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Произошла непредвиденная ошибка при экспорте в PDF.\n\nСистемная информация: {ex.Message}";
                }
                finally
                {
                    if (pdfDoc.IsOpen())
                    {
                        pdfDoc.Close();
                    }
                    if (writer != null)
                    {
                        writer.Close();
                    }
                }
            }
        }
        private void PopulateExportableTables()
        {
            ExportableTables.Add(new ExportableTableInfo { DisplayName = "Объекты недвижимости", ViewModelType = typeof(RealEstateObjectViewModel), IsSelected = false });
            ExportableTables.Add(new ExportableTableInfo { DisplayName = "Документы", ViewModelType = typeof(DocumentViewModel), IsSelected = false });
            ExportableTables.Add(new ExportableTableInfo { DisplayName = "Оценки", ViewModelType = typeof(ValuationViewModel), IsSelected = false });
            ExportableTables.Add(new ExportableTableInfo { DisplayName = "Параметры оценки объектов", ViewModelType = typeof(ValuationParameterLinkViewModel), IsSelected = false });
            ExportableTables.Add(new ExportableTableInfo { DisplayName = "Сводный отчет по объектам", ViewModelType = null, IsSelected = false });
        }
        private bool CanBackupDatabase(object parameter) => true;
        private bool CanExportTablesToPdf(object parameter)
        {
            return ExportableTables.Any(t => t.IsSelected);
        }
        private void ExportCustomReportToPdf(Document pdfDoc, Font subHeaderFont, Font cellHeaderFont, Font normalFont)
        {
            pdfDoc.Add(new Paragraph(new Phrase("Таблица: Сводный отчет по объектам", subHeaderFont)) { Alignment = Element.ALIGN_LEFT, SpacingAfter = 10f });
            string query = @"
                SELECT
                    REO.CadastralNumber AS Кадастровый_номер,
                    REO.Address AS Адрес,
                    RT.Name AS Тип_недвижимости,
                    R.Name AS Регион,
                    REO.TotalArea AS Общая_площадь,
                    REO.ConstructionYear AS Год_постройки,
                    ISNULL(DocStats.Количество_документов, 0) AS Количество_документов, 
                    DocStats.Самая_ранняя_дата_документа,
                    DocStats.Самая_поздняя_дата_документа
                FROM
                    RealEstateObject AS REO
                JOIN
                    RealEstateType AS RT ON REO.TypeId = RT.Id
                JOIN
                    Region AS R ON REO.RegionId = R.Id
                LEFT JOIN (
                    SELECT
                        ObjectId,
                        COUNT(Id) AS Количество_документов,
                        FORMAT(MIN(IssueDate), 'dd.MM.yyyy') AS Самая_ранняя_дата_документа,
                        FORMAT(MAX(IssueDate), 'dd.MM.yyyy') AS Самая_поздняя_дата_документа
                    FROM
                        Document
                    GROUP BY
                        ObjectId
                ) AS DocStats ON REO.Id = DocStats.ObjectId
                ORDER BY
                    REO.CadastralNumber;";
            try
            {
                DataTable dt = _dbManager.GetData(query);
                if (dt != null && dt.Rows.Count > 0)
                {
                    PdfPTable pdfTable = new PdfPTable(dt.Columns.Count)
                    {
                        WidthPercentage = 100,
                        SpacingBefore = 5f,
                        SpacingAfter = 10f
                    };
                    pdfTable.SetWidths(new float[] { 1.5f, 2f, 1f, 1f, 1f, 1f, 1.2f, 1.2f, 1.2f });
                    foreach (DataColumn column in dt.Columns)
                    {
                        PdfPCell headerCell = new PdfPCell(new Phrase(column.ColumnName.Replace("_", " "), cellHeaderFont))
                        {
                            BackgroundColor = new BaseColor(76, 175, 80),
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            VerticalAlignment = Element.ALIGN_MIDDLE,
                            Padding = 8,
                            BorderColor = BaseColor.GRAY
                        };
                        pdfTable.AddCell(headerCell);
                    }
                    foreach (DataRow row in dt.Rows)
                    {
                        foreach (DataColumn column in dt.Columns)
                        {
                            string cellValue = row[column] == DBNull.Value ? "" : row[column].ToString();
                            pdfTable.AddCell(new Phrase(cellValue, normalFont));
                        }
                    }
                    pdfDoc.Add(pdfTable);
                }
                else
                {
                    pdfDoc.Add(new Paragraph(new Phrase("Нет данных для отображения.", normalFont)) { SpacingAfter = 10f });
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при экспорте сводного отчета: {ex.Message}";
                pdfDoc.Add(new Paragraph(new Phrase($"[Ошибка при экспорте отчета: {ex.Message}]", normalFont)) { SpacingAfter = 10f });
            }
        }
        private void ExportCrudTableToPdf(Document pdfDoc, ICrudOperations viewModel, Font subHeaderFont, Font cellHeaderFont, Font normalFont)
        {
            pdfDoc.Add(new Paragraph(new Phrase($"Таблица: {viewModel.GetDisplayName()}", subHeaderFont)) { Alignment = Element.ALIGN_LEFT, SpacingAfter = 10f });
            var columnMappings = viewModel.GetDisplayColumnMappings();
            var items = viewModel.GetDisplayItems();
            if (items.Any())
            {
                PdfPTable pdfTable = new PdfPTable(columnMappings.Count)
                {
                    WidthPercentage = 100,
                    SpacingBefore = 5f,
                    SpacingAfter = 10f
                };
                pdfTable.DefaultCell.Padding = 5;
                pdfTable.DefaultCell.BorderWidth = 0.5f;
                pdfTable.DefaultCell.BorderColor = BaseColor.LIGHT_GRAY;
                foreach (var mapping in columnMappings)
                {
                    PdfPCell headerCell = new PdfPCell(new Phrase(mapping.Value, cellHeaderFont))
                    {
                        BackgroundColor = new BaseColor(76, 175, 80),
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        VerticalAlignment = Element.ALIGN_MIDDLE,
                        Padding = 8,
                        BorderColor = BaseColor.GRAY
                    };
                    pdfTable.AddCell(headerCell);
                }
                foreach (var item in items)
                {
                    foreach (var mapping in columnMappings)
                    {
                        var propertyName = mapping.Key;
                        var property = item.GetType().GetProperty(propertyName);
                        string cellValue = string.Empty;
                        if (property != null)
                        {
                            object value = property.GetValue(item);
                            if (value is DateTime dateValue) cellValue = dateValue.ToString("dd.MM.yyyy");
                            else if (value is decimal decValue) cellValue = decValue.ToString("N2", CultureInfo.CurrentCulture);
                            else if (value is double dblValue) cellValue = dblValue.ToString("N2", CultureInfo.CurrentCulture);
                            else if (value is float fltValue) cellValue = fltValue.ToString("N2", CultureInfo.CurrentCulture);
                            else if (value != null) cellValue = value.ToString();
                        }
                        pdfTable.AddCell(new Phrase(cellValue, normalFont));
                    }
                }
                pdfDoc.Add(pdfTable);
            }
            else
            {
                pdfDoc.Add(new Paragraph(new Phrase("Нет данных для отображения.", normalFont)) { SpacingAfter = 10f });
            }
        }
    }
}