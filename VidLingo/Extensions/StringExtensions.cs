using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VidLingo.Extensions
{
    public static class StringExtensions
    {
        public static string RemoveSpecialCharacters(this string input) {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            // حذف تمامی کاراکترهای نشانه‌گذاری و سمبول‌ها
            string cleaned = Regex.Replace(input, @"[\p{P}\p{S}]", "");

            // حذف فاصله‌های اضافی و نرمال‌سازی
            cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();

            return cleaned;
        }
    }
}
