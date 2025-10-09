# ✅ تست راه‌حل تصویر سیاه

## 📋 Checklist تست

### مرحله 1: آماده‌سازی محیط تست

- [ ] برنامه را build کنید:
  ```powershell
  cd d:\VidLingo
  dotnet build VidLingo\VidLingo.csproj
  ```

- [ ] برنامه را اجرا کنید:
  ```powershell
  dotnet run --project VidLingo\VidLingo.csproj
  ```

---

### مرحله 2: تست کدک‌های مختلف

#### تست 1: H.264 8-bit (کنترل استاندارد)
- [ ] یک فایل H.264 MP4 معمولی باز کنید
- [ ] پخش شود و تصویر + صدا نمایش داده شود
- [ ] Log: `Using D3D11 hardware acceleration`

**نتیجه انتظاری**: ✅ پخش کامل بدون مشکل

---

#### تست 2: HEVC 8-bit
- [ ] یک فایل HEVC 8-bit باز کنید
- [ ] پخش شود و تصویر + صدا نمایش داده شود
- [ ] Log: `Using D3D11 hardware acceleration`

**نتیجه انتظاری**: ✅ پخش کامل با LibVLC

---

#### تست 3: HEVC 10-bit (تست اصلی)
- [ ] یک فایل HEVC 10-bit (مثل Dexter.mkv) باز کنید
- [ ] برنامه خودکار از LibVLC استفاده کند
- [ ] پخش شود و تصویر + صدا نمایش داده شود
- [ ] دکمه Play/Pause/Stop کار کند
- [ ] کنترل Volume کار کند

**Log های انتظاری**:
```
🎬 Codec analysis: hevc Main 10 10-bit, Modern: True, High-bit: True
⚙️ Using D3D11 hardware acceleration for modern/high-bit codec
✅ LibVLC instance created
✅ VideoView created and attached to MediaPlayer
🎬 Audio track added (ID: 0)
🎬 Video track added (ID: 0)
✅ Video track selected (ID: 0)
📺 LibVLC: Video output initialized (Count: 1)
🎬 LibVLC: Video started playing
```

**نتیجه انتظاری**: ✅ تصویر کامل بدون black screen

---

#### تست 4: VP9 10-bit
- [ ] یک فایل VP9 10-bit (WebM) باز کنید
- [ ] پخش شود با تصویر + صدا
- [ ] Log: Hardware acceleration فعال است

**نتیجه انتظاری**: ✅ پخش کامل

---

#### تست 5: AV1
- [ ] یک فایل AV1 باز کنید
- [ ] پخش شود با تصویر + صدا
- [ ] Log: Hardware acceleration فعال است

**نتیجه انتظاری**: ✅ پخش کامل

---

### مرحله 3: تست دکمه دیباگ

- [ ] روی دکمه **🔍 دیباگ** کلیک کنید
- [ ] پنجره‌ای باز شود با اطلاعات:
  - وضعیت پخش
  - پلیر فعال
  - تعداد track های video/audio
  - تنظیمات fallback

**نتیجه انتظاری**: ✅ نمایش اطلاعات کامل

---

### مرحله 4: تست Fallback

#### سناریو 1: GPU Driver قدیمی (شبیه‌سازی)
اگر D3D11 کار نکرد، Log ها باید این‌ها را نشان دهند:

```
⚠️ LibVLC: No video output! This may cause black screen.
🔁 Retrying playback with software decoding...
⚙️ Using software decoding (fallback)
```

- [ ] برنامه خودکار به software decoding می‌رود
- [ ] تصویر نمایش داده می‌شود (ممکن است کندتر باشد)

---

#### سناریو 2: تبدیل ویدیو
اگر هیچ روشی کار نکرد:

- [ ] دکمه **🔄 تبدیل کدک** نمایش داده می‌شود
- [ ] روی آن کلیک کنید
- [ ] FFmpeg ویدیو را به H.264 تبدیل می‌کند
- [ ] فایل جدید باز می‌شود و پخش می‌شود

---

### مرحله 5: تست کنترل‌های UI

با یک فایل HEVC 10-bit:

- [ ] دکمه **▶️ پخش** کار می‌کند
- [ ] دکمه **⏸️ توقف موقت** کار می‌کند
- [ ] دکمه **⏹️ توقف** کار می‌کند
- [ ] Slider **Volume** تغییر صدا می‌دهد
- [ ] Slider **Position** تغییر زمان می‌دهد

---

## 🔍 بررسی Log ها

### Log های موفقیت‌آمیز:
```
✅ D3D11 hardware acceleration
✅ VideoView created
📺 Video output initialized (Count: 1)
🎬 Video started playing
```

### Log های مشکل‌دار:
```
❌ No video tracks detected
📺 Video output initialized (Count: 0)
⚠️ No video output!
```

اگر Log های مشکل‌دار دیدید:
1. بررسی کنید fallback اتفاق افتاده است
2. از دکمه دیباگ استفاده کنید
3. GPU driver ها را به‌روز کنید

---

## 📊 نتایج تست

### تست شده با:

| کدک | Bit Depth | نتیجه | یادداشت |
|-----|-----------|-------|---------|
| H.264 | 8-bit | ⬜ | باید کار کند |
| HEVC | 8-bit | ⬜ | باید کار کند |
| HEVC | 10-bit | ⬜ | **تست اصلی** |
| VP9 | 8-bit | ⬜ | باید کار کند |
| VP9 | 10-bit | ⬜ | تست advanced |
| AV1 | 8-bit | ⬜ | تست advanced |
| AV1 | 10-bit | ⬜ | تست advanced |

✅ = موفق | ⚠️ = نیاز به fallback | ❌ = شکست

---

## 🛠️ عیب‌یابی

### مشکل 1: همچنان تصویر سیاه است

**راه‌حل‌ها**:
1. GPU driver ها را به‌روز کنید
2. HEVC extensions ویندوز را نصب کنید
3. از دکمه "تبدیل کدک" استفاده کنید

---

### مشکل 2: پخش خیلی کند است

**راه‌حل‌ها**:
1. بررسی کنید software decoding استفاده می‌شود
2. از hardware acceleration اطمینان حاصل کنید
3. فایل را به H.264 تبدیل کنید

---

### مشکل 3: دکمه‌ها کار نمی‌کنند

**راه‌حل‌ها**:
1. از دکمه دیباگ استفاده کنید
2. بررسی کنید کدام پلیر فعال است
3. Log ها را بررسی کنید

---

## ✅ تائید نهایی

پس از تست، این‌ها باید درست باشند:

- [ ] HEVC 10-bit با تصویر پخش می‌شود
- [ ] همه کنترل‌ها (Play/Pause/Volume) کار می‌کنند
- [ ] دکمه دیباگ اطلاعات صحیح نشان می‌دهد
- [ ] fallback خودکار کار می‌کند
- [ ] Log های مفید نمایش داده می‌شوند

---

**تاریخ تست**: ___________
**تست شده توسط**: ___________
**نتیجه کلی**: ⬜ موفق | ⬜ نیاز به بهبود
