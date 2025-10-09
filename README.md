

# VidLingo: Cross-Platform Video Player with Advanced Codec Support

**VidLingo** is a powerful cross-platform video player built for language learners and movie enthusiasts. Available on **Windows, macOS, and Linux**, **VidLingo** allows users to watch videos with subtitles, click on words for instant translation, and set reminders to review translations later. It's the perfect tool for turning your video-watching experience into a language learning opportunity.  

---

## ✨ New in Version 2.0 - Black Screen Fix

### 🎬 Advanced Codec Support
- ✅ **HEVC 10-bit** (H.265) - Full support with hardware acceleration
- ✅ **VP9 10-bit** - WebM videos with high quality
- ✅ **AV1** - Next-gen codec support
- ✅ **All standard codecs** (H.264, VP8, MPEG-4, etc.)

### 🔥 Smart Player Selection
- Automatically selects the best player for your video codec
- LibVLC for advanced codecs (HEVC 10-bit, VP9, AV1)
- Native MediaElement for standard codecs
- Seamless fallback between players

### 🛠️ Intelligent Fallback System
The player now includes a **4-stage automatic fallback system**:
1. **D3D11 Hardware Acceleration** - Fastest, uses GPU
2. **Software Decoding** - For older GPUs
3. **Win32 Video Output** - Compatibility mode
4. **RV32 Chroma** - Final compatibility fallback

### 🔍 Debug Tools
- New **Debug Button** to diagnose playback issues
- Detailed logging for troubleshooting
- Real-time codec information display

---

## Features  

- **Cross-Platform Support**: Runs on Windows, macOS, and Linux using .NET 9+ and MAUI.  
- **Universal Video Playback**: Play virtually any video format with advanced codec support.  
- **Smart Codec Detection**: Automatically detects video codec and selects optimal player.
- **Hardware Acceleration**: Uses D3D11 for fast, efficient video rendering.
- **Subtitle Support**: Load subtitles in `.srt` or `.vtt` format and display them in sync with your video.  
- **Word Translation**: Click on any word in the subtitles for instant translation using **LibreTranslate** (local Docker) or external APIs (Google Translate/DeepL).  
- **Translation Storage**: Save translated words to an SQLite database for future reference.  
- **Reminders**: Set reminders to review tricky words and improve vocabulary retention.  
- **Docker Integration**: Self-hosted translation service via LibreTranslate in one command.  

---

## Using Docker for Translation Service  

To use a **self-hosted translation service** instead of external APIs:  

1. **Install Docker**:  
   Follow the [official Docker installation guide](https://docs.docker.com/get-docker/).  

2. **Run LibreTranslate**:  
   Start the translation service on port `5000`:  
   ```bash  
   docker run -it -p 5000:5000 libretranslate/libretranslate  
   ```  

3. **Configure VidLingo**:  
   Update `appsettings.json` to use the local LibreTranslate instance:  
   ```json  
   {  
     "TranslationSettings": {  
       "ApiUrl": "http://localhost:5000/translate"
     }  
   }  
   ```  

---

## 🎯 Supported Video Formats

| Format | 8-bit | 10-bit | Status |
|--------|-------|--------|--------|
| **H.264 (AVC)** | ✅ | ✅ | Full Support |
| **HEVC (H.265)** | ✅ | ✅ | Full Support with HW Acceleration |
| **VP9** | ✅ | ✅ | Full Support |
| **VP8** | ✅ | N/A | Full Support |
| **AV1** | ✅ | ✅ | Full Support with HW Acceleration |
| **MPEG-4** | ✅ | N/A | Full Support |
| **MPEG-2** | ✅ | N/A | Full Support |

### Container Formats
- MP4, MKV, AVI, MOV, WebM, FLV, and more

---

## 🚀 Quick Start

### Prerequisites
- Windows 10/11 with .NET 9+
- GPU with D3D11 support (recommended for best performance)
- Optional: HEVC Video Extensions from Microsoft Store

### Build and Run
```powershell
cd d:\VidLingo
dotnet build VidLingo\VidLingo.csproj
dotnet run --project VidLingo\VidLingo.csproj
```

### Using the Player
1. Click **"انتخاب ویدیو"** to select a video file
2. The player will automatically:
   - Detect the video codec
   - Select the optimal player (LibVLC for HEVC 10-bit, etc.)
   - Apply hardware acceleration if available
3. Use playback controls (Play/Pause/Stop)
4. Adjust volume and seek position with sliders
5. Click **🔍 دیباگ** button for diagnostic information

---

## 🔧 Troubleshooting

### Black Screen Issue
If you see only audio without video:

1. **Check GPU Drivers**: Update to the latest version
2. **Install HEVC Extensions**: From Microsoft Store
3. **Use Debug Button**: Click 🔍 to see diagnostic info
4. **Convert Video**: Click **🔄 تبدیل کدک** to convert to H.264

For detailed troubleshooting, see:
- `BLACK_SCREEN_FIX_GUIDE.md` - Complete guide
- `QUICK_FIX_SUMMARY.md` - Quick reference
- `TEST_BLACK_SCREEN_FIX.md` - Testing checklist

---

## Configuration Options  

### Translation Service  
- **LibreTranslate (Recommended)**:  
  - Pros: No API key required, runs locally.  
  - Cons: Slightly slower than cloud services.  
- **Cloud APIs (Google/DeepL)**:  
  - Add your API key in `appsettings.json`.  

### Translation Storage  
Translations are automatically saved to an SQLite database:  
- Default path: `./Data/translations.db`  
- Customize the path in `appsettings.json`:  
  ```json  
  {  
    "DatabaseSettings": {  
      "ConnectionString": "Data Source=/custom/path/translations.db"  
    }  
  }  
  ```  

---

## Recent Updates (v1.1.0)  

- Added **LibreTranslate integration via Docker** 🐳  
- Improved translation storage performance  
- Fixed subtitle synchronization bugs  

---

## Getting Started  

### Prerequisites  
- .NET 8.0+  
- Docker (optional, for self-hosted translation)  
- IDE (e.g., Visual Studio 2022)  

### Installation  
1. Clone the repository:  
   ```bash  
   git clone https://github.com/sep96/vidlingo.git  
   cd vidlingo  
   ```  

---
