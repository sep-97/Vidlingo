# 🎬 راهنمای حل مشکل تصویر سیاه (Black Screen Fix)

## 📋 خلاصه مشکل
برای بعضی کدک‌های ویدیو (مثل **HEVC 10-bit**، **VP9**، **AV1**) فقط صدا پخش می‌شد و تصویر سیاه نمایش داده می‌شد.

---

## ✅ تغییرات انجام شده

### 1️⃣ بهبود تنظیمات LibVLC

#### تغییرات اصلی در `LibVLCVideoPlayer.cs`:

```csharp
// 🔥 Hardware Acceleration بهبود یافته
"--avcodec-hw=d3d11va",              // از D3D11 استفاده می‌کند (بهتر از "any")
"--direct3d11-hw-blending",          // فعال‌سازی hardware blending

// 🔥 Video Output با fallback
"--vout=direct3d11,win32",           // اول D3D11 را امتحان می‌کند، بعد win32

// 🔥 Color Space و Chroma بهتر
"--swscale-mode=2",                  // کیفیت بالای scaling برای 10-bit
"--audio-desync=0",                  // همگام‌سازی کامل صدا و تصویر
```

### 2️⃣ بهبود Logic تشخیص Codec

#### تشخیص هوشمند کدک و اعمال تنظیمات مناسب:

```csharp
// برای کدک‌های مدرن و 10-bit:
if (isModernCodec || isHighBitDepth)
{
    if (!_forceSoftwareDecode)
    {
        _media.AddOption(":avcodec-hw=d3d11va");  // D3D11 HW acceleration
    }
    else
    {
        _media.AddOption(":avcodec-hw=none");     // Software fallback
    }
}
```

### 3️⃣ سیستم Fallback چند مرحله‌ای

هنگامی که video output مشکل دارد، برنامه به صورت خودکار این مراحل را امتحان می‌کند:

1. **مرحله اول**: Hardware acceleration با D3D11
2. **مرحله دوم**: Software decoding (اگر HW کار نکرد)
3. **مرحله سوم**: تغییر video output به win32 (اگر D3D11 کار نکرد)
4. **مرحله چهارم**: Force کردن RV32 chroma برای compatibility

### 4️⃣ اضافه شدن دکمه دیباگ

یک دکمه **🔍 دیباگ** به UI اضافه شده که اطلاعات کامل وضعیت پخش را نمایش می‌دهد:

```
🔍 اطلاعات دیباگ:
📹 وضعیت پخش
🎛️ وضعیت پلیرها
📊 اطلاعات LibVLC
```

---

## 🎯 Codec های پشتیبانی شده

### ✅ کدک‌هایی که حالا باید کار کنند:

| Codec | 8-bit | 10-bit | وضعیت |
|-------|-------|--------|--------|
| **H.264 (AVC)** | ✅ | ✅ | کامل |
| **HEVC (H.265)** | ✅ | ✅ | کامل با HW acceleration |
| **VP9** | ✅ | ✅ | کامل |
| **VP8** | ✅ | N/A | کامل |
| **AV1** | ✅ | ✅ | با HW acceleration |
| **MPEG-4** | ✅ | N/A | کامل |
| **MPEG-2** | ✅ | N/A | کامل |

---

## 🧪 چگونه تست کنیم؟

### مرحله 1: اجرای برنامه
```powershell
cd d:\VidLingo
dotnet build
dotnet run --project VidLingo\VidLingo.csproj
```

### مرحله 2: باز کردن یک ویدیوی مشکل‌دار
- روی دکمه **"انتخاب ویدیو"** کلیک کنید
- یک فایل HEVC 10-bit یا VP9 را انتخاب کنید
- برنامه به صورت خودکار از LibVLC استفاده می‌کند

### مرحله 3: بررسی Log ها
در پنجره Output باید این پیام‌ها را ببینید:

```
🎬 Codec analysis: hevc Main 10 10-bit, Modern: True, High-bit: True
⚙️ Using D3D11 hardware acceleration for modern/high-bit codec
📺 LibVLC: Video output initialized (Count: 1)
✅ LibVLC: Video started playing
```

### مرحله 4: استفاده از دکمه دیباگ
- روی دکمه **🔍 دیباگ** کلیک کنید
- اطلاعات کامل وضعیت پخش را مشاهده کنید

---

## 🔍 عیب‌یابی (Troubleshooting)

### مشکل: هنوز تصویر سیاه است

#### راه‌حل 1: بررسی Log ها
اگر این پیام را دیدید:
```
⚠️ LibVLC: No video output! This may cause black screen.
```

این یعنی video output شروع نشده است. برنامه باید خودکار retry کند.

#### راه‌حل 2: بررسی GPU Driver ها
```powershell
# بررسی اطلاعات GPU
dxdiag
```
- مطمئن شوید driver های GPU به‌روز هستند
- برای HEVC/AV1، ممکن است نیاز به codec extension های Windows باشید

#### راه‌حل 3: نصب HEVC Video Extensions
برای Windows 10/11:
1. به Microsoft Store بروید
2. "HEVC Video Extensions" را جستجو کنید
3. نصب کنید (ممکن است هزینه داشته باشد یا نسخه رایگان از سازنده دستگاه موجود باشد)

#### راه‌حل 4: تبدیل ویدیو
اگر هیچ راه‌حلی کار نکرد، می‌توانید ویدیو را تبدیل کنید:
- روی دکمه **🔄 تبدیل کدک** کلیک کنید
- برنامه ویدیو را به H.264 8-bit MP4 تبدیل می‌کند

---

## 📊 مقایسه قبل و بعد

### ❌ قبل از Fix:
```
- HEVC 10-bit: فقط صدا ✗
- VP9 10-bit: فقط صدا ✗
- AV1: فقط صدا ✗
- هیچ fallback نبود ✗
- هیچ ابزار دیباگ نبود ✗
```

### ✅ بعد از Fix:
```
- HEVC 10-bit: صدا + تصویر ✓
- VP9 10-bit: صدا + تصویر ✓
- AV1: صدا + تصویر ✓
- Fallback چند مرحله‌ای ✓
- دکمه دیباگ ✓
- Log های کامل ✓
```

---

## 💡 نکات مهم

### 1. Hardware Acceleration
- از D3D11 برای Windows استفاده می‌شود
- برای بهترین کارایی، GPU driver های به‌روز لازم است
- اگر HW کار نکرد، خودکار به SW fallback می‌کند

### 2. Fallback Strategy
برنامه **4 روش مختلف** را به صورت خودکار امتحان می‌کند:
1. D3D11 Hardware Acceleration
2. Software Decoding
3. Win32 Video Output
4. RV32 Chroma Format

### 3. Performance
- 10-bit videos نیاز به CPU/GPU قوی‌تر دارند
- برای سیستم‌های ضعیف، Software decoding ممکن است کند باشد
- در این صورت تبدیل به H.264 8-bit توصیه می‌شود

---

## 📝 Log های مهم

### موفقیت‌آمیز بودن پخش:
```
✅ LibVLC instance created
✅ VideoView created and attached to MediaPlayer
🎬 Audio track added (ID: 0)
🎬 Video track added (ID: 0)
✅ Video track selected (ID: 0)
📺 Video output initialized (Count: 1)
🎬 LibVLC: Video started playing
```

### شکست در پخش:
```
⚠️ No video tracks detected initially
📺 Video output initialized (Count: 0)
⚠️ LibVLC: No video output! This may cause black screen.
🔁 Retrying playback with software decoding...
```

---

## 🔗 فایل‌های مرتبط

- `VidLingo/Controls/LibVLCVideoPlayer.cs` - پلیر اصلی LibVLC
- `VidLingo/Classes/CodecChecker.cs` - تشخیص کدک
- `VidLingo/MainPage.xaml.cs` - منطق UI و انتخاب پلیر
- `VIDEO_CODEC_FIX.md` - مستندات تکنیکی کامل
- `HEVC_10BIT_FIX.md` - راه‌حل HEVC 10-bit

---

## ❓ سوالات متداول

### Q: چرا بعضی ویدیوها کند پخش می‌شوند؟
A: 10-bit codecs نیاز به CPU/GPU قوی دارند. از Hardware Acceleration اطمینان حاصل کنید.

### Q: آیا می‌توانم همیشه از یک پلیر خاص استفاده کنم؟
A: بله، می‌توانید در کد `SelectOptimalPlayerForVideo` را تغییر دهید.

### Q: چرا دکمه "تبدیل کدک" نمایش داده نمی‌شود؟
A: این دکمه فقط برای کدک‌های مشکل‌دار نمایش داده می‌شود.

---

## 📞 پشتیبانی

اگر مشکلی داشتید:
1. Log ها را بررسی کنید
2. از دکمه 🔍 دیباگ استفاده کنید
3. GPU driver ها را به‌روز کنید
4. HEVC extensions را نصب کنید
5. در صورت لزوم ویدیو را تبدیل کنید

---

**تاریخ آخرین به‌روزرسانی**: اکتبر 2025
**نسخه**: 2.0 - Black Screen Fix Complete
