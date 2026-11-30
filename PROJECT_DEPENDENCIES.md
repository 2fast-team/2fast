# Project2FA - Technical Documentation

## Project Overview

**Project2FA** is a multi-platform two-factor authentication application developed for both UWP (Universal Windows Platform) and with Uno Platform for cross-platform support.

---

## Dependency Graph

```mermaid
graph TB
    %% Haupt-Anwendungen
    UWP[Project2FA.UWP<br/>UWP App<br/>Windows 10/11]
    UNO[Project2FA.Uno<br/>Cross-Platform App<br/>Android/iOS/Desktop]
    
    %% Core-Bibliothek
    CORE[Project2FA.Core<br/>Business Logic<br/>net11.0/netstandard2.0]
    
    %% Shared Projects
    SHARED[Project2FA.Shared<br/>Shared Code]
    
    %% Uno Template Components
    UNOSERV[UNOversalTemplate.Services<br/>Shared Project]
    UNOIOC[UNOversalTemplate.IoC.MS<br/>Dependency Injection]
    UNOCORE[UNOversalTemplate.Core<br/>Core Utilities]
    UNOCTRLS[UnoLibrary.Controls<br/>UI Controls]
    
    %% Externe Git-Submodule
    BIOMETRY[BiometryService<br/>Git Submodule<br/>Biometric Auth]
    BIOMETRY_ABS[BiometryService.Abstractions<br/>Interfaces]
    OTP[Otp.NET<br/>Git Submodule<br/>TOTP/HOTP]
    WEBDAV[WebDAVClientPortable<br/>Git Submodule<br/>Cloud Sync]
    ZXING[ZXing.Net.Uno<br/>Git Submodule<br/>QR Scanner]
    CAMERA[CommunityToolkit.Uno.Camera<br/>Camera Access]
    
    %% Haupt-Abhängigkeiten UWP
    UWP --> CORE
    UWP --> SHARED
    UWP --> BIOMETRY
    UWP --> OTP
    UWP --> WEBDAV
    
    %% Haupt-Abhängigkeiten UNO
    UNO --> CORE
    UNO --> SHARED
    UNO --> BIOMETRY
    UNO --> OTP
    UNO --> WEBDAV
    UNO --> ZXING
    UNO --> CAMERA
    UNO --> UNOCTRLS
    
    %% Uno Template Imports
    UNO -.-> UNOSERV
    UNO -.-> UNOIOC
    UNO -.-> UNOCORE
    
    %% BiometryService Beziehungen
    BIOMETRY --> BIOMETRY_ABS
    
    %% ZXing Abhängigkeit
    ZXING --> CAMERA
    
    %% NuGet Package Dependencies
    MVVM[CommunityToolkit.Mvvm 8.4.2]
    PROTOBUF[protobuf-net 3.4.40]
    DRYIOC[DryIoc.dll 5.4.3]
    BOUNCY[BouncyCastle.Cryptography 2.7.0]
    NEWTONSOFT[Newtonsoft.Json.Encryption 2.2.0]
    CRYPTODATA[System.Security.Cryptography.ProtectedData 11.0.0]
    MSDEP[Microsoft.Extensions.DependencyInjection 11.0.0]
    NETANALYZER[Microsoft.CodeAnalysis.NetAnalyzers 11.0.100]
    
    CORE --> MVVM
    CORE --> PROTOBUF
    CORE --> CRYPTODATA
    CORE --> NETANALYZER
    UNO --> MVVM
    UNO --> PROTOBUF
    UNO --> BOUNCY
    UNO --> NEWTONSOFT
    UWP --> MVVM
    UWP --> PROTOBUF
    UWP --> CRYPTODATA
    UWP --> NETANALYZER
    UWP --> MSDEP
    WEBDAV --> MVVM
    WEBDAV --> NETANALYZER
    ZXING --> CAMERA
    
    %% Styling
    classDef app fill:#4CAF50,stroke:#2E7D32,stroke-width:3px,color:#fff
    classDef core fill:#2196F3,stroke:#1565C0,stroke-width:2px,color:#fff
    classDef submodule fill:#FF9800,stroke:#E65100,stroke-width:2px,color:#fff
    classDef shared fill:#9C27B0,stroke:#6A1B9A,stroke-width:2px,color:#fff
    classDef nuget fill:#607D8B,stroke:#37474F,stroke-width:1px,color:#fff
    classDef template fill:#00BCD4,stroke:#006064,stroke-width:2px,color:#fff
    
    class UWP,UNO app
    class CORE core
    class BIOMETRY,BIOMETRY_ABS,OTP,WEBDAV,ZXING,CAMERA submodule
    class SHARED shared
    class MVVM,PROTOBUF,DRYIOC,BOUNCY,NEWTONSOFT,CRYPTODATA,MSDEP,NETANALYZER nuget
    class UNOSERV,UNOIOC,UNOCORE,UNOCTRLS template
```

### Legend

| Color | Category | Description |
|-------|----------|-------------|
| 🟢 **Green** | **Main Applications** | Solution Entry Points |
| 🔵 **Blue** | **Core Library** | Business Logic Layer |
| 🟠 **Orange** | **Git Submodules** | External Repositories as Submodules |
| 🟣 **Purple** | **Shared Projects** | Shared Code Between Platforms |
| 🔷 **Cyan** | **UNO Template** | Template Components for Uno Platform |
| ⚫ **Gray** | **NuGet Packages** | External Package Dependencies |

**Line Types:**
- **Solid (—)**: Direct Project References
- **Dashed (- -)**: Shared Project Imports

---

## Project Architecture

### 1. Main Applications

#### Project2FA.UWP
- **Type**: UWP Application
- **Target**: Windows 10/11 (UAP)
- **Minimum Version**: 10.0.17763.0
- **Target Version**: 10.0.26100.0
- **Platforms**: x64, ARM64
- **Features**: 
  - AppBundle Enabled
  - Code Signing Enabled (SHA256 Timestamp)
  - .NET Analyzers (latest)
  - Native AOT Support

#### Project2FA.Uno
- **Type**: Cross-Platform Application (Uno.Sdk 7.0.22)
- **Target Frameworks**: 
  - net11.0-android (Min API 26.0)
  - net11.0-ios (Min API 15.0)
  - net11.0-desktop
- **Platforms**: AnyCPU, ARM64, x64
- **UnoFeatures**: Material, Dsp, Toolkit, Cupertino, Svg, Skia
- **AOT**: Enabled for iOS and Android (Release)
- **Trimming**: Enabled for Release builds
- **Features**: 
  - Material Design
  - DSP (Design System Provider)
  - Toolkit
  - Cupertino Design
  - SVG Support
  - Skia Graphics

### 2. Core Library

#### Project2FA.Core
- **Type**: Class Library
- **Target Frameworks**: 
  - net11.0
  - netstandard2.0
- **Platforms**: x86, x64, ARM, ARM64, AnyCPU
- **Purpose**: Platform-Independent Business Logic

### 3. Git Submodules (External Repositories)

| Submodule | Repository | Purpose |
|-----------|------------|-------|
| **BiometryService** | `https://github.com/nventive/BiometryService` | Biometric Authentication (Fingerprint, Face ID) |
| **Otp.NET** | `https://github.com/kspearrin/Otp.NET` | TOTP/HOTP Implementation for 2FA Codes |
| **WebDAVClientPortable** | - | WebDAV Client for Cloud Synchronization |
| **ZXing.Net.Uno** | `https://github.com/2fast-team/ZXing.Net.Uno` | QR-Code Scanning (Barcode Reader) |
| **UNOversalTemplate** | `https://github.com/jp-weber/UNOversalTemplate` | Platform Template with Services, IoC, Controls |

### 4. Shared Projects

- **Project2FA.Shared**: Shared C# Code Between UWP and Uno
- **UNOversalTemplate.Services**: Services Layer (Navigation, Dialog, etc.)
- **UNOversalTemplate.IoC.MS**: Dependency Injection Container (Microsoft.Extensions.DependencyInjection)
- **UNOversalTemplate.Core**: Base Utilities and Helpers

### 5. Project Libraries

- **UnoLibrary.Controls**: Reusable UI Controls for Uno Platform

---

## NuGet Dependencies

### Shared Dependencies (UNO + Core + UWP)

| Package | Version | Verwendung |
|---------|---------|------------|
| **CommunityToolkit.Mvvm** | 8.4.2 | MVVM Framework (ObservableObject, RelayCommand, etc.) |
| **protobuf-net** | 3.4.40 | Protocol Buffers Serialization |
| **Microsoft.CodeAnalysis.NetAnalyzers** | 11.0.100 | Code Analysis and Best Practices |

### Project2FA.Core Specific

| Package | Version | Usage |
|---------|---------|-------|
| **System.Security.Cryptography.ProtectedData** | 11.0.0 | Data Encryption (DPAPI) |

### Project2FA.UWP Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **BouncyCastle.Cryptography** | 2.7.0 | Cryptography Library |
| **CommunityToolkit.Labs.Uwp.TokenView** | 0.1.250828-build.2223 | Experimental TokenView Control |
| **CommunityToolkit.Uwp.Animations** | 8.3.260804-build.1839 | Animations |
| **CommunityToolkit.Uwp.Behaviors** | 8.3.260804-build.1839 | Behaviors |
| **CommunityToolkit.Uwp.Collections** | 8.3.260804-build.1839 | Collections |
| **CommunityToolkit.Uwp.Controls.Primitives** | 8.3.260804-build.1839 | Control Primitives |
| **CommunityToolkit.Uwp.Controls.Segmented** | 8.2.250604 | Segmented Control |
| **CommunityToolkit.Uwp.Controls.SettingsControls** | 8.3.260804-build.1839 | Settings Controls |
| **CommunityToolkit.Uwp.Extensions** | 8.3.260804-build.1839 | Extensions |
| **CommunityToolkit.Uwp.Lottie** | 8.3.260804-build.1839 | Lottie Animations |
| **CommunityToolkit.Uwp.Media** | 8.3.260804-build.1839 | Media Utilities |
| **ComputeSharp.D2D1.Uwp** | 2.1.0 | Direct2D Compute Shaders |
| **HtmlAgilityPack** | 1.13.1 | HTML Parsing |
| **Markdig** | 1.6.0 | Markdown Parser |
| **Microsoft.Extensions.DependencyInjection** | 11.0.0 | DI Container |
| **Microsoft.NETCore.UniversalWindowsPlatform** | 6.2.14 | UWP Framework |
| **Microsoft.Services.Store.Engagement** | 1.0.4370.26 | Microsoft Store Engagement |
| **Microsoft.UI.Xaml** | 10.2307.3001 | WinUI 3 Components |
| **Microsoft.Web.WebView2** | 2.8.7 | WebView2 Control |
| **Microsoft.Xaml.Behaviors.Uwp.Managed** | 1.9.0 | XAML Behaviors |
| **QRCoder** | 3.0.1 | QR Code Generation |
| **Roman-Numerals** | 2.1.0 | Roman Numeral Conversion |
| **System.Private.Uri** | 4.3.2 | URI Utilities |
| **System.Text.RegularExpressions** | 4.3.1 | Regex Utilities |
| **ZXing.Net** | 0.16.11 | Barcode/QR Scanner |

### Project2FA.Uno Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **BouncyCastle.Cryptography** | 2.7.0 | Cryptography Library |
| **CommunityToolkit.Labs.WinUI.TokenView** | 0.1.250828-build.2223 | Experimental TokenView Control |
| **CommunityToolkit.Mvvm** | 8.4.2 | MVVM Framework |
| **CommunityToolkit.WinUI.Animations** | 8.3.261126-build.1913 | Animations |
| **CommunityToolkit.WinUI.Behaviors** | 8.3.261126-build.1913 | Behaviors |
| **CommunityToolkit.WinUI.Collections** | 8.3.261126-build.1913 | Collections |
| **CommunityToolkit.WinUI.Controls.Primitives** | 8.3.261126-build.1913 | Control Primitives |
| **CommunityToolkit.WinUI.Controls.SettingsControls** | 8.3.261126-build.1913 | Settings Controls |
| **CommunityToolkit.WinUI.Extensions** | 8.3.261126-build.1913 | Extensions |
| **CommunityToolkit.WinUI.Triggers** | 8.3.261126-build.1913 | Triggers |
| **protobuf-net** | 3.4.40 | Protocol Buffers Serialization |
| **System.Security.Cryptography.ProtectedData** | 9.0.5 | Data Encryption (Desktop only) |

### UnoLibrary.Controls Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **ColorCode.Core** | 2.0.15 | Syntax Highlighting |
| **CommunityToolkit.WinUI.Controls.Primitives** | 8.3.261026-build.1872 | Control Primitives |
| **HtmlAgilityPack** | 1.13.1 | HTML Parsing |
| **Markdig** | 1.6.0 | Markdown Parser |
| **Roman-Numerals** | 2.1.0 | Roman Numeral Conversion |

### BiometryService Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **Microsoft.SourceLink.GitHub** | 11.0.100 | Source Link Support |
| **Xamarin.AndroidX.Biometric** | 1.1.0.33 | Android Biometric API |
| **Xamarin.AndroidX.Collection.Jvm** | 1.7.0 | Android Collection Utilities |

### ZXing.Net.Uno Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **ZXing.Net** | 0.16.11 | Barcode/QR Library |

### CommunityToolkit.Uno.Camera Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **Xamarin.AndroidX.Camera.Camera2** | 1.6.2 | Android Camera API |
| **Xamarin.AndroidX.Camera.Lifecycle** | 1.6.2 | Camera Lifecycle |
| **Xamarin.AndroidX.Camera.View** | 1.6.2 | Camera View |
| **Xamarin.AndroidX.Camera.Extensions** | 1.6.2 | Camera Extensions |

### WebDAVClientPortable Specific

| Package | Version | Verwendung |
|---------|---------|------------|
| **CommunityToolkit.Mvvm** | 8.4.2 | MVVM Framework |
| **Microsoft.CodeAnalysis.NetAnalyzers** | 11.0.100 | Code Analysis |
| **PortableWebDavLibrary** | 1.1.9 | WebDAV Client |
| **System.Text.Json** | 11.0.0 | JSON Serialization |

---

## Technology Stack

### Frameworks & Platforms
- **.NET Versions**: .NET 11, .NET Standard 2.0
- **UI-Frameworks**: 
  - UWP (Universal Windows Platform)
  - Uno Platform 7.0.22 (Multi-Platform UI)
  - WinUI 3 Components
- **Uno.Sdk**: 7.0.22 (managed via global.json)

### Architecture Patterns
- **MVVM**: Model-View-ViewModel (via CommunityToolkit.Mvvm)
- **Dependency Injection**: Microsoft.Extensions.DependencyInjection / DryIoc
- **Repository Pattern**: For Data Access

### Security
- Biometric Authentication
- TOTP/HOTP 2FA
- AES Encryption
- BouncyCastle Cryptography
- Protected Data API (DPAPI)

### Data Storage
- Protocol Buffers (protobuf-net)
- Encrypted JSON
- WebDAV Cloud-Sync

### Native Compilation
- **AOT**: Enabled for iOS and Android (Release builds)
- **Trimming**: Enabled for Release builds
- **TrimmerRootAssemblies**: BiometryService, BiometryService.Abstractions

---

## Platform Support

| Platform | Support | Details |
|----------|---------|---------|
| **Windows 10/11** | ✅ Full Support | Via UWP and Uno (Desktop) |
| **Android** | ✅ Full Support | API Level 26+ (.NET 11) |
| **iOS** | ✅ Full Support | Via Uno Platform (.NET 11, Min API 15.0) |
| **macOS** | ✅ Full Support | Via Uno Desktop (.NET 11) |
| **Linux** | ✅ Full Support | Via Uno Desktop (.NET 11) |

---

## Build Configuration

### Platforms
- **UWP**: x64, ARM64
- **Uno**: AnyCPU, ARM64, x64
- **Core**: x86, x64, ARM, ARM64, AnyCPU

### Compiler Settings
- **Language Version**: C# 10.0 (UWP), C# 14.0 (BiometryService), C# 13.0 (Otp.NET)
- **Nullable**: Enabled
- **.NET Analyzers**: Enabled (11.0.100)
- **Trim Analyzer**: Enabled (Uno)
- **AOT Compatible**: Enabled (BiometryService, ZXing.Net.Uno, UnoLibrary.Controls)

### Code Signing
- **UWP**: Enabled (SHA256 Timestamp)
- **Uno**: Enabled

---

## Repository Structure

```
C:\Xamarin\2fast\
├── Project2FA\                  # UWP Main Project
│   └── Project2FA.UWP\
├── src\                         # Uno Main Project
│   ├── Project2FA.Uno\
│   └── UnoLibrary.Controls\
├── Project2FA.Core\             # Shared Business Logic
├── BiometryService\             # Git Submodule (nventive)
├── Otp.NET\                     # Git Submodule (kspearrin)
├── UNOversalTemplate\           # Git Submodule (jp-weber)
├── ZXing.Net.Uno\              # Git Submodule (2fast-team)
│   ├── src\ZXing.Net.Uno\
│   └── src\CommunityToolkit.Uno.Camera\
└── WebDAVClientPortable\       # WebDAV Client Library
```

---

## Git-Repositories

| Repository | Branch | Remote URL |
|------------|--------|------------|
| **2fast** (Main) | master | https://github.com/2fast-team/2fast |
| **BiometryService** | main | https://github.com/nventive/BiometryService |
| **Otp.NET** | master | https://github.com/kspearrin/Otp.NET |
| **UNOversalTemplate** | master | https://github.com/jp-weber/UNOversalTemplate |
| **ZXing.Net.Uno** | main | https://github.com/2fast-team/ZXing.Net.Uno |

---

## Development Environment

- **IDE**: Microsoft Visual Studio Community 2026 (18.4.0)
- **Terminal**: PowerShell (pwsh.exe)
- **global.json SDKs**:
  - `MSBuild.Sdk.Extras`: 3.0.44
  - `Uno.Sdk`: 7.0.22

---



*Last Updated: 2026-11-30*
*Document Version: 2.0*
