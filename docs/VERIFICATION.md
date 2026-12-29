# Windows verification record

**Baseline · 1.0.0-rc.4 · Windows x64 · 29 December 2026**

[Repeat the checks](TESTING.md) · [English test summary](results.txt) · [Open 1.0 checks](https://github.com/marick-py/OrmaLoop-Desktop/milestone/1)

The tested workflow covers window capture, annotation, reopening sessions, and exporting reports, images and clips. The main outstanding check is a real voice recording and listening test. Microphone and system audio start off. Use a test window and replay 30 seconds before relying on narration.

The baseline PC used Windows 11 x64 build 26200 at 100% scaling, an RTX 4070 SUPER with driver 621.47, .NET SDK 10.0.405, .NET and Windows Desktop 10.0.16, ScreenRecorderLib 7.0.1 and FFmpeg/ffprobe 9.0.1. All test content was synthetic. No personal session, microphone, system audio or full desktop was recorded.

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
- Audio packet preview was disabled by the library. Source labels, signal monitoring and end-of-recording checks improve diagnosis. A moving mix meter cannot establish microphone audibility.
- Verify selected source dimensions for high-resolution tests. A small logical layout does not simulate changing Windows scaling.

1. With consent, select a real microphone, speak near both ends and compare the original with the exported clip. Test system mixing only if requested. [Voice test](https://github.com/marick-py/OrmaLoop-Desktop/issues/1)
2. Test physical hotkeys, wheel, dragging, focus, real polling rates, multiple displays and 150% scaling. [Display and input test](https://github.com/marick-py/OrmaLoop-Desktop/issues/2)
3. Optional integration checks still need an authorized development site and phone with scrcpy. No external project or phone was used for this baseline.

MediaComposition can return a nearby frame. The sample marker at 2.000 s produced an image at 1.933 s. For a brief event inspect the clip and adjust the marker in 50 ms steps if necessary.
