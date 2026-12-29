# <img src="docs/logo.png" width="36" alt=""> Threadvia

[English](README.md) · [MITNC-1.0 许可证](LICENSE)

把文件拖进 Threadvia，按文件名搜索本机的 Codex 对话。点「继续对话」回到 Codex。

[下载 Threadvia.exe（Windows x64）](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)

![拖入 PDF 查找关联的 Codex 对话](docs/demo.gif)

Threadvia 会查找对话中的文件路径和各对话的 `outputs` 文件夹，不会修改原记录。遇到重名文件，请核对路径。

在任意应用里按 `Ctrl+Alt+J` 都能呼出搜索。界面默认跟随 Windows 显示语言，点右上角的地球图标可切换中英文。

## 从源码构建

需要 .NET Framework 4.8 和 [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)。脚本会从 NuGet 下载 WebView2 SDK。

```powershell
.\build.ps1
.\dist\Threadvia.exe
```
