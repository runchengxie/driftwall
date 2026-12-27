# Photo sources

[简体中文](SOURCES.zh-CN.md) · [Setup](guide.md) · [Home](../README.md)

## Choose a source

The application lists 12 providers. New settings select Wallhaven and Bing. The [source registry](../src/Driftwall/Sources/SourceRegistry.cs) determines which require keys. [Provider terms](../src/Driftwall/Core/ProviderTerms.cs) supply the warnings in Settings. Check each provider's current terms and individual image credits before sharing or commercial use. The software license covers no third-party photographs.

| Source | Key | Check before use |
|---|---|---|
| Wallhaven | Optional | Rights vary by uploader. |
| Bing daily | None | Review personal desktop use restrictions. |
| NASA APOD | Optional | Check the named photographer and copyright for each entry. |
| ESA/Webb HD | None | Keep the full credit and check [ESA/Webb terms](https://esawebb.org/copyright/) and exceptions. |
| RSS feeds | None | The feed determines available sizes and rights. |
| Local folder | None | Use files you have permission to display. |
| My collections | None | Original terms still apply. |
| Reddit | None | Restricted and off by default. Check API permissions and post rights. |
| Unsplash | Required | Preserve attribution and download reporting. Check production quotas. |
| Pixabay | Required | Review caching and hotlinking conditions. |
| Flickr | Required | Check each photo's license. |
| Pexels | Required | Restricted and off by default. Check restrictions on wallpaper apps. |

Keep personal keys out of builds. Before distributing a product, check access limits and obtain any permissions required by each enabled service. A provider appearing here does not establish permission.

<a id="webb"></a>
## ESA/Webb HD

Browse → ESA/Webb HD uses the first two [gallery pages](https://esawebb.org/images/), up to six results per batch. The separate RSS source selects from images exposed by a feed. The gallery checks detail pages for credits and download paths, filters likely diagrams by title and skips images over 125 megapixels. Gallery markup can change. A new selection need not be a new publication.

The default is original TIFF with large JPEG fallback. The smaller of the cache budget and 512 MiB limits each full Webb download. After a failed original request the app can prefer an available JPEG for 20 minutes. Set `preferWebbJpeg` to favor a full-size JPEG. Webb photos must cover both target dimensions. Previews never stand in for a full wallpaper.

Use Fill with one active screen or a spanned desktop. In Crop, outlines mark displays. Drag and zoom up to native resolution or 4×, whichever comes first. Save crop records the photo and screen layout under `%LOCALAPPDATA%\Driftwall\framing`. Choose Auto frame and Save crop to remove the override. Center uses a centered crop. Cancel discards edits.

Auto framing favors brightness and contrast inside the displays and penalizes seams. It can zoom up to 12% when resolution permits. It cannot identify a specific object. With the no-repeat window enabled, rotation compares thumbnail gradients across crops and scales against queued and recent Webb photos. Missing thumbnails fall back to photo keys. Heavy edits can evade detection and similar scenes may match. Manual selection still shows variants.

## Add a provider

Implement `IPhotoSource` in `src/Driftwall/Sources/`, usually through `PhotoSourceBase`. Instances are shared. Register the provider in `SourceRegistry`, add a `ProviderTermsTable` entry, align both guides and add offline fixtures. See [development checks](guide.md#development).
