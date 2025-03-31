using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VidLingo.Classes
{
    public static class FileHelper
    {
        public static string GetInstallationDirectory()
        {
#if WINDOWS
        // مسیر نصب برنامه در ویندوز (معمولاً نیاز به دسترسی Admin دارد)
        return AppContext.BaseDirectory;
#elif ANDROID
            // مسیر ذخیره‌سازی عمومی اندروید
            return Android.OS.Environment.ExternalStorageDirectory?.AbsolutePath
                ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
#elif IOS || MACCATALYST
        // مسیر Documents در iOS
        return Foundation.NSSearchPath.GetDirectories(
            Foundation.NSSearchPathDirectory.DocumentDirectory, 
            Foundation.NSSearchPathDomain.User).FirstOrDefault();
#else
        // سایر پلتفرم‌ها
        return FileSystem.AppDataDirectory;
#endif
        }

        public static string GetFilePath(string fileName)
        {
            var basePath = GetInstallationDirectory();
            return Path.Combine(basePath, fileName);
        }
    }
}
