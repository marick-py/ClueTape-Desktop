# Optional integrations

[Guide](GUIDE.md) · [Session and export format](FORMAT.md)

**Choose the evidence you need.** For a website you control, [watch the development module](https://marick-py.github.io/ClueTape-Desktop/#web). For another site you have permission to test, use the HAR instructions below. If a program produces text output, [watch the terminal walkthrough](https://marick-py.github.io/ClueTape-Desktop/#terminal). Review files before attaching them.

## Network requests without changing a website

Use **Data and AI → Traces → Browser network log** when you can test the site but cannot change its code. A HAR file is an HTTP Archive. Treat even a sanitized copy as private. It can contain URLs, query strings, response bodies and form data.

1. Open the **Network** panel in [Chrome DevTools](https://developer.chrome.com/docs/devtools/network/reference/#save-as-har) or [Edge DevTools](https://learn.microsoft.com/microsoft-edge/devtools/network/reference). Undock DevTools and record only the browser window. Clear the request list.
2. Reproduce the issue and mark it. Wait for the request to finish and stop the recording. Export **HAR (sanitized)** from the Network panel. If the file exceeds 8 MiB or 20,000 requests, repeat just the relevant step.
3. Select **Attach traces** in ClueTape and choose the local `.har` file. Check the [alignment](#attach-traces). Use one network source per request to avoid duplicate counts. You can still add a terminal trace or an instrumented page with automatic network collection turned off.
4. Review the markers and export only the evidence needed. Never attach the original HAR to a report.

Only request start, duration and HTTP status from the [HAR entry](https://github.com/ahmadnassri/har-spec/blob/master/versions/1.2.md#entries) become events. Unknown status and coverage remain uncertain. Request identity, headers, payloads, response text and absolute timestamps stay out of the report. To capture console levels and named actions, use the development module below.

## Development websites

From **Data and AI → Traces**, choose a development website, a terminal command or a log file. The helper prepares code for you to review. It does not execute the command, run JavaScript or connect to a browser. Choose 500, 2,000 or 20,000 events. The generated examples start at 2,000.

Use `integrations/web/cluetape.mjs` only in a development page you control. Importing it alone installs no listeners. Update imports of `reviewkit.mjs` to `cluetape.mjs`. Previous trace files still work.

```js
if (import.meta.env.DEV) {
  const { startReview } = await import('./cluetape.mjs')
  window.clueTape?.stop?.()
  window.clueTape = startReview({ detail: 'focus', limit: 2000, consoleLevels: true, network: true })
}
```

Use fixed labels that contain no user data.

```html
<button data-review="OpenConversation">Open</button>
```

You can also annotate routes and request timing explicitly. In this example your own `loadConversation` function returns a Response.

```js
window.clueTape?.route('Conversation')
const done = window.clueTape?.request('GetConversation')
try {
  const response = await loadConversation()
  done?.(response.status)
} finally {
  done?.()
}
window.clueTape?.mark('ConversationRendered')
```

1. Start recording the appropriate test window. Use the same PC and browser tab.
2. Reproduce the problem and add a marker in ClueTape.
3. Before leaving or refreshing the page, call `window.clueTape.download()` in the development console. This stops collection and saves `cluetape-web.json`. Use `stop()` to get the object without a download. Start a fresh instance for another test.
4. Attach the trace during review. Select an event to inspect the corresponding video time. Reattach the trace when reopening a session.

| JavaScript detail | Events retained |
| --- | --- |
| `errors` | JS errors, rejections, console errors if enabled and HTTP statuses of 400 or higher |
| `focus` | Errors plus labeled clicks, marks, routes, long frames, warnings and requests lasting at least 800 ms |
| `all` | All supported observations from the selected channels |

The module observes labeled clicks, errors and rejected promises without message text, and [long animation frames](https://developer.chrome.com/docs/web-platform/long-animation-frames) where supported. The default `startReview()` leaves HTTP timing manual through `request`. These options work independently.

- `consoleLevels` records the time and level of error, warn, log, info and debug calls. The last three are grouped. The original methods still receive their arguments. Calling `stop()` restores them and releases observers. Previously logged messages, other tabs and browser-internal messages are outside the capture.
- `network` observes completed fetch and XHR requests through [Resource Timing](https://www.w3.org/TR/resource-timing/). It records type, start, duration and status when the browser exposes it. Opaque or blocked requests may lack data. Manual and automatic events may describe the same request.

Automatic collection excludes DOM contents, URLs, headers, payloads and console text. Labels start with a letter and accept up to 63 further ASCII letters, digits, periods, hyphens or underscores. A personal identifier could still match this pattern. Use static labels.

The module accepts `limit` from 1 through 20,000. The API defaults to `all` and 20,000. At capacity, incoming errors can replace ordinary events. If every slot already contains an error, a new HTTP 5xx can replace a lower-priority error. Once every slot holds a 5xx, further events are counted as dropped. `dropped` records overflow, including replacements. `filtered` counts observations skipped by the active filter. Disabled listeners cannot contribute to those counts. Refreshing the page discards unsaved data. Browser time uses `performance.timeOrigin + performance.now()`. Desktop time uses the first callback's UTC origin adjusted for estimated startup delay. Clock changes, sleep and capture latency affect alignment. Long-frame detection cannot identify every dropped frame at 60 Hz.

## Terminal output

In PowerShell 7.3 or later, use a command that emits lines of text. For English packages the script is `tools/Trace-Terminal.ps1`. In legacy packages use the terminal script bundled in the tools directory.

```powershell
'info test', 'warning test', 'error test' | .\tools\Trace-Terminal.ps1
node server.js 2>&1 | .\tools\Trace-Terminal.ps1 -Level Warnings -Limit 2000
```

The pipeline forwards output to the terminal and creates a new JSONL file in the working directory. Use `-Path` to choose an unused filename. It stores receipt time and an approximate category per line. Words such as error, failed, fatal and warning are heuristics. Buffering can delay events. Choose `-Level Errors`, `Warnings` (includes errors) or `All` (default). `-Limit` accepts 1 through 20,000 and defaults to 20,000. New files are named `cluetape-terminal-….jsonl`. Once full, a later error can replace a lower-priority entry from the first sixteen lines. Attachment restores timestamp order. A final summary reports filtered and omitted events. A missing summary indicates an older, still open or interrupted trace. Avoid binary output or interactive programs requiring a direct terminal.

GUI applications may expose no standard output. ClueTape does not attach to unrelated processes or read existing terminal history. If the application writes a test log you selected, you can follow it explicitly.

```powershell
Get-Content -LiteralPath .\app.log -Tail 0 -Wait | .\tools\Trace-Terminal.ps1
```

Stop the pipeline with Ctrl+C before attaching the file. Keep private terminal text outside the recorded area.

## Attach traces

1. In the editor, seek to a recognizable event and choose **Attach traces**. Select up to six web JSON, HAR or terminal JSONL files together with Ctrl+click. Files must be 8 MiB or smaller. Up to 20,000 matching events can be attached in total.
2. For a recording and trace made on the same PC, try an offset of zero. With different clocks, choose **Find reference** for each source. Search by time, status or label, select the event and choose **Match to playhead**. Positive offsets move events later. Optionally enter the estimated uncertainty in milliseconds. Blank means unknown.
3. **Imported MP4 files** have no reliable recording clock. Match a reference event for every trace. The app uses elapsed time from the first event in each file. Reset removes the reference. The reference does not have to be the first event.
4. Check the per-source summary, overlap and clock adjustment before attaching. Each source must overlap the video. The editor keeps in-range events for this review. Choose **Events** (Ctrl+J) to search the aligned list, or remove traces and attach a revised set. A single time match cannot measure drift.
5. In **Codex and Claude**, choose the diagnostic detail separately. The handoff can include source codes, counts and uncertainty without exposing local paths or the raw trace. Approximate timing can guide an investigation. It cannot prove a cause.

### Find an event and mark it

Open **Events** in the editor. The first selection is the event closest to the playhead. Search by code, time or label with Ctrl+F. Filter by source, errors, warnings, HTTP requests, slow requests (at least 800 ms) or named actions. **Within 5 s** keeps events five seconds on either side of the current position. Use **Go to event** or double-click to review the video. **New marker** starts a blank note at that time. The marker contains no copied trace text.

These filters apply to browsing only. The original trace selection stays intact. The assistant handoff has separate diagnostic and scope controls.

A terminal on an authorized backend can produce its own compatible trace. Transfer the trace yourself and align it to a visible reference. ClueTape does not open a remote connection.

## Android through scrcpy

- With a device already authorized in your normal ADB environment, run `.\tools\Android.ps1`. Install scrcpy on PATH first. Use `-Serial` to distinguish devices.
- Select the **ClueTape Android** window. The helper enables touch indicators and disables phone audio. Narration uses the PC microphone if deliberately enabled.
- Optional `-DeviceVideo` writes an additional device video in the recording library. This can help distinguish mirroring stutter. A pre-existing scrcpy window also works.
- For rendering performance inside the Android application consider a separate [Perfetto FrameTimeline](https://perfetto.dev/docs/data-sources/frametimeline) capture.

[scrcpy recording](https://github.com/Genymobile/scrcpy/blob/master/doc/recording.md) · [Touch indicators](https://github.com/Genymobile/scrcpy/blob/master/doc/device.md)

## Optional FFmpeg renderer

Windows provides the default media engine. To use a trusted installation of FFmpeg with libx264, launch the application in the same PowerShell session.

```powershell
$env:CLUETAPE_FFMPEG = (Get-Command ffmpeg.exe -ErrorAction Stop).Source
.\portable\ClueTape.exe
```

Select FFmpeg in the editor. ClueTape requires an absolute path and downloads no executable. This setting applies to the current shell and its child processes. If `CLUETAPE_FFMPEG` is absent, ClueTape reads `ORMALOOP_FFMPEG` and then `REVIEWKIT_FFMPEG` for compatibility.

### When imported frames look early

An MP4 with reordered frames may show a still image slightly earlier than the requested time in Windows. Check a visible clock or a known transition. With FFmpeg configured, select **More settings → Adjust next MP4 import**, then **Import MP4**. This option applies to one manual import. It is never stored in startup settings.

This creates a separate library copy using [stream copy](https://ffmpeg.org/ffmpeg.html#Streamcopy) and [signed composition offsets](https://ffmpeg.org/ffmpeg-formats.html#mov_002fmp4_002f3gp). The original file stays intact. The operation requests all streams and can fail if a track is incompatible. Import normally in that case. Recheck a known moment before matching traces. The adjustment does not correct a drifting clock or repair damaged video.
