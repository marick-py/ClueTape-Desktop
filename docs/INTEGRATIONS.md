# Optional integrations

[Guide](GUIDE.md) · [Session and export format](FORMAT.md)

## Development websites

Use `integrations/web/reviewkit.mjs` only in a development page you control. Importing it alone installs no listeners. The module name and trace identifiers are kept for compatibility with earlier releases.

```js
if (import.meta.env.DEV) {
  const { startReview } = await import('./reviewkit.mjs')
  window.reviewkit = startReview({ consoleLevels: true, network: true })
}
```

Use fixed labels that contain no user data.

```html
<button data-review="OpenConversation">Open</button>
```

You can also annotate routes and request timing explicitly. In this example your own `loadConversation` function returns a Response.

```js
window.reviewkit?.route('Conversation')
const done = window.reviewkit?.request('GetConversation')
try {
  const response = await loadConversation()
  done?.(response.status)
} finally {
  done?.()
}
window.reviewkit?.mark('ConversationRendered')
```

1. Start recording the appropriate test window. Use the same PC and browser tab.
2. Reproduce the problem and add a marker in OrmaLoop.
3. Before leaving or refreshing the page, call `window.reviewkit.download()` in the development console. This stops collection and saves `reviewkit-web.json`. Use `stop()` to get the object without a download. Start a fresh instance for another test.
4. Attach the trace during review. Select an event to inspect the corresponding video time. Reattach the trace when reopening a session.

The module observes labeled clicks, errors and rejected promises without message text, and [long animation frames](https://developer.chrome.com/docs/web-platform/long-animation-frames) where supported. The default `startReview()` leaves HTTP timing manual through `request`. These options work independently.

- `consoleLevels` records the time and level of error, warn, log, info and debug calls. The last three are grouped. The original methods still receive their arguments. Calling `stop()` restores them and releases observers. Previously logged messages, other tabs and browser-internal messages are outside the capture.
- `network` observes completed fetch and XHR requests through [Resource Timing](https://www.w3.org/TR/resource-timing/). It records type, start, duration and status when the browser exposes it. Opaque or blocked requests may lack data. Manual and automatic events may describe the same request.

Automatic collection excludes DOM contents, URLs, headers, payloads and console text. Labels start with a letter and accept up to 63 further ASCII letters, digits, periods, hyphens or underscores. A personal identifier could still match this pattern. Use static labels.

RC4 caps collection at 20,000 events. The trace reports losses in `dropped`. Refreshing the page discards unsaved data. Browser time uses `performance.timeOrigin + performance.now()`. Desktop time uses the first callback's UTC origin adjusted for estimated startup delay. Clock changes, sleep and capture latency affect alignment. Long-frame detection cannot identify every dropped frame at 60 Hz.

## Terminal output

In PowerShell 7.3 or later, use a command that emits lines of text. For English packages the script is `tools/Trace-Terminal.ps1`. In legacy packages use the terminal script bundled in the tools directory.

```powershell
'info test', 'warning test', 'error test' | .\tools\Trace-Terminal.ps1
node server.js 2>&1 | .\tools\Trace-Terminal.ps1
```

The pipeline forwards output to the terminal and creates a new JSONL file in the working directory. Use `-Path` to choose an unused filename. It stores receipt time and an approximate category per line. Words such as error, failed, fatal and warning are heuristics. Buffering can delay events. RC4 limits the trace to 20,000 events and reports overflow on close. Avoid binary output or interactive programs requiring a direct terminal.

GUI applications may expose no standard output. OrmaLoop does not attach to unrelated processes or read existing terminal history. If the application writes a test log you selected, you can follow it explicitly.

```powershell
Get-Content -LiteralPath .\app.log -Tail 0 -Wait | .\tools\Trace-Terminal.ps1
```

Stop the pipeline with Ctrl+C before attaching the file. Keep private terminal text outside the recorded area.

## Attach traces

For automatic alignment, record on the same PC while collecting events. Select up to six web JSON or terminal JSONL files together using Ctrl+click. RC4 accepts up to 8 MB per file and 20,000 matching events in total. Each file must overlap the recording. An imported MP4 alone lacks the original clock reference. Timing suggests correlation, not causation. Inspect the event list and remove traces you do not want in the report.

## Android through scrcpy

- With a device already authorized in your normal ADB environment, run `.\tools\Android.ps1`. Install scrcpy on PATH first. Use `-Serial` to distinguish devices.
- Select the **OrmaLoop Android** window. The helper enables touch indicators and disables phone audio. Narration uses the PC microphone if deliberately enabled.
- Optional `-DeviceVideo` writes an additional device video in the recording library. This can help distinguish mirroring stutter. A pre-existing scrcpy window also works.
- For rendering performance inside the Android application consider a separate [Perfetto FrameTimeline](https://perfetto.dev/docs/data-sources/frametimeline) capture.

[scrcpy recording](https://github.com/Genymobile/scrcpy/blob/master/doc/recording.md) · [Touch indicators](https://github.com/Genymobile/scrcpy/blob/master/doc/device.md)

## Optional FFmpeg renderer

Windows provides the default media engine. To use a trusted installation of FFmpeg with libx264, launch the application in the same PowerShell session.

```powershell
$env:ORMALOOP_FFMPEG = (Get-Command ffmpeg.exe -ErrorAction Stop).Source
.\portable\OrmaLoop.exe
```

Select FFmpeg in the editor. OrmaLoop requires an absolute path and downloads no executable. This setting applies to the current shell and its child processes.
