# 🎯 VidLingo - Quick Summary

## What is it?
Smart video player for language learning with subtitle translation capability

## How does it work?

### ⚡ Main Flow:
```
Select Video → FFmpeg Playback → Display Subtitles → Click on Word → Translation API → Show Meaning
```

### 🔧 Tech Stack:
- **.NET 9 MAUI** - Main framework
- **FFMpegCore** - Video playback
- **LibreTranslate** - Translation service (Docker)
- **SQLite** - Store translations
- **Windows** - Target platform

### 📁 Key Files:
```
📄 FFmpegMediaView.cs     → Video playback engine
📄 MediaViewer.cs         → Video control wrapper
📄 Translator.cs          → Translation engine
📄 MainPage.xaml          → User interface
📄 MauiProgram.cs         → Main configuration
```

### ⚙️ Current Challenges:
1. **Performance** - Frame-by-frame playback is slow
2. **UI Freeze** - Potential interface freezing
3. **Windows Only** - Only Windows platform
4. **FFmpeg Dependencies** - Requires binaries

### 🚀 Setup:
```bash
# 1. LibreTranslate
docker run -p 5000:5000 libretranslate/libretranslate

# 2. FFmpeg files
# Copy ffmpeg.exe and ffprobe.exe to FFmpeg/ folder

# 3. Build
dotnet build
```

### 💡 Important Note:
InitializeComponent() in MainPage.xaml.cs is commented out - needs to be activated!
