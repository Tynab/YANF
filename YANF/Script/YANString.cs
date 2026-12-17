using System;
using System.Globalization;
using static System.Globalization.NumberStyles;

namespace YANF.Script
{
    public static class YANString
    {
        /// <summary>
        /// Chuyển chuỗi sang số double.
        /// </summary>
        /// <returns>Số kiểu double.</returns>
        /// <remarks>
        /// Dấu phân cách hàng nghìn chỉ được chấp nhận khi chia nhóm đúng (sau 2.0.0): với vi-VN, "1.234,5" là 1234,5 nhưng
        /// "1.5" trả về 0 (trước đây là 15).
        /// </remarks>
        public static double ParseDouble(this string str) => str.TryParseDouble(DEFAULT_DOUBLE_STYLE, null, out var num) ? num : 0d;

        /// <summary>
        /// Chuyển chuỗi sang số int.
        /// </summary>
        /// <returns>Số kiểu int.</returns>
        public static int ParseInt(this string str)
        {
            int.TryParse(str, out var num);
            return num;
        }

        /// <summary>
        /// Tries to convert a string to a <see cref="double"/> using the given culture-specific format
        /// (<see cref="NumberStyles.Float"/> | <see cref="NumberStyles.AllowThousands"/>, the same styles as <see cref="ParseDouble(string)"/>).
        /// </summary>
        /// <remarks>
        /// A group separator is accepted only between groups of the culture's sizes (<see cref="NumberFormatInfo.NumberGroupSizes"/>), in
        /// the integer part: with vi-VN, "1.234,5" is 1234.5 but "1.5" and "1.2.3" fail. <see cref="double.TryParse(string, NumberStyles, IFormatProvider, out double)"/>
        /// alone accepts a group separator anywhere, so "1.5" read as 15 in 2.0.0.
        /// </remarks>
        /// <param name="str">The string to convert. Null or empty fails.</param>
        /// <param name="provider">The format to parse with, e.g. <see cref="CultureInfo.InvariantCulture"/> or <c>new CultureInfo("vi-VN")</c>; null means <see cref="CultureInfo.CurrentCulture"/>.</param>
        /// <param name="result">The parsed value, or 0 when the conversion fails.</param>
        /// <returns>True if <paramref name="str"/> was converted; false otherwise, so a real 0 can be told apart from a failure.</returns>
        public static bool TryParseDouble(this string str, IFormatProvider provider, out double result) => str.TryParseDouble(DEFAULT_DOUBLE_STYLE, provider, out result);

        /// <summary>
        /// Tries to convert a string to a <see cref="double"/> with the given number styles and culture-specific format, for example
        /// <see cref="NumberStyles.Float"/> alone to reject any group separator.
        /// </summary>
        /// <remarks>
        /// With <see cref="NumberStyles.AllowThousands"/>, a group separator is accepted only between groups of the culture's sizes
        /// (<see cref="NumberFormatInfo.NumberGroupSizes"/>), in the integer part.
        /// </remarks>
        /// <param name="str">The string to convert. Null or empty fails.</param>
        /// <param name="style">The number styles, as for <see cref="double.TryParse(string, NumberStyles, IFormatProvider, out double)"/>.</param>
        /// <param name="provider">The format to parse with; null means <see cref="CultureInfo.CurrentCulture"/>.</param>
        /// <param name="result">The parsed value, or 0 when the conversion fails.</param>
        /// <returns>True if <paramref name="str"/> was converted; false otherwise.</returns>
        /// <exception cref="ArgumentException"><paramref name="style"/> is not a valid <see cref="NumberStyles"/> value for a floating-point number.</exception>
        public static bool TryParseDouble(this string str, NumberStyles style, IFormatProvider provider, out double result)
        {
            if (double.TryParse(str, style, provider, out result) && ((style & AllowThousands) == 0 || HasValidGroups(str, NumberFormatInfo.GetInstance(provider))))
            {
                return true;
            }
            result = 0d;
            return false;
        }

        /// <summary>
        /// Tries to convert a string to an <see cref="int"/> using the given culture-specific format
        /// (<see cref="NumberStyles.Integer"/>, the same style as <see cref="ParseInt(string)"/>).
        /// </summary>
        /// <param name="str">The string to convert. Null or empty fails.</param>
        /// <param name="provider">The format to parse with, e.g. <see cref="CultureInfo.InvariantCulture"/>; null means <see cref="CultureInfo.CurrentCulture"/>.</param>
        /// <param name="result">The parsed value, or 0 when the conversion fails.</param>
        /// <returns>True if <paramref name="str"/> was converted; false otherwise, so a real 0 can be told apart from a failure.</returns>
        public static bool TryParseInt(this string str, IFormatProvider provider, out int result) => int.TryParse(str, Integer, provider, out result);

        /// <summary>
        /// Converts a string to a <see cref="double"/> using the given culture-specific format, or returns <paramref name="fallback"/> when it cannot be converted.
        /// </summary>
        /// <param name="str">The string to convert.</param>
        /// <param name="provider">The format to parse with, e.g. <see cref="CultureInfo.InvariantCulture"/>; null means <see cref="CultureInfo.CurrentCulture"/>.</param>
        /// <param name="fallback">The value returned when <paramref name="str"/> is null, empty or not a number in that format.</param>
        /// <returns>The parsed value, or <paramref name="fallback"/>.</returns>
        public static double ParseDouble(this string str, IFormatProvider provider, double fallback) => str.TryParseDouble(provider, out var num) ? num : fallback;

        /// <summary>
        /// Converts a string to an <see cref="int"/> using the given culture-specific format, or returns <paramref name="fallback"/> when it cannot be converted.
        /// </summary>
        /// <param name="str">The string to convert.</param>
        /// <param name="provider">The format to parse with, e.g. <see cref="CultureInfo.InvariantCulture"/>; null means <see cref="CultureInfo.CurrentCulture"/>.</param>
        /// <param name="fallback">The value returned when <paramref name="str"/> is null, empty, out of range or not a number in that format.</param>
        /// <returns>The parsed value, or <paramref name="fallback"/>.</returns>
        public static int ParseInt(this string str, IFormatProvider provider, int fallback) => str.TryParseInt(provider, out var num) ? num : fallback;

        // The styles of ParseDouble(string) (those of double.TryParse(string, out double))
        private const NumberStyles DEFAULT_DOUBLE_STYLE = Float | AllowThousands;

        // The exponent letters of a number
        private static readonly char[] EXPONENT = { 'e', 'E' };

        // True when every group separator in str stands between groups of the culture's sizes, in the integer part (after a leading
        // sign, before the decimal separator and the exponent); only called once double.TryParse has accepted str
        private static bool HasValidGroups(string str, NumberFormatInfo nfi)
        {
            var group = nfi.NumberGroupSeparator;
            if (string.IsNullOrEmpty(group) || str.IndexOf(group, StringComparison.Ordinal) < 0)
            {
                return true;
            }
            var s = str.Trim();
            var start = 0;
            if (!string.IsNullOrEmpty(nfi.NegativeSign) && s.StartsWith(nfi.NegativeSign, StringComparison.Ordinal))
            {
                start = nfi.NegativeSign.Length;
            }
            else if (!string.IsNullOrEmpty(nfi.PositiveSign) && s.StartsWith(nfi.PositiveSign, StringComparison.Ordinal))
            {
                start = nfi.PositiveSign.Length;
            }
            var end = s.Length;
            var dec = string.IsNullOrEmpty(nfi.NumberDecimalSeparator) ? -1 : s.IndexOf(nfi.NumberDecimalSeparator, start, StringComparison.Ordinal);
            if (dec >= 0)
            {
                end = dec;
            }
            var exp = s.IndexOfAny(EXPONENT, start);
            if (exp >= 0 && exp < end)
            {
                end = exp;
            }
            if (s.IndexOf(group, end, StringComparison.Ordinal) >= 0)
            {
                // a group separator in the fraction or the exponent
                return false;
            }
            var groups = s.Substring(start, end - start).Split(new[] { group }, StringSplitOptions.None);
            var sizes = nfi.NumberGroupSizes;
            var index = 0;
            // the groups right of a separator, from the right: each has the size of its place (the last size repeats; 0 ends grouping)
            for (var i = groups.Length - 1; i >= 1; i--)
            {
                var size = GroupSize(sizes, index++);
                if (size <= 0 || groups[i].Length != size || !IsDigits(groups[i]))
                {
                    return false;
                }
            }
            // the leftmost group: 1 digit up to the size of its place
            var first = groups[0];
            var firstSize = GroupSize(sizes, index);
            return first.Length > 0 && IsDigits(first) && (firstSize <= 0 || first.Length <= firstSize);
        }

        private static int GroupSize(int[] sizes, int index) => sizes == null || sizes.Length == 0 ? 3 : sizes[Math.Min(index, sizes.Length - 1)];

        private static bool IsDigits(string s)
        {
            foreach (var c in s)
            {
                if (c < '0' || c > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
