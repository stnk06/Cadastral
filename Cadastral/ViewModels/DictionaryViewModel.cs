using Cadastral.Commands;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Cadastral.ViewModels
{
    public class DictionaryViewModel : INotifyPropertyChanged
    {
        private readonly DbManager _dbManager;
        private readonly string _tableName;
        private readonly PropertyInfo[] _properties;
        public string ExtraStringColumn { get; }
        public string ExtraStringColumnName { get; }
        public bool HasExtraStringColumn => !string.IsNullOrEmpty(ExtraStringColumn);
        public string DisplayName { get; }
        public Type ModelType { get; }

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        private ObservableCollection<object> _items;
        public ObservableCollection<object> Items
        {
            get => _items;
            set { _items = value; OnPropertyChanged(); }
        }

        private object _selectedItem;
        public object SelectedItem
        {
            get => _selectedItem;
            set { _selectedItem = value; OnPropertyChanged(); }
        }

        private object _editedItem;
        public object EditedItem
        {
            get => _editedItem;
            set
            {
                _editedItem = value;
                if (_editedItem != null && HasExtraStringColumn)
                {
                    var prop = ModelType.GetProperty(ExtraStringColumn);
                    EditedItemExtraValue = prop?.GetValue(_editedItem)?.ToString();
                }
                else
                {
                    EditedItemExtraValue = null;
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsEditing));
            }
        }

        private string _editedItemExtraValue;
        public string EditedItemExtraValue
        {
            get => _editedItemExtraValue;
            set
            {
                _editedItemExtraValue = value;
                OnPropertyChanged();
            }
        }

        public bool IsEditing => EditedItem != null;

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand CancelEditCommand { get; }

        public DictionaryViewModel(string tableName, string displayName, Type modelType, string extraStringColumn = null, string extraStringColumnName = null)
        {
            _dbManager = new DbManager();
            _tableName = tableName;
            _properties = modelType.GetProperties().Where(p => p.CanRead && p.CanWrite).ToArray();
            ExtraStringColumn = extraStringColumn;
            ExtraStringColumnName = extraStringColumnName;
            DisplayName = displayName;
            ModelType = modelType;

            AddCommand = new RelayCommand(p => OnAdd(), p => !IsEditing);
            EditCommand = new RelayCommand(p => OnEdit(), p => SelectedItem != null && !IsEditing);
            DeleteCommand = new RelayCommand(p => OnDelete(), p => SelectedItem != null && !IsEditing);
            SaveCommand = new RelayCommand(p => OnSave(), p => IsEditing);
            CancelEditCommand = new RelayCommand(p => OnCancel(), p => IsEditing);

            LoadData();
        }

        private void LoadData()
        {
            ErrorMessage = null;
            Items = new ObservableCollection<object>();
            try
            {
                var dt = _dbManager.GetData($"SELECT * FROM {_tableName} ORDER BY Name");
                if (dt == null) return;

                foreach (DataRow row in dt.Rows)
                {
                    var item = Activator.CreateInstance(ModelType);
                    foreach (var prop in _properties)
                    {
                        if (dt.Columns.Contains(prop.Name) && row[prop.Name] != DBNull.Value)
                        {
                            var value = Convert.ChangeType(row[prop.Name], prop.PropertyType);
                            prop.SetValue(item, value);
                        }
                    }
                    Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось загрузить справочник «{DisplayName}».\n\nСистемная информация: {ex.Message}";
            }
        }

        private void OnAdd()
        {
            ErrorMessage = null;
            EditedItem = Activator.CreateInstance(ModelType);
        }

        private void OnEdit()
        {
            ErrorMessage = null;
            var editableClone = Activator.CreateInstance(ModelType);
            foreach (var prop in _properties)
            {
                var value = prop.GetValue(SelectedItem);
                prop.SetValue(editableClone, value);
            }
            EditedItem = editableClone;
        }

        private void OnDelete()
        {
            ErrorMessage = null;
            var name = ModelType.GetProperty("Name")?.GetValue(SelectedItem)?.ToString() ?? "выбранную запись";
            var result = MessageBox.Show($"Вы действительно хотите удалить запись «{name}»?\n\nЭто действие необратимо.",
                                         "Подтверждение удаления",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                var id = (int)ModelType.GetProperty("Id").GetValue(SelectedItem);
                _dbManager.ExecuteNonQuery($"DELETE FROM {_tableName} WHERE Id = @Id", new SqlParameter("@Id", id));
                MessageBox.Show($"Запись «{name}» была успешно удалена.", "Удаление завершено", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось удалить запись. Возможно, она используется в других таблицах.\n\nСистемная информация: {ex.Message}";
            }
        }

        private void OnSave()
        {
            ErrorMessage = null;
            try
            {
                var idProp = ModelType.GetProperty("Id");
                var nameProp = ModelType.GetProperty("Name");
                var id = (int)idProp.GetValue(EditedItem);
                var name = (string)nameProp.GetValue(EditedItem);

                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Поле «Название» является обязательным. Пожалуйста, заполните его.",
                                    "Некорректный ввод", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (HasExtraStringColumn)
                {
                    var prop = ModelType.GetProperty(ExtraStringColumn);
                    if (prop != null)
                    {
                        var convertedValue = System.Convert.ChangeType(EditedItemExtraValue, prop.PropertyType);
                        prop.SetValue(EditedItem, convertedValue);
                    }
                }

                var parameters = new List<SqlParameter>();
                var columns = new List<string>();
                var values = new List<string>();
                var setClauses = new List<string>();

                foreach (var prop in _properties.Where(p => p.Name != "Id"))
                {
                    columns.Add(prop.Name);
                    values.Add($"@{prop.Name}");
                    setClauses.Add($"{prop.Name} = @{prop.Name}");
                    parameters.Add(new SqlParameter($"@{prop.Name}", prop.GetValue(EditedItem) ?? DBNull.Value));
                }

                string query;
                if (id == 0)
                {
                    query = $"INSERT INTO {_tableName} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";
                }
                else
                {
                    query = $"UPDATE {_tableName} SET {string.Join(", ", setClauses)} WHERE Id = @Id";
                    parameters.Add(new SqlParameter("@Id", id));
                }
                _dbManager.ExecuteNonQuery(query, parameters.ToArray());

                MessageBox.Show("Данные успешно сохранены!", "Сохранение завершено", MessageBoxButton.OK, MessageBoxImage.Information);

                OnCancel();
                LoadData();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Не удалось сохранить данные. Проверьте корректность введенных значений.\n\nСистемная информация: {ex.Message}";
            }
        }

        private void OnCancel()
        {
            ErrorMessage = null;
            EditedItem = null;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}