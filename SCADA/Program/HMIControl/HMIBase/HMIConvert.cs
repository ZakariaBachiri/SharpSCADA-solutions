using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace HMIControl
{
    public class BoolToVisibleOrHidden : IValueConverter
    {
        #region Constructors
        /// <summary>
        /// The default constructor
        /// </summary>
        public BoolToVisibleOrHidden() { }
        #endregion

        #region IValueConverter Members
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? Visibility.Visible : Visibility.Hidden;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (Visibility)value == Visibility.Visible;
        }
        #endregion
    }

    public class StoreCVToHeightConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ((double)value * 127);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Bool2Visible : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null && (bool)value ? Visibility.Hidden : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return null;
        }
    }

    public class BoolToOpacityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? 1 : 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class StoreCVToOpacityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ((double)value == 0.0) ? 0 : 0.25;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_ScaleStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "Add material", "Unload", "Complete", "Wait", "Tare detection", "", "", "Pause", "Hold" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_MixerStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "Start motor", "Dry mix", "Wet mix", "Unload", "Unload", "Complete", "", "Pause", "Hold" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_LiquidBufStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "", "Wait", "Unload", "Complete", "Exception", "Pulse blow", "", "Pause", "Hold" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_HandAddStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "Add", "Wait", "Wait", "Unload", "Complete", "Error", "", "Pause", "Hold" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_LiquidAddStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "Add material", "Wait", "Wait", "Unload", "Complete", "Error", "Tare detection", "Pause", "Hold" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_CheckStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "Delay", "Weight check", "Wait", "Unload", "Complete", "Error", "Feed material", "Pause", "Hold" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_BufferStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "", "Wait", "Unload", "Complete", "", "", "", "Pause", "" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class Int16_GrindStatusConverter : IValueConverter
    {
        string[] list = new string[] { "Idle", "Start device", "Initial adjustment", "Start adjustment", "Running adjustment", "Overload", "AutoCloseMachine", "Emergency stop", "Pause", "" };
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            short index = (short)value;
            string ret = string.Empty;
            for (int i = 0; i < list.Length; i++)
            {
                if (((1<< i) & index) != 0)
                    ret += list[i] + ".";
            }
            return ret.TrimEnd('.');
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
