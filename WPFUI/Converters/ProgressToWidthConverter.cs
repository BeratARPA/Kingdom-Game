using System.Globalization;
using System.Windows.Data;

namespace WPFUI.Converters
{
    public class ProgressToWidthConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 2 && 
                values[0] is double progress && 
                values[1] is double maximum && 
                maximum > 0)
            {
                // Calculate percentage and return as ratio (0-1)
                var percentage = Math.Min(1.0, Math.Max(0.0, progress / maximum));
                
                // If parameter contains container width, use it
                if (parameter is string paramStr && double.TryParse(paramStr, out double containerWidth) && containerWidth > 0)
                {
                    return percentage * containerWidth;
                }
                
                // Default to 60 pixels width (same as used in XAML)
                return percentage * 60.0;
            }
            return 0.0;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
    
    // Keep the old converter for backward compatibility but fix it
    public class ProgressToPercentageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double progress && progress >= 0)
            {
                var percentage = Math.Min(100, Math.Max(0, progress));
                return percentage;
            }
            return 0.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
