using System; 
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Cadastral.Commands;

namespace Cadastral.ViewModels
{
    public class TablesManagementViewModel : INotifyPropertyChanged
    {
        private readonly Dictionary<string, Type> _viewModelTypes;

        private object _currentTableViewModel;
        public object CurrentTableViewModel
        {
            get => _currentTableViewModel;
            set
            {
                if (_currentTableViewModel != value)
                {
                    _currentTableViewModel = value;
                    OnPropertyChanged(nameof(CurrentTableViewModel));
                }
            }
        }

        public ICommand ChangeTableCommand { get; }

        public TablesManagementViewModel()
        {
            _viewModelTypes = new Dictionary<string, Type>
            {

                { "RealEstateObject", typeof(RealEstateObjectViewModel) },
                { "Document", typeof(DocumentViewModel) },
                { "Valuation", typeof(ValuationViewModel) },
                { "ValuationParameterLink", typeof(ValuationParameterLinkViewModel) }
            };

            if (_viewModelTypes.Any())
            {
                CurrentTableViewModel = Activator.CreateInstance(_viewModelTypes.First().Value);
            }

            ChangeTableCommand = new RelayCommand(ChangeTable);
        }

        private void ChangeTable(object parameter)
        {
            if (parameter is string tableName)
            {
                if (_viewModelTypes.TryGetValue(tableName, out Type viewModelType))
                {

                    if (_currentTableViewModel == null || _currentTableViewModel.GetType() != viewModelType)
                    {

                        CurrentTableViewModel = Activator.CreateInstance(viewModelType);
                    }
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
