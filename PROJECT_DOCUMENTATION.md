# VidLingo Project Documentation

## Project Overview
**VidLingo** is a cross-platform video player built with .NET MAUI that provides the following features:
- Video playback with FFmpeg
- Subtitle display
- Word translation by clicking on subtitles
- Translation storage for review

## Project Structure

### 📁 Root Directory
```
VidLingo/
├── VidLingo.sln              # Solution File
├── LICENSE                   # MIT License
├── README.md                 # Project description
├── .gitignore               # Git ignore rules
└── VidLingo/                # Main project
```

### 📁 VidLingo/ (Main Project)

#### 🔧 Configuration Files
- `VidLingo.csproj` - Project settings and dependencies
- `MauiProgram.cs` - Main MAUI App configuration

#### 🎯 Core Application Files
- `App.xaml` / `App.xaml.cs` - Main Application class
- `AppShell.xaml` / `AppShell.xaml.cs` - Shell navigation
- `MainPage.xaml` / `MainPage.xaml.cs` - Main video player page

#### 📁 Classes/ (Utility Classes)
- `FileHelper.cs` - File handling helper
- `TranslationResponse.cs` - Translation API response model
- `Translator.cs` - Main text translation class

#### 📁 Controls/ (Custom Controls)
- `FFmpegMediaView.cs` - FFmpeg video playback control
- `GStreamerView.cs` - Alternative control (currently empty)
- `MediaViewer.cs` - Wrapper control for MediaView

#### 📁 Extensions/
- `StringExtensions.cs` - String helper methods

#### 📁 Services/
- `IFolderPicker.cs` - Folder picker interface
- `WindowsFolderPicker.cs` - Windows folder picker implementation

#### 📁 Platforms/ (Platform-specific code)
- `Windows/` - Windows-specific code
  - `FFmpegMediaViewHandler.cs` - Handler for FFmpegMediaView
  - `App.xaml` / `App.xaml.cs` - WinUI App
  - `Package.appxmanifest` - Windows Package settings
- `Android/` - Android-specific code
- `iOS/` - iOS-specific code
- `MacCatalyst/` - MacCatalyst-specific code
- `Tizen/` - Tizen-specific code

#### 📁 Resources/
- `AppIcon/` - Application icons
- `Fonts/` - Fonts
- `Images/` - Images
- `Styles/` - XAML styles
  - `Colors.xaml` - Color definitions
  - `Styles.xaml` - General styles

## Features and Capabilities

### 🎬 Video Player
- **FFmpeg Integration**: Using FFMpegCore for video playback
- **Frame-by-Frame Playback**: Frame-by-frame rendering
- **Seek Support**: Video seeking capability
- **Multiple Format Support**: Support for various video formats

### 📝 Subtitles
- **SRT Support**: Support for SRT subtitle files
- **Dual Subtitle**: Display two subtitles simultaneously
- **Time Sync**: Subtitle synchronization with video
- **Click to Translate**: Click on words for translation

### 🌐 Translation
- **LibreTranslate Integration**: Using local LibreTranslate API
- **Docker Support**: Running translation service with Docker
- **Multiple Alternatives**: Display multiple translation options
- **Persian Target**: Translation to Persian language

### 💾 Storage
- **SQLite Database**: Store translations in local database
- **Translation History**: Translation history
- **Reminder System**: Reminder system for word review

## Technical Architecture

### 🏗️ Architecture Pattern
- **MVVM Pattern**: Using Model-View-ViewModel pattern
- **Platform Handlers**: Custom handlers for each platform
- **Dependency Injection**: Dependency injection in MauiProgram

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

## Workflow

### 🎬 Video Playback
1. User selects video file
2. Analyze file with FFProbe
3. Extract duration and frame rate information
4. Start frame-by-frame playback
5. Update playback position

### 📝 Subtitle Management
1. Load SRT file
2. Parse timestamps and text
3. Synchronize with video position
4. Display active subtitle

### 🌐 Translation Process
1. Click on word in subtitle
2. Clean word from punctuation marks
3. Send request to LibreTranslate API
4. Receive translation and alternative options
5. Display result to user
6. Store in database

## Issues and Challenges

### ⚠️ Current Issues
1. **MainPage.xaml.cs**: InitializeComponent() is commented out
2. **Performance**: Frame-by-frame playback may be slow
3. **Error Handling**: Needs improvement in error management
4. **UI Responsiveness**: UI may freeze during playback

### 🔧 Technical Notes
- FFmpeg binaries must be copied to output folder
- LibreTranslate must run on localhost:5000
- Only Windows is supported (currently)

## Setup and Execution

### Prerequisites
1. Visual Studio 2022 with .NET 9.0
2. Windows 10/11 SDK
3. Docker Desktop (for LibreTranslate)

### Setup Steps
1. Install FFmpeg binaries in FFmpeg/ folder
2. Run LibreTranslate:
   ```bash
   docker run -it -p 5000:5000 libretranslate/libretranslate
   ```
3. Build and run project in Visual Studio

### Required Files
- FFmpeg binaries: `ffmpeg.exe`, `ffprobe.exe`
- Video files: supported formats
- Subtitle files: `.srt` format

## Extension and Development

### 🚀 Suggested Features
1. Support for more subtitle formats (VTT, ASS)
2. Improved video playback performance
3. Better UI for displaying translations
4. More advanced reminder system
5. Support for more languages

### 🔧 Technical Improvements
1. Hardware Acceleration usage
2. Frame caching system
3. Better Async/Await
4. Improved Memory Management

## Conclusion
VidLingo project is an interesting and practical idea for language learning that uses FFmpeg for video playback and LibreTranslate for translation. Despite some technical challenges, it has good foundations for further development.
