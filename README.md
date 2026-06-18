# TTS Hub

> Multi-language Text-to-Speech desktop application built with .NET MAUI, combining **Supertonic-3** (English/Vietnamese) and **Piper TTS** (Chinese and other languages).

## Architecture

```
TtsHub/
├── TtsHub.Core/               # Business logic
│   ├── Engines/
│   │   ├── ITtsEngine.cs      # Common interface
│   │   ├── SupertonicEngine.cs  # ONNX Runtime (en, vi)
│   │   └── PiperEngine.cs       # Subprocess (zh, fr, de, ...)
│   ├── Models/
│   │   ├── TtsModels.cs       # TtsRequest, TtsResult
│   │   ├── VoiceInfo.cs       # Voice metadata
│   │   └── AppSettings.cs     # Persistent settings
│   └── Services/
│       ├── TtsService.cs      # Engine router
│       ├── LanguageDetector.cs
│       └── AudioPlayer.cs     # NAudio playback
│
└── TtsHub.App/                # .NET MAUI UI
    ├── ViewModels/
    │   ├── MainViewModel.cs
    │   └── SettingsViewModel.cs
    ├── Views/
    │   ├── MainPage.xaml      # TTS main screen
    │   └── SettingsPage.xaml  # Engine configuration
    └── Resources/
        ├── Styles/Colors.xaml
        ├── Styles/Styles.xaml
        └── Raw/piper/         # Place Piper binary here
```

## Prerequisites

### 1. .NET MAUI
```bash
dotnet workload install maui
```

### 2. Inter Fonts (required for UI)
Download from https://fonts.google.com/specimen/Inter and place in `TtsHub.App/Resources/Fonts/`:
- `Inter-Regular.ttf`
- `Inter-Medium.ttf`
- `Inter-SemiBold.ttf`
- `Inter-Bold.ttf`

### 3. Supertonic-3 Model (for English & Vietnamese)
```bash
# Install git-lfs first
git lfs install
git clone https://huggingface.co/Supertone/supertonic
```
Then point Settings → **Supertonic Model Path** to `supertonic-3.onnx`.

### 4. Piper TTS Binary (for Chinese & other languages)
Download the binary from: https://github.com/rhasspy/piper/releases

```bash
# Linux example:
wget https://github.com/rhasspy/piper/releases/download/v1.2.0/piper_linux_x86_64.tar.gz
tar xvf piper_linux_x86_64.tar.gz
chmod +x piper/piper
```

### 5. Piper Voice Models
Download from: https://huggingface.co/rhasspy/piper-voices

Recommended voices:
| Language | File |
|----------|------|
| Chinese | `zh_CN-huayan-medium.onnx` + `.onnx.json` |
| French | `fr_FR-upmc-medium.onnx` + `.onnx.json` |
| German | `de_DE-thorsten-medium.onnx` + `.onnx.json` |
| Japanese | `ja_JP-kokoro-medium.onnx` + `.onnx.json` |

## Build & Run

```bash
# Restore packages
dotnet restore TtsHub.sln

# Run on Windows
dotnet build TtsHub.App/TtsHub.App.csproj -f net9.0-windows10.0.19041.0
dotnet run --project TtsHub.App -f net9.0-windows10.0.19041.0

# Run on macOS
dotnet run --project TtsHub.App -f net9.0-maccatalyst
```

## Configuration

On first launch, open **Settings** (⚙ button) and configure:
1. **Supertonic Model Path** → path to `supertonic-3.onnx`
2. **Piper Binary Path** → path to `piper` executable
3. **Piper Voices Folder** → folder containing `.onnx` voice files
4. Click **Scan Voices** to discover available voices
5. Click **Save Settings**

## Features

- 🎯 **Smart routing**: Supertonic-3 for English/Vietnamese, Piper for everything else
- 🔍 **Auto language detection** based on Unicode script analysis
- 🎵 **Waveform animation** during playback
- ⚡ **Speed control** (0.5× – 2.0×)
- 💾 **Export to WAV** file
- ⚙ **Persistent settings** saved to app data folder
- 🌙 **Dark theme** with glassmorphism design

## Engine Details

| Feature | Supertonic-3 | Piper |
|---------|-------------|-------|
| Languages | English, Vietnamese | 30+ languages |
| Output | 44.1 kHz WAV | 22 kHz WAV |
| Mode | ONNX Runtime (local) | Subprocess binary |
| Quality | Neural TTS | Neural TTS |
| Offline | ✅ Yes | ✅ Yes |
# PiperTts-CrossPlatform
