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
    public class ValuationViewModel : CrudViewModelBase<Valuation>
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
        private DateTime? _filterMinValuationDate;
        public DateTime? FilterMinValuationDate
        {
            get => _filterMinValuationDate;
            set
            {
                if (SetProperty(ref _filterMinValuationDate, value))
                {
                }
            }
        }
        private DateTime? _filterMaxValuationDate;
        public DateTime? FilterMaxValuationDate
        {
            get => _filterMaxValuationDate;
            set
            {
                if (SetProperty(ref _filterMaxValuationDate, value))
                {
                }
            }
        }
        private int? _selectedValuationObjectId;
        public int? SelectedValuationObjectId
        {
            get => _selectedValuationObjectId;
            set
            {
                if (SetProperty(ref _selectedValuationObjectId, value))
                {
                }
            }
        }
        private decimal? _filterMinCadastralValue;
        public decimal? FilterMinCadastralValue
        {
            get => _filterMinCadastralValue;
            set
            {
                if (SetProperty(ref _filterMinCadastralValue, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private decimal? _filterMaxCadastralValue;
        public decimal? FilterMaxCadastralValue
        {
            get => _filterMaxCadastralValue;
            set
            {
                if (SetProperty(ref _filterMaxCadastralValue, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private string _filterValuationMethod;
        public string FilterValuationMethod
        {
            get => _filterValuationMethod;
            set
            {
                if (SetProperty(ref _filterValuationMethod, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }

        public ObservableCollection<RealEstateObject> RealEstateObjectsForComboBox { get; set; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand ResetFilterCommand { get; }
        private DispatcherTimer _filterTimer;

        public ValuationViewModel() : base()
        {
            _dbManager = new DbManager();
            if (_dbManager == null)
            {
                ErrorMessage = "Ошибка инициализации менеджера БД. Функционал страницы может быть ограничен.";
                return;
            }
            RealEstateObjectsForComboBox = new ObservableCollection<RealEstateObject>();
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


        protected override void OnAdd(object parameter = null)
        {
            ErrorMessage = null;
            base.OnAdd(parameter);
            EditedItem = new Valuation { ValuationDate = DateTime.Today };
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

                var validationErrors = new List<string>();
                if (EditedItem.ObjectId <= 0) validationErrors.Add("• Объект недвижимости");
                if (EditedItem.CadastralValue <= 0) validationErrors.Add("• Кадастровая стоимость (должна быть больше 0)");
                if (string.IsNullOrWhiteSpace(EditedItem.ValuationMethod)) validationErrors.Add("• Метод оценки");

                if (validationErrors.Count > 0)
                {
                    string errorMessage = "Для сохранения оценки необходимо заполнить поля:\n\n" + string.Join("\n", validationErrors);
                    MessageBox.Show(errorMessage, "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var parametersList = new List<SqlParameter>
                {
                    new SqlParameter("@ObjectId", EditedItem.ObjectId),
                    new SqlParameter("@ValuationDate", EditedItem.ValuationDate),
                    new SqlParameter("@CadastralValue", EditedItem.CadastralValue),
                    new SqlParameter("@ValuationMethod", EditedItem.ValuationMethod)
                };

                if (EditedItem.Id == 0)
                {
                    query = "INSERT INTO Valuation (ObjectId, ValuationDate, CadastralValue, ValuationMethod) VALUES (@ObjectId, @ValuationDate, @CadastralValue, @ValuationMethod)";
                }
                else
                {
                    query = "UPDATE Valuation SET ObjectId = @ObjectId, ValuationDate = @ValuationDate, CadastralValue = @CadastralValue, ValuationMethod = @ValuationMethod WHERE Id = @Id";
                    parametersList.Add(new SqlParameter("@Id", EditedItem.Id));
                }

                _dbManager.ExecuteNonQuery(query, parametersList.ToArray());
                MessageBox.Show("Данные об оценке успешно сохранены.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                base.OnSave(parameter);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при сохранении оценки.\n\nСистемная информация: {ex.Message}";
            }
        }

        protected override void OnDelete(object parameter = null)
        {
            ErrorMessage = null;
            if (SelectedItem == null) return;

            var result = MessageBox.Show($"Вы уверены, что хотите удалить оценку для объекта:\n{SelectedItem.RealEstateObjectAddress}?\n\nЭто действие необратимо.",
                                         "Подтверждение удаления",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для OnDelete.");
                    _dbManager.ExecuteNonQuery("DELETE FROM Valuation WHERE Id = @Id", new SqlParameter("@Id", SelectedItem.Id));
                    MessageBox.Show("Оценка была успешно удалена.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                    base.OnDelete(parameter);
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Ошибка удаления оценки. Возможно, она связана с другими данными.\n\nСистемная информация: {ex.Message}";
                }
            }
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
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке данных для подстановки: {ex.Message}";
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
            FilterMinValuationDate = null;
            FilterMaxValuationDate = null;
            SelectedValuationObjectId = null;
            FilterMinCadastralValue = null;
            FilterMaxCadastralValue = null;
            FilterValuationMethod = null;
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
                    SELECT v.Id, v.ObjectId, reo.Address AS RealEstateObjectAddress,
                           v.ValuationDate, v.CadastralValue, v.ValuationMethod
                    FROM Valuation v
                    JOIN RealEstateObject reo ON v.ObjectId = reo.Id";
                var parametersList = new List<SqlParameter>();
                var conditions = new List<string>();
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    conditions.Add($"(reo.Address LIKE @SearchText OR v.ValuationMethod LIKE @SearchText)");
                    parametersList.Add(new SqlParameter("@SearchText", $"%{SearchText}%"));
                }
                if (FilterMinValuationDate.HasValue)
                {
                    conditions.Add("v.ValuationDate >= @MinValuationDate");
                    parametersList.Add(new SqlParameter("@MinValuationDate", FilterMinValuationDate.Value));
                }
                if (FilterMaxValuationDate.HasValue)
                {
                    conditions.Add("v.ValuationDate <= @MaxValuationDate");
                    parametersList.Add(new SqlParameter("@MaxValuationDate", FilterMaxValuationDate.Value));
                }
                if (SelectedValuationObjectId.HasValue)
                {
                    conditions.Add("v.ObjectId = @ObjectId");
                    parametersList.Add(new SqlParameter("@ObjectId", SelectedValuationObjectId.Value));
                }
                if (FilterMinCadastralValue.HasValue)
                {
                    conditions.Add("v.CadastralValue >= @MinCadastralValue");
                    parametersList.Add(new SqlParameter("@MinCadastralValue", FilterMinCadastralValue.Value));
                }
                if (FilterMaxCadastralValue.HasValue)
                {
                    conditions.Add("v.CadastralValue <= @MaxCadastralValue");
                    parametersList.Add(new SqlParameter("@MaxCadastralValue", FilterMaxCadastralValue.Value));
                }
                if (!string.IsNullOrWhiteSpace(FilterValuationMethod))
                {
                    conditions.Add("v.ValuationMethod LIKE @FilterValuationMethod");
                    parametersList.Add(new SqlParameter("@FilterValuationMethod", $"%{FilterValuationMethod}%"));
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
                query += " ORDER BY v.Id";
                using (var dt = _dbManager.GetData(query, parametersList.ToArray()))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            Items.Add(new Valuation
                            {
                                Id = (int)row["Id"],
                                ObjectId = (int)row["ObjectId"],
                                RealEstateObjectAddress = row.IsNull("RealEstateObjectAddress") ? string.Empty : (string)row["RealEstateObjectAddress"],
                                ValuationDate = (DateTime)row["ValuationDate"],
                                CadastralValue = (decimal)row["CadastralValue"],
                                ValuationMethod = row.IsNull("ValuationMethod") ? string.Empty : (string)row["ValuationMethod"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке оценок: {ex.Message}\nSQL Запрос: {query}";
            }
        }
        public override Dictionary<string, string> GetDisplayColumnMappings()
        {
            return new Dictionary<string, string>
            {
                { "Id", "ID" },
                { "RealEstateObjectAddress", "Объект оценки" },
                { "ValuationDate", "Дата оценки" },
                { "CadastralValue", "Кадастровая стоимость" },
                { "ValuationMethod", "Метод оценки" }
            };
        }
        public override string GetDisplayName()
        {
            return "Оценки";
        }
    }
}