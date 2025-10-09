# 📚 راهنمای مستندات VidLingo - حل مشکل تصویر سیاه

## 🎯 شروع سریع

اگر **ویدیویی دارید که فقط صدا پخش می‌شود** و **تصویر سیاه** است:

1. ✅ ابتدا `QUICK_FIX_SUMMARY.md` را بخوانید
2. ✅ برنامه را build و اجرا کنید
3. ✅ از دکمه **🔍 دیباگ** استفاده کنید
4. ✅ اگر کار نکرد، `BLACK_SCREEN_FIX_GUIDE.md` را بخوانید

---

## 📄 فهرست مستندات

### 🚀 برای کاربران عادی

| فایل | مناسب برای | زمان مطالعه |
|------|------------|-------------|
| **`QUICK_FIX_SUMMARY.md`** | شروع سریع و حل مشکل فوری | ⏱️ 3 دقیقه |
| **`BLACK_SCREEN_FIX_GUIDE.md`** | راهنمای کامل استفاده و عیب‌یابی | ⏱️ 10 دقیقه |
| **`TEST_BLACK_SCREEN_FIX.md`** | تست کردن برنامه | ⏱️ 15 دقیقه |
| **`README.md`** | معرفی پروژه و امکانات | ⏱️ 5 دقیقه |

### 🔧 برای توسعه‌دهندگان

| فایل | مناسب برای | جزئیات |
|------|------------|--------|
| **`CHANGES_SUMMARY.md`** | درک تغییرات تکنیکی | کامل و تکنیکی |
| **`VIDEO_CODEC_FIX.md`** | جزئیات فنی fix | مستندات کد |
| **`HEVC_10BIT_FIX.md`** | راه‌حل HEVC 10-bit | تاریخچه مشکل |
| **`HEVC_FIX_SUMMARY.md`** | خلاصه تغییرات HEVC | خلاصه فارسی |

### 📋 مستندات قدیمی (مرجع)

| فایل | محتوا |
|------|--------|
| `AUTO_CONVERSION_SOLUTION.md` | تبدیل خودکار ویدیو |
| `FFMPEG_TROUBLESHOOTING.md` | مشکلات FFmpeg |
| `TECHNICAL_ANALYSIS.md` | تحلیل تکنیکی قدیمی |
| `PROJECT_DOCUMENTATION.md` | مستندات اولیه پروژه |
| `VLC_ENABLED.md` | فعال‌سازی VLC |

---

## 🎯 سناریوهای استفاده

### سناریو 1: کاربر عادی با مشکل تصویر سیاه

```
شما → QUICK_FIX_SUMMARY.md
     ↓
   مشکل حل شد؟
     ↓
    خیر
     ↓
   BLACK_SCREEN_FIX_GUIDE.md
     ↓
   بخش "عیب‌یابی"
     ↓
   مشکل حل شد ✅
```

**فایل‌های مورد نیاز**:
- `QUICK_FIX_SUMMARY.md`
- `BLACK_SCREEN_FIX_GUIDE.md`

---

### سناریو 2: تست کردن برنامه

```
شما → TEST_BLACK_SCREEN_FIX.md
     ↓
   اجرای Checklist
     ↓
   همه تست‌ها OK؟
     ↓
    بله
     ↓
   موفق ✅
```

**فایل‌های مورد نیاز**:
- `TEST_BLACK_SCREEN_FIX.md`
- `QUICK_FIX_SUMMARY.md` (مرجع)

---

### سناریو 3: توسعه‌دهنده می‌خواهد کد را بفهمد

```
شما → CHANGES_SUMMARY.md
     ↓
   درک تغییرات کلی
     ↓
   VIDEO_CODEC_FIX.md
     ↓
   جزئیات فنی کد
     ↓
   LibVLCVideoPlayer.cs
     ↓
   کد را تغییر دهید 🛠️
```

**فایل‌های مورد نیاز**:
- `CHANGES_SUMMARY.md`
- `VIDEO_CODEC_FIX.md`
- کد در `VidLingo/Controls/`

---

## 📖 توضیح هر فایل

### 1. `QUICK_FIX_SUMMARY.md`
**هدف**: شروع سریع و حل فوری مشکل

**محتوا**:
- خلاصه مشکل
- راه‌حل در 4 گام
- نتیجه پیش‌بینی شده
- لینک به مستندات کامل

**مناسب برای**: همه - اولین فایلی که باید بخوانید

---

### 2. `BLACK_SCREEN_FIX_GUIDE.md`
**هدف**: راهنمای کامل حل مشکل

**محتوا**:
- خلاصه مشکل
- تغییرات انجام شده (تکنیکی اما قابل فهم)
- کدک‌های پشتیبانی شده
- نحوه تست
- عیب‌یابی کامل
- FAQ

**مناسب برای**: کاربران و توسعه‌دهندگان

---

### 3. `TEST_BLACK_SCREEN_FIX.md`
**هدف**: Checklist تست کامل

**محتوا**:
- Checklist گام به گام
- تست کدک‌های مختلف
- تست UI و دکمه‌ها
- تست Fallback
- بررسی Log ها
- فرم گزارش تست

**مناسب برای**: تسترها و توسعه‌دهندگان

---

### 4. `CHANGES_SUMMARY.md`
**هدف**: خلاصه کامل تمام تغییرات

**محتوا**:
- مشکل اصلی
- **تمام** تغییرات کد (با مثال)
- فایل‌های تغییر یافته
- مستندات جدید
- نتایج پیش‌بینی شده
- نکات تکنیکی

**مناسب برای**: توسعه‌دهندگان

---

### 5. `VIDEO_CODEC_FIX.md`
**هدف**: مستندات فنی کامل

**محتوا**:
- علت مشکل (تکنیکی)
- راه‌حل‌ها با کد کامل
- قبل و بعد
- کدک‌های پشتیبانی شده
- نحوه تست
- Log های دیباگ

**مناسب برای**: توسعه‌دهندگان و کسانی که می‌خواهند عمیق بفهمند

---

### 6. `HEVC_10BIT_FIX.md` و `HEVC_FIX_SUMMARY.md`
**هدف**: راه‌حل خاص HEVC 10-bit

**محتوا**:
- مشخصات فایل Dexter
- مشکل قبلی
- راه‌حل با LibVLC
- نتیجه

**مناسب برای**: مرجع - نشان می‌دهد مشکل اصلی چه بود

---

### 7. `README.md`
**هدف**: معرفی پروژه

**محتوا** (به‌روز شده):
- معرفی VidLingo
- ویژگی‌های نسخه 2.0
- کدک‌های پشتیبانی شده
- Quick Start
- Troubleshooting
- لینک به مستندات

**مناسب برای**: همه - صفحه اصلی پروژه

---

## 🔍 یافتن سریع اطلاعات

### می‌خواهید بدانید...

#### "چطور مشکل را حل کنم؟"
→ `QUICK_FIX_SUMMARY.md`

#### "چه کدک‌هایی پشتیبانی می‌شوند؟"
→ `README.md` یا `BLACK_SCREEN_FIX_GUIDE.md`

#### "چه تغییراتی داده شده؟"
→ `CHANGES_SUMMARY.md`

#### "چطور تست کنم؟"
→ `TEST_BLACK_SCREEN_FIX.md`

#### "کد چطور کار می‌کند؟"
→ `VIDEO_CODEC_FIX.md` + کد در `LibVLCVideoPlayer.cs`

#### "GPU driver ها مهم هستند؟"
→ `BLACK_SCREEN_FIX_GUIDE.md` بخش "عیب‌یابی"

#### "Fallback چیست؟"
→ `CHANGES_SUMMARY.md` بخش "سیستم Fallback"

#### "دکمه دیباگ چطور کار می‌کند؟"
→ `BLACK_SCREEN_FIX_GUIDE.md` بخش "تست کردن"

---

## 📊 نقشه ذهنی مستندات

```
VidLingo Documentation
│
├── 🚀 Quick Start
│   ├── QUICK_FIX_SUMMARY.md ⭐ START HERE
│   └── README.md
│
├── 📖 User Guides
│   ├── BLACK_SCREEN_FIX_GUIDE.md (کامل)
│   └── TEST_BLACK_SCREEN_FIX.md (تست)
│
├── 🔧 Developer Docs
│   ├── CHANGES_SUMMARY.md (خلاصه)
│   ├── VIDEO_CODEC_FIX.md (فنی)
│   └── HEVC_10BIT_FIX.md (مثال)
│
└── 📚 Reference
    ├── HEVC_FIX_SUMMARY.md
    ├── AUTO_CONVERSION_SOLUTION.md
    ├── FFMPEG_TROUBLESHOOTING.md
    └── ... (مستندات قدیمی)
```

---

## ✅ Checklist مطالعه

برای حل مشکل تصویر سیاه:

- [ ] `QUICK_FIX_SUMMARY.md` (3 دقیقه)
- [ ] اجرا و تست
- [ ] `BLACK_SCREEN_FIX_GUIDE.md` (اگر کار نکرد)
- [ ] بخش عیب‌یابی
- [ ] `TEST_BLACK_SCREEN_FIX.md` (برای تست کامل)

برای توسعه:

- [ ] `CHANGES_SUMMARY.md` (درک کلی)
- [ ] `VIDEO_CODEC_FIX.md` (جزئیات فنی)
- [ ] کد در `LibVLCVideoPlayer.cs`
- [ ] `TEST_BLACK_SCREEN_FIX.md` (تست)

---

## 🎯 خلاصه

| اگر هستید... | ابتدا بخوانید... | سپس... |
|--------------|-------------------|--------|
| **کاربر عادی** | `QUICK_FIX_SUMMARY.md` | `BLACK_SCREEN_FIX_GUIDE.md` |
| **تستر** | `TEST_BLACK_SCREEN_FIX.md` | `QUICK_FIX_SUMMARY.md` |
| **توسعه‌دهنده** | `CHANGES_SUMMARY.md` | `VIDEO_CODEC_FIX.md` |
| **کنجکاو** | `README.md` | `BLACK_SCREEN_FIX_GUIDE.md` |

---

**نکته**: تمام مستندات به فارسی و با جزئیات کامل نوشته شده‌اند. 
از علامت ⭐ برای فایل‌های مهم استفاده شده است.

**تاریخ**: اکتبر 2025  
**نسخه مستندات**: 2.0
