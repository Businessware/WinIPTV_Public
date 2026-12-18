// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System;
using System.ComponentModel;

public static class GenericStringConverter
{
    /// <summary>
    /// Converts a string representation to an instance of a generic struct type T.
    /// </summary>
    public static T FromString<T>(string input) where T : struct
    {
        // Get the converter for the target type T
        var converter = TypeDescriptor.GetConverter(typeof(T));

        if (converter != null && converter.CanConvertFrom(typeof(string)))
        {
            // Use the converter to convert the string
            try
            {
                return (T)converter.ConvertFromString(input)!;
            }
            catch (Exception ex)
            {
                throw new FormatException(
                    $"Input string was not in a correct format for type {typeof(T).Name}.", ex);
            }
        }

        throw new NotSupportedException(
            $"The type {typeof(T).Name} does not have a TypeConverter that can handle string conversion.");
    }
}

