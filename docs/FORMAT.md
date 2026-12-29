# Session and export format

JSON uses UTF-8, camelCase field names and integer milliseconds. See Model.cs, Timeline.cs, Export.cs and WebTrace.cs for the canonical types. In RC4 the clip index uses schema 1. Session schema depends on private intervals.

## Private intervals

One or more `privateRanges` entries require schema 2. Older readers reject it. Each range satisfies `0 <= from < until <= durationMs`, including the start and excluding the end. Overlapping ranges act as a union and override marker inclusion.

While any rule exists, only text for markers outside protected intervals can be exported in `REVIEW.md`. It may contain notes, times, categories and coordinates. Context, SRT, diagnostics, raw events, index, images, audio and video are blocked for the entire session. The original, previous exports and clipboard are unchanged. Removing the last rule restores schema 1 without automatically reselecting excluded markers. Close older editors before upgrading.

## Private session folder

| Entry | Meaning |
| --- | --- |
| `recording.mp4` | Original capture or copy of an imported MP4 |
| `session.json` | Editable manifest with included and excluded markers |
| `events.jsonl` | Recorder callbacks and optional mouse events. Absent for imported video |
| `Export-…` | Unique output directory for each successful export |

The manifest includes `id`, `startUtc`, `durationMs`, `source`, `targetFps`, `microphone`, `systemAudio`, `pointer`, `hardwareRequested`, probed dimensions, `framesObserved`, `eventsLost` and `markers`. Capture flags describe requests. Imported videos cannot establish the original audio devices.

A marker's GUID is stable within a session. `atMs` is relative to the recording. `kind` is `bug`, `interface`, `performance` or `note`. Shapes use normalized endpoints from 0 to 1 with a top-left origin. An arrow's `to` endpoint is the tip. Box endpoints are opposite corners.

Optional `videoMbps` values are 4, 10, 18 and 30. `hideCursor` controls cursor visibility. Missing settings preserve legacy bitrate behavior and a visible cursor. Picker thumbnails and titles are excluded.

## Timing compatibility

Schema 1 accepts optional `eventOffsetMs` between zero and `durationMs`. Older 0.1.0 sessions default to zero without rewriting the video or log. Saves omit a zero offset. On new sessions, `startUtc` and `markers[].atMs` already include the adjustment. Add `eventOffsetMs` to `ms` **only when reading the private events.jsonl directly**. Exported logs, clips and indexes are already aligned. Older writers could discard the optional field.

```jsonl
{"ms":501,"event":"frame","cursor":{"x":0.41,"y":0.52},"frame":31}
{"ms":504,"event":"leftDown","cursor":{"x":0.41,"y":0.52}}
{"ms":516,"event":"move","cursor":{"x":0.42,"y":0.52}}
{"ms":537,"event":"leftUp","cursor":{"x":0.42,"y":0.52}}
{"ms":570,"event":"wheel","cursor":{"x":0.42,"y":0.52},"delta":-120}
```

Events include `frame`, `move`, `wheel`, `hWheel` and Down/Up pairs for `left`, `middle`, `right`, `x1` and `x2`. Frame callbacks can lack a cursor position. Releasing a drag outside the target can leave a missing release event. Wheel delta preserves the signed Windows value. The frame counter always refers to the source recording.

## Short summaries

Text-only ZIPs contain `REVIEW.md`. Visual summaries in RC4 add an annotated PNG per included marker with a maximum long edge of 1,024 pixels. Times refer to the full video. Selecting one ID for copying retains shared context. RC4 summaries allow up to five highlighted IDs, 600 context characters and, per marker, 900 note characters, three shapes in percentage coordinates, six diagnostic groups and 500 caption characters.

For overlapping windows, events are assigned to the nearest included marker. Subtitle matching uses the cue midpoint and breaks ties in favor of the first marker. The nearest cues are selected first and displayed chronologically. Diagnostic groups are ordered by severity and maximum duration, using the timestamp of the longest event. Omissions are shown in the text.

## Full clip archive

| Entry | Contents |
| --- | --- |
| `REVIEW.md` | Human-readable context, IDs, original and clip times, notes, diagnostics and available captions |
| `index.json` | Structured index with an `items` array and export settings |
| `R001.mp4` | Interval around the first included marker |
| `R001.png` | Annotated frame for the same marker |
| `R001.jsonl` | Clip-relative events when available and selected |
| `full.mp4` | Optional complete recording, requiring explicit confirmation |

Export IDs such as R001 are reassigned chronologically. The RC4 index adds optional `sessionId` and `items[].markerId` GUIDs for matching revisions of the same session. Briefs omit these identifiers.

For `sourceMs=14320`, `fromMs=6320` and `untilMs=26320` the marker occurs at `clipMs=8000`. Intervals include the first instant and exclude the last. Add `fromMs` to a clip event's `ms` to recover original time. Overlapping clips may contain the same event. SRT timings are clamped to the clip while overlapping cue text stays intact.

`observations` reports callback count, maximum interval and exported mouse input count. `diagnosticsLost` reports losses declared by attached traces. For compatibility, `web` also contains consoleLog, consoleWarn, consoleError, fetch, xhr, terminalLine, terminalError and terminalWarning. Events are included by start time and retain their original duration.

Disabling events omits JSONL files. Remove attached traces and SRT separately. Excluding audio or even one marker blocks inclusion of the entire original. Excluding a marker alone cannot censor visible content or speech in overlapping clips. Review labels and notes as carefully as the media.
