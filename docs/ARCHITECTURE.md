# Architecture

[Home](../README.md) · [Session format](FORMAT.md) · [Verification](VERIFICATION.md)

## Boundaries

| Component | Responsibility | Main check |
| --- | --- | --- |
| OrmaLoop.Core | Session model, markers, time windows, events, subtitles, diagnostics and export | .NET 10 console tests |
| OrmaLoop.Desktop | WPF lifecycle, P/Invoke, Windows sources, overlays and native media | Windows x64 build and smoke test |
| integrations/web | Opt-in events from a development page | Node.js and browser tests |
| tools/Android.ps1 | Launch scrcpy with an identifiable window title | Authorized PC and phone |

The default path runs locally without Python, OBS, Node.js, FFmpeg or paid APIs. The app does not run agents or manage their credentials.

## Source selection

Only visible rows need [DWM thumbnails](https://learn.microsoft.com/windows/win32/dwm/thumbnail-ovw). The compositor positions previews in physical pixels in the list and the larger preview. The displays tab uses StretchBlt to downsample a monitor into memory. Periodic display refresh requires foreground focus. A failed window preview must never fall back to the desktop. Previews stop when the window is hidden or recording begins. Protected surfaces can appear black.

Summary generation, grouping and image selection happen after capture. Optional traces are correlated with UTC during review. Text mode skips mouse log reads and transcoding. Visual summaries use only the PNG generation path.

## Recording lifecycle

1. `Native.Sources` lists visible windows from other processes and available monitors. It excludes minimized and cloaked windows. The picker uses titles for selection and keeps them out of the manifest. Recheck the window handle and PID before starting.
2. `MainWindow.StartClick` creates a unique folder, initial session and floating panel. `InputSession` registers shortcuts and, if requested, mouse-only Raw Input. Hiding the source window preserves the receiving handle. Focus returns to the target when possible.
3. `CaptureJob` configures one Windows Graphics Capture source via ScreenRecorderLib. The default is H.264 Main at 30 fps and 10 Mbit/s. Other presets request 15 fps at 4 Mbit/s or 60 fps at 18 Mbit/s. Hardware encoding is preferred. The user can choose software encoding. Audio starts off. Optional audio uses stereo AAC at 128 kbit/s. Losing an explicitly selected input blocks recording until the user chooses another. With both sources enabled, PC output is attenuated to 0.35 to leave room for speech. Packet preview drives the combined level indicator.
4. `OnFrameRecorded` observes the first frame, establishes a monotonic reference and samples cursor position per callback without copying a full video frame into application memory. `OnAudioPacketRecorded` updates the combined peak meter. Asynchronous task continuations avoid disposing the recorder inside a native callback.
5. The UI creates markers. Drawing and text tools retain their opening timestamp. `DrawWindow` covers the source in physical coordinates, requests exclusion from capture and stores normalized geometry. `StrokeView` shares geometry between preview and PNG.
6. Stop waits for native MP4 finalization, releases input handlers, drains the event queue and probes the recording with MediaClip. File duration takes precedence over the timer. The editor saves after 350 ms of inactivity and again on close.

## Clocks and performance

The first recorder callback establishes zero for the private log. Stopwatch measures callback, input and marker times. UTC links external diagnostics to the recording. Observed times can differ from encoder presentation timestamps. Events from distinct producers can arrive out of order.

A static source can produce black frames before the first callback. After an explicit stop, `CaptureJob.AlignToVideo` compares MP4 duration with elapsed time between the first callback and the stop request. It accepts a lead-in larger than one frame only within the measured startup delay. It shifts markers forward, moves the UTC origin earlier and records `eventOffsetMs`. `Exporter.Slice` applies this once to the private log. Reopening does not recompute it. This estimates startup delay only. It cannot correct internal drift, and spontaneous termination lacks a stop reference.

A fixed-rate recording can duplicate a static surface. Long callback intervals can reflect encoding or scheduling delays. Establish application latency with an independent visible reference, instrumentation or rendering trace.

`TraceWriter` uses a bounded channel of 16,384 events and a single consumer. Producers avoid waiting for disk I/O. Rejected events increment a loss counter. The writer streams JSONL and closes it on stop. Interval calculations sort timestamps. The counter measures internal queue losses only, excluding any input already aggregated or dropped by Windows.

## Export and privacy

`Disk.BeginReview` holds an exclusive file handle during editing to prevent competing saves. Close older editors before upgrading. `Session.Shared` applies inclusion and private ranges before planning. `Brief` and `Exporter` validate the requested format and attachments.

`Timeline.Plan` creates chronological half-open intervals for included markers, up to 200 per export. `Exporter.RunAsync` writes to a temporary directory beside the original. It reads the log once and distributes events among active windows. For long sessions with many markers, evaluate time indexing before adding complexity. Clips are processed serially to limit GPU and memory use.

- `MediaWriter` creates a Windows.Media.Editing composition per interval, sets start and end trims, extracts a nearby frame, renders the PNG and transcodes using precise trimming. It checks audio presence and a 500 ms duration tolerance. The tolerance is an integrity guard, not measured frame accuracy.
- `FfmpegWriter` uses an optional trusted executable with an absolute path and an argument list. WPF handles annotations. Windows media components still drive preview and inspection. See [Integrations](INTEGRATIONS.md).

The ZIP closes before the temporary directory is renamed. On failure or cancellation, cleanup targets only the temporary export. A forced process exit can leave incomplete data. Never overwrite the original or an earlier successful export.

## On-demand analysis

`ReviewTools.Earlier` scans the log off the UI thread when requested. `ReviewTools.Compare` reads an earlier index without rescanning the video. `Delivery` measures planned content before rendering. Standard mode avoids unnecessary preflight work for ordinary sessions. Quality checks use samples, so brief glitches can escape detection.

## References

[ScreenRecorderLib 7.0.1](https://www.nuget.org/packages/ScreenRecorderLib/7.0.1) · [ScreenRecorderLib source](https://github.com/sskodje/ScreenRecorderLib) · [Windows media editing](https://learn.microsoft.com/windows/apps/develop/media-authoring-processing/media-compositions-and-editing) · [Raw Input](https://learn.microsoft.com/windows/win32/inputdev/about-raw-input)

Keep source selection explicit. Preserve original recordings. Keep key content, credentials, raw console text and HTTP payloads out of automatic diagnostic collection.
