# OrmaLoop user guide

[Home](../README.md) · [Demo scenarios](DEMO.md) · [Release notes](../CHANGELOG.md) · [Troubleshooting](TESTING.md)

OrmaLoop records a single window or display, or works with an existing MP4. Mark the moments worth reviewing, describe the expected result and choose how much evidence to share. All of these steps run on your PC.

## Install and start

1. Download the Windows x64 ZIP from [Releases](https://github.com/marick-py/OrmaLoop-Desktop/releases). Extract the entire folder to its final location. The automatic *Source code* downloads require compilation.
2. Use Windows x64 with Media Foundation, media components and the [Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe). Windows 11 is recommended. The build targets Windows 10 build 19041 or newer. The runtime is bundled and the executable is unsigned.
3. In an English package run **Verify.cmd**. The check enumerates audio devices and makes two temporary exports from the bundled synthetic sample without starting a recording. Expect `PASS`. See [Testing](TESTING.md) if it fails.
4. Open **Launch.cmd** or **portable/OrmaLoop.exe**. Run **Add to Start.cmd** once to create a shortcut for the current Windows user. Search for OrmaLoop in Start. Keep all files together.
5. The RC2–RC4 archives use Italian command names. In RC4 you can use **portable/OrmaLoop.exe** directly. Earlier ReviewKit builds use **portable/ReviewKit.exe**. The feature descriptions below use English names.

For a first review without recording, press **F1** and open the sample, or import `samples/test-pattern.mp4`. The app copies the five-second video into the library. It has a counter and silent AAC audio. Pause at two seconds, press **M**, draw an arrow at the counter and select one second on either side of the marker.

## Choose a source

**Windows** lists open, visible windows. Restore a minimized window before selecting it. Search by title with **Ctrl+F**, check the larger preview and refresh the list if needed. OrmaLoop will not switch to a display if window capture fails.

**Displays** records an entire monitor, including notifications and other apps. When thumbnails are enabled, display previews refresh about once a second in the foreground. Turn thumbnails off before opening this tab during a screen share. Previews stay in memory and stop before recording. Protected content can appear black.

| Profile | Suggested use | Approximate video size per minute |
| --- | --- | ---: |
| Light · 15 fps | Text and mostly static screens | 30 MB |
| Balanced · 30 fps | Everyday app and website reviews | 75 MB |
| Smooth · 60 fps | Fast transitions and animation | 135 MB |
| Custom | 4–30 Mbit/s at 15, 30 or 60 fps | 30–225 MB |

These estimates exclude audio and auxiliary files. Start with 30 fps and hardware encoding. The driver selects the encoder. Try software encoding if acceleration fails. Actual frame rate depends on the scene and system load. Cursor visibility in the video and mouse event logging are independent settings.

## Record and annotate

Microphone and system audio start off. To narrate, explicitly choose an input. If it disappears, select another device. Optional system audio mixes the default output with the microphone. The level indicator shows the mix, which can move even if your voice is absent. Record and replay 30 seconds before an important session.

Try a **five-second test** first. It stops about five seconds after the first frame and opens the result in the editor. Windows startup can add about a second. The test is saved in the library.

For a longer recording, start capture, wait for the elapsed timer and confirm the audio source. Drag the floating panel by its top edge if necessary. A static window may produce a short black lead-in. Reproduce the action before marking it. Use Stop and allow the MP4 to close before editing.

| During recording | Action |
| --- | --- |
| Ctrl+Alt+1 | Report a bug |
| Ctrl+Alt+2 | Suggest an interface change |
| Ctrl+Alt+3 | Mark a performance issue |
| Ctrl+Alt+4 | Mark a voice note in the continuous audio |
| Ctrl+Alt+A | Drag from the tail of an arrow to its tip |
| Ctrl+Alt+R | Drag between opposite corners of a rectangle |
| Ctrl+Alt+N | Write a note and save with Ctrl+Enter |
| Esc | Cancel the active drawing or note |
| Ctrl+Alt+S | Stop and open the review |

Global shortcuts are registered only during capture. If another app owns a shortcut, use the panel. While drawing, the overlay intercepts the drag and keeps a Stop button available. Each live drawing starts an interface marker at tool activation. The app underneath may keep moving. Adjust timing afterward. Drawings appear on PNGs. The original and clips stay unannotated. Windows may show a capture border.

## Review a recording

- Press **M** or use the marker button to add a marker. Choose its row or timeline diamond to seek. Adjust in 50 ms steps and move the marker to the playhead. Time steps do not guarantee frame accuracy.
- Pause at a marker to add an arrow or box. Undo the latest stroke, edit the category and write what happened and what you expected.
- Clear a marker's inclusion checkbox to keep its card and drawings out of the report. Its pixels and speech can still appear in overlapping clips.
- Add project, build, commit and environment context if useful. Attach a UTF-8 SRT aligned to the full recording and optional [diagnostic traces](INTEGRATIONS.md). Reattach them when reopening a session. The app does not transcribe speech.
- Choose 1–60 seconds on each side. Defaults are eight seconds before and twelve after. Extend the trailing interval for a longer comment. Nearby clips may overlap.
- To resume a review, open `session.json` beside `recording.mp4` and any `events.jsonl`. Import an existing MP4 if it has no session. The native reader does not import OBS chapters.

## Find the relevant moment

Open the analysis and privacy controls after stopping. These checks run locally on demand.

- **Look back** searches the previous 15 seconds for the latest left click, labeled web click and error. The relevant logs must be available. Seek to an event, inspect the recording, then move or add a marker. Three nearby clicks in two seconds warrant review but cannot prove a freeze.
- **Quality check** reports the source, lost events and available space. It checks three small samples for nearly black frames. It can miss brief glitches and flag dark themes, so verify visually.
- **Private intervals** preserve the original and block all media, events, context and SRT in new exports. Only outside markers can leave as text with timestamps, categories, coordinates and notes. Read those notes. Previous ZIPs, clipboard contents and source files remain unchanged. There is no automatic blurring.
- **Before and after** opens `index.json` from an earlier clips export. Stable identities work even after renumbering in the same session. Across sessions, use exactly the same unique note and category for each step. Compare timing relative to the first shared marker, click and error counts, and maximum labeled HTTP request durations. Copy only the differences if the recipient already has the baseline.

## Keep the report small

Select all markers or one ID in the AI preview. Choose a review, checklist, ticket, help request or proposed test. These formats change copied text only. Start with the default 2,000-character cap, increase it to 6,000 or 12,000, or disable it. Summaries are generated locally without contacting a model.

| Format | Contents |
| --- | --- |
| Text summary | `REVIEW.md` only. No video, audio, raw log or mouse log read |
| Summary + PNG | One annotated image per included marker with a maximum long edge of 1,024 pixels in RC4 |
| Clips and details | Video clips and an index, with optional audio and events |

The ZIP includes all checked markers. Selecting a single ID for the clipboard does not change the ZIP. Both summary formats report omissions. For a coding assistant, begin with [the review prompt](REVIEW-PROMPT.md) and send an extra file only when it answers a specific question.

Choose a format, then inspect the export limits. A limit violation stops the export and identifies what to reduce. The profile applies to the current review.

| Profile | Characters | PNGs | Total pixels | Video | Diagnostic events |
| --- | ---: | ---: | ---: | ---: | ---: |
| Essential | 2,000 | 2 | 2.5 million | 15 s | 50 |
| Intermediate | 6,000 | 6 | 12.5 million | 60 s | 300 |
| Standard | Regular checks, up to 200 markers | — | — | — | — |

Disable raw events and full video when using Essential or Intermediate. Overlapping clip durations count separately. Diagnostics count before grouping. These caps measure neither model tokens nor final ZIP size. Clipboard limits are separate.

## Share, store and upgrade

Each export creates a new `Export-…` folder in the session. Review individual files and `review.zip` before sending anything. Including the entire original requires a separate explicit confirmation. With audio excluded or any marker unchecked, the full original cannot be included.

A new installation uses the Windows Videos folder under `OrmaLoop` with a fallback to `%LOCALAPPDATA%\OrmaLoop\Sessions`. Existing ReviewKit libraries are reused when available. Files are unencrypted and remain until you delete them. Cloud synchronization of the containing folder also applies to recordings. Allow room for the original, individual exports and ZIPs.

Close older editors before updating. Keep your recordings separate from the program folder. If moving the app, remove only the old personal Start shortcut before creating a new one. Sessions stay on schema 1 until a private interval requires schema 2. Removing the last rule returns to schema 1 without reselecting previously excluded markers. See [Format](FORMAT.md).

## Build from source

See [Contributing](../CONTRIBUTING.md) for prerequisites. The .NET 10 SDK needs NuGet access on the initial restore. ScreenRecorderLib is pinned to 7.0.1.

```powershell
dotnet restore OrmaLoop.slnx --locked-mode
dotnet build OrmaLoop.slnx -c Release --no-restore -warnaserror
dotnet run --project tests/OrmaLoop.Tests -c Release --no-build
.\tools\Build.ps1 -Publish -Smoke
```

For optional media checks add `-FFmpeg "C:\Tools\ffmpeg.exe"` with ffprobe alongside it. Use the newly built executable in `artifacts\win-x64`. The launch script in a downloaded package still runs its bundled copy.

[Architecture](ARCHITECTURE.md) · [Testing](TESTING.md) · [Verification](VERIFICATION.md) · [Dependencies](../licenses/README.md)
