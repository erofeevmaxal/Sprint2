param([string]$CachePath = "$PSScriptRoot/Cache")
$ErrorActionPreference = 'Stop'
$revision = '67d9350522a07f10c1629c3facfb7314774d1b3d'
$sdkVersion = '1.0.3800.47'
$source = Join-Path $CachePath 'unity-webview'

if (!(Test-Path (Join-Path $source '.git'))) {
    git clone --no-checkout https://github.com/gree/unity-webview.git $source
    if ($LASTEXITCODE -ne 0) { throw 'WebView clone failed' }
    git -C $source checkout --detach $revision
    if ($LASTEXITCODE -ne 0) { throw 'Pinned WebView checkout failed' }
}
$actual = git -C $source rev-parse HEAD
if ($actual -ne $revision) {
    throw "Expected upstream revision $revision; checkout that revision in $source before building."
}

$sdkDirectory = Join-Path $source "plugins/Windows/packages/Microsoft.Web.WebView2.$sdkVersion"
if (!(Test-Path (Join-Path $sdkDirectory 'build/native/include/WebView2.h'))) {
    $archive = Join-Path $CachePath "webview2-$sdkVersion.zip"
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$sdkVersion/microsoft.web.webview2.$sdkVersion.nupkg" -OutFile $archive
    Expand-Archive -LiteralPath $archive -DestinationPath $sdkDirectory -Force
}

$vswhere = "${env:ProgramFiles(x86)}/Microsoft Visual Studio/Installer/vswhere.exe"
$installation = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$installation) { throw 'Install Visual Studio Build Tools with MSVC v143 and Windows SDK.' }
$msbuild = Join-Path $installation 'MSBuild/Current/Bin/MSBuild.exe'
& $msbuild (Join-Path $source 'plugins/Windows/WebViewPlugin.vcxproj') /p:Configuration=Release /p:Platform=x64 /p:PlatformToolset=v143 /verbosity:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'WebView native build failed' }

$dll = Join-Path $source 'plugins/Windows/bin/x64/Release/WebView.dll'
Get-FileHash $dll -Algorithm SHA256
Write-Output "Built: $dll"
Write-Output 'Close Unity before replacing Assets/ThirdParty/UnityWebView/Plugins/x86_64/WebView.dll.'
