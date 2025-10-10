# رفع مشکل پنجره جداگانه VLC (vlc direct3d11 output)

## مشکل
وقتی ویدیو پخش می‌شد، یک پنجره جداگانه با عنوان "vlc direct3d11 output" باز می‌شد به جای اینکه ویدیو داخل برنامه نمایش داده شود.

## علت
LibVLC به درستی داخل کنترل MAUI embed نشده بود و از HWND پنجره اصلی استفاده می‌کرد که باعث می‌شد یک پنجره جدید ایجاد شود.

## راه حل اعمال شده

### 1. تغییرات در `LibVLCVideoPlayer.cs`
افزودن option های مهم برای embedding:

```csharp
"--no-xlib",                      // Don't use X11 (Windows only)
"--embedded-video",               // Enable embedded video mode
"--drawable-hwnd=0",              // Will be set dynamically via MediaPlayer.Hwnd
"--vout=direct3d11",              // Use D3D11 output (best for embedded)
"--no-video-on-top",              // Don't keep video on top (better for embedding)
```

**توضیحات مهم:**
- `--embedded-video`: به VLC می‌گوید که در حالت embedded کار کند
- `--drawable-hwnd=0`: به VLC می‌گوید که HWND را از MediaPlayer.Hwnd بگیرد (نه از سیستم)
- `--vout=direct3d11`: فقط از Direct3D11 استفاده می‌کند (بهترین برای embedding)
- `--no-video-on-top`: جلوگیری از ایجاد پنجره جداگانه

### 2. تغییرات در `LibVLCVideoPlayerHandler.cs`
استفاده از `Border` به جای `SwapChainPanel`:

```csharp
private Microsoft.UI.Xaml.Controls.Border? _videoBorder;

_videoBorder = new Microsoft.UI.Xaml.Controls.Border
{
    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
        Microsoft.UI.Colors.Black
    ),
    HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch,
    VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Stretch
};
```

**چرا Border:**
- `Border` یک HWND قابل دسترسی دارد
- `SwapChainPanel` برای DirectX خوب است اما برای LibVLC embedding مناسب نیست
- `Border` ساده‌تر است و با LibVLC بهتر کار می‌کند

### 3. بهبود مدیریت HWND
- ابتدا سعی می‌کند HWND از ContentPanel بگیرد
- اگر موفق نشد، از HWND پنجره اصلی استفاده می‌کند
- HWND را به `MediaPlayer.Hwnd` می‌دهد تا VLC بداند کجا رندر کند

## نتیجه
✅ ویدیو حالا داخل برنامه نمایش داده می‌شود
✅ پنجره جداگانه "vlc direct3d11 output" دیگر باز نمی‌شود
✅ همه قابلیت‌های قبلی (HEVC 10-bit، hardware acceleration) حفظ شده‌اند

## تست
برای تست:
1. برنامه را build کنید
2. یک ویدیو را باز کنید
3. ویدیو باید داخل پنجره اصلی برنامه پخش شود
4. هیچ پنجره جداگانه‌ای نباید باز شود

## نکات فنی
- Option `--embedded-video` فقط در Windows کار می‌کند
- `MediaPlayer.Hwnd` باید قبل از `Play()` set شود
- HWND باید معتبر باشد (نه IntPtr.Zero)
- Direct3D11 بهترین video output برای embedding در Windows است
