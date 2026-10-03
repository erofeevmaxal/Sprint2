# unity-webview (Windows x64)

Unmodified managed adapter and Windows DLL built from:
https://github.com/gree/unity-webview

Pinned revision: `67d9350522a07f10c1629c3facfb7314774d1b3d`.
WebView2 SDK: `1.0.3800.47`. MSVC toolset override: `v143`.
License: zlib, included in LICENSE.txt. WebView2 SDK license is also included.

Rebuild from repository root with `Tools/Build-WebView.ps1`. It builds into an
ignored cache and does not replace the DLL loaded by Unity. Close Unity before
copying its output into Plugins/x86_64/WebView.dll.

The prebuilt DLL is versioned so teammates and Linux-hosted Unity CI can build the
Windows game without compiling C++. Windows players need WebView2 Runtime installed.
Only Windows Editor and Windows x64 Player are configured for this native DLL.
The probe does not run in Linux Editor and is not part of the main game scene list.

DLL SHA256 at first build:
`A190B745F148543776C2775BB6894D9CED832B0F938C5F776B1FB87617F19319`.
