# Windows 配置与维护

[English](guide.md) · [首页](../README.zh-CN.md) · [图片来源与取景](SOURCES.zh-CN.md)

## 构建与启动

在 Windows 10 2004 或更高版本上安装 .NET 10 SDK。用 `dotnet --list-sdks` 确认包含 10.x。在本仓库根目录用 PowerShell 运行 `.\build.ps1`。默认生成可独立运行的 x64 程序 `dist\Driftwall.exe`。ARM64 使用 `-Runtime win-arm64`。使用 `-FrameworkDependent` 时需要兼容的 .NET Desktop Runtime。构建脚本可能重启正在输出目录运行的程序。

切换版本前先从托盘退出。把程序复制到当前用户可写的固定目录，保留原程序并私下备份 `%LOCALAPPDATA%\Driftwall`。回退时先退出，再恢复旧程序和配套设置。未签名的构建可能显示未知发布者警告，运行前请核实来源。

## 更新

桌面应用只检查 [runchengxie/driftwall](https://github.com/runchengxie/driftwall/releases) 的正式发布。**Check now** 使用相同渠道。没有符合条件的发布时不会提供下载，也不会转向 Project Max。CI 构建产物和预发布版均不参与更新。默认开启自动安装。关闭 **Install updates automatically** 后仍会检查更新，安装需手动确认。单独运行 `--rotate-once` 不会启动桌面更新器。

旧版本仍可能安装上游发布。请先退出旧程序，手动替换一次。两个版本都可能显示 1.0.5，请核对设置中标明的更新来源，并记录提交和程序哈希。

维护者可在本仓库干净的 main 分支执行以下命令比较上游。命令不会合并代码或改变远端配置。

```powershell
git fetch --no-tags https://github.com/projectmax-org/driftwall.git main
git log --oneline HEAD..FETCH_HEAD
```

将有用的改动放在独立分支审查，合并前执行下方检查。发布需单独授权。正式更新的版本号须高于已安装版本，标签 `vMAJOR.MINOR.PATCH` 与项目版本一致。发布流程先测试标签对应的代码，再一起发布 `DriftwallSetup-<version>.exe`、`Driftwall.exe` 和 `SHA256SUMS.txt`。

## 第一次换图

新配置默认启用 Wallhaven 和 Bing，每 30 分钟轮换。在 Browse 中添加 **ESA/Webb HD**。如果只想看 Webb，请停用其他来源。选择 **Fill** 和一图跨屏，将鼠标移到图片上，点 **Crop** 调整构图，再点 **Save crop** 和 **Set**。参阅[画质限制](SOURCES.zh-CN.md#webb)。

Ctrl+右箭头切到下一张，Ctrl+左箭头返回，F5 重新渲染，Esc 收到托盘。

<a id="daily"></a>
## 每天定时换图

1. 单独使用计划任务时，关闭应用内间隔轮换和登录启动。其他换图触发器和 Windows 幻灯片也可能更换壁纸。
2. 在 Windows 任务计划程序里选择仅当用户登录时运行，设置每天触发。程序栏填写固定路径，参数栏只填 `--rotate-once`。按需启用错过计划后补跑。
3. 手动测试会更换桌面。下面的命令等待图形程序退出。退出码为 0 表示桌面已更换，失败或超时返回非零值。

```powershell
$process = Start-Process -FilePath .\Driftwall.exe -ArgumentList '--rotate-once' -Wait -PassThru
$process.ExitCode
```

在安装目录执行示例。即使暂停间隔轮换，命令仍然生效。若已有实例，程序会转交给它执行，请确保版本相同。客户端最多等待五分钟。独立运行时，八分钟后请求取消。暂停每天换图需禁用计划任务。

**Settings → Behaviour → Sync lock screen** 默认关闭。桌面设置成功后，优先使用主屏渲染的 PNG，主屏未更新则使用首个更新的屏幕。锁屏失败会单独记入日志。关闭同步后会保留上次图片。登录前他人也可能看到这张图。登录界面的背景由 Windows 另行控制。

## 磁盘占用与排查

编辑 `%LOCALAPPDATA%\Driftwall\settings.json` 前先退出程序。将以下字段合入现有配置，保留其他字段。这个示例优先下载全尺寸 JPEG 并关闭预取。

```json
{
  "preferWebbJpeg": true,
  "prefetchCount": 0,
  "cacheSizeMegabytes": 1024
}
```

默认优先 TIFF，预取 2 张。原图与缩略图目录各自使用一份预算（64–65536 MiB，默认 1024）。每次计划换图返回前都会检查两个目录。超限后按最久未访问的顺序尝试清理到预算的 80%。下载临时文件、收藏和渲染后的 PNG 另计。文件被占用或下载中断时，实际占用可能更高。

检查同一应用数据目录中的 `driftwall.log` 和计划任务历史。桌面未更换时，核对登录用户、已选来源、网络连接和原图分辨率。任务成功也要另查锁屏同步结果。

<a id="development"></a>
## 开发与检查

在 `src/Driftwall` 中，`Sources/SourceRegistry.cs` 解析已配置的来源，`Core/RotationService.cs` 负责排队和筛选，`Core/ImageCache.cs` 负责下载。`Wallpaper/ImageComposer.cs` 按各屏幕尺寸生成 PNG，`Wallpaper/WallpaperEngine.cs` 调用 Windows 设置壁纸。WPF 界面、托盘和调度器共用这些服务。`Core/OneShot.cs` 还支持独立计划进程。

```powershell
.\build.ps1 -Installer
dotnet run --project tools/SelfTest -c Release -- --webb
.\tools\check-docs.ps1
```

安装包构建会按需获取 Inno Setup，并生成 `dist\DriftwallSetup-<version>.exe`。CI 构建产物和正式发布分开管理。离线测试使用合成数据。在可临时更换桌面的 Windows 测试环境另行运行 `dotnet run --project tools/SelfTest -c Release`。它会临时更换壁纸并尝试恢复。原桌面无法安全恢复时，检查日志中的跳过记录。离线测试不覆盖生产桌面、真实 API 密钥和在线图库可用性。

GitHub Pages 从 main 的 `docs/` 发布静态文件。修改时同步两份 HTML 和各指南的中英文版本。网页切换语言不会改变英文桌面界面。
