using System.Globalization;
using System.Windows.Data;
using WPFUI.Models;

namespace WPFUI.Converters
{
    public class ResourceCapacityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Dictionary<ResourceType, int> capacities &&
                parameter is string resourceTypeName &&
                Enum.TryParse<ResourceType>(resourceTypeName, out var resourceType))
            {
                return capacities.TryGetValue(resourceType, out var capacity) ? capacity : 0;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
