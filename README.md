# Driftwall · Webb edition

[简体中文](README.zh-CN.md) · [Four-screen demo](https://runchengxie.github.io/driftwall/) · [Setup and operations](docs/guide.md) · [Photo sources](docs/SOURCES.md)

This independent Windows fork of [Project Max’s Driftwall](https://github.com/projectmax-org/driftwall) adds high-resolution ESA/Webb gallery photos, framing across monitor seams, visual repeat filtering, scheduled one-shot changes and optional lock screen sync.

The upstream application already supports RSS (including Webb), spanning and interval rotation. Its installer does not contain these additions. **Build this checkout** on Windows 10 version 2004 or later with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
.\build.ps1
.\dist\Driftwall.exe
```

Disable **Install updates automatically** in Settings to keep the fork. The updater still targets upstream. Both builds share the same user settings. Exit any other instance before opening this build.

Choose **Browse → ESA/Webb HD** and add it to rotation. For a fixed daily time, follow the [Task Scheduler instructions](docs/guide.md#daily). No fork installer is published here.

[Development and checks](docs/guide.md#development) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md) · [MIT license](LICENSE) © 2026 Project Max. Photographs retain their own terms.
