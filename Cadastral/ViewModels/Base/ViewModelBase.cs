using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Cadastral.ViewModels.Base
{
    /// <summary>
    /// Базовый класс для всех ViewModel, реализующий интерфейс INotifyPropertyChanged.
    /// </summary>
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// Уведомляет подписчиков об изменении свойства.
        /// </summary>
        /// <param name="propertyName">Имя измененного свойства.</param>
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Вспомогательный метод для установки значения свойства и вызова OnPropertyChanged.
        /// Избегает лишних уведомлений, если значение не изменилось.
        /// </summary>
        /// <typeparam name="T">Тип свойства.</typeparam>
        /// <param name="storage">Ссылка на поле для хранения значения.</param>
        /// <param name="value">Новое значение.</param>
        /// <param name="propertyName">Имя свойства. Автоматически определяется компилятором.</param>
        /// <returns>True, если значение было изменено, иначе false.</returns>
        protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(storage, value))
            {
                return false;
            }

            storage = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
