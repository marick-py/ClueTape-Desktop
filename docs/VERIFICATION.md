# Windows verification record

## 1.0.0-rc.7 · Case review candidate

Local Windows validation used synthetic files. The portable suite passed 221 checks, including a one-millisecond overlap at a private boundary. Offscreen WPF checks covered inline photo references, source-independent notes, crop and mask pixels, metadata removal, pen strokes, a real preview, its invalidation on a selection change, and two annotated case references in the generated folder and ZIP. Both isolated timeline scenarios passed. Four web groups and the 20,006-line terminal scenario passed. Six entries were omitted at the configured 20,000-event limit. Terminal output remained intact.

A software encoder processed a 320 × 192 synthetic still at 15 fps. The still and video region decoded at 180 × 120. Two overlapping Replay saves were readable while recording. A four-second buffer later retained playable intervals from 3,000 to 5,467 ms and from 3,000 to 5,867 ms. Decoded durations were 2,466 and 2,866 ms. Encoded data arrived late enough that a save could be shorter than requested. The generated clip and a synthetic silent WAV passed the import rendering checks. These are fixture results, not a guarantee of live source timing.

**Open for physical qualification.** Real window and display capture, the system picker, mixed scaling, low disk conditions, focus and input behavior, the new microphone path, PC audio, recognition quality, actual encoder compatibility, long-session timing and comparative resource use remain to be checked on the candidate. Live zoom is pending. Presentation effects are temporary. Video drawings travel as timed vectors in the case timeline. Existing RC6 measurements below apply only to their listed builds.

## 1.0 validation branch · 30 December 2026

The in-progress build uses fragmented MP4. The earlier window tests below used another configuration. On Windows 11 the first validation pass completed 178 portable checks, 27 offscreen UI checks and five checkpoint checks. The release build had no warnings or errors.

A synthetic 12 s fragmented file was cut through a data block. Windows reported 12 s from the original header. The complete prefix contained 7,800 ms. The recovery command saved a new session of that duration and decoded a frame at both ends. The original file and later note stayed intact. An eight-second audio and video fixture cut inside its last data block recovered 7,021 ms. Flash and audio events both landed at 2,021 ms and 6,021 ms. There was no live input or playback in these recovery tests.

### Voice, timing and Smart Review

The updated Release build passed 197 portable checks and four web test groups. A deterministic fixture placed 450 phrases on a 30-minute timeline with one manual marker. The Review profile produced 150 cards, 1,971 bytes on the first page and 183,942 bytes of text across the package. Another fixture included 160 markers and 20,000 events. The first HTTP 500 appeared after 389 bytes of a 981-byte Smart index. These are reading costs in bytes. No billing or inference measurement was made.

Windows setup downloaded and verified the pinned CPU engine and multilingual model in an isolated test folder. Short synthetic Italian and English narration yielded three phrases each. Some tokens had zero-length intervals. Only reconstructable words with valid times receive estimates. The input file digest matched after cancellation, missing runtime files and successful transcription. The SRT and word checks use artificial speech. No microphone or system output was recorded.

The frame table matched ffprobe within 0.355 ms for all 360 native fragmented frames, 325 synthetic speech frames and 240 audio timing frames. This tests the source table and the time requested from the renderer. Windows does not report the returned thumbnail's actual PTS. Some fragmented inputs without finalized duration metadata have a shorter Windows editing range than their last packet. The selected speech ends at the readable interval. The local SRT and original recording are retained. The recovery tests above also passed after sharing the fragment reader with the frame table.

### Synthetic window and editor checks

The updated Release build passed 200 portable checks and 29 offscreen layout checks. A low-motion window at 640 × 360 and 30 fps ran for ten minutes with hardware encoding and click logging. The first run exposed a shorter Windows seek range and late markers on restart. The fix retires the optional terminal fragment index on newly finalized captures after checking the movie duration. Existing recordings and imported files are left intact.

The repeat decoded 18,015 frames in 600.500 seconds. The first and last color transitions were 38 ms and 39 ms after their markers. Stop took 45 ms. This run used 0.38% of total CPU on the test PC, peaked at 201 MiB and reported zero lost events. A seek to 600.300 seconds and an export of the last interval succeeded. The clip image matched the preview pixel for pixel. Three immediate five-second restarts finalized in 53, 94 and 78 ms. All six marker offsets were within 30 ms of the transitions.

The 75-second static and moving window tests with hardware encoding and a static software run passed the 150 ms timing threshold. The picker and recording workflow passed on synthetic windows. The isolated review and editor checks passed after fixing scrollbar command availability, the path in local agent requests and image decoding from the ZIP. The checks included a reopened draft, a marker loop, both follow-up crops, private ranges and ZIP previews with synthetic audio on and off.

Open checks include real audio devices, physical input and mixed display scaling. The [release checklist](https://github.com/marick-py/ClueTape-Desktop/issues/6) tracks these separately.

## Published RC5

**1.0.0-rc.5 · Windows x64 · 30 December 2026**

[Repeat the checks](TESTING.md) · [English test summary](results.txt) · [Open 1.0 checks](https://github.com/marick-py/ClueTape-Desktop/milestone/1)

RC5 is a release candidate. The tests below use fictional examples. Check your selected source with a short recording before relying on it. Long live window captures with the final encoder, physical speech, audio mixing and mixed-DPI displays still require separate tests.

The baseline PC used Windows 11 x64 build 26200 at 100% scaling, an RTX 4070 SUPER with driver 621.47, .NET SDK 10.0.405, .NET and Windows Desktop 10.0.16, ScreenRecorderLib 7.0.1 during diagnosis, 6.6.0 for the candidate and FFmpeg/ffprobe 9.0.1. All test content was synthetic. No personal session, microphone, system audio or full desktop was recorded.

## RC5 · Focused handoffs and Windows interface

The Release build completed with warnings treated as errors. The portable suite exercised 168 checks without an external media tool and 180 when including FFmpeg. The Windows suite checked 27 interface behaviors and five checkpoint cases. On an inactive Windows desktop, 81 checks covered the review and source lists, with 63 additional checks in the editor. These counts describe the suites. They overlap in coverage.

The first packaged build opened with `Launch.cmd` on an isolated desktop in 1.409 seconds and exited normally. The internal checksums for 535 files matched, including the portable application and 126 project files. All ten icon sizes in the executable matched Film Detective. The self-contained executable opened the bundled video, prepared a chat draft and card, and exported clips with and without the sample's silent AAC track.

### A short first read

A portable test placed 19,996 warnings and four actions or requests across 160 markers. It added an excluded marker, two identical HTTP status codes with different durations and a known error near the last included marker. The Quick index was **928 bytes**, including the error after **375 UTF-8 bytes**. One run took 30 ms. All 160 IDs appeared exactly once across the pages, starting with R160. The test enforced the 1,024, 2,048 and 4,096 byte limits for index pages and standalone chat drafts. Long international text retained an excerpt of both observed and expected results, the error and the previous action.

The plain text test locked the mouse log and used a renderer that would fail on any call. The archived text matched the preview. Tests covered masked text before truncation, omitted markers in overlapping intervals, missing terminal coverage, late web errors, stable baselines, renumbering and changes-only updates. No paid model calls were involved. Bytes and pixels measure the amount of evidence, not charges.

| Synthetic input or export | Result |
| --- | --- |
| 8,000 moves, press, release and scroll | Full · 8,003 mouse entries. Sampled · 13. Clicks · 3. Frames and markers · 0. No event file for markers only. |
| Four markers at the same time and size | One source decode. Four images in a standard visual summary, three distinct PNGs for the assistant. Every marker remained present. |
| Standard visual summary | 357,796 PNG bytes, 921,600 pixels. ZIP 358,672 bytes. |
| Assistant handoff | 268,452 PNG bytes, 691,200 pixels. ZIP 269,918 bytes. A one-pixel annotation change remained distinct. |
| Imported MP4 with Chrome and terminal reference points | Seven events. A 561-byte draft included a click, HTTP 503 and a terminal error. No raw text, paths or query strings. |

The PNG comparison alternated order on the included 640×360 sample. The standard summary took 879, 422 and 472 ms. The assistant folder and ZIP took 530, 433 and 499 ms. It measures an exact duplicate at the same moment. Changing the requested size or time forced a fresh decode. The box crop and saved PNG were compared pixel by pixel. The windows tests also verified a 512 px long edge, silent clips, late cancellation, private ranges and text-only recovery.

### Local event processing

On a generated 57,892,890-byte mouse log with one million rows, Look back found the same 15 clicks before and after the block reader change. The median of three warm searches changed from 140 to 118 ms. Current-thread allocations per call changed from 136,842,520 to 1,463,744 bytes. A separate click summary found the same eight clicks with 1,464,224 bytes allocated. These measurements cover temporary managed allocations on one thread. They do not measure peak RAM.

The local HTTP archive test combined UTC and UTC+02:00 timestamps, sorted them, retained HTTP 503 and reported status zero as unavailable. Sentinel values in the URL, request, response, headers and filename were absent from the projected data and assistant handoff. Invalid dates and malformed rows were rejected. This test used generated HAR entries. The browser test below uses the development module.

The headless Chrome run recorded a click, a console signal, fetch 503 and XHR 204 on a local development page. The PowerShell test forwarded 20,006 lines in 825 ms in one run, counted six omissions and preserved higher-priority late errors. Custom limits, early close and the absence of raw text were checked.

### Windows and compatibility

- Tested the library with 27 synthetic folders, including an unreadable manifest, a pending capture and a protected session. Browsing loaded 24 then 3 without decoding video. Filtering, clearing, reopening a local name and omitting it from shared text passed.
- A separate, inactive Windows desktop exercised WPF controls. Checks covered button and keyboard commands, opt-in setup, two live-list layouts, the selected option, both scrollbar menus, page scrolling, destructive confirmations and marker selection across filtered lists. Test copies used an in-memory destination. No system clipboard or physical input test was required.
- The legacy 0.1.0 fixture remained readable. A recorded RC3 sample retained both markers, a 31,000 ms duration and 988 ms offset. Reprocessing old synthetic observations yielded HTTP 503 and a terminal error for R002. Its 549-byte draft and 1,018-byte text ZIP were prepared locally. Standard export sizes were 717 bytes for the summary and 127,295 bytes for three FFmpeg clips and their accompanying files in the ZIP.
- A pre-pin RC5 workflow test covered immediate stop, three stop routes, minimization, resize, source closure and a five-second trial. The trial lasted 5,165 ms, with no audio, event log or reported loss. The two measured corners of the visible content spanned rows 59–282 for predicted rows 59–285.
- Two light and sound pulses at 2 s and 6 s were trimmed into an interval beginning at 1.230 s. Flashes landed at 770 and 4,770 ms, audio at 791 and 4,791 ms. The offset was +21 ms at both ends. The silent version kept both video transitions and had no audio track. This checks file export only.

### Imported video timing

The bundled clip's visible counter exposed an early thumbnail on Windows. A separate moving bar test at 30 fps compared four five-second MP4s on this PC. With zero reordered frames, ten requested positions matched the bar. The other three inputs showed one or two frames of delay in the image relative to the requested time, except at the beginning. Rewriting the container timestamps with FFmpeg reproduced the expected position at all 30 of those points. Stream hashes matched after adjusting the sample and in the automated moving bar regression. This is a file-specific option. The app never applies a constant shift across all recordings.

### Native encoder regression

**Keep the candidate label.** The final RC5 dependency is [ScreenRecorderLib 6.6.0](https://www.nuget.org/packages/ScreenRecorderLib/6.6.0). Run the live window matrix, the low-motion ten-minute test and three restarts on that version before recommending sustained capture. Keep audio off unless the test has explicit consent.

#### Earlier RC5 window tests with 7.0.1

The source picker displayed three live thumbnails at the standard size and two at the larger size. Searching, scrolling and resizing released invisible rows. Hiding, switching source type and closing released the preview without a desktop fallback. The monitor list used disconnected or synthetic fixtures. No entire desktop was recorded.

Four 60-second synthetic window tests at 2560×1440 with 100% scaling produced the following results. All had zero reported queue losses. Each row describes one run at the requested rate. CPU is process time divided by total logical capacity. The peak working set includes earlier tests in that process. GPU columns show maximum sampled process engine usage over 15–18 samples. An encoding preference does not identify the active codec implementation.

| Request | CPU | Peak MiB | Callbacks | Decoded frames | Encode / 3D | Initial / final offset |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 30 fps software | 3.31% | 881 | 1,792 | 1,798 | 0 / 13% | +30 / −4 ms |
| 30 fps hardware | 0.77% | 917 | 1,797 | 1,830 | 21 / 8% | −9 / −1 ms |
| 60 fps software | 4.18% | 937 | 2,992 | 3,296 | 0 / 14% | +33 / +22 ms |
| 60 fps hardware | 0.86% | 949 | 3,515 | 3,339 | 35 / 16% | +25 / +24 ms |

At 640×360 and 30 fps with hardware requested, three 30-second trials used 37,314 bytes for 899 frame events, 286 bytes for four synthetic click entries, and no event file for markers alone. CPU was 1.13%, 1.18% and 1.05% respectively. Each trial reported zero queue loss. These small differences do not establish a CPU ranking.

Two 75-second window tests completed with initial and final offsets of +5 / −28 ms and −1 / +5 ms. Other runs refused samples at 49.236 s and 40.874 s (0xc00d36b5), ran out of buffers (0xc00d4a3e) or stalled on save. Two software runs exceeded the completion timeout on a low-motion scene. The ten-minute window test did not finalize within 30 seconds. Its checkpoint retained 600,026 ms, both markers at 1,501 and 598,506 ms, 12,247 callbacks and zero queue losses. A separate source-closure timeout left a readable MP4. Rechecking the file matters.

#### Isolating the writer without screen capture

A standalone harness sent a single PNG to the native encoder. On 7.0.1 software stalled and hardware reported 0xc00d36b5. Low latency did not reliably resolve this. In two other completed 75-second file tests only 2,052 of 2,250 and 1,640 of 2,249 nominal frames decoded. The [upstream comparison](https://github.com/sskodje/ScreenRecorderLib/compare/v6.6.0...v7.0.1) includes a change to [periodic writer flushing](https://github.com/sskodje/ScreenRecorderLib/blob/v7.0.1/ScreenRecorderLibNative/RecordingManager.cpp#L597-L607). A [Media Foundation flush](https://learn.microsoft.com/en-us/windows/win32/api/mfreadwrite/nf-mfreadwrite-imfsinkwriter-flush) can discard queued samples. These observations do not establish the root cause.

With 6.6.0 the standalone harness completed a 600.033 s static file with 17,097 callbacks and 18,001 decoded frames. It finalized in 54 ms. Three five-second runs in separate processes also completed. ClueTape's PNG test used a frame from the sample, 640×360, 30 fps. The 75-second software and hardware runs had 2,162 and 1,520 callbacks, 2,249 and 2,247 decoded frames and a mean absolute RGB error under one code value at both markers.

A subsequent **ClueTape ten-minute file test** used a single encoder at idle priority restricted to two logical processors. No other hardware encoding was observed at startup. The H.264 file was 14,261,736 bytes and 600,000 ms long, with 16,294 callbacks and **18,000 of 18,000 frames decoded**. Stop completed in 102 ms. The two markers at 1,014 and 599,019 ms each showed a mean absolute RGB error of 0.66. Three more recordings in the same process lasted 5,000 ms each and decoded 150 frames each. Their callback counts were 147, 146 and 142. They finalized in 83, 108 and 162 ms. All four had two readable markers, no audio and zero reported queue losses. Reopening the long file, seeking to 0.2 and 599.8 seconds and exporting the last 1.2 seconds without audio passed. The exported PNG matched the preview pixel for pixel. This test exercises the application recorder with a PNG input. It cannot verify motion or live window capture.

Stress tests also exposed a limit on 6.6.0. With overlapping encoders at idle priority restricted to two logical processors, one longer run exhausted buffers after about 454 s. A second software run produced 2,247 frames from only 266 callbacks. A separate video-file experiment missed a color change or timed out under contention. In another ten-minute attempt, the encoder stalled at 753 callbacks during severe CPU contention. The video was unreadable but the checkpoint saved 600,025 ms and both markers. Windows reported full CPU utilization during the stress tests. Do not equate container duration or decodable frame count with live motion.

The panel warns about infrequent or missing updates. Playback checks, click inspection, the report and the assistant handoff call out recordings with few updates. This warning alone cannot distinguish a still scene from a capture problem. Stop releases input hooks and starts a checkpoint before asking the encoder to finish. A simulated stall verified exclusive editing, marker and log persistence and reopening. The app preserves the original and offers a text recovery view if the video cannot be verified. No complete MP4 is guaranteed after encoder failure.

## RC4 · OrmaLoop

- Release build with no warnings. 71 portable checks and eight FFmpeg media checks passed. Node.js, an isolated Chrome profile with fetch 503 and XHR 204, and PowerShell also passed. The terminal test forwarded 20,006 lines in 280 ms, reported six beyond the limit and handled early termination.
- Reprocessing the RC3 combined test yielded seven events, with HTTP 503 and a terminal error on R002. No automatic raw text or URL capture. The text ZIP was 574 bytes in 29 ms. Three FFmpeg clips accounted for 126,987 bytes in 451 ms, compared with 387 ms previously. Single runs include process startup and do not establish a video speedup. The 0.1.0 sample remained readable.
- An RC3 session retained both markers, 31,000 ms duration and a 988 ms offset. Tests covered schema 2, exclusive editing, overlapping private intervals, deselection and inspection of the resulting archive for disallowed content.
- Four successive captures, immediate stop and an automatic five-second test succeeded. Including WGC startup, the latter lasted about 6.1 s. Checks covered protected reopening, PNG size reduction, three brightness samples, click and error navigation, and delivery limits.
- With 120 distracting requests, the HTTP 500 for R002 at 17.950 s appeared after 247 UTF-8 bytes. The clipboard stopped at 2,000 characters and reported omissions. A text export completed with the mouse log locked and a renderer configured to fail if called.
- Index comparisons covered renumbering, unique notes and ambiguous notes. Repeated-click checks covered time correction, future events, missing data and loss reporting.

| Run | CPU | Working set at 5 s | Callbacks | Lost events | Start / end offset |
| --- | ---: | ---: | ---: | ---: | ---: |
| RC3 · 15 fps, hardware requested | 2.67% | 198 MiB | 92 | 0 | Not compared |
| RC4 · 15 fps, hardware requested | 2.53% | 196 MiB | 91 | 0 | +32 / +29 ms |
| RC3 · 30 fps, software | 1.39% | 255 MiB | 899 | 0 | +42 / +21 ms |
| RC4 · 30 fps, software | 1.45% | 255 MiB | 899 | 0 | −17 / +27 ms |

These were individual six- and thirty-second tests on this PC. The process also hosted the synthetic scene. RC4 yielded 104 and 930 decoded frames respectively. GPU activity cannot be attributed to an individual encoder. The 1440p and ten-minute results below came from earlier candidates.

## RC3 · Source selection and diagnostics

- 49 portable checks and eight media checks, plus Windows, JavaScript and PowerShell checks.
- Three simultaneous DWM window thumbnails verified in a synthetic window recording. Tests covered 17 rows, scrolling, filtering, disabling thumbnails, changing groups and releasing resources. Display previews used synthetic images. Physical display capture and mixed-DPI rendering remain open.
- A 15 fps run requested hardware encoding at 4 Mbit/s with the cursor hidden. The 30 fps software test yielded 930 decoded frames with no rejected events.
- An isolated Chrome page and Node terminal ran alongside the synthetic scene. Seven matching events included fetch 503 and XHR 204. The HTTP and terminal errors appeared on R002. Automatic traces excluded raw text and URLs. The 20,006-line test preserved 20,000 events and reported six omissions. Time of receipt remains approximate.

## Earlier Windows checks

| Area | Evidence |
| --- | --- |
| Build and startup | RC2 passed 46 automated checks. The Start shortcut and extracted application launched successfully. Native components loaded. Two inputs were enumerated without opening streams |
| Native export | Five-second 640×360 H.264 sample at 30 fps. Two 2.000 s clips. First AAC track 2.005 s, second clip silent without a track. The 640×360 PNG showed the intended arrow |
| Synthetic audio | An 850 Hz tone in a sample copy yielded a measurable signal, −24.1 dB mean and −20.8 dB peak. No audio track in the second clip. No human listening test |
| WPF editor | Playback, seek, multiline note, category, arrow, box, undo, move to 2.050 s, reopening, SRT and context. Excluded note and final-millisecond marker checked in two ZIPs. Layout tested down to 910×470 logical units |
| WGC with audio off | 30 s at 640×360 using software. 900 callbacks, 930 decoded frames, no rejected events, −2 and −5 ms offsets. Four reference corners confirmed. Cancellation preserved the session, original size and preceding ZIP |
| Lifecycle | Immediate stop, four sequential recordings, panel stop, synthetic hotkey, stop during drawing, minimize, restore, resize and source closure. Windows accepted panel exclusion |
| Input | Focus and occlusion filtering with two WPF handles. 8,000 simulated moves and eight button or wheel events without losses. Verified overlap, content filtering and restrictions on including the original |
| Compatibility | Version 0.1.0 opened with zero offset. Chrome 159 generated two labeled clicks and a route change on a local page. The trace appeared only in the second of three simultaneous FFmpeg clips. The browser itself was outside the capture |
| Negative tests | Missing DLL and missing sample each returned exit code 1, FAIL and HRESULT 0x80070002. An invalid microphone ID was rejected before opening |

## Timing and stability

A static window could produce about a second of black lead-in. Before correction, color changes in a ten-minute run occurred 987 ms after the first marker and 1,027 ms after the last. Brief tests with immediate motion stayed under 10 ms. Startup delay varies.

The correction estimates lead-in using finalized MP4 duration, stop time and first callback delay. It aligns markers, events and UTC without rewriting the video. The black frames may remain. See [eventOffsetMs](FORMAT.md) and [timing design](ARCHITECTURE.md).

After correction a ten-minute 30 fps hardware run with intermittent activity showed **61 ms at the start and 62 ms at the end**, a 1 ms difference. Duration was 600.968 s. Sampled memory ranged from 187 to 195 MiB. There were 8,014 callbacks, 6,939 decoded frames and zero rejected events. Three restarts showed offsets of 23/28, 0/9 and 24/2 ms. The acceptance threshold was 150 ms per point. Activity differed between runs. This test measures visible timing only. Audio drift remains unverified.

## Earlier 2560×1440 matrix

Four runs used a synthetic window verified at physical size, larger than the available desktop. The counter ran for 60 seconds after the first callback with two color changes and audio off.

| Requested | Decoded frames | Callbacks | Maximum gap | CPU | GPU Video Encode | Start / end |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 30 fps software | 1,830 | 1,796 | 244 ms | 2.52% | 0% | +22 / +40 ms |
| 30 fps hardware | 1,830 | 1,797 | 64 ms | 0.92% | 13.3% | −6 / +24 ms |
| 60 fps software | 3,597 | 2,695 | 167 ms | 3.72% | 0% | +23 / +39 ms |
| 60 fps hardware | 3,479 | 3,542 | 49 ms | 1.24% | 29.1% | +20 / +7 ms |

Requested fps, callback count and decoded frames describe different things. Repeated static frames and scheduler delays complicate interpretation. These measurements do not guarantee an encoder choice or throughput on other hardware.

## Fixes and remaining checks

- Immediate stop could leave a zero-byte MP4. The panel now reports missing frames and avoids opening an empty file.
- Resizing could distort coordinates across black bars. Mouse and drawing paths now share a transform. The resize test observed rows 59–282 for predicted 59–285.
- RC5 checks separate endpoint levels when available. A moving meter cannot establish microphone audibility in the saved recording.
- Verify selected source dimensions for high-resolution tests. A small logical layout does not simulate changing Windows scaling.

1. Complete [the window and file checks](TESTING.md#interactive-window-checks) on the final candidate and compare decoded motion at both ends.
2. With consent, select a real microphone, speak near both ends and compare the original with the exported clip. Test system mixing only if requested. [Voice test](https://github.com/marick-py/ClueTape-Desktop/issues/1)
3. Test physical hotkeys, wheel, dragging, focus, real polling rates, multiple displays and 150% scaling. [Display and input test](https://github.com/marick-py/ClueTape-Desktop/issues/2)
4. Optional integration checks still need an authorized development site and phone with scrcpy. No external project or phone was used for this baseline.

MediaComposition can return a nearby frame. An earlier version of the sample at 2.000 s produced an image at 1.933 s. For a brief event inspect the clip and adjust the marker in 50 ms steps if necessary.
