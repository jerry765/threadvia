# MOKE Orbit

**Drop a file into Orbit to find the Codex conversation that produced it.**

[Download for Windows x64](https://github.com/jerry765/moke-orbit/releases/latest/download/MokeOrbit.exe) · [Releases](https://github.com/jerry765/moke-orbit/releases) · [简体中文](README.md) · [MIT](LICENSE)

![Orbit showing a fictional workspace with recent threads and files](docs/preview.png)

If you remember the route map but forgot which thread it came from, drop the PDF onto Orbit. Open a matching file, check its path, and jump back to the conversation in Codex.

Orbit is an independent Windows desktop companion with a Simplified Chinese interface. Search runs locally without an API key. The screenshot uses fictional data.

## Getting started

1. Complete a conversation in the Codex desktop app under your Windows account.
2. Download and run [MokeOrbit.exe](https://github.com/jerry765/moke-orbit/releases/latest/download/MokeOrbit.exe). The executable is unsigned and requires no installer.
3. Press `Ctrl + K` and type a phrase, project name, or filename. Pick a result with the arrow keys and press Enter.

Closing the window sends Orbit to the system tray. Press `Ctrl + Alt + J` to bring it back or click its tray icon. Press `Ctrl + R` to refresh. To quit, right-click the tray icon and select 退出.

## What you can do

- **Search a document.** Enable 同时查文件正文 to include text from DOCX, XLSX, PPTX, TXT, MD, CSV and TSV files. Extraction covers roughly the first 250,000 characters of supported files up to 24 MiB each. PDFs are searchable by name.
- **Start a new thread with context.** Edit the handoff note (续办便笺) built from previous requests, the last reply and related files. Review it before copying.
- **Gather files across threads.** Add files to the basket (收集箱) and export a new ZIP. Duplicate filenames get numbered. Only selected files are included.
- **Keep important threads handy.** Star, rename or pin a conversation locally without changing its title in Codex.

## Data and compatibility

Windows 10/11 x64, .NET Framework 4.8 and the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) are required. Returning to a thread uses the `codex://` handler registered by Codex.

Orbit opens `state_5.sqlite` and `thread_history_1.sqlite` read-only and consults `session_index.jsonl` under `%USERPROFILE%\.codex`. It reads local threads with `source = 'vscode'`, including archived conversations. Changes to Codex's internal storage format or a custom data directory may prevent some or all records from appearing.

Orbit associates paths in messages and files in session-specific `outputs` folders under `Documents\Codex`. Dragging a file searches by filename. Renamed files may be missed. Excerpts may be shortened and sensitive information may still be present. Check notes and files before sharing.

The search index lives in memory. WebView2 data, stars, pins and custom names live in `%LOCALAPPDATA%\MokeOrbit`. Orbit does not upload conversations or files or register itself to run at login.

## Build

Run the following in PowerShell from the repository root on Windows x64.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\dist\MokeOrbit.exe
```

The build script downloads [Microsoft.Web.WebView2 1.0.4258.31](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4258.31) from NuGet on first use. It caches the required files under `sdk` and uses the .NET Framework C# compiler to build a single executable.

[History.cs](History.cs) reads local conversations. [Data.cs](Data.cs) handles search, file associations and ZIP export. [Host.cs](Host.cs) integrates with Windows. [index.html](index.html) contains the UI and canvas artwork.

## License and feedback

The project uses the [MIT License](LICENSE). [WebView2 license and notices](third-party/WebView2) are also embedded in the executable. This project is independent and is not affiliated with OpenAI.

When [reporting a problem](https://github.com/jerry765/moke-orbit/issues), include the Windows and Codex versions and steps to reproduce. Redact personal data in screenshots and keep your conversation databases private.
