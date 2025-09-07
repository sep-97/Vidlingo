# 🎯 VidLingo - خلاصه کلیدی

## چیست؟
ویدیو پلیر هوشمند برای یادگیری زبان با قابلیت ترجمه زیرنویس

## چطور کار می‌کند؟

### ⚡ Flow اصلی:
```
انتخاب ویدیو → FFmpeg پخش → نمایش زیرنویس → کلیک روی کلمه → API ترجمه → نمایش معنی
```

### 🔧 Stack فنی:
- **.NET 9 MAUI** - Framework اصلی
- **FFMpegCore** - پخش ویدیو
- **LibreTranslate** - سرویس ترجمه (Docker)
- **SQLite** - ذخیره ترجمه‌ها
- **Windows** - پلتفرم هدف

### 📁 فایل‌های کلیدی:
```
📄 FFmpegMediaView.cs     → قلب پخش ویدیو
📄 MediaViewer.cs         → Wrapper کنترل ویدیو
📄 Translator.cs          → موتور ترجمه
📄 MainPage.xaml          → رابط کاربری
📄 MauiProgram.cs         → تنظیمات اصلی
```

### ⚙️ چالش‌های فعلی:
1. **Performance** - پخش فریم به فریم کند
2. **UI Freeze** - احتمال قفل شدن رابط
3. **Windows Only** - فقط ویندوز
4. **FFmpeg Dependencies** - نیاز به binaries

### 🚀 راه‌اندازی:
```bash
# 1. LibreTranslate
docker run -p 5000:5000 libretranslate/libretranslate

# 2. FFmpeg files
# کپی ffmpeg.exe و ffprobe.exe در پوشه FFmpeg/

# 3. Build
dotnet build
```

### 💡 نکته مهم:
InitializeComponent() در MainPage.xaml.cs کامنت شده - باید فعال شود!
