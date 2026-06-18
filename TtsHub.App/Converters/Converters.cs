using System.Globalization;

namespace TtsHub.App.Converters;

/// <summary>bool → opacity: true = 1.0, false = 0.35 (dimmed)</summary>
public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? 1.0 : 0.35;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>object → bool: not null</summary>
public class IsNotNullConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value != null;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>string → bool: not empty/null</summary>
public class IsNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        !string.IsNullOrEmpty(value as string);
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>int → bool: > 0</summary>
public class IsPositiveConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int i && i > 0;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>bool → inverted bool</summary>
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is false;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        value is false;
}

/// <summary>isSynthesizing bool → Speak button text</summary>
public class SpeakButtonTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? "⏳  Synthesizing…" : "▶  Speak";
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>hasError bool → border color (error or normal)</summary>
public class ErrorBorderConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#EF4444") : Color.FromArgb("#252540");
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>status ready bool → background color</summary>
public class StatusBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#0D1A0D") : Color.FromArgb("#1A0D0D");
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>status ready bool → text color (green / red)</summary>
public class StatusTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#10B981") : Color.FromArgb("#F59E0B");
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}

/// <summary>hasError bool → status icon emoji</summary>
public class StatusIconConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? "⚠️" : "ℹ️";
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        throw new NotImplementedException();
}
