using System;
using System.Globalization;
using System.Windows.Data;

namespace Cadastral.Converters
{
    public class IdToFormTitleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int id && id > 0)
            {
                return $"Редактирование записи ID: {id}";
            }
            return "Добавление новой записи";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
