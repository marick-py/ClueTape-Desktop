# Architecture

## Case review in RC7

`MainWindow` preserves the timeline recorder. `CaseHome` selects a project, library root and explicit session. `CaseStudio` owns the floating card, session-only hotkeys, draft commits and independent recording lifetimes. `CaseStore` owns immutable media IDs, pending work and the session lease. Reopening restores drafts without restarting capture. `CasePhoto` edits normalized marks and an original-pixel crop. Windows Graphics Capture targets the selected source. A source change never switches to desktop capture.

`CaseVideo` crops before encoding. `CaseVoice` pins a microphone and writes PCM independently. `CaseHistory` supplies only silent encoded fragments to `ReplayBuffer`. The latter accepts a narrowly validated H.264 layout and keeps a bounded set of complete runs. Saving starts at an in-range IDR and pins immutable fragment references while writing outside the encoder lock. Continuous additionally writes a private original. A hardware encoder using another layout can fail closed. Only one save runs at a time.

`CasePackage` projects one immutable selection into an isolated folder. The preview and ZIP share those bytes. The renderer flattens approved crops and masks. Explicit imported media is transcoded. Pending writes, replaced originals, unlisted files and changed previews block delivery. No assistant API is required.

[Home](../README.md) · [Session format](FORMAT.md) · [Verification](VERIFICATION.md)

## Boundaries

| Component | Responsibility | Main check |
| --- | --- | --- |
| ClueTape.Core | Session model, markers, time windows, events, subtitles, diagnostics and export | .NET 10 console tests |
| ClueTape.Desktop | WPF lifecycle, P/Invoke, Windows sources, overlays and native media | Windows x64 build and smoke test |
| integrations/web | Opt-in events from a development page | Node.js and browser tests |
| tools/Android.ps1 | Launch scrcpy with an identifiable window title | Authorized PC and phone |

The default path runs locally without Python, OBS, Node.js, FFmpeg or paid APIs. The app does not run agents or manage their credentials.

## Source selection

Only visible rows need [DWM thumbnails](https://learn.microsoft.com/windows/win32/dwm/thumbnail-ovw). The compositor positions previews in physical pixels in the list and the larger preview. The Screens tab uses StretchBlt to downsample a monitor into memory. Periodic display refresh requires foreground focus. A failed window preview must never fall back to the desktop. Previews stop when the window is hidden or recording begins. Protected surfaces can appear black.

Summary generation, grouping and image selection happen after capture. Optional traces are correlated by UTC or explicit reference during review. Text mode skips transcoding and reads mouse data only on explicit request. Visual summaries use only the PNG generation path.

## Local interface

`Theme.xaml` supplies keyboard focus, menus, source lists, multi-selection, text editing, progress and both scrollbar orientations. Each scrollbar keeps a hit target at least 16 DIP wide. `SearchField` clears on Escape or a click. Native file dialogs and standard window controls remain available. On supported systems the title bar follows the dark theme outside high contrast mode.

`MarkerPicker` can request thumbnails from `MediaWriter` after an explicit selection. It reads visible rows one at a time and cancels work when a row leaves the list. A text mask or a notes-only session disables this option. The preview does not change the selected evidence.

`LibraryWindow` opens on demand. A worker enumerates top-level `RK-*` directories and reads local manifests in groups of 24. It skips linked and offline entries. For manifests over 2 MiB it offers an explicit open. Browsing does not decode video or read event logs. Session names are optional, local to the manifest and absent from exported models. A separate opt-in startup file stores capture preferences without an audio or source selection.

## Recording lifecycle

1. `Native.Sources` lists visible windows from other processes and available monitors. It excludes minimized and cloaked windows. The picker uses titles for selection and keeps them out of the manifest. Recheck the window handle and PID before starting.
2. `MainWindow.StartClick` creates a unique folder, initial session and floating panel. `InputSession` optionally registers shortcuts and independently enables mouse-only Raw Input for the selected profile. The HUD shows keys only for successful registrations. Hiding the source window preserves the receiving handle. Focus returns to the target when possible.
3. `CaptureJob` configures one Windows Graphics Capture source via ScreenRecorderLib. The default is H.264 Main at 30 fps and 10 Mbit/s. Other presets request 15 fps at 4 Mbit/s or 60 fps at 18 Mbit/s. Hardware encoding is preferred. The user can choose software encoding. Audio starts off. Optional audio uses stereo AAC at 128 kbit/s. Losing an explicitly selected input blocks recording until the user chooses another. With both sources enabled, PC output is attenuated to 0.35 to leave room for speech. At startup `AudioEndpoint` resolves the default communication input or the selected microphone and the default PC output only for enabled sources. The matching IDs are pinned in memory for the session. A disconnected endpoint stops recording.
4. `OnFrameRecorded` observes the first frame, establishes a monotonic reference and increments a counter. Only frame profiles enqueue callback times. Only full logging reads the cursor per frame. No full frame crosses into managed memory in this callback. The panel samples separate [Windows endpoint meters](https://learn.microsoft.com/en-us/windows/win32/api/endpointvolume/nn-endpointvolume-iaudiometerinformation) on its UI timer. There is no sample buffer in managed code and the meters are released at Stop. A missing meter produces an explicit warning. Input activity does not guarantee audible speech in the encoded mix. Asynchronous task continuations avoid disposing the recorder inside a native callback.
5. The UI creates markers. Drawing and text tools retain their opening timestamp. `DrawWindow` covers the source in physical coordinates, requests exclusion from capture and stores normalized geometry. `StrokeView` shares geometry between preview and PNG.
6. A stop request or the native finalizing state releases the shortcuts and raw input handler. An eight-second window without updates, or with fewer than one quarter of the target number of callbacks, raises a warning. A static surface can also produce few callbacks. Stop starts a checkpoint of marker times and the event queue before requesting native MP4 finalization. A delayed save can be minimized. MediaClip checks duration and dimensions before enabling normal editing. Truncated or unreadable recordings offer text recovery without moving saved marker times. The editor saves after 350 ms of inactivity and again on close.

New recordings use fragmented MP4. The recorder samples on-disk length and available space every three seconds off the UI thread, separate from the frame callback. The application distinguishes releasing input hooks from releasing the native source. A completed index and actual frame reads gate review of a new capture.

For interrupted files, `FragmentRecovery` reads length-delimited metadata, keeps complete fragment/data pairs and copies the prefix into a staging directory. It recalculates the movie duration from the video track. Missing tracks, inconsistent sizes, discontinuous decode times and unsupported layouts can prevent recovery. The copy enters the library only after Windows can open both ends. Seek samples cannot guarantee every frame or live audio quality.

## Clocks and performance

The first recorder callback establishes zero for the private log. Stopwatch measures callback, input and marker times. UTC links external diagnostics to the recording. Observed times can differ from encoder presentation timestamps. Events from distinct producers can arrive out of order.

A static source can produce black frames before the first callback. After an explicit stop, `CaptureJob.AlignToVideo` compares MP4 duration with elapsed time between the first callback and the stop request. It accepts a lead-in larger than one frame only within the measured startup delay. It shifts markers forward, moves the UTC origin earlier and records `eventOffsetMs`. `Exporter.Slice` applies this once to the private log. Reopening does not recompute it. This estimates startup delay only. It cannot correct internal drift, and spontaneous termination lacks a stop reference.

A fixed-rate recording can duplicate a static surface. Long callback intervals can reflect encoding or scheduling delays. Establish application latency with an independent visible reference, instrumentation or rendering trace.

`TraceWriter` uses a bounded channel of 16,384 events and a single consumer. Producers avoid waiting for disk I/O. Rejected events increment a loss counter. The writer streams JSONL and closes it on stop. Interval calculations sort timestamps. The counter measures internal queue losses only, excluding any input already aggregated or dropped by Windows.

Skipping events avoids the channel and file entirely. Click and sampled profiles discard movement before expensive window geometry queries. The sampled profile permits one move per 100 ms. Buttons and scroll packets remain eligible. The cursor in the recording is a separate setting.

## Export and privacy

`Disk.BeginReview` holds an exclusive file handle during capture and editing to prevent competing saves. Close older editors before upgrading. `Session.Shared` applies inclusion and private ranges before planning. `Brief` and `Exporter` validate the requested format and attachments.

`Timeline.Plan` creates chronological half-open intervals for included markers, up to 200 per export. `Exporter.RunAsync` writes to a temporary directory beside the original. It reads the log once and distributes events among active windows. For long sessions with many markers, evaluate time indexing before adding complexity. Clips are processed serially to limit GPU and memory use.

- `MediaWriter` creates a Windows.Media.Editing composition per interval, sets start and end trims, extracts a nearby frame, renders the PNG and transcodes using precise trimming. It checks audio presence and a 500 ms duration tolerance. The tolerance is an integrity guard, not measured frame accuracy.
- `FfmpegWriter` uses an optional trusted executable with an absolute path and an argument list. WPF handles annotations. Windows media components still drive preview and inspection. See [Integrations](INTEGRATIONS.md).

The ZIP closes before the temporary directory is renamed. On failure or cancellation, cleanup targets only the temporary export. A forced process exit can leave incomplete data. Never overwrite the original or an earlier successful export.

## Windows playback duration

On the validation machine, Windows Media Foundation treated the final random access point as the movie duration on native fragmented recordings. A 600.500 s movie appeared to end at 600.000 s, hiding the lead-in that the marker clock must compensate for. A 5.500 s restart appeared to end at 4.000 s.

For a newly completed recording with a finalized movie duration, the capture writer marks the optional trailing random access table as MP4 padding after the native encoder releases the file. The four-byte type changes from `mfra` to `free`. The table bytes and completion footer stay in place, sample data stays intact and Windows uses the movie header. The reader accepts both types with a matching footer. Existing recordings, imports and recovery sources are never finalized by the reader. Speech processing starts later and never writes to the original.

## Post-stop speech

Only the explicit setup confirmation downloads the [whisper.cpp CPU runtime](https://github.com/ggml-org/whisper.cpp/releases/tag/v1.9.2) and the [multilingual base model](https://huggingface.co/ggerganov/whisper.cpp/blob/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-base-q5_1.bin). They are optional and distributed separately. `SpeechKit` pins both hashes and rechecks them before local execution. The session path is never a download argument. Setup stores the ZIP and weights under the user's local ClueTape application data.

The recorder owns video finalization. After read-back, `LocalSpeech` decodes the recorded mix into a temporary 16 kHz mono WAV. It runs the CPU CLI on the temporary file, consumes local SRT and token JSON, and removes the working directory. Interruption of the entire process may leave temporary files. `SpeechTiming` combines token fragments and preserves unknown times. `LiveReview` associates phrases with stable marker IDs or creates timed notes for unmarked comments. Processing never rewrites the input movie.

## Assistant workflow

Smart packaging uses the filtered cards to generate the reading instructions, timeline and selected captions. Content limits include those files. When identical images share a path, both the card and the timeline point to it. Native fragmented video uses a bounded metadata pass for visual evidence. Text-only packages skip frame indexing and rendering.

`AgentPack.Prepare` uses the same nearest-marker assignment as the short report. It filters scope, masks selected text before truncation, groups diagnostics and constructs bounded index pages plus a standalone chat draft. It checks the current selection before publishing. The normal text path requires no media access. `ClickMap` is opt-in and streams just the relevant left clicks. `Revision` persists only local identifiers and hashes when the user explicitly saves a baseline.

`Delivery` checks the requested folder limits before rendering. PNG-only exports reuse a composition for the source. Full-size input is necessary to extract a box before downscaling. The assistant exporter compares encoded PNG digests within one export, redirects duplicate references and retains each marker. `Exporter.PublishAsync` gives both workflows the same cancellation, staging and ZIP lifecycle.

`WebTrace.Inspect` validates the narrow event schema. The local HAR reader projects only request start, duration and status to an unlabelled HTTP event. It releases the parsed document before alignment. `Align` applies a per-source offset and discards events outside the recording. Imports require explicit reference events. Estimated uncertainty travels with the trace, while absolute clock origins and file paths stay local. See [the trace guide](INTEGRATIONS.md).

## On-demand analysis

`ClickResponse` compares four small images on request. It checks overall and localized pixel changes, ignoring the known click position where available. It cannot establish causation. `ReviewTools.Earlier` scans the log off the UI thread when requested. It shares a block reader with `ClickMap` to avoid allocating a string for each movement row. `ReviewTools.Compare` reads an earlier index without rescanning the video. `Delivery` measures planned content before rendering. Standard mode avoids unnecessary preflight work for ordinary sessions. Quality checks use samples, so brief glitches can escape detection.

## References

[ScreenRecorderLib 6.6.0](https://www.nuget.org/packages/ScreenRecorderLib/6.6.0) · [ScreenRecorderLib source](https://github.com/sskodje/ScreenRecorderLib) · [Windows media editing](https://learn.microsoft.com/windows/apps/develop/media-authoring-processing/media-compositions-and-editing) · [Raw Input](https://learn.microsoft.com/windows/win32/inputdev/about-raw-input)

Keep source selection explicit. Preserve original recordings. Keep key content, credentials, raw console text and HTTP payloads out of automatic diagnostic collection.
