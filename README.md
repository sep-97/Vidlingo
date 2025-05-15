# .Net MAUI IS TRASH DO NOT USE IT !

but : 

# VidLingo: Cross-Platform Video Player with Subtitles, Word Translation, and Reminders  

**VidLingo** is a cross-platform video player built for language learners and movie enthusiasts. Available on **Windows, macOS, and Linux**, **VidLingo** allows users to watch videos with subtitles, click on words for instant translation, and set reminders to review translations later. It's the perfect tool for turning your video-watching experience into a language learning opportunity.  

---

## Features  

- **Cross-Platform Support**: Runs on Windows, macOS, and Linux using .NET 6+ and Avalonia or MAUI.  
- **Video Playback**: Play, pause, and stop videos with ease.  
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
