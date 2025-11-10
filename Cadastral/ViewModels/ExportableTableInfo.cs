using Cadastral.ViewModels.Base;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Cadastral.ViewModels
{
    public class ExportableTableInfo : ViewModelBase
    {
        public string DisplayName { get; set; }
        public Type ViewModelType { get; set; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }
    }
}
