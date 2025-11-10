using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;
using Cadastral.Models;
using Cadastral.ViewModels.Base;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Threading;
using Cadastral.Commands;

namespace Cadastral.ViewModels
{
    public class DocumentViewModel : CrudViewModelBase<Document>
    {
        private readonly DbManager _dbManager;

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        private string _searchText;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }

        private string _filterDocumentNumber;
        public string FilterDocumentNumber
        {
            get => _filterDocumentNumber;
            set
            {
                if (SetProperty(ref _filterDocumentNumber, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private DateTime? _filterMinIssueDate;
        public DateTime? FilterMinIssueDate
        {
            get => _filterMinIssueDate;
            set
            {
                if (SetProperty(ref _filterMinIssueDate, value))
                {
                }
            }
        }
        private DateTime? _filterMaxIssueDate;
        public DateTime? FilterMaxIssueDate
        {
            get => _filterMaxIssueDate;
            set
            {
                if (SetProperty(ref _filterMaxIssueDate, value))
                {
                }
            }
        }
        private int? _selectedObjectId;
        public int? SelectedObjectId
        {
            get => _selectedObjectId;
            set
            {
                if (SetProperty(ref _selectedObjectId, value))
                {
                }
            }
        }
        private int? _selectedTypeId;
        public int? SelectedTypeId
        {
            get => _selectedTypeId;
            set
            {
                if (SetProperty(ref _selectedTypeId, value))
                {
                }
            }
        }

        public ObservableCollection<RealEstateObject> RealEstateObjectsForComboBox { get; set; }
        public ObservableCollection<DocumentType> DocumentTypes { get; set; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand ResetFilterCommand { get; }
        private DispatcherTimer _filterTimer;

        public DocumentViewModel() : base()
        {
            _dbManager = new DbManager();
            if (_dbManager == null)
            {
                ErrorMessage = "Ошибка инициализации менеджера БД. Функционал страницы может быть ограничен.";
                return;
            }
            RealEstateObjectsForComboBox = new ObservableCollection<RealEstateObject>();
            DocumentTypes = new ObservableCollection<DocumentType>();
            ApplyFilterCommand = new RelayCommand(ApplyFilter);
            ResetFilterCommand = new RelayCommand(ResetFilter);
            _filterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _filterTimer.Tick += (s, e) =>
            {
                _filterTimer.Stop();
                LoadData();
            };
            LoadLookupData();
            LoadData();
        }

        private void LoadLookupData()
        {
            ErrorMessage = null;
            try
            {
                if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для LoadLookupData.");
                RealEstateObjectsForComboBox.Clear();
                string queryObjects = "SELECT Id, Address FROM RealEstateObject ORDER BY Address";
                using (var dt = _dbManager.GetData(queryObjects))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            RealEstateObjectsForComboBox.Add(new RealEstateObject
                            {
                                Id = (int)row["Id"],
                                Address = row.IsNull("Address") ? string.Empty : (string)row["Address"]
                            });
                        }
                    }
                }
                DocumentTypes.Clear();
                string queryTypes = "SELECT Id, Name FROM DocumentType ORDER BY Name";
                using (var dt = _dbManager.GetData(queryTypes))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            DocumentTypes.Add(new DocumentType
                            {
                                Id = (int)row["Id"],
                                Name = row.IsNull("Name") ? string.Empty : (string)row["Name"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке связанных данных (объекты, типы документов).\n\nСистемная информация: {ex.Message}";
            }
        }


        protected override void OnAdd(object parameter = null)
        {
            ErrorMessage = null;
            base.OnAdd(parameter);
            EditedItem = new Document { IssueDate = DateTime.Today };
        }

        protected override void OnEdit(object parameter = null)
        {
            ErrorMessage = null;
            if (SelectedItem == null) return;
            base.OnEdit(parameter);
            EditedItem = SelectedItem.Clone();
        }

        protected override void OnSave(object parameter = null)
        {
            ErrorMessage = null;
            if (EditedItem == null) return;
            string query = string.Empty;
            try
            {
                if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для OnSave.");
                if (EditedItem.ObjectId <= 0 || EditedItem.TypeId <= 0 || string.IsNullOrWhiteSpace(EditedItem.DocumentNumber))
                {
                    MessageBox.Show("Для сохранения документа необходимо заполнить все обязательные поля:\n\n• Объект недвижимости\n• Тип документа\n• Номер документа",
                                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var parametersList = new List<SqlParameter>
                {
                    new SqlParameter("@ObjectId", EditedItem.ObjectId),
                    new SqlParameter("@TypeId", EditedItem.TypeId),
                    new SqlParameter("@DocumentNumber", EditedItem.DocumentNumber),
                    new SqlParameter("@IssueDate", EditedItem.IssueDate)
                };

                if (EditedItem.Id == 0)
                {
                    query = "INSERT INTO Document (ObjectId, TypeId, DocumentNumber, IssueDate) VALUES (@ObjectId, @TypeId, @DocumentNumber, @IssueDate)";
                }
                else
                {
                    query = "UPDATE Document SET ObjectId = @ObjectId, TypeId = @TypeId, DocumentNumber = @DocumentNumber, IssueDate = @IssueDate WHERE Id = @Id";
                    parametersList.Add(new SqlParameter("@Id", EditedItem.Id));
                }

                _dbManager.ExecuteNonQuery(query, parametersList.ToArray());
                MessageBox.Show("Документ успешно сохранен.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                base.OnSave(parameter);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при сохранении документа.\n\nСистемная информация: {ex.Message}";
            }
        }

        protected override void OnDelete(object parameter = null)
        {
            ErrorMessage = null;
            if (SelectedItem == null) return;

            var result = MessageBox.Show($"Вы действительно хотите удалить документ №{SelectedItem.DocumentNumber}?\n\nЭто действие необратимо.",
                                         "Подтверждение удаления",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для OnDelete.");
                    _dbManager.ExecuteNonQuery("DELETE FROM Document WHERE Id = @Id", new SqlParameter("@Id", SelectedItem.Id));
                    MessageBox.Show("Документ был успешно удален.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                    base.OnDelete(parameter);
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Ошибка удаления документа. Возможно, он связан с другими данными.\n\nСистемная информация: {ex.Message}";
                }
            }
        }

        private void ApplyFilter(object parameter)
        {
            ErrorMessage = null;
            _filterTimer.Stop();
            LoadData();
        }
        private void ResetFilter(object parameter)
        {
            ErrorMessage = null;
            FilterDocumentNumber = null;
            FilterMinIssueDate = null;
            FilterMaxIssueDate = null;
            SelectedObjectId = null;
            SelectedTypeId = null;
            SearchText = null;
            LoadData();
        }
        protected override void LoadData()
        {
            ErrorMessage = null;
            Items.Clear();
            string query = string.Empty;
            try
            {
                if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для LoadData.");
                query = @"
                    SELECT d.Id, d.ObjectId, reo.Address AS RealEstateObjectAddress,
                           d.TypeId, dt.Name AS DocumentTypeName,
                           d.DocumentNumber, d.IssueDate
                    FROM Document d
                    JOIN RealEstateObject reo ON d.ObjectId = reo.Id
                    JOIN DocumentType dt ON d.TypeId = dt.Id";
                var parametersList = new List<SqlParameter>();
                var conditions = new List<string>();
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    conditions.Add($"(d.DocumentNumber LIKE @SearchText OR reo.Address LIKE @SearchText OR dt.Name LIKE @SearchText)");
                    parametersList.Add(new SqlParameter("@SearchText", $"%{SearchText}%"));
                }
                if (!string.IsNullOrWhiteSpace(FilterDocumentNumber))
                {
                    conditions.Add("d.DocumentNumber LIKE @FilterDocumentNumber");
                    parametersList.Add(new SqlParameter("@FilterDocumentNumber", $"%{FilterDocumentNumber}%"));
                }
                if (FilterMinIssueDate.HasValue)
                {
                    conditions.Add("d.IssueDate >= @MinIssueDate");
                    parametersList.Add(new SqlParameter("@MinIssueDate", FilterMinIssueDate.Value));
                }
                if (FilterMaxIssueDate.HasValue)
                {
                    conditions.Add("d.IssueDate <= @MaxIssueDate");
                    parametersList.Add(new SqlParameter("@MaxIssueDate", FilterMaxIssueDate.Value));
                }
                if (SelectedObjectId.HasValue)
                {
                    conditions.Add("d.ObjectId = @ObjectId");
                    parametersList.Add(new SqlParameter("@ObjectId", SelectedObjectId.Value));
                }
                if (SelectedTypeId.HasValue)
                {
                    conditions.Add("d.TypeId = @TypeId");
                    parametersList.Add(new SqlParameter("@TypeId", SelectedTypeId.Value));
                }
                if (conditions.Count > 0)
                {
                    if (query.Contains(" WHERE ") && !string.IsNullOrWhiteSpace(SearchText))
                    {
                        query += " AND " + string.Join(" AND ", conditions);
                    }
                    else
                    {
                        query += " WHERE " + string.Join(" AND ", conditions);
                    }
                }
                query += " ORDER BY d.Id";
                using (var dt = _dbManager.GetData(query, parametersList.ToArray()))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            Items.Add(new Document
                            {
                                Id = (int)row["Id"],
                                ObjectId = (int)row["ObjectId"],
                                RealEstateObjectAddress = row.IsNull("RealEstateObjectAddress") ? string.Empty : (string)row["RealEstateObjectAddress"],
                                TypeId = (int)row["TypeId"],
                                DocumentTypeName = row.IsNull("DocumentTypeName") ? string.Empty : (string)row["DocumentTypeName"],
                                DocumentNumber = row.IsNull("DocumentNumber") ? string.Empty : (string)row["DocumentNumber"],
                                IssueDate = (DateTime)row["IssueDate"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке документов: {ex.Message}\nSQL Запрос: {query}";
            }
        }
        public override Dictionary<string, string> GetDisplayColumnMappings()
        {
            return new Dictionary<string, string>
            {
                { "Id", "ID" },
                { "DocumentNumber", "№ Документа" },
                { "RealEstateObjectAddress", "Объект" },
                { "DocumentTypeName", "Тип Документа" },
                { "IssueDate", "Дата Выдачи" }
            };
        }
        public override string GetDisplayName()
        {
            return "Документы";
        }
    }
}