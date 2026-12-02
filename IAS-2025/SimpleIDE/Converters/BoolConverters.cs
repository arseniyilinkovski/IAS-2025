using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SimpleIDE.Converters
{
    public class BoolToLoginTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? "Вход" : "Регистрация";
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => false;
    }

    public class BoolToLoginButtonTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? "Войти" : "Зарегистрироваться";
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => false;
    }

    public class BoolToToggleTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? "Нет аккаунта? Зарегистрироваться" : "Уже есть аккаунт? Войти";
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => false;
    }

    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(bool)value;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => false;
    }

    public class InverseVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? Visibility.Collapsed : Visibility.Visible;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => false;
    }
}