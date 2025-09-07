# مستندات پروژه VidLingo

## خلاصه پروژه
**VidLingo** یک ویدیو پلیر چندپلتفرمه که با استفاده از .NET MAUI ساخته شده و قابلیت‌های زیر را دارد:
- پخش ویدیو با FFmpeg
- نمایش زیرنویس‌ها
- ترجمه کلمات با کلیک روی زیرنویس
- ذخیره ترجمه‌ها برای بازبینی

## ساختار پروژه

### 📁 Root Directory
```
VidLingo/
├── VidLingo.sln              # Solution File
├── LICENSE                   # MIT License
├── README.md                 # توضیحات پروژه
├── .gitignore               # Git ignore rules
└── VidLingo/                # پروژه اصلی
```

### 📁 VidLingo/ (پروژه اصلی)

#### 🔧 Configuration Files
- `VidLingo.csproj` - تنظیمات پروژه و وابستگی‌ها
- `MauiProgram.cs` - پیکربندی اصلی MAUI App

#### 🎯 Core Application Files
- `App.xaml` / `App.xaml.cs` - کلاس اصلی Application
- `AppShell.xaml` / `AppShell.xaml.cs` - Shell navigation
- `MainPage.xaml` / `MainPage.xaml.cs` - صفحه اصلی ویدیو پلیر

#### 📁 Classes/ (کلاس‌های کاربردی)
- `FileHelper.cs` - Helper برای کار با فایل‌ها
- `TranslationResponse.cs` - مدل پاسخ API ترجمه
- `Translator.cs` - کلاس اصلی ترجمه متن

#### 📁 Controls/ (کنترل‌های سفارشی)
- `FFmpegMediaView.cs` - کنترل پخش ویدیو با FFmpeg
- `GStreamerView.cs` - کنترل جایگزین (فعلاً خالی)
- `MediaViewer.cs` - کنترل wrapper برای MediaView

#### 📁 Extensions/
- `StringExtensions.cs` - متدهای کمکی برای String

#### 📁 Services/
- `IFolderPicker.cs` - Interface انتخاب پوشه
- `WindowsFolderPicker.cs` - پیاده‌سازی انتخاب پوشه برای Windows

#### 📁 Platforms/ (کدهای خاص هر پلتفرم)
- `Windows/` - کدهای خاص Windows
  - `FFmpegMediaViewHandler.cs` - Handler برای FFmpegMediaView
  - `App.xaml` / `App.xaml.cs` - WinUI App
  - `Package.appxmanifest` - تنظیمات Windows Package
- `Android/` - کدهای خاص Android
- `iOS/` - کدهای خاص iOS
- `MacCatalyst/` - کدهای خاص MacCatalyst
- `Tizen/` - کدهای خاص Tizen

#### 📁 Resources/
- `AppIcon/` - آیکون‌های برنامه
- `Fonts/` - فونت‌ها
- `Images/` - تصاویر
- `Styles/` - استایل‌های XAML
  - `Colors.xaml` - تعریف رنگ‌ها
  - `Styles.xaml` - استایل‌های عمومی

## ویژگی‌ها و قابلیت‌ها

### 🎬 ویدیو پلیر
- **FFmpeg Integration**: استفاده از FFMpegCore برای پخش ویدیو
- **Frame-by-Frame Playback**: پخش فریم به فریم
- **Seek Support**: قابلیت جهش در ویدیو
- **Multiple Format Support**: پشتیبانی از فرمت‌های مختلف ویدیو

### 📝 زیرنویس
- **SRT Support**: پشتیبانی از فایل‌های زیرنویس SRT
- **Dual Subtitle**: امکان نمایش دو زیرنویس همزمان
- **Time Sync**: همگام‌سازی زیرنویس با ویدیو
- **Click to Translate**: کلیک روی کلمات برای ترجمه

### 🌐 ترجمه
- **LibreTranslate Integration**: استفاده از API محلی LibreTranslate
- **Docker Support**: اجرای سرویس ترجمه با Docker
- **Multiple Alternatives**: نمایش چندین گزینه ترجمه
- **Persian Target**: ترجمه به فارسی

### 💾 ذخیره‌سازی
- **SQLite Database**: ذخیره ترجمه‌ها در پایگاه داده محلی
- **Translation History**: تاریخچه ترجمه‌ها
- **Reminder System**: سیستم یادآوری برای مرور کلمات

## معماری فنی

### 🏗️ Architecture Pattern
- **MVVM Pattern**: استفاده از الگوی Model-View-ViewModel
- **Platform Handlers**: Handler های سفارشی برای هر پلتفرم
- **Dependency Injection**: تزریق وابستگی در MauiProgram

### 📦 Dependencies
```xml
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
<PackageReference Include="CommunityToolkit.Maui" Version="8.0.1" />
<PackageReference Include="Microsoft.WindowsAppSDK" Version="1.6.250205002" />
<PackageReference Include="FFMpegCore" Version="5.1.0" />
```

### 🎯 Target Framework
```xml
<TargetFrameworks>net9.0-windows10.0.19041.0</TargetFrameworks>
<RuntimeIdentifier>win10-x64</RuntimeIdentifier>
```

## جریان کار (Workflow)

### 🎬 پخش ویدیو
1. انتخاب فایل ویدیو توسط کاربر
2. تحلیل فایل با FFProbe
3. استخراج اطلاعات duration و frame rate
4. شروع پخش فریم به فریم
5. به‌روزرسانی موقعیت پخش

### 📝 مدیریت زیرنویس
1. بارگذاری فایل SRT
2. Parse کردن timestamps و متن
3. همگام‌سازی با موقعیت ویدیو
4. نمایش زیرنویس فعال

### 🌐 فرآیند ترجمه
1. کلیک روی کلمه در زیرنویس
2. پاک‌سازی کلمه از علائم نگارشی
3. ارسال درخواست به LibreTranslate API
4. دریافت ترجمه و گزینه‌های جایگزین
5. نمایش نتیجه به کاربر
6. ذخیره در پایگاه داده

## مشکلات و چالش‌ها

### ⚠️ مشکلات فعلی
1. **MainPage.xaml.cs**: InitializeComponent() کامنت شده
2. **Performance**: پخش فریم به فریم ممکن است کند باشد
3. **Error Handling**: نیاز به بهبود مدیریت خطا
4. **UI Responsiveness**: UI ممکن است در حین پخش قفل شود

### 🔧 نکات فنی
- FFmpeg binaries باید در پوشه خروجی کپی شوند
- LibreTranslate باید روی localhost:5000 اجرا شود
- فقط Windows پشتیبانی می‌شود (فعلاً)

## راه‌اندازی و اجرا

### پیش‌نیازها
1. Visual Studio 2022 با .NET 9.0
2. Windows 10/11 SDK
3. Docker Desktop (برای LibreTranslate)

### مراحل راه‌اندازی
1. نصب FFmpeg binaries در پوشه FFmpeg/
2. اجرای LibreTranslate:
   ```bash
   docker run -it -p 5000:5000 libretranslate/libretranslate
   ```
3. Build و اجرای پروژه در Visual Studio

### فایل‌های مورد نیاز
- FFmpeg binaries: `ffmpeg.exe`, `ffprobe.exe`
- Video files: فرمت‌های پشتیبانی شده
- Subtitle files: `.srt` format

## گسترش و توسعه

### 🚀 قابلیت‌های پیشنهادی
1. پشتیبانی از فرمت‌های زیرنویس بیشتر (VTT, ASS)
2. بهبود عملکرد پخش ویدیو
3. UI بهتر برای نمایش ترجمه‌ها
4. سیستم یادآوری پیشرفته‌تر
5. پشتیبانی از زبان‌های بیشتر

### 🔧 بهبودهای فنی
1. استفاده از Hardware Acceleration
2. Caching سیستم برای فریم‌ها
3. Async/Await بهتر
4. Memory Management بهبود یافته

## نتیجه‌گیری
پروژه VidLingo یک ایده جالب و کاربردی برای یادگیری زبان است که از FFmpeg برای پخش ویدیو و LibreTranslate برای ترجمه استفاده می‌کند. با وجود برخی چالش‌های فنی، پایه‌های خوبی برای توسعه بیشتر دارد.
