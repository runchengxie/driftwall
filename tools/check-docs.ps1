# Offline checks for local references and the published configuration examples.
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $pages = @('README.md', 'README.zh-CN.md', 'SECURITY.md', 'SECURITY.zh-CN.md',
        'CONTRIBUTING.md', 'CONTRIBUTING.zh-CN.md', 'docs/index.html', 'docs/zh-CN.html') +
        @(Get-ChildItem docs/*.md | ForEach-Object FullName)
    foreach ($page in $pages) {
        $file = Get-Item -LiteralPath $page
        $body = Get-Content -Raw -LiteralPath $page
        $pattern = if ($file.Extension -eq '.html') { '(?:href|src)="([^"]+)"' } else { '\]\(([^)]+)\)' }
        foreach ($link in [regex]::Matches($body, $pattern)) {
            $href = $link.Groups[1].Value -creplace '^https://github.com/runchengxie/driftwall/blob/main/docs/', ''
            if ($href -match '^https://') { continue }
            $path, $anchor = $href -split '#', 2
            $target = if ($path) { Join-Path $file.DirectoryName $path } else { $file.FullName }
            if (!(Test-Path -LiteralPath $target)) { throw "$page missing $href" }
            if ($anchor -and !(Get-Content -Raw -LiteralPath $target).Contains('id="' + $anchor + '"')) {
                throw "$page missing anchor $href"
            }
        }
    }
    if ((Get-FileHash LICENSE).Hash -ne (Get-FileHash docs/LICENSE.txt).Hash) { throw 'Pages license mismatch' }
    $updater = Get-Content src/Driftwall/Core/UpdateService.cs -Raw
    if (!$updater.Contains('Repository = "runchengxie/driftwall"')) { throw 'Unexpected update channel' }
    foreach ($path in @('src/Driftwall/Driftwall.csproj', 'installer/Driftwall.iss',
        'src/Driftwall/UI/ViewModels/SettingsViewModel.cs')) {
        $content = Get-Content -LiteralPath $path -Raw
        if (!$content.Contains('https://runchengxie.github.io/driftwall/')) { throw "$path missing fork site" }
        if ($path.EndsWith('SettingsViewModel.cs')) {
            if (!$content.Contains('"https://github.com/" + UpdateService.Repository')) { throw 'Source link must follow the update channel' }
        }
        elseif (!$content.Contains('https://github.com/runchengxie/driftwall')) { throw "$path missing fork repository" }
    }
    $settings = Get-Content src/Driftwall/Core/AppSettings.cs -Raw
    $switch = Get-Content src/Driftwall/Core/OneShot.cs -Raw
    if (!$switch.Contains('Switch = "--rotate-once"')) { throw 'Check the documented one-shot command' }
    $examples = foreach ($locale in @('', '.zh-CN')) {
        $guide = Get-Content "docs/guide$locale.md" -Raw
        $example = [regex]::Match($guide, '(?s)```json\s+(.*?)```').Groups[1].Value | ConvertFrom-Json
        if ($example.preferWebbJpeg -ne $true -or $example.prefetchCount -ne 0 -or $example.cacheSizeMegabytes -ne 1024) {
            throw "Unexpected example in guide$locale.md"
        }
        foreach ($key in $example.PSObject.Properties.Name) {
            if ($settings -notmatch "public (bool|int) $key ") { throw "Unknown setting $key" }
        }
        $example | ConvertTo-Json -Compress
    }
    if ($examples[0] -cne $examples[1]) { throw 'Different settings across languages' }
    Write-Output "Checked $($pages.Count) pages, license, command and configuration examples."
}
finally { Pop-Location }
