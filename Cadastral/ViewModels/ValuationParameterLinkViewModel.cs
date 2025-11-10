using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;
using Cadastral.Models;
using Cadastral.ViewModels.Base;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Threading;
using Cadastral.Commands;

namespace Cadastral.ViewModels
{
    public class ValuationParameterLinkViewModel : CrudViewModelBase<ValuationParameterLink>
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
        private int? _filterValuationId;
        public int? FilterValuationId
        {
            get => _filterValuationId;
            set
            {
                if (SetProperty(ref _filterValuationId, value))
                {
                }
            }
        }
        private int? _filterParameterId;
        public int? FilterParameterId
        {
            get => _filterParameterId;
            set
            {
                if (SetProperty(ref _filterParameterId, value))
                {
                }
            }
        }

        public ObservableCollection<Valuation> ValuationsForComboBox { get; set; }
        public ObservableCollection<ValuationParameter> ValuationParametersForComboBox { get; set; }
        private ValuationParameter _selectedParameterInForm;
        public ValuationParameter SelectedParameterInForm
        {
            get => _selectedParameterInForm;
            set
            {
                if (SetProperty(ref _selectedParameterInForm, value))
                {
                    if (EditedItem != null)
                    {
                        EditedItem.ParameterDataType = value?.DataType;
                        EditedItem.ValueNumericParsed = null;
                        EditedItem.ValueStringParsed = null;
                        EditedItem.ValueDateParsed = null;
                        EditedItem.ParameterValue = null;
                    }
                }
            }
        }
        private bool _canChangeKeys;
        public bool CanChangeKeys
        {
            get => _canChangeKeys;
            set => SetProperty(ref _canChangeKeys, value);
        }
        public ICommand ApplyFilterCommand { get; }
        public ICommand ResetFilterCommand { get; }
        private DispatcherTimer _filterTimer;

        public ValuationParameterLinkViewModel() : base()
        {
            _dbManager = new DbManager();
            if (_dbManager == null)
            {
                ErrorMessage = "Ошибка инициализации менеджера БД. Функционал страницы может быть ограничен.";
                return;
            }
            ValuationsForComboBox = new ObservableCollection<Valuation>();
            ValuationParametersForComboBox = new ObservableCollection<ValuationParameter>();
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
            EditedItem = new ValuationParameterLink();
            CanChangeKeys = true;
            SelectedParameterInForm = null;
        }

        protected override void OnEdit(object parameter = null)
        {
            ErrorMessage = null;
            if (SelectedItem == null) return;
            base.OnEdit(parameter);
            EditedItem = SelectedItem.Clone();
            CanChangeKeys = false;
            SelectedParameterInForm = ValuationParametersForComboBox.FirstOrDefault(p => p.Id == EditedItem.ParameterId);
        }

        protected override void OnSave(object parameter = null)
        {
            ErrorMessage = null;
            if (EditedItem == null) return;
            string query = string.Empty;
            try
            {
                if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для OnSave.");

                if (EditedItem.ValuationId <= 0 || EditedItem.ParameterId <= 0)
                {
                    MessageBox.Show("Необходимо выбрать как оценку объекта, так и параметр оценки.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (SelectedParameterInForm == null)
                {
                    MessageBox.Show("Не удалось определить тип данных для выбранного параметра. Попробуйте выбрать параметр заново.", "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                bool isValueEmpty = false;
                switch (SelectedParameterInForm.DataType?.ToLower())
                {
                    case "number":
                        isValueEmpty = !EditedItem.ValueNumericParsed.HasValue;
                        break;
                    case "string":
                        isValueEmpty = string.IsNullOrWhiteSpace(EditedItem.ValueStringParsed);
                        break;
                    case "date":
                        isValueEmpty = !EditedItem.ValueDateParsed.HasValue;
                        break;
                }

                if (isValueEmpty)
                {
                    MessageBox.Show("Поле «Значение» не может быть пустым. Пожалуйста, введите или выберите значение.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var parametersList = new List<SqlParameter>
                {
                    new SqlParameter("@ValuationId", EditedItem.ValuationId),
                    new SqlParameter("@ParameterId", EditedItem.ParameterId),
                    new SqlParameter("@ParameterValue", (object)EditedItem.ParameterValue ?? DBNull.Value)
                };

                string checkQuery = "SELECT COUNT(*) FROM ValuationParameterLink WHERE ValuationId = @ValuationId AND ParameterId = @ParameterId";
                bool exists = (int)_dbManager.ExecuteScalar(checkQuery, new SqlParameter("@ValuationId", EditedItem.ValuationId), new SqlParameter("@ParameterId", EditedItem.ParameterId)) > 0;

                if (IsAddingNew)
                {
                    if (exists)
                    {
                        MessageBox.Show("Такой параметр для данной оценки уже существует. Вы не можете добавить его повторно. Вместо этого вы можете отредактировать существующую запись.", "Ошибка дублирования", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    query = "INSERT INTO ValuationParameterLink (ValuationId, ParameterId, ParameterValue) VALUES (@ValuationId, @ParameterId, @ParameterValue)";
                }
                else
                {
                    query = "UPDATE ValuationParameterLink SET ParameterValue = @ParameterValue WHERE ValuationId = @ValuationId AND ParameterId = @ParameterId";
                }

                _dbManager.ExecuteNonQuery(query, parametersList.ToArray());
                MessageBox.Show("Параметр оценки успешно сохранен.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                base.OnSave(parameter);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при сохранении параметра оценки.\n\nСистемная информация: {ex.Message}";
            }
        }

        protected override void OnDelete(object parameter = null)
        {
            ErrorMessage = null;
            if (SelectedItem == null) return;
            var result = MessageBox.Show($"Вы уверены, что хотите удалить параметр «{SelectedItem.ValuationParameterName}» для объекта:\n{SelectedItem.RealEstateObjectAddress}?",
                                         "Подтверждение удаления",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для OnDelete.");
                    _dbManager.ExecuteNonQuery("DELETE FROM ValuationParameterLink WHERE ValuationId = @ValuationId AND ParameterId = @ParameterId",
                        new SqlParameter("@ValuationId", SelectedItem.ValuationId),
                        new SqlParameter("@ParameterId", SelectedItem.ParameterId));
                    MessageBox.Show("Параметр оценки успешно удален.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                    base.OnDelete(parameter);
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Ошибка удаления параметра оценки.\n\nСистемная информация: {ex.Message}";
                }
            }
        }
        private void LoadLookupData()
        {
            ErrorMessage = null;
            try
            {
                if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для LoadLookupData.");
                ValuationsForComboBox.Clear();
                string queryValuations = @"
                    SELECT v.Id, reo.Address AS RealEstateObjectAddress
                    FROM Valuation v
                    JOIN RealEstateObject reo ON v.ObjectId = reo.Id
                    ORDER BY reo.Address";
                using (var dt = _dbManager.GetData(queryValuations))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            ValuationsForComboBox.Add(new Valuation
                            {
                                Id = (int)row["Id"],
                                RealEstateObjectAddress = row.IsNull("RealEstateObjectAddress") ? string.Empty : (string)row["RealEstateObjectAddress"]
                            });
                        }
                    }
                }
                ValuationParametersForComboBox.Clear();
                string queryParameters = "SELECT Id, Name, DataType FROM ValuationParameter ORDER BY Name";
                using (var dt = _dbManager.GetData(queryParameters))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            ValuationParametersForComboBox.Add(new ValuationParameter
                            {
                                Id = (int)row["Id"],
                                Name = row.IsNull("Name") ? string.Empty : (string)row["Name"],
                                DataType = row.IsNull("DataType") ? string.Empty : (string)row["DataType"]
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
            FilterValuationId = null;
            FilterParameterId = null;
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
                    SELECT vpl.ValuationId, vpl.ParameterId, vpl.ParameterValue,
                           reo.Address AS RealEstateObjectAddress,
                           vp.Name AS ValuationParameterName, vp.DataType AS ParameterDataType
                    FROM ValuationParameterLink vpl
                    JOIN Valuation v ON vpl.ValuationId = v.Id
                    JOIN RealEstateObject reo ON v.ObjectId = reo.Id
                    JOIN ValuationParameter vp ON vpl.ParameterId = vp.Id";
                var parametersList = new List<SqlParameter>();
                var conditions = new List<string>();
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    conditions.Add($"(reo.Address LIKE @SearchText OR vp.Name LIKE @SearchText OR vpl.ParameterValue LIKE @SearchText)");
                    parametersList.Add(new SqlParameter("@SearchText", $"%{SearchText}%"));
                }
                if (FilterValuationId.HasValue)
                {
                    conditions.Add("vpl.ValuationId = @FilterValuationId");
                    parametersList.Add(new SqlParameter("@FilterValuationId", FilterValuationId.Value));
                }
                if (FilterParameterId.HasValue)
                {
                    conditions.Add("vpl.ParameterId = @FilterParameterId");
                    parametersList.Add(new SqlParameter("@FilterParameterId", FilterParameterId.Value));
                }
                if (conditions.Count > 0)
                {
                    query += " WHERE " + string.Join(" AND ", conditions);
                }
                query += " ORDER BY vpl.ValuationId, vpl.ParameterId";
                using (var dt = _dbManager.GetData(query, parametersList.ToArray()))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            var item = new ValuationParameterLink
                            {
                                ValuationId = (int)row["ValuationId"],
                                ParameterId = (int)row["ParameterId"],
                                ParameterValue = row.IsNull("ParameterValue") ? string.Empty : (string)row["ParameterValue"],
                                RealEstateObjectAddress = row.IsNull("RealEstateObjectAddress") ? string.Empty : (string)row["RealEstateObjectAddress"],
                                ValuationParameterName = row.IsNull("ValuationParameterName") ? string.Empty : (string)row["ValuationParameterName"],
                                ParameterDataType = row.IsNull("ParameterDataType") ? string.Empty : (string)row["ParameterDataType"]
                            };
                            Items.Add(item);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке параметров оценки объектов: {ex.Message}\nSQL Запрос: {query}";
            }
        }
        public override Dictionary<string, string> GetDisplayColumnMappings()
        {
            return new Dictionary<string, string>
            {
                { "RealEstateObjectAddress", "Объект оценки" },
                { "ValuationParameterName", "Параметр" },
                { "ParameterDataType", "Тип данных" },
                { "DisplayValue", "Значение" }
            };
        }
        public override string GetDisplayName()
        {
            return "Параметры оценки объектов";
        }
    }
}