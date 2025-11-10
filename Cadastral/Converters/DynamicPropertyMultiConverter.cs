using System;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace Cadastral.Converters
{

    public class DynamicPropertyMultiConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
            {
                return null;
            }

            object sourceObject = values[0];

            string propertyName = values[1] as string;

            if (sourceObject == null || string.IsNullOrEmpty(propertyName) || values[0] == System.Windows.DependencyProperty.UnsetValue)
            {
                return null;
            }

            try
            {
                PropertyInfo propInfo = sourceObject.GetType().GetProperty(propertyName);
                if (propInfo == null)
                {
                    return $"[Свойство '{propertyName}' не найдено]";
                }

                return propInfo.GetValue(sourceObject);
            }
            catch (Exception)
            {
                return "[Ошибка привязки]";
            }
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException("DynamicPropertyMultiConverter является односторонним конвертером.");
        }
    }
}
