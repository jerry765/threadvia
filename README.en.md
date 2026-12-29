<div align="center">

<img src="docs/logo.png" width="88" height="88" alt="Threadvia">

# Threadvia

**Found the file? Get back to the Codex thread behind it.**  
拖入一个文件，找回那次 Codex 对话。

**English** · [简体中文](README.md)

[![Windows x64](https://img.shields.io/badge/Windows-x64-8064cc?style=flat-square)](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)
[![Latest release](https://img.shields.io/github/v/release/jerry765/threadvia?style=flat-square&color=6652a8)](https://github.com/jerry765/threadvia/releases/latest)
[![MIT License](https://img.shields.io/badge/license-MIT-397d71?style=flat-square)](LICENSE)

**[Download for Windows](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)** · [Quick start](#quick-start) · [Build](#build) · [Report an issue](https://github.com/jerry765/threadvia/issues)

![Drop a route PDF, check the matching file path, then view the original request and reply](docs/demo.gif)

<sub>10-second demo with sample data · Simplified Chinese interface</sub>

</div>

You have the PDF of last week's bike route. You want Codex to mark two more water stops. Which conversation had the original map?

Drop the PDF into **Threadvia**, check the path, and open a linked thread. Read the request and reply, then choose **继续对话** to pick up where you left off in Codex.

Threadvia searches Codex history and related files on your Windows PC. No installer or API key required.

## Quick start

1. Complete a conversation in the Codex desktop app under your current Windows account.
2. Download and run [Threadvia.exe](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe). You'll need Windows 10/11 x64, .NET Framework 4.8 and the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The executable is unsigned.
3. Drop a file or press <kbd>Ctrl</kbd> + <kbd>K</kbd> to search for a phrase. Use the arrow keys to select a result and press <kbd>Enter</kbd> to see the details.

> [!TIP]
> Closing the window sends Threadvia to the system tray. Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>J</kbd> from another app to start searching. If that shortcut is taken, click the tray icon.

## Start with what you remember

| What you have | What to try |
| --- | --- |
| A PDF or an image | Drop it onto the window. Open a matching file to see linked threads. Check the path if several files share a name. |
| A phrase like “mark two water stops” | Search for `water stops` to find matching requests and replies, even if the thread title has changed. |
| A value from a spreadsheet | Enable **同时查文件正文** to include text in linked spreadsheets, documents and slides. |
| A rough date | Browse **对话时间线** by date or pick a workspace in the sidebar. Archived threads are included. |

Star a conversation, change its display name or pin it to the home screen. These changes stay in Threadvia.

- **Continue in a fresh thread.** Open the handoff note (**续办便笺**). Edit the initial request, recent instructions, last reply and file list before copying them into a new conversation.
- **Gather files across threads.** Click `+` next to a file to add it to the basket (**收集箱**). Export a new ZIP containing only your selections. Duplicate filenames get numbered automatically.

<details>
<summary><b>View the full workspace screenshot</b></summary>

![Threadvia showing workspaces, recent threads and related files](docs/preview.png)

</details>

## FAQ

<details>
<summary><b>Why are some threads missing?</b></summary>

Press <kbd>Ctrl</kbd> + <kbd>R</kbd> to refresh. Threadvia reads `state_5.sqlite`, `thread_history_1.sqlite` and `session_index.jsonl` under `%USERPROFILE%\.codex` in read-only mode. It currently recognises threads with `source = 'vscode'`. Custom data locations or changes to the Codex storage format can affect coverage. Reopening a conversation requires the `codex://` protocol handler registered by Codex.

</details>

<details>
<summary><b>Does dropping a file upload it? Which formats support text search?</b></summary>

Dropping a file searches by filename only. Threadvia links local paths mentioned in messages and files in session-specific `outputs` folders under `Documents\Codex`. Renamed files may no longer match. If a file was overwritten, the current version opens.

File content search is off by default. When enabled, it reads DOCX, XLSX, PPTX, MD, TXT, CSV and TSV files up to 24 MiB each and extracts roughly the first 250,000 characters per file. PDFs are searchable by filename.

</details>

<details>
<summary><b>Where is my data stored?</b></summary>

The search index lives in memory. A new installation keeps stars, display names, pins and WebView2 data under `%LOCALAPPDATA%\Threadvia`. Upgrades reuse the existing local profile. Threadvia does not upload your conversations or files or start automatically at login. Right-click the tray icon and select **退出** to quit.

Long messages are shortened. Excerpts may still contain personal information. Review notes, files and screenshots before sharing, and keep your conversation databases private.

</details>

## Build

Run these commands in PowerShell on Windows x64.

```powershell
git clone https://github.com/jerry765/threadvia.git
cd threadvia
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\dist\Threadvia.exe
```

The first build fetches the [WebView2 SDK](third-party/README.md) from NuGet and caches it under `sdk`. The build script uses the .NET Framework C# compiler to produce a single executable.

[History reader](History.cs) · [Search and ZIP export](Data.cs) · [Windows host](Host.cs) · [Interface](index.html)

## Contributing

[Issues](https://github.com/jerry765/threadvia/issues) and pull requests are welcome. Please include your Windows and Codex versions and steps to reproduce the problem with sample data.

Threadvia is an independent community project with no affiliation to OpenAI. The project uses the [MIT License](LICENSE). [Third-party notices](third-party/README.md) apply to bundled components.
