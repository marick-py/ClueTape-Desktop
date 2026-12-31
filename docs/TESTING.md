# Windows test plan

## RC7 cases

- The portable suite covers leases, moved libraries, pending operations, late completions, edits, conservative privacy bounds, digest mismatch, unsupported evidence, archive parity, UTF-8 limits, synthetic trace priority and byte/time eviction.
- Run `dotnet run --project tests/ClueTape.WindowsTests -c Release -- --offline` to exercise the WPF case card, photo rendering, mentions, delivery preview, preview invalidation and a real two-PNG ZIP without opening any window.
- Run the same command with `--case-source` on a Windows machine with a supported local encoder. It uses a generated 320 × 192 image, a 180 × 120 crop, a software video stream, overlapping saves, an imported clip and a generated silent WAV. No screen, speaker or microphone input is requested.
- For interactive qualification, use an authorized test window. Check a covered window, a screen with the card excluded, redraw after changing display scale, source closure, conflicts, shortcuts after End, low space, interrupted saves, native microphone selection and PC audio separately. Verify a 30-minute session against decoded timestamps and matched RC6 measurements. Record required consent and skipped checks without claiming a pass.

[Recorded results](VERIFICATION.md) · [Test summary](results.txt) · [Data format](FORMAT.md)

Use a synthetic test window and the included pattern video. Keep private recordings outside the repository. Record the build, Windows version, display scale, source size, driver, profile and audio choices for each run. Report skipped checks separately.

## RC6 speech and Smart Review validation

Run the portable suite first. It includes a 30-minute logical timeline, overlapping owners, unknown token boundaries, privacy rules, word masks, restoration, selected evidence and a folder/ZIP comparison. No speech runtime, account or audio device is needed for those checks.

Use the Windows test executable for optional integration tests. Point it only at synthetic fixtures. `--install-voice` downloads and verifies the pinned CPU runtime and model into a new test folder, outside the user's speech installation. This is the only network step. Use `--voice <synthetic.mp4> <kit-folder> <expected-word>` with a fragmented video, a nonuniform frame timeline and a spoken phrase. It checks the input digest across cancellation, missing files and transcription, reopens saved phrases and prepares an annotated Smart ZIP. Inspect the selected words and actual media. `--frame-table <fragmented.mp4>` writes sorted presentation times in milliseconds for comparison with video packet PTS from ffprobe.

For the desktop flow, verify that audio starts off. Cancel setup and confirm that recording has not begun. Test the separate speech and handoff switches, privacy changes, reopening and ZIP inspection. Require consent before audio device tests. A synthetic transcript is not evidence that a microphone works.

## Check the downloaded package

Extract the entire Windows ZIP and run **Verify.cmd** in an English package. From any extracted ClueTape package with the bundled sample you can run the same check in PowerShell.

```powershell
$sample = (Resolve-Path .\samples\test-pattern.mp4).Path
$out = Join-Path $env:TEMP ('ClueTape-' + [guid]::NewGuid().ToString('N'))
$arguments = '--check "' + $sample + '" "' + $out + '"'
$process = Start-Process .\portable\ClueTape.exe -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
Get-Content (Join-Path $out 'check.txt')
$process.ExitCode
```

Expect exit code 0 and a final `PASS`. The test loads native components, enumerates inputs without starting audio streams and creates a text-only handoff and two temporary clip exports. Verify a two-second clip with audio, one without, and an annotated PNG. Inspect the error category and HRESULT for a failure. Never test a missing DLL by altering an installed application. Use a disposable copy.

## Build and repeat

Use Windows x64, the .NET 10 SDK, PowerShell 7.3 or later and Node.js. Install VC++ x64 and Media Foundation components. Build and verify the freshly published copy.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\tests\Terminal.ps1
node integrations/web/test.mjs
```

Publishing also runs the non-interactive layout and checkpoint tests. The build script includes the web test when Node.js is available. The final command runs it in isolation. For optional FFmpeg checks, supply `-FFmpeg "C:\Tools\ffmpeg.exe"` with ffprobe alongside it. Use `node tests/Browser.mjs "C:\Program Files\Google\Chrome\Application\chrome.exe"` for a local development page in an isolated browser profile.

## Windows automation

Use these checks for synthetic data without visible windows, input hooks or recording devices. The first loads the WPF theme and lays out the handoff window at two sizes. The second simulates a recorder that never completes. The last reads and trims the bundled file without playing it.

```powershell
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --offline
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --checkpoint
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --inspect samples/test-pattern.mp4 5000
```

Additional isolated checks use an inactive Windows desktop for the WPF windows. No desktop switch is requested. The tests fail if Windows cannot isolate the editor. They verify the editor commands, timing, note focus path, generated text and sharing choices using synthetic data and a test clipboard destination. Physical keyboard, screen reader and system clipboard checks remain separate. The image test compares three pairs of exports of the same four markers.

```powershell
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --isolated-editor
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --isolated-review
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --reuse
```

### Encoder tests without screen capture

These tests use the same recorder and stop path with a PNG from the bundled video. There are no window sources, audio streams or input hooks. Run one encoder at a time. The first two runs last 75 seconds with hardware requested or disabled. The last lasts ten minutes followed by three five-second restarts in the same process. They check duration, callbacks, markers, absence of audio and the mean color difference across the whole image near both ends. An additional check decodes every frame with ffprobe and compares the count with duration and target rate. Use the root folder printed by each completed run.

```powershell
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --file-hardware
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --file-software
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --file-long
.\tools\CheckTiming.ps1 -Folder ".\artifacts\windows-REPLACE" -Still
```

Record whether other encoders were running, CPU affinity, priority and the stop time. A file with repeated frames may decode at the requested rate even when the recorder sends few updates. A still cannot verify motion, Windows Graphics Capture, cursor visibility or live audio.

### Recovery and review

The file-only audio test also cuts an MP4 inside a data block and verifies the recovered timeline, both flash and audio events and the original files. Use `--recover partial.mp4 expectedMs` only with a synthetic fixture between one and eleven seconds long. Test with and without audio. Check that the library only publishes the recovered copy after read-back. The new fragmented files may omit the declared frame count. Check decoded frames against target rate and duration even when that count is absent.

On a synthetic session, seek away from a selected marker, save a draft and reopen. Check both the marker and playhead, sharing off, filters after reattaching test traces, loop boundaries at the first and last marker, and pause. Compare both previews of a first-box follow-up against the two saved PNGs. Open Preview ZIP, compare each entry against the archive and check that masking, missing evidence and scope changes are accurately described.

### Interactive window checks

Run the following switches separately from an interactive Windows desktop. Most capture checks display synthetic windows. The large-window tests can occupy the screen. Schedule those runs when they will not interrupt work.

```powershell
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --editor
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --preview
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --workflow
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --capture
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --probe
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --matrix
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --light
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --steady
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --steady-software
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --motion
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --economy
dotnet run --project tests/ClueTape.WindowsTests -c Release -- --long
```

| Switch | Coverage |
| --- | --- |
| `--editor` | Startup, audio selection, input filtering, simulated mouse packets, playback, seeking, markers, persistence, native exports and privacy |
| `--preview` | Synthetic picker and editor renderings in artifacts, including search, visible thumbnails and export limits |
| `--workflow` | Immediate stop, panel controls, test hotkeys, stopping while drawing, minimize, resize, source closure and letterboxing |
| `--capture` | Thirty-second software capture with four reference corners, clips, events and cancellation during rendering |
| `--probe` | Short checks at 30 and 60 fps |
| `--matrix` | Four 60-second 2560×1440 captures using software and hardware encoding |
| `--light` | Six seconds at 15 fps, hardware requested |
| `--steady`, `--steady-software` | 75 seconds with a counter that changes once per second, hardware requested then disabled |
| `--motion` | 75 seconds with frequent counter changes, hardware requested |
| `--economy` | Three 30-second runs with frame times, clicks or markers. Compare log sizes, CPU, peak memory and losses |
| `--long` | Ten minutes at 30 fps with intermittent activity and three short restarts |

The synthetic tests cannot establish how a real microphone sounds, how a physical pointing device behaves or how a mixed-DPI desktop renders. See [measurements](VERIFICATION.md) before comparing versions.

For a small synthetic window on a separate display, put `--secondary` before `--steady`, `--steady-software`, `--motion`, `--capture`, `--light`, `--economy`, `--long` or `--picker`. The picker checks the live list with three synthetic sources at both thumbnail sizes. This path requires a second display, uses a nonactivating test window and skips real user input. The test process fails if native completion takes more than 30 seconds after Stop. Keep the failed session for diagnosis. Check the first and last transitions with `tools/CheckTiming.ps1`.

## File-based audio timing

With FFmpeg and ffprobe on PATH, run `.\tests\AudioTiming.ps1` after a Release build. The script generates an eight-second synthetic video with paired light and audio pulses at 2 and 6 s. It exports a six-second native clip starting at 1.230 s with and without audio. It measures the two transitions in each output, checks for a missing or unexpected audio track and fails on offsets over 100 ms. There is no playback or device access. The second part generates a moving white bar in a 30 fps MP4 with reordered frames. It runs the optional timing adjustment, compares hashes of both compressed streams and checks the position of the bar in ten Windows thumbnails through 4,999 ms. Live input still needs a separate authorized test.

## Assistant handoff regression

- Test the library with 27 synthetic sessions, including an incomplete file, a private range and an unreadable manifest. Verify the page boundary, active filters, local naming and absence of the library label in exported materials.
- Use 160 markers and 20,000 events. The test places a known HTTP 500 near the final included marker, adds a duplicate, a large number of warnings and an excluded marker. Record UTF-8 bytes before the first error, opening page size and preparation time. Test all three limits with multibyte notes.
- Test click and request timestamps in the same millisecond. Verify the action stays in the context without an ordering claim. Compare labeled action sequences and skip ambiguous tracks.
- Check **Copy for chat** without attachments, page search, hidden phrases, one ID only, cropped images, silent clips, exact PNG reuse, cancellation and the path-free chat prompt. Keep real clipboard contents unchanged during automation.
- Save a complete text baseline. Change and renumber markers. Verify only changed and new cards are sent. Repeat with private ranges, masked text, a different session and no visible change.
- With all log profiles, simulate 8,000 moves, a button press and release and a scroll. Expect 8,003 mouse entries in full mode, 13 in sampled mode, 3 in clicks mode and none for the two non-mouse modes. Markers only must create no event file.
- Import a synthetic HAR with mixed time zones, one missing status and private sentinel strings in the URL, headers, response body and filename. Confirm only relative times, durations and statuses reach event data. Check malformed rows and local times without an offset are rejected.
- For a larger log, write one million compact CRLF rows with `ms` from 0 to 999,999. Use `{"ms":0,"event":"leftDown","cursor":{"x":0.24,"y":0.5}}`, replacing the event with `move` except every thousandth row. Set duration to 1,000,000 ms and a marker at 999,500 ms. Warm up once, then compare three Release calls to `ReviewTools.Earlier` with `Stopwatch` and `GC.GetAllocatedBytesForCurrentThread`. Expect 15 recent clicks and the last at 999,000 ms. With 8 s before and 12 s after, `ClickMap` should report 8 clicks.
- With 20,000 sample events, verify that the list creates only visible rows and finds the final HTTP 503. Check the source, near-time and severity filters. Verify that Go to event seeks without editing, New marker inserts a blank marker and removing the traces disables Ctrl+J.
- Match traces to an imported MP4. Confirm attachment stays blocked until every source has an explicit anchor. Reset one anchor and check again. For a live, legacy or interrupted terminal trace, show unconfirmed counts.
- Simulate an interrupted capture with markers after the end of the readable video. Verify that recovery leaves original marker times and exclusions intact, without rendering, loading a baseline or reading attached evidence.

## Editor without capture

1. Open a copy of the bundled MP4. Seek to 2 s. Make a note with two lines and non-ASCII characters, adjust its category, and add an arrow and rectangle.
2. Undo the last stroke and move the marker 50 ms. Reopen the session and confirm that the time, category, note and remaining shape persist. Test a narrow window and keyboard focus.
3. Attach the sample SRT and add fictional context. Include overlapping markers, one at the end and one excluded. Export with and without audio. Check the index, clip duration, local timestamps, PNGs, captions and absence of excluded notes.
4. Check text-only export with a renderer that would fail if called and an unavailable mouse log. Compare a one-ID clipboard selection with all checked markers in the ZIP.
5. Protect a time interval. Verify that media, context, traces, raw logs, captions and markers inside it cannot enter a fresh export. Reopen, try a stale export plan, then remove the rule. Excluded markers must stay deselected.
6. Compare an older index after marker renumbering. Across sessions, test unique notes, ambiguous notes and a missing marker. Check export limits independently by characters, PNGs, pixel count, duration and diagnostic count.

## Live checks

- Choose a synthetic window, verify thumbnails, toggle preview off, search by title and switch source groups. An unavailable target must never trigger capture of another window or display.
- Make a five-second test with audio off. Record a 30-second sample with visible reference changes near both ends. Mark both changes and compare offsets against the decoded video. Report start and end separately.
- Exercise every [shortcut](GUIDE.md), move the floating panel and stop while drawing. Verify the overlay receives the drag and the original stays clean. Test a second application occupying a shortcut.
- Turn off global shortcuts, save the setup and reopen the app. Check the panel without key hints. With shortcuts on, verify available key hints against the registered commands. Check that Cancel discards a pending note and Ctrl+Enter saves with the original opening time.
- On permitted hardware, test physical clicks, wheel, dragging, side buttons, focus changes and mixed-DPI monitors at 100% and 150%. Check arrow coordinates after resizing and moving across displays. Record any clipping and focus loss.
- After consent, select the microphone explicitly. Say a number while changing a visible counter at the beginning, middle and end. Listen to the recording and exported clip. Test PC audio only with separate consent. Check both endpoint meters, then verify the speech in the saved mix by ear.
- Compare 15, 30 and 60 fps where supported. Record CPU, memory, callback counts and gaps, decoded frame count, internal event losses, export time and output size. Record the actual capture dimensions.
- Attach [optional test traces](INTEGRATIONS.md) from the same clock. Check click labels, console severity, fetch 503, XHR 204, a synthetic terminal warning and a terminal error. Confirm timing, removal, counts and exclusion of raw text and URLs.
- Check immediate stop, repeated starts, minimizing, source closure, cancellation mid-export, a full output path and missing media in disposable sessions. Preserve the source and every prior successful export.

## Troubleshooting

| Symptom | First checks |
| --- | --- |
| Native library or startup failure | Extract all files. Check x64 architecture, VC++ runtime and Windows media components |
| Black or static capture | Confirm visibility, protected content and source support. Try a moving test window |
| Silent preview | Check track presence and selected input. Listen to the actual clip |
| Valid video but failed export | Retry on the sample and compare native and optional FFmpeg renderers. Record the error category |
| Waiting for the first frame | Check Windows Graphics Capture availability and whether the target is producing frames |
| Slow finalization | Allow the muxer to finish writing the MP4 index. Record duration and storage conditions |
| Shortcut unavailable | Check the panel warning and use the equivalent button. Some layouts map AltGr to Ctrl+Alt |

Share only sanitized measurements, relevant steps and a minimal synthetic example.
