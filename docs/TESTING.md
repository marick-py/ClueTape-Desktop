# Windows test plan

[Recorded results](VERIFICATION.md) · [Test summary](results.txt) · [Data format](FORMAT.md)

Use a synthetic test window and the included pattern video. Keep private recordings outside the repository. Record the build, Windows version, display scale, source size, driver, profile and audio choices for each run. Report skipped checks separately.

## Check the downloaded package

Extract the entire Windows ZIP and run **Verify.cmd** in an English package. From any extracted OrmaLoop package with the bundled sample you can run the same check in PowerShell.

```powershell
$sample = (Resolve-Path .\samples\test-pattern.mp4).Path
$out = Join-Path $env:TEMP ('OrmaLoop-' + [guid]::NewGuid().ToString('N'))
$arguments = '--check "' + $sample + '" "' + $out + '"'
$process = Start-Process .\portable\OrmaLoop.exe -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
Get-Content (Join-Path $out 'check.txt')
$process.ExitCode
```

Expect exit code 0 and a final `PASS`. The test loads native components, enumerates inputs without starting audio streams and creates two temporary exports. Verify a two-second clip with audio, one without, and an annotated PNG. Inspect the error category and HRESULT for a failure. Never test a missing DLL by altering an installed application. Use a disposable copy.

## Build and repeat

Use Windows x64, the .NET 10 SDK, PowerShell 7.3 or later and Node.js. Install VC++ x64 and Media Foundation components. Build and verify the freshly published copy.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\tests\Terminal.ps1
node integrations/web/test.mjs
```

The build script includes the web test when Node.js is available. The final command runs it in isolation. For optional FFmpeg checks, supply `-FFmpeg "C:\Tools\ffmpeg.exe"` with ffprobe alongside it. Use `node tests/Browser.mjs "C:\Program Files\Google\Chrome\Application\chrome.exe"` for a local development page in an isolated browser profile.

## Windows automation

Run the switches separately from an interactive Windows desktop. Most capture checks display synthetic windows. The large-window tests can occupy the screen. Schedule those runs when they will not interrupt work.

```powershell
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --editor
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --preview
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --workflow
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --capture
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --probe
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --matrix
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --long
```

| Switch | Coverage |
| --- | --- |
| `--editor` | Startup, audio selection, input filtering, simulated mouse packets, playback, seeking, markers, persistence, native exports and privacy |
| `--preview` | Synthetic picker and editor renderings in artifacts, including search, visible thumbnails and export limits |
| `--workflow` | Immediate stop, panel controls, test hotkeys, stopping while drawing, minimize, resize, source closure and letterboxing |
| `--capture` | Thirty-second software capture with four reference corners, clips, events and cancellation during rendering |
| `--probe` | Short checks at 30 and 60 fps |
| `--matrix` | Four 60-second 2560×1440 captures using software and hardware encoding |
| `--long` | Ten minutes at 30 fps with intermittent activity and three short restarts |

The synthetic tests cannot establish how a real microphone sounds, how a physical pointing device behaves or how a mixed-DPI desktop renders. See [measurements](VERIFICATION.md) before comparing versions.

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
- On permitted hardware, test physical clicks, wheel, dragging, side buttons, focus changes and mixed-DPI monitors at 100% and 150%. Check arrow coordinates after resizing and moving across displays. Record any clipping and focus loss.
- After consent, select the microphone explicitly. Say a number while changing a visible counter at the beginning, middle and end. Listen to the recording and exported clip. Test PC audio only with separate consent. A moving mix meter alone cannot prove voice quality.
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
