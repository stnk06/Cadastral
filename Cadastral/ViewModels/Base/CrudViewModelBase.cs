using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Cadastral.Models.Base;
using System.Collections;
using Cadastral.Commands;

namespace Cadastral.ViewModels.Base
{

    public abstract class CrudViewModelBase<T> : INotifyPropertyChanged, ICrudOperations where T : ModelBase, new()
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<TProperty>(ref TProperty field, TProperty value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<TProperty>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private ObservableCollection<T> _items;
        public ObservableCollection<T> Items
        {
            get => _items;
            set => SetProperty(ref _items, value);
        }

        private T _selectedItem;
        public T SelectedItem
        {
            get => _selectedItem;
            set => SetProperty(ref _selectedItem, value);
        }

        private T _editedItem;
        public T EditedItem
        {
            get => _editedItem;
            set
            {
                if (SetProperty(ref _editedItem, value))
                {
                    IsEditing = (value != null); 
                }
            }
        }

        private bool _isEditing;

        public bool IsEditing
        {
            get => _isEditing;
            set => SetProperty(ref _isEditing, value);
        }

        private bool _isAddingNew;
        public bool IsAddingNew
        {
            get => _isAddingNew;
            set => SetProperty(ref _isAddingNew, value);
        }


        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand CancelEditCommand { get; }
        public ICommand LoadAllCommand { get; }
        public ICommand ExportToPdfCommand { get; }


        public CrudViewModelBase()
        {
            Items = new ObservableCollection<T>();
            AddCommand = new RelayCommand(OnAdd);
            EditCommand = new RelayCommand(OnEdit, CanEdit);
            DeleteCommand = new RelayCommand(OnDelete, CanDelete);
            SaveCommand = new RelayCommand(OnSave, CanSave);
            CancelEditCommand = new RelayCommand(OnCancelEdit);
            LoadAllCommand = new RelayCommand(_ => LoadData());
            ExportToPdfCommand = new RelayCommand(ExportToPdf);
        }

        protected virtual void OnAdd(object parameter = null)
        {
            EditedItem = new T();
            IsAddingNew = true;
        }

        protected virtual bool CanEdit(object parameter) => SelectedItem != null && !IsEditing;

        protected virtual void OnEdit(object parameter = null)
        {

            IsAddingNew = false; 
        }

        protected virtual bool CanDelete(object parameter) => SelectedItem != null && !IsEditing;

        protected virtual void OnDelete(object parameter = null)
        {

        }

        protected virtual bool CanSave(object parameter) => EditedItem != default(T); 

        protected virtual void OnSave(object parameter = null)
        {
            LoadData();
            EditedItem = default(T);
            IsAddingNew = false;
        }

        protected virtual void OnCancelEdit(object parameter = null)
        {
            EditedItem = default(T);
            IsAddingNew = false; 
        }

        protected abstract void LoadData();

        public void SaveChanges()
        {
            OnSave(null); 
        }

        public void CancelChanges()
        {
            OnCancelEdit(null); 
        }

        public ObservableCollection<object> GetDisplayItems()
        {
            return new ObservableCollection<object>(Items.Cast<object>());
        }

        public abstract Dictionary<string, string> GetDisplayColumnMappings();
        public abstract string GetDisplayName();

        public void ExportToPdf(object parameter)
        {
            System.Windows.MessageBox.Show($"Экспорт таблицы '{GetDisplayName()}' в PDF...", "Экспорт в PDF", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
    }
}
