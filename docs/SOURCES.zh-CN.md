# 图片来源

[English](SOURCES.md) · [配置](guide.zh-CN.md) · [首页](../README.zh-CN.md)

## 选择来源

应用列出 12 个来源。新配置默认选中 Wallhaven 和 Bing。[来源注册表](../src/Driftwall/Sources/SourceRegistry.cs)决定哪些需要密钥。[来源条款表](../src/Driftwall/Core/ProviderTerms.cs)提供设置页的提示。分享或商用前请核对各服务的最新条款和单张图片的署名。软件许可不涵盖第三方照片。

| 来源 | 密钥 | 使用前核对 |
|---|---|---|
| Wallhaven | 可选 | 不同上传者的授权可能不同。 |
| Bing daily | 无需 | 查看个人桌面使用限制。 |
| NASA APOD | 可选 | 逐项核对摄影者和版权。 |
| ESA/Webb HD | 无需 | 保留完整署名，核对 [ESA/Webb 条款](https://esawebb.org/copyright/)和例外。 |
| RSS feeds | 无需 | 可用尺寸与授权取决于订阅源。 |
| Local folder | 无需 | 使用有权展示的本地文件。 |
| My collections | 无需 | 仍适用原图条款。 |
| Reddit | 无需 | 受限，默认关闭。核对 API 权限和帖子图片权利。 |
| Unsplash | 需要 | 保留署名和下载上报，核对生产配额。 |
| Pixabay | 需要 | 核对缓存和外链条件。 |
| Flickr | 需要 | 逐张核对许可。 |
| Pexels | 需要 | 受限，默认关闭。核对壁纸应用限制。 |

不要把个人密钥打包进程序。分发产品前应核对访问限制，取得已启用服务所要求的许可。列入此表不代表已获授权。

<a id="webb"></a>
## ESA/Webb HD

Browse → ESA/Webb HD 使用[图库](https://esawebb.org/images/)前两页，每批最多六张。单独的 RSS 来源从订阅源提供的图片中挑选。高清图库会在详情页核对署名和下载路径，按标题过滤可能的示意图，跳过超过 1.25 亿像素的图片。图库页面结构可能变化。新选中的图片不一定是新发布的。

默认优先原始 TIFF，失败后尝试大尺寸 JPEG。每个 Webb 原图下载上限取缓存预算与 512 MiB 中较小的值。原图请求失败后，应用可在 20 分钟内优先使用可用的 JPEG。设置 `preferWebbJpeg` 可优先选择全尺寸 JPEG。Webb 图片的宽高都要覆盖目标尺寸。预览图不会用作正式壁纸。

在单个活动屏幕或一图跨屏时使用 Fill。Crop 中的轮廓表示屏幕。可以拖动和缩放，放大上限取原生分辨率和 4 倍中先达到的值。Save crop 按图片和屏幕布局将设置保存在 `%LOCALAPPDATA%\Driftwall\framing`。选择 Auto frame 再保存可取消自定义位置。Center 居中裁剪，Cancel 放弃修改。

自动取景优先把明亮、对比度高的区域放在屏幕内部，尽量避开拼缝。分辨率足够时最多自动放大 12%。它无法识别指定天体。开启防重复后，轮换程序会比较不同裁剪和缩放下的缩略图梯度，检查队列和近期 Webb 图片。缺少缩略图时按图片标识判断。大幅修改可能漏检，相似场景可能误判。手动选图仍能看到变体。

## 添加来源

在 `src/Driftwall/Sources/` 中实现 `IPhotoSource`，通常继承 `PhotoSourceBase`。实例由应用共享。在 `SourceRegistry` 注册，在 `ProviderTermsTable` 添加条款，同步两种语言的说明并添加离线测试样本。参阅[开发检查](guide.zh-CN.md#development)。
