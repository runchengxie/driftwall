# Driftwall · Webb 版

[English](README.md) · [四屏演示](https://runchengxie.github.io/driftwall/zh-CN.html) · [配置与维护](docs/guide.zh-CN.md) · [图片来源](docs/SOURCES.zh-CN.md)

这是基于 [Project Max 的 Driftwall](https://github.com/projectmax-org/driftwall) 独立维护的 Windows 版本，增加了 ESA/Webb 高清图库、跨屏取景、相似图过滤、定时单次换图和可选的锁屏同步。

原版已有 Webb RSS、跨屏铺图和间隔轮换。原版安装包不包含上述扩展。请在 Windows 10 2004 或更高版本安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，从本仓库根目录构建。

```powershell
.\build.ps1
.\dist\Driftwall.exe
```

本版只检查[本仓库的正式发布](https://github.com/runchengxie/driftwall/releases)。旧版本仍可能检查 Project Max 的更新，切换前请先退出。两个版本共用设置。需要手动确认安装时，请关闭 **Install updates automatically**。

在 **Browse → ESA/Webb HD** 选图并加入轮换。如需每天定时换图，参阅[任务计划程序设置](docs/guide.zh-CN.md#daily)。本仓库暂未发布独立安装包。

[开发与检查](docs/guide.zh-CN.md#development) · [贡献指南](CONTRIBUTING.md) · [安全说明](SECURITY.md) · [MIT 许可](LICENSE) © 2026 Project Max。照片另有使用条款。
