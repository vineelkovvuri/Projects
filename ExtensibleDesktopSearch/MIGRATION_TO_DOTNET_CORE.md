# .NET Core Migration Guide

This project has been upgraded from .NET Framework to .NET 10.0 (cross-platform).

## Changes Made

### 1. Project Files Converted to SDK-Style Format

All `.csproj` files have been converted from the old .NET Framework format to the modern SDK-style format:

- **Extensible Desktop Search.csproj** - Main WinForms application (net10.0-windows)
- **IEDSInterface\IEDSInterface.csproj** - Interface library (net10.0)
- **ABCFileParser\ABCFileParser.csproj** - Parser library (net10.0)
- **Lucene.Net\Lucene.Net-2.0.0.csproj** - Lucene.NET library (net10.0)
- **Net\Net.csproj** - Networking/Mail library (net10.0)

### 2. NuGet Package Updates

The following legacy assembly references have been replaced with modern NuGet packages:

- `ICSharpCode.SharpZipLib` → **SharpZipLib v1.4.2**
- `taglib-sharp` → **TagLibSharp v2.3.0**
- Added **System.Configuration.ConfigurationManager v8.0.0** for Lucene.Net

### 3. Key Configuration Changes

- **Target Framework**: .NET 10.0 (STS release)
- **Windows-specific**: The main application targets `net10.0-windows` to support WinForms
- **Nullable Reference Types**: Enabled for better null safety
- **Implicit Usings**: Disabled to maintain explicit using statements

## Prerequisites

To build and run this project, you need:

1. **.NET 10.0 SDK** (or later)
   - Download: https://dotnet.microsoft.com/download/dotnet/10.0
   - Verify installation: `dotnet --version`

2. **Visual Studio 2022** (recommended) or VS Code with C# extension
   - Visual Studio 2022 version 17.12 or later for full .NET 10.0 support

## Building the Project

### Command Line
```bash
cd "d:\repos\Projects\ExtensibleDesktopSearch\ExtensibleDesktopSearch"
dotnet restore
dotnet build "Extensible Desktop Search.csproj"
```

### Visual Studio
1. Open `Extensible Desktop Search.csproj` in Visual Studio 2022
2. Build → Build Solution (or press Ctrl+Shift+B)

### Running the Application
```bash
dotnet run --project "Extensible Desktop Search.csproj"
```

## Potential Compatibility Issues to Address

After the .NET SDK is installed and the project builds, you may need to address:

1. **API Changes**: Some .NET Framework APIs may have changed or been removed in .NET Core
   - Review any compilation errors and update API usage accordingly
   
2. **Platform-Specific Code**: 
   - `System.Configuration` APIs may need adjustment
   - Some Windows-specific APIs might require the `Microsoft.Windows.Compatibility` package

3. **Third-Party Libraries**:
   - Some dependencies (like IdSharp) may not have .NET Core versions
   - Consider finding alternatives or using compatibility shims

4. **Configuration Files**:
   - App.config is not used in .NET Core
   - Consider migrating to appsettings.json or environment variables

## Cleanup

The following old project files can be removed after successful migration:
- `Extensible Desktop Search.v8.csproj`
- `Lucene.Net-2.0.0.v8.csproj`
- `Lucene.Net-2.0.0.v9.csproj`
- `Net.v8.csproj`
- `Net.v9.csproj`

## Testing

After building successfully:
1. Test all application features thoroughly
2. Verify file indexing and searching functionality
3. Test audio/video/document parsers
4. Verify email indexing capabilities
5. Test all GUI components and user controls

## Benefits of .NET Core Migration

- **Cross-platform**: Can run on Windows, Linux, and macOS
- **Performance**: Improved performance and lower memory usage
- **Modern tooling**: Better IDE support and development experience
- **Active support**: .NET 10.0 is an STS release with support until May 2026
- **Modern APIs**: Access to latest .NET features and improvements

## Rollback

If you need to revert to .NET Framework:
1. The original project files were overwritten
2. Use version control (git) to restore previous versions
3. Or manually recreate the old .csproj format from backups

## Support and Resources

- [.NET 10.0 Migration Guide](https://docs.microsoft.com/en-us/dotnet/core/porting/)
- [Windows Forms on .NET](https://docs.microsoft.com/en-us/dotnet/desktop/winforms/)
- [.NET API Browser](https://docs.microsoft.com/en-us/dotnet/api/)
