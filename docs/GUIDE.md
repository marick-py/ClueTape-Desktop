# ClueTape user guide

[Home](../README.md) · [Demo scenarios](DEMO.md) · [Release notes](../CHANGELOG.md) · [Troubleshooting](TESTING.md)

## Start a case review in RC7

Select one window or screen and choose **Start review**. [Follow the case walkthrough](CASES.md) to create a silent report, add optional voice and export a selected package. Choose **Record timeline** for the separate workflow below.

## From voice to a review in RC6

The following workflow is in the validation build. The published RC5 walkthroughs use manual captions.

1. Choose a window or display. Turn on **Microphone** only when you want to record your voice. **Transcribe on Stop** starts checked and only applies to microphone sessions. Disable it for a recording without speech analysis. The five-second test skips processing.
2. Select **Set up local speech** once. Confirm the 68 MB download of the CPU runtime and a multilingual model. If prompted when starting a recording, choose Record again after setup. Nothing records during setup. After installation, processing runs offline.
3. Speak naturally. Mark a bug, a performance issue or a suggestion. Use an arrow or box to point at the relevant part. Unmarked speech can also create a timed note. With **PC audio** enabled, the recognizer hears the entire mix, including other apps.
4. **Review on Stop** saves a local Smart Review Package after video verification. Microphone selection enables this switch. Turn it off before recording to apply exclusions before creating any ZIP. Transcription can still run independently. Canceling processing leaves the original in your library.
5. Check the ZIP before sending anything. For changes, close the handoff and use the editor. On reopening a session, **Use saved speech** restores timings for included markers. You can also attach an edited SRT. Edits to SRT do not retain word estimates. Private ranges disable speech and media exports. Earlier local exports remain unchanged.

Speech can contain recognition errors. Inspect the phrases that matter. Full local captions and timing data are unencrypted. Keep the session folder private. For troubleshooting and a handoff example, see [sharing with an assistant](CODEX-CLAUDE.md).

## Review as you work

[Choose a window or screen](#choose-a-source), enable your microphone and start recording. Once the timer starts, use the app as usual and describe what you see. Keep talking as you mark each point.

- **“Move this button.”** Click **Arrow** on the floating panel or press **Ctrl+Alt+A**. Drag toward the button, then release to resume clicking in your app.
- **“Save just failed.”** Click **Bug** or press **Ctrl+Alt+1**. Use **Text** for a written note.
- **“Here's why that matters.”** Click **Memo** or press **Ctrl+Alt+4** to bookmark the continuous recording. This does not turn on the microphone or transcribe speech.

Choose **Stop** when you finish. [Jump to the moments you marked](#review-a-recording) and choose what to share. Audio for exported clips is opt-in. For written feedback in RC5, use typed notes or attach an external SRT transcript. You can also edit later or import an MP4.

[All recording shortcuts](#record-and-annotate) · [Install on Windows](#install-and-start)

## Choose your first task

| Goal | Short walkthrough | What you should see |
| --- | --- | --- |
| Record one window | [Select a source](https://marick-py.github.io/ClueTape-Desktop/#source) and [run a test](https://marick-py.github.io/ClueTape-Desktop/#test-capture) | Only the intended window appears on playback. |
| Show a bug | [Draw an arrow](https://marick-py.github.io/ClueTape-Desktop/#annotation) and [write a ticket](https://marick-py.github.io/ClueTape-Desktop/#ticket) | The observed and expected results are visible together. |
| Investigate a request | [Find a web error](https://marick-py.github.io/ClueTape-Desktop/#web) or [attach a terminal trace](https://marick-py.github.io/ClueTape-Desktop/#terminal) | You can jump to an event at its estimated time. |
| Send a small report | [Check limits](https://marick-py.github.io/ClueTape-Desktop/#limits) and [review privacy](https://marick-py.github.io/ClueTape-Desktop/#privacy) | You can tell which evidence will be included. |
| Optional editing | [Try the built-in sample](https://marick-py.github.io/ClueTape-Desktop/#first-review) | Your first marker in the list. No desktop recording is needed. |

[All demonstrations and transcripts](DEMO.md) · [Assistant guide](CODEX-CLAUDE.md) · [Questions](https://github.com/marick-py/ClueTape-Desktop/discussions)

## Install and start

1. Download the Windows x64 ZIP from [Releases](https://github.com/marick-py/ClueTape-Desktop/releases). Extract the entire folder to its final location. The automatic *Source code* downloads require compilation.
2. Use Windows x64 with Media Foundation, media components and the [Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe). Windows 11 is recommended. The build targets Windows 10 build 19041 or newer. The runtime is bundled and the executable is unsigned.
3. Run **Verify.cmd**. The check lists the number of audio inputs and creates a text handoff plus two clip exports from the bundled synthetic sample. It does not record. Expect `PASS`. See [Testing](TESTING.md) if it fails.
4. Open **Launch.cmd** or **portable/ClueTape.exe**. Run **Add to Start.cmd** once to create a shortcut for the current Windows user. Search for ClueTape in Start. Keep all files together.
5. The RC2–RC4 archives use Italian command names. In RC4 you can use **portable/OrmaLoop.exe** directly. Earlier ReviewKit builds use **portable/ReviewKit.exe**. The feature descriptions below use English names.

Press **F1** for **Start here**, **Shortcuts** and **Share**. For a first review without recording, open the sample, or import `samples/test-pattern.mp4`. The app copies the five-second video into the library. It has a counter and silent AAC audio. Pause at two seconds, press **M**, draw an arrow at the counter and select one second on either side of the marker.

For your own MP4, **Import MP4** makes a local copy. If the preview is a frame or two early, see [adjusting MP4 timing](INTEGRATIONS.md#when-imported-frames-look-early).

## Keyboard-only sample review

In RC5, with the full package extracted, start ClueTape and use the following sequence. The shortcuts in the editor and sharing window are local to those windows.

1. Press **F1**, then **Enter** on **Try sample video**. Wait for the player to load.
2. Press **Ctrl+T** to focus the timeline. From the start, press **Page Up** twice for two seconds. **Page Down** moves back a second. Left and right adjust by 50 ms.
3. Press **Ctrl+M**. A new marker opens with the note ready to type. Write what you saw. Press **Ctrl+E** and type the expected result.
4. Press **Ctrl+Enter** to save and open **Codex and Claude**. Wait for the preview. Use **Ctrl+F** and **F3** to find text if needed.
5. Check the selected page and press **Ctrl+Shift+C** to copy it. In text mode, the first page is the standalone chat message. **Ctrl+C** remains available for a text selection. Press **Esc** to close the handoff.

These shortcuts do not start a recording. Use **Tab** and **Shift+Tab** to move between controls.

## Choose a source

**Windows** lists open, visible windows. Restore a minimized window before selecting it. Search by title with **Ctrl+F**. Choose **Large** or press **Ctrl+L** to enlarge the thumbnails beside the names in either list. Select a row to see a larger preview. Maximize the window to see more sources at once. Refresh the list if needed. ClueTape will not switch to a display if window capture fails.

The time estimate below the video profile uses the destination drive, selected bitrate, optional audio and a 5% allowance for overhead. **More settings → Warn below** sets a reserve from 500 MB to 10 GB. The estimate ends at that reserve. Free space can change and the recording can continue beyond it. A low-space warning on the panel does not take focus.

**More settings → Save setup** remembers the free space warning, the video rate, bitrate, cursor, hardware preference, global shortcuts, thumbnail visibility and size, event detail and initial assistant profile for this Windows user. It never saves a window, search, microphone or audio setting. **Use defaults** changes the controls here. Save again to use them at next launch. If startup settings are unreadable, previews and event logs start off.

**Screens** records an entire monitor, including notifications and other apps. When thumbnails are enabled, display previews refresh about once a second in the foreground. Turn thumbnails off before opening this tab during a screen share. Previews stay in memory and stop before recording. Protected content can appear black.

| Profile | Suggested use | Approximate video size per minute |
| --- | --- | ---: |
| Light · 15 fps | Text and mostly static screens | 30 MB |
| Balanced · 30 fps | Everyday app and website reviews | 75 MB |
| Smooth · 60 fps | Fast transitions and animation | 135 MB |
| Custom | 4–30 Mbit/s at 15, 30 or 60 fps | 30–225 MB |

These estimates exclude audio and auxiliary files. Start with 30 fps and hardware encoding. The driver selects the encoder. Try software encoding if acceleration fails. Actual frame rate depends on the scene and system load. Cursor visibility in the video and mouse event logging are independent settings.

Before you start, **Data and AI** controls the local event log. **Clicks and scroll** is the default. Choose **Markers only** to avoid the event file, **Pointer path at 10 Hz** for gestures, **Frame times only** for callback timing or **Mouse and frame times** for both at full detail. The second list sets the initial assistant profile. **Traces** prepares optional web and terminal collection. For a browser tab without a development integration, follow the [network log instructions](INTEGRATIONS.md#network-requests-without-changing-a-website). [Which profile should I use?](CODEX-CLAUDE.md#before-recording)

## Record and annotate

Microphone and system audio start off. The source picker waits until you enable the microphone to list inputs. To narrate, choose the intended microphone or the Windows default communications input. **PC audio** uses the default playback device at the start. ClueTape keeps the selected devices throughout the recording. If either disconnects, recording stops. Select another device and try again.

The floating panel shows a level for each enabled device when available. **No meter** means Windows did not provide a level. Even a moving microphone bar cannot verify speech quality in the final mix. Record and replay 30 seconds before an important session.

Try a **five-second test** first. It stops about five seconds after the first frame and opens the result in the editor. Windows startup can add about a second. The test is saved in the library.

For a longer recording, start capture, wait for the elapsed timer and confirm the audio source. Drag the floating panel by its top edge if necessary. A static window may produce a short black lead-in. Reproduce the action before marking it. Use Stop and allow the MP4 to close before editing.

The recording panel separates received updates, bytes on disk and saved markers. Windows buffers writes. Seeing a nonempty file does not establish that the video is readable. Stop releases the shortcuts while Windows finishes writing. ClueTape checks the duration and samples near both ends before opening a new recording for review.

After a failed save, reopen the original from the library. **Recover a copy** can keep the complete part of a new fragmented recording in a separate session. Check timing, audio and marker placement. Only earlier markers travel with it. All markers, original media and logs stay in the original folder. Recovery needs free space and at least one complete fragment. Private ranges block this option. Older recordings without fragments may only have saved notes.

**Few video updates** can be normal with a still window. If the overall update rate was low, the report and chat draft also warn the reader to check playback. If movement looks frozen, stop, check playback and try 30 or 15 fps with fewer other programs using the encoder. Try the other hardware setting. A stalled video may be unreadable. You can reopen saved notes from the library even if the video fails. See the [encoder test results](VERIFICATION.md#native-encoder-regression).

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

Global shortcuts are registered only during capture. To leave other apps' key combinations available, turn off **More settings → Global shortcuts**. Click **Save setup** to remember the choice. The recording panel shows only available keys and remains usable with shortcuts disabled. A text note displays its opening time. Use **Ctrl+Enter** to save it or **Esc** to discard it before stopping.

While drawing, the overlay intercepts the drag and keeps a Stop button available. Each live drawing starts an interface marker at tool activation. The app underneath may keep moving. Adjust timing afterward. Drawings appear on PNGs. The original and clips stay unannotated. Windows may show a capture border.

## Review a recording

- Press **M** or use the marker button to add a marker. Choose its row or timeline diamond to seek. Adjust in 50 ms steps and move the marker to the playhead. Time steps do not guarantee frame accuracy.
- Pause at a marker to add an arrow or box. Undo the latest stroke, edit the category and write what happened and what you expected. Set the reported outcome after checking it.
- Clear a marker's inclusion checkbox to keep its card and drawings out of the report. Its pixels and speech can still appear in overlapping clips.
- Add project, build, commit and environment context if useful. Attach a UTF-8 SRT aligned to the full recording and optional [diagnostic traces](INTEGRATIONS.md). Reattach them when reopening a session. RC5 needs manual captions. RC6 also supports local speech after Stop.
- Choose 1–60 seconds on each side. Defaults are eight seconds before and twelve after. Extend the trailing interval for a longer comment. Nearby clips may overlap.
- With traces attached, press **Ctrl+J** to [search events](INTEGRATIONS.md#find-an-event-and-mark-it). Look for a status such as `HTTP 503` or narrow the list to a source. Go to the moment or add a blank marker there.
- Type an optional **Library name** under the video. This label is stored in the local session and excluded from reports. The draft beside it stays local until you check **Include context in export**. On reopening, ClueTape restores the selected marker, playhead and draft with sharing off. Event filters return after you reattach traces. Private intervals clear the draft and filter history.
- Use **Loop ±2 s** or **Ctrl+L** to replay the four seconds around a marker. The loop stays inside the video. Press it again to return to the marker. Pausing or seeking also ends the loop.
- Press **Ctrl+O** on the home screen to open **Library**. Search by label, date (`YYYY-MM-DD`) or folder ID. Filter by source or status. **Load older** adds another 24 sessions to the search. Use **Ctrl+F** to focus any search field and **Esc** to clear it.
- Double-click a session or press **Enter** to resume. **Session folder** opens the selected folder and **Library folder** opens the full archive. A damaged manifest will not hide the rest of the library.
- To open a moved or older folder, choose **Open session…** on the home screen. Select `session.json` beside `recording.mp4` and any `events.jsonl`. Import an existing MP4 if it has no session. The native reader does not import OBS chapters.

## Find the relevant moment

Open the analysis and privacy controls after stopping. These checks run locally on demand.

- **Look back** searches the previous 15 seconds for the latest left click, labeled web click and error. The relevant logs must be available. Seek to an event, inspect the recording, then move or add a marker. Three nearby clicks in two seconds warrant review but cannot prove a freeze.
- **Check response** compares four small video samples around a selected click, 120 ms before it and 150, 500 and 1,200 ms afterward. Nearby requests and errors can provide context. Unrelated motion can trigger a difference, and short changes can be missed. **Add to context** includes the observation only if you choose.
- **Quality check** reports the source, lost events and available space. It checks three small samples for nearly black frames. It can miss brief glitches and flag dark themes, so verify visually.
- **Private ranges** preserve the original and block all media, events, context and SRT in new exports. Only outside markers can leave as text with timestamps, categories, coordinates, notes, expectations and reported results. Read that text. Previous ZIPs, clipboard contents and source files remain unchanged. There is no automatic blurring.
- **Before and after** opens `index.json` from an earlier clips export. Stable identities work even after renumbering in the same session. Across sessions, use exactly the same unique note and category for each step. Compare timing relative to the first shared marker, click and error counts, and maximum labeled HTTP request durations. With a single source of labeled web actions in each step, the comparison reports the first differing action or the largest change between consecutive actions. Counts and durations alone cannot verify a fix. Choose 2,000 characters, 6,000 characters or all changes. Copy only the differences if the recipient already has the baseline.

## Keep the report small

For a complete message or a focused folder, choose **Codex and Claude**. Select an ID or use **Choose…** to pick several. Search or filter by category and check the total before pressing **Use selection**. Start with **Quick → Text only → Copy for chat**. Use **Create folder and ZIP** for a paged index and individual cards. In this window the selected IDs apply to the exported folder too. [See the walkthrough](CODEX-CLAUDE.md).

The editor also has a shorter **AI preview**. Select all markers or one ID in that preview. Choose a review, checklist, ticket, help request or proposed test. These formats change copied text only. Start with the default 2,000-character cap, increase it to 6,000 or 12,000, or disable it. Summaries are generated locally without contacting a model.

| Format | Contents |
| --- | --- |
| Text summary · default | `REVIEW.md` only. No video, audio, raw log or mouse log read |
| Summary + PNG | One annotated image per included marker with a maximum long edge of 1,024 pixels |
| Clips and details | Video clips and an index, with optional audio and events |

The regular editor export includes all checked markers. Selecting a single ID in **AI preview** changes the clipboard only. Both summary formats report omissions. For a coding assistant, begin with [the review prompt](REVIEW-PROMPT.md) and send an extra file only when it answers a specific question.

Choose **Limit** next to the format. The same limit applies in **Analysis and privacy** and **Codex and Claude** during this review. A limit violation stops the export and identifies what to reduce. The clip audio, events and full video boxes start unchecked. Switching to a summary clears them.

| Profile | Characters | PNGs | Total pixels | Video | Diagnostic events |
| --- | ---: | ---: | ---: | ---: | ---: |
| Small | 2,000 | 2 | 2.5 million | 15 s | 50 |
| Medium | 6,000 | 6 | 12.5 million | 60 s | 300 |
| Standard | Regular checks, up to 200 markers | — | — | — | — |

Choosing Small or Medium clears and disables raw events and full video. Returning to Standard leaves them off. Overlapping clip durations count separately. Diagnostics count before grouping. These caps measure neither model tokens nor final ZIP size. Clipboard limits are separate.

## If a recording stops unexpectedly

If the recorder receives no new frames for eight seconds, the panel asks you to check whether the scene is moving. Stop releases input shortcuts and starts flushing marker and event data independently of the MP4. The same applies if the native writer starts closing the file on its own. During a slow save, you can minimize the panel and open the session folder. Wait for Windows to finish if possible. After a minute you can explicitly exit with a warning that the MP4 may be unusable.

Reopen `session.json`. If Windows cannot verify the video, the app offers a text handoff from the saved markers when available. It keeps original times and exclusions. No video, click log or trace is shared through recovery. Keep the original folder intact.

## Share, store and upgrade

Each export creates a new `Export-…` folder in the session. Review individual files and `review.zip` before sending anything. Including the entire original requires a separate explicit confirmation. With audio excluded or any marker unchecked, the full original cannot be included.

A new installation uses the Windows Videos folder under `ClueTape` with a fallback to `%LOCALAPPDATA%\ClueTape\Sessions`. The app first looks for the library used by ReviewKit, then OrmaLoop. Existing folders are never merged or moved. Use **Open session** for a recording in another location. Files are unencrypted and remain until you delete them. Cloud synchronization of the containing folder also applies to recordings. Allow room for the original, individual exports and ZIPs.

Close older editors before updating. Keep your recordings separate from the program folder. If moving the app, remove only the old personal Start shortcut before creating a new one. Sessions stay on schema 1 until a private interval requires schema 2. Removing the last rule returns to schema 1 without reselecting previously excluded markers. See [Format](FORMAT.md).

## Build from source

See [Contributing](../CONTRIBUTING.md) for prerequisites. The .NET 10 SDK needs NuGet access on the initial restore. ScreenRecorderLib is pinned to 6.6.0. Repeat the [native encoder tests](TESTING.md#encoder-tests-without-screen-capture) and a live window test before changing this dependency.

```powershell
dotnet restore ClueTape.slnx --locked-mode
dotnet build ClueTape.slnx -c Release --no-restore -warnaserror
dotnet run --project tests/ClueTape.Tests -c Release --no-build
.\tools\Build.ps1 -Publish -Smoke
```

For optional media checks add `-FFmpeg "C:\Tools\ffmpeg.exe"` with ffprobe alongside it. Use the newly built executable in `artifacts\win-x64`. The launch script in a downloaded package still runs its bundled copy.

[Architecture](ARCHITECTURE.md) · [Testing](TESTING.md) · [Verification](VERIFICATION.md) · [Dependencies](../licenses/README.md)
