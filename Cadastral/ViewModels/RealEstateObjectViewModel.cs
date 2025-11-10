using Cadastral.Commands;
using Cadastral.Models;
using Cadastral.ViewModels.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Cadastral.ViewModels
{
    public class RealEstateObjectViewModel : CrudViewModelBase<RealEstateObject>
    {
        private readonly DbManager _dbManager;

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        #region Filter Properties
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
        private string _filterCadastralNumber;
        public string FilterCadastralNumber
        {
            get => _filterCadastralNumber;
            set
            {
                if (SetProperty(ref _filterCadastralNumber, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private string _filterAddress;
        public string FilterAddress
        {
            get => _filterAddress;
            set
            {
                if (SetProperty(ref _filterAddress, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private int? _selectedRegionId;
        public int? SelectedRegionId
        {
            get => _selectedRegionId;
            set
            {
                if (SetProperty(ref _selectedRegionId, value))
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
        private decimal? _filterMinArea;
        public decimal? FilterMinArea
        {
            get => _filterMinArea;
            set
            {
                if (SetProperty(ref _filterMinArea, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private decimal? _filterMaxArea;
        public decimal? FilterMaxArea
        {
            get => _filterMaxArea;
            set
            {
                if (SetProperty(ref _filterMaxArea, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private int? _filterMinYear;
        public int? FilterMinYear
        {
            get => _filterMinYear;
            set
            {
                if (SetProperty(ref _filterMinYear, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private int? _filterMaxYear;
        public int? FilterMaxYear
        {
            get => _filterMaxYear;
            set
            {
                if (SetProperty(ref _filterMaxYear, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private decimal? _filterMinWear;
        public decimal? FilterMinWear
        {
            get => _filterMinWear;
            set
            {
                if (SetProperty(ref _filterMinWear, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        private decimal? _filterMaxWear;
        public decimal? FilterMaxWear
        {
            get => _filterMaxWear;
            set
            {
                if (SetProperty(ref _filterMaxWear, value))
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            }
        }
        #endregion

        public ObservableCollection<Region> AllRegions { get; set; }
        public ObservableCollection<RealEstateType> AllRealEstateTypes { get; set; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand ResetFilterCommand { get; }
        private DispatcherTimer _filterTimer;

        public RealEstateObjectViewModel() : base()
        {
            _dbManager = new DbManager();
            if (_dbManager == null)
            {
                ErrorMessage = "Ошибка инициализации менеджера БД. Функционал страницы может быть ограничен.";
                return;
            }
            AllRegions = new ObservableCollection<Region>();
            AllRealEstateTypes = new ObservableCollection<RealEstateType>();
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
            EditedItem = new RealEstateObject { ConstructionYear = DateTime.Now.Year };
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
                if (string.IsNullOrWhiteSpace(EditedItem.CadastralNumber)) validationErrors.Add("• Кадастровый номер");
                if (string.IsNullOrWhiteSpace(EditedItem.Address)) validationErrors.Add("• Адрес");
                if (EditedItem.RegionId <= 0) validationErrors.Add("• Регион");
                if (EditedItem.TypeId <= 0) validationErrors.Add("• Тип недвижимости");
                if (EditedItem.TotalArea <= 0) validationErrors.Add("• Общая площадь (должна быть больше 0)");

                var selectedType = AllRealEstateTypes.FirstOrDefault(t => t.Id == EditedItem.TypeId);
                bool isLandPlot = selectedType?.Name == "Земельный участок";

                if (!isLandPlot)
                {
                    if (EditedItem.ConstructionYear <= 1800 || EditedItem.ConstructionYear > DateTime.Now.Year) validationErrors.Add("• Год постройки (некорректное значение)");
                    if (EditedItem.PhysicalWear < 0 || EditedItem.PhysicalWear > 100) validationErrors.Add("• Физический износ (должен быть в диапазоне от 0 до 100)");
                }

                if (validationErrors.Count > 0)
                {
                    string errorMessage = "Пожалуйста, исправьте следующие поля:\n\n" + string.Join("\n", validationErrors);
                    MessageBox.Show(errorMessage, "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var parametersList = new List<SqlParameter>
                {
                    new SqlParameter("@CadastralNumber", EditedItem.CadastralNumber),
                    new SqlParameter("@Address", EditedItem.Address),
                    new SqlParameter("@RegionId", EditedItem.RegionId),
                    new SqlParameter("@TypeId", EditedItem.TypeId),
                    new SqlParameter("@TotalArea", EditedItem.TotalArea),
                    new SqlParameter("@ConstructionYear", isLandPlot ? (object)DBNull.Value : EditedItem.ConstructionYear),
                    new SqlParameter("@PhysicalWear", isLandPlot ? (object)DBNull.Value : EditedItem.PhysicalWear)
                };

                if (EditedItem.Id == 0)
                {
                    query = "INSERT INTO RealEstateObject (CadastralNumber, Address, RegionId, TypeId, TotalArea, ConstructionYear, PhysicalWear) VALUES (@CadastralNumber, @Address, @RegionId, @TypeId, @TotalArea, @ConstructionYear, @PhysicalWear)";
                }
                else
                {
                    query = "UPDATE RealEstateObject SET CadastralNumber = @CadastralNumber, Address = @Address, RegionId = @RegionId, TypeId = @TypeId, TotalArea = @TotalArea, ConstructionYear = @ConstructionYear, PhysicalWear = @PhysicalWear WHERE Id = @Id";
                    parametersList.Add(new SqlParameter("@Id", EditedItem.Id));
                }

                _dbManager.ExecuteNonQuery(query, parametersList.ToArray());
                MessageBox.Show("Объект недвижимости успешно сохранен.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                base.OnSave(parameter);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при сохранении объекта недвижимости.\n\nСистемная информация: {ex.Message}";
            }
        }

        protected override void OnDelete(object parameter = null)
        {
            ErrorMessage = null;
            if (SelectedItem == null) return;

            var result = MessageBox.Show($"Вы уверены, что хотите удалить объект с кадастровым номером:\n{SelectedItem.CadastralNumber}?\n\nВнимание! Удаление объекта приведет к удалению всех связанных с ним документов и оценок.",
                                         "Подтверждение удаления объекта",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для OnDelete.");
                    _dbManager.ExecuteNonQuery("DELETE FROM RealEstateObject WHERE Id = @Id", new SqlParameter("@Id", SelectedItem.Id));
                    MessageBox.Show("Объект недвижимости и все связанные с ним данные были успешно удалены.", "Выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                    base.OnDelete(parameter);
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Ошибка удаления объекта.\n\nСистемная информация: {ex.Message}";
                }
            }
        }

        private void LoadLookupData()
        {
            ErrorMessage = null;
            try
            {
                if (_dbManager == null) throw new InvalidOperationException("DbManager не инициализирован для LoadLookupData.");
                AllRegions.Clear();
                string queryRegions = "SELECT Id, Name FROM Region ORDER BY Name";
                using (var dt = _dbManager.GetData(queryRegions))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            AllRegions.Add(new Region
                            {
                                Id = (int)row["Id"],
                                Name = row.IsNull("Name") ? string.Empty : (string)row["Name"]
                            });
                        }
                    }
                }
                AllRealEstateTypes.Clear();
                string queryTypes = "SELECT Id, Name FROM RealEstateType ORDER BY Name";
                using (var dt = _dbManager.GetData(queryTypes))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            AllRealEstateTypes.Add(new RealEstateType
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
            FilterCadastralNumber = null;
            FilterAddress = null;
            SelectedRegionId = null;
            SelectedTypeId = null;
            FilterMinArea = null;
            FilterMaxArea = null;
            FilterMinYear = null;
            FilterMaxYear = null;
            FilterMinWear = null;
            FilterMaxWear = null;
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
                    SELECT reo.Id, reo.CadastralNumber, reo.Address,
                           reo.RegionId, r.Name AS RegionName,
                           reo.TypeId, ret.Name AS RealEstateTypeName,
                           reo.TotalArea, reo.ConstructionYear, reo.PhysicalWear
                    FROM RealEstateObject reo
                    JOIN Region r ON reo.RegionId = r.Id
                    JOIN RealEstateType ret ON reo.TypeId = ret.Id";
                var parametersList = new List<SqlParameter>();
                var conditions = new List<string>();
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    conditions.Add($"(reo.CadastralNumber LIKE @SearchText OR reo.Address LIKE @SearchText)");
                    parametersList.Add(new SqlParameter("@SearchText", $"%{SearchText}%"));
                }
                if (!string.IsNullOrWhiteSpace(FilterCadastralNumber))
                {
                    conditions.Add("reo.CadastralNumber LIKE @FilterCadastralNumber");
                    parametersList.Add(new SqlParameter("@FilterCadastralNumber", $"%{FilterCadastralNumber}%"));
                }
                if (!string.IsNullOrWhiteSpace(FilterAddress))
                {
                    conditions.Add("reo.Address LIKE @FilterAddress");
                    parametersList.Add(new SqlParameter("@FilterAddress", $"%{FilterAddress}%"));
                }
                if (SelectedRegionId.HasValue)
                {
                    conditions.Add("reo.RegionId = @RegionId");
                    parametersList.Add(new SqlParameter("@RegionId", SelectedRegionId.Value));
                }
                if (SelectedTypeId.HasValue)
                {
                    conditions.Add("reo.TypeId = @TypeId");
                    parametersList.Add(new SqlParameter("@TypeId", SelectedTypeId.Value));
                }
                if (FilterMinArea.HasValue)
                {
                    conditions.Add("reo.TotalArea >= @MinArea");
                    parametersList.Add(new SqlParameter("@MinArea", FilterMinArea.Value));
                }
                if (FilterMaxArea.HasValue)
                {
                    conditions.Add("reo.TotalArea <= @MaxArea");
                    parametersList.Add(new SqlParameter("@MaxArea", FilterMaxArea.Value));
                }
                if (FilterMinYear.HasValue)
                {
                    conditions.Add("reo.ConstructionYear >= @MinYear");
                    parametersList.Add(new SqlParameter("@MinYear", FilterMinYear.Value));
                }
                if (FilterMaxYear.HasValue)
                {
                    conditions.Add("reo.ConstructionYear <= @MaxYear");
                    parametersList.Add(new SqlParameter("@MaxYear", FilterMaxYear.Value));
                }
                if (FilterMinWear.HasValue)
                {
                    conditions.Add("reo.PhysicalWear >= @MinWear");
                    parametersList.Add(new SqlParameter("@MinWear", FilterMinWear.Value));
                }
                if (FilterMaxWear.HasValue)
                {
                    conditions.Add("reo.PhysicalWear <= @MaxWear");
                    parametersList.Add(new SqlParameter("@MaxWear", FilterMaxWear.Value));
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
                query += " ORDER BY reo.Id";
                using (var dt = _dbManager.GetData(query, parametersList.ToArray()))
                {
                    if (dt != null)
                    {
                        foreach (System.Data.DataRow row in dt.Rows)
                        {
                            Items.Add(new RealEstateObject
                            {
                                Id = (int)row["Id"],
                                CadastralNumber = row.IsNull("CadastralNumber") ? string.Empty : (string)row["CadastralNumber"],
                                Address = row.IsNull("Address") ? string.Empty : (string)row["Address"],
                                RegionId = (int)row["RegionId"],
                                RegionName = row.IsNull("RegionName") ? string.Empty : (string)row["RegionName"],
                                TypeId = (int)row["TypeId"],
                                RealEstateTypeName = row.IsNull("RealEstateTypeName") ? string.Empty : (string)row["RealEstateTypeName"],
                                TotalArea = (decimal)row["TotalArea"],
                                ConstructionYear = row.IsNull("ConstructionYear") ? 0 : (int)row["ConstructionYear"],
                                PhysicalWear = row.IsNull("PhysicalWear") ? 0m : (decimal)row["PhysicalWear"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке объектов недвижимости: {ex.Message}\nSQL Запрос: {query}";
            }
        }
        public override Dictionary<string, string> GetDisplayColumnMappings()
        {
            return new Dictionary<string, string>
            {
                { "Id", "ID" },
                { "CadastralNumber", "Кадастровый номер" },
                { "Address", "Адрес" },
                { "RegionName", "Регион" },
                { "RealEstateTypeName", "Тип недвижимости" },
                { "TotalArea", "Общая площадь" },
                { "ConstructionYear", "Год постройки" },
                { "PhysicalWear", "Физ. износ (%)" }
            };
        }
        public override string GetDisplayName()
        {
            return "Объекты недвижимости";
        }
    }
}