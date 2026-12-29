# <img src="docs/logo.png" width="36" alt=""> Threadvia

[简体中文](README.zh-CN.md) · [MITNC-1.0](LICENSE)

Drop a file into Threadvia to search your local Codex history by filename. Click **Open in Codex** to resume a conversation.

[Download Threadvia.exe for Windows x64](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)

![Finding a Codex conversation by dropping a PDF into Threadvia](docs/demo-en.gif)

Threadvia checks messages and each thread's `outputs` folder. If several files share a name, check their paths. It never changes your Codex history.

Press `Ctrl+Alt+J` to search from any app. To change the language, use the globe menu in the top right. The default follows Windows.

## Build

Requires .NET Framework 4.8 and [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/). The script fetches the WebView2 SDK from NuGet.

```powershell
.\build.ps1
.\dist\Threadvia.exe
```
