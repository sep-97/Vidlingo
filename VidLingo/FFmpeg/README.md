# FFmpeg Setup Instructions

## Download Required Files

You need to download FFmpeg binaries and place them in this folder.

### Step 1: Download FFmpeg
1. Go to: https://www.gyan.dev/ffmpeg/builds/
2. Download **release builds** for Windows
3. Choose: `ffmpeg-release-essentials.zip`

### Step 2: Extract Files
1. Extract the downloaded zip file
2. Navigate to: `ffmpeg-x.x.x-essentials_build/bin/`
3. Copy these files to this folder (`VidLingo/FFmpeg/`):
   - `ffmpeg.exe`
   - `ffprobe.exe`

### Expected Structure:
```
VidLingo/
├── FFmpeg/
│   ├── ffmpeg.exe
│   ├── ffprobe.exe
│   └── README.md (this file)
```

### Alternative: Manual Download Links
- **ffmpeg.exe**: ~70MB
- **ffprobe.exe**: ~70MB

### Verification
After copying the files, the application should automatically detect them and enable video playback functionality.

### Note
These files are required for:
- Video frame extraction
- Media analysis (duration, format detection)
- Video seeking and playback control
