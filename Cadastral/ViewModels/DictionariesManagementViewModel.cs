using Cadastral.Commands;
using Cadastral.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Cadastral.ViewModels
{
    public class DictionariesManagementViewModel : INotifyPropertyChanged
    {

        private readonly Dictionary<string, (string DisplayName, Type ModelType, string ExtraProp, string ExtraPropName)> _dictionaryInfo;

        private object _currentDictionaryViewModel;
        public object CurrentDictionaryViewModel
        {
            get => _currentDictionaryViewModel;
            set
            {
                _currentDictionaryViewModel = value;
                OnPropertyChanged();
            }
        }

        public ICommand ChangeTableCommand { get; }

        public DictionariesManagementViewModel()
        {
            _dictionaryInfo = new Dictionary<string, (string, Type, string, string)>
            {
                { "Region", ("Регионы", typeof(Region), "Code", "Код региона") },
                { "RealEstateType", ("Типы недвижимости", typeof(RealEstateType), null, null) },
                { "DocumentType", ("Типы документов", typeof(DocumentType), null, null) },
                { "ValuationParameter", ("Параметры оценки", typeof(ValuationParameter), "DataType", "Тип данных") }
            };

            ChangeTableCommand = new RelayCommand(ChangeTable);

            ChangeTable("Region");
        }

        private void ChangeTable(object parameter)
        {
            if (parameter is string key && _dictionaryInfo.TryGetValue(key, out var info))
            {
                if (CurrentDictionaryViewModel is DictionaryViewModel vm && vm.ModelType == info.ModelType)
                {
                    return;
                }

                CurrentDictionaryViewModel = new DictionaryViewModel(
                    tableName: key,
                    displayName: info.DisplayName,
                    modelType: info.ModelType,
                    extraStringColumn: info.ExtraProp,
                    extraStringColumnName: info.ExtraPropName
                );
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
