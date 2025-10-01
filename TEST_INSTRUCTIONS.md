# 🧪 اسکریپت تست ویدیوی Dexter (HEVC 10-bit)

## مراحل تست:

### 1️⃣ بررسی اطلاعات ویدیو
```powershell
# اجرا کنید تا codec رو ببینید
.\VidLingo\FFmpeg\ffprobe.exe -v quiet -select_streams v:0 -show_entries stream=codec_name,profile,pix_fmt,width,height,bit_rate -of json "D:\Movie20250822\Dexter.S01E02.720p.10bit.BluRay.2CH.x265.PSA.Sermovie.mkv"
```

### 2️⃣ در برنامه VidLingo:

#### الف) باز کردن فایل:
1. روی دکمه **"Select Video"** کلیک کنید
2. فایل رو انتخاب کنید:
   ```
   D:\Movie20250822\Dexter.S01E02.720p.10bit.BluRay.2CH.x265.PSA.Sermovie.mkv
   ```

#### ب) چک کردن لاگ‌ها (در Output window):
باید این پیام‌ها رو ببینید:
```
🔍 Codec Analysis Results:
   - Codec: hevc
   - Profile: Main 10
   - Pixel Format: yuv420p10le
   - Compatible with MediaElement: False

✅ Using LibVLC Player for hevc Main 10 - Full hardware acceleration enabled
✅ Switched to LibVLC Player with VideoView and Hardware Acceleration
🎬 LibVLC Video Player (Full Video Rendering)
✅ LibVLC initialized for full video rendering
✅ VideoView created and attached to MediaPlayer
📁 Loading video with LibVLC: Dexter.S01E02...
✅ Video loaded successfully in LibVLC with enhanced codec support
🎬 Audio track added (ID: X)
🎬 Video track added (ID: X)
✅ Video track selected (ID: X)
📺 Video output initialized (Count: 1)
```

#### ج) پخش ویدیو:
1. روی دکمه **Play** کلیک کنید
2. باید این پیام‌ها رو ببینید:
```
▶️ LibVLC Play command sent
🎬 LibVLC: Video started playing
✅ Video started playing
```

---

## ✅ نشانه‌های موفقیت:

### 1. در UI:
- ✅ Status Label: `🎬 LibVLC Player: Dexter.S01E02... (x265/HEVC 10-bit)`
- ✅ Video Info: `🎬 LibVLC - hevc (Main 10)`
- ✅ Aspect Ratio: `📐 1280x720 | yuv420p10le | HW Accelerated`

### 2. در Video Player:
- ✅ **تصویر نمایش داده میشه** (نه سیاه!)
- ✅ صدا پخش میشه
- ✅ تصویر و صدا همگام هستن

### 3. Controls:
- ✅ دکمه Play/Pause کار می‌کنه
- ✅ Volume slider کار می‌کنه
- ✅ Position slider کار می‌کنه (میتونید seek کنید)
- ✅ دکمه Stop کار می‌کنه

---

## ❌ اگر مشکل دارید:

### علامت 1: تصویر سیاه
در لاگ دنبال این باشید:
```
⚠️ No video output! This may cause black screen.
📺 Video output initialized (Count: 0)
```

**راه حل:**
1. بررسی کنید که VideoView create شده:
   ```
   ✅ VideoView created and attached to MediaPlayer
   ```
2. بررسی کنید که video track ها detect شدن:
   ```
   🎬 Video track added
   ✅ Video track selected
   ```

### علامت 2: Error در بارگذاری
```
❌ Failed to initialize LibVLC
❌ Error loading video in LibVLC
```

**راه حل:**
1. بررسی کنید که LibVLC.dll ها موجودن:
   ```
   VidLingo\bin\Debug\net9.0-windows...\runtimes\win-x64\native\
   ```
2. VideoLAN.LibVLC.Windows package نصب باشه

### علامت 3: Controls کار نمی‌کنن
```
خطا در کنترل پخش
```

**راه حل:**
1. بررسی کنید که `_isUsingLibVLC = true` شده باشه
2. لاگ ها رو چک کنید که switch به LibVLC انجام شده:
   ```
   ✅ Switched to LibVLC Player
   ```

---

## 🔧 دستورات مفید:

### چک کردن codec:
```powershell
.\VidLingo\FFmpeg\ffprobe.exe -v quiet -select_streams v:0 -show_entries stream=codec_name,profile,pix_fmt -of csv=p=0 "path\to\video.mkv"
```

### چک کردن audio:
```powershell
.\VidLingo\FFmpeg\ffprobe.exe -v quiet -select_streams a:0 -show_entries stream=codec_name -of csv=p=0 "path\to\video.mkv"
```

### چک کردن تمام streams:
```powershell
.\VidLingo\FFmpeg\ffprobe.exe -v quiet -show_streams "path\to\video.mkv"
```

---

## 📊 نتایج مورد انتظار:

| بررسی | نتیجه مورد انتظار |
|-------|-------------------|
| Codec Detection | ✅ hevc, Main 10, yuv420p10le |
| Player Selection | ✅ LibVLC (not MediaElement) |
| VideoView | ✅ Created and attached |
| Video Output | ✅ Count = 1 |
| Playback | ✅ Video + Audio |
| Controls | ✅ All working |
| Performance | ✅ Smooth with HW acceleration |

---

## 🎬 ویدیوهای دیگر برای تست:

بعد از موفقیت با Dexter، این ویدیوها رو هم تست کنید:

### 1. HEVC 8-bit (باید با MediaElement کار کنه):
- فایل‌های x265 عادی بدون 10-bit

### 2. H.264 (باید با MediaElement کار کنه):
- فایل‌های x264 معمولی

### 3. VP9 (اگر دارید):
- برای تست codec های دیگه

---

## 📝 گزارش مشکل:

اگر مشکل داشتید، این اطلاعات رو بفرستید:

1. **لاگ کامل** از Output window
2. **اسکرین‌شات** از UI
3. **نتیجه FFprobe:**
   ```powershell
   .\VidLingo\FFmpeg\ffprobe.exe -v quiet -select_streams v:0 -show_entries stream=codec_name,profile,pix_fmt -of csv=p=0 "video_path"
   ```

---

**آماده تست هستید!** 🚀

برنامه در حال اجراست، فایل Dexter رو باز کنید و Play کنید!
