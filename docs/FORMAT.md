# Session and export format

## Case sessions in RC7

The case library is separate from the timeline archive. A generated `CT-<id>` directory contains a `case-session.json` manifest with schema `cluetape-case/1`. A text-only review has no required MP4. CaseStore checks the schema, obtains an exclusive lease, saves pending evidence before finalization, and replaces the manifest through a flushed same-directory temporary file. Interrupted evidence stays private. Keep the whole directory together when moving a closed library.

Each case has a stable GUID and a human-readable C-number. Evidence numbers are local, monotonically allocated and independent of list order. A comment belongs to the case and resolves its numbered mentions to immutable attachment IDs. A draft can be incomplete. Voice links are explicit. Source files have generated names, lengths in milliseconds where applicable and a digest checked before use in a handoff. Source dimensions and normalized strokes refer to the full still or recorded video region. Crops use original pixel coordinates. Reopening starts a new monotonic segment. Imported media uses its import time. Capture intervals conservatively include uncertain startup and shutdown boundaries for exclusion.

The `cluetape-case-export/1` timeline contains only the selected case projection. Times are session-relative. Clip offset is relative to the history source. Stroke and speech timings are relative to the attached media. Edited speech phrases lose their word timing. Private intervals suppress intersecting items and all diagnostic summaries. Omission of an attachment suppresses linked comments. Text-only and budgeted exports may describe an included item without a file. Identical rendered images share a path. The recipient needs only the new Review folder or its matching ZIP. See [case review](CASES.md).

JSON uses UTF-8, camelCase field names and integer milliseconds. See Model.cs, Timeline.cs, Export.cs and WebTrace.cs for the canonical types. The RC5 clip index uses schema 1. Session schema depends on private intervals.

## Private intervals

One or more `privateRanges` entries require schema 2. Older readers reject it. Each range satisfies `0 <= from < until <= durationMs`, including the start and excluding the end. Overlapping ranges act as a union and override marker inclusion.

While any rule exists, only text for markers outside protected intervals can be exported. A standard summary uses `REVIEW.md` and an assistant handoff can also include text-only detail cards. They can contain notes, times, categories, expected and reported results and coordinates. Context, SRT, diagnostics, raw events, structured clip index, images, audio and video are blocked for the entire session. The original, previous exports and clipboard are unchanged. Removing the last rule restores schema 1 without automatically reselecting excluded markers. Close older editors before upgrading.

## Private session folder

| Entry | Meaning |
| --- | --- |
| `recording.mp4` | Original capture or copy of an imported MP4 |
| `session.json` | Editable manifest with included and excluded markers |
| `events.jsonl` | Events selected by the recording profile. Absent for markers only and imported video |
| `.cluetape-base.json` | Optional private revision reference. Never copied to an export |
| `Export-…` | Unique output directory for each successful export |

The manifest includes `id`, `startUtc`, `durationMs`, `source`, `targetFps`, `microphone`, `systemAudio`, `pointer`, `hardwareRequested`, probed dimensions, `framesObserved`, `eventsLost` and `markers`. Capture flags describe requests. Imported videos cannot establish the original audio devices.

A marker's GUID is stable within a session. `atMs` is relative to the recording. `kind` is `bug`, `interface`, `performance` or `note`. Shapes use normalized endpoints from 0 to 1 with a top-left origin. An arrow's `to` endpoint is the tip. Box endpoints are opposite corners.

Optional `videoMbps` values are 4, 10, 18 and 30. `hideCursor` controls cursor visibility. Missing settings preserve legacy bitrate behavior and a visible cursor. Picker thumbnails and titles are excluded.

### Local startup settings

Only **Save setup** writes `%LOCALAPPDATA%/ClueTape/startup.json`, separately from recordings. It contains `fps`, `mbps`, `hardware`, `cursor`, `detail`, `firstRead`, `thumbnails`, `large` and `shortcuts`. Global capture shortcuts default to on when omitted. Audio starts off. No source identifiers, file paths or text are stored. Neither a handoff nor a legacy session requires this file. If missing, an existing OrmaLoop setup is read in place. New settings go to ClueTape only.

The local editor uses the same `.ormaloop.lock` lease as RC4. It reads a previous `.ormaloop-base.json` reference only when no ClueTape baseline exists. New references always use `.cluetape-base.json`. The trace formats `reviewkit-web/1` and `reviewkit-terminal/1` remain unchanged.

### RC5 optional fields

- `localName` is a label the user optionally types in the editor. It appears in the library only. Handing off a report or saving a comparison baseline excludes the label. Never send the entire session folder.
- `detail` is `markers`, `clicks`, `sampled`, `frames` or `full`. The legacy `pointer` flag remains consistent with the mouse-enabled profiles. Without `detail`, a recording with the flag enabled uses full logging. Other recordings default to frame times. Imports have no recording log.
- `firstRead` defaults to `quick`. Other options are `review` and `technical`. The editor can override this starting choice. `mouseUnavailable` records a failed input registration.
- `pendingVideo` marks a recording until the native reader verifies it. A checkpoint keeps the stop time and events independent of final MP4 encoding. Recovery computes a temporary timeline that includes all saved marker times without modifying the original manifest.
- Each marker may contain `expected` and `outcome`. The latter defaults to `unchecked` and also accepts `reproduced`, `fixed` or `notReproduced`. These values are user reports.
- Trace attachments include optional `sources` with per-source code, filtering, dropped counts, supported channels, offset and uncertainty. `relativeToFirst` denotes a manual anchor for imported video. `hasSummary` describes terminal counts. A missing final summary may indicate a legacy file, a live trace or an interrupted write. Raw paths, hostnames and absolute trace origins are excluded.
- Sources use a letter and selection number. `W` indicates a web module, `T` a terminal and `H` a browser HTTP archive. A HAR source has `level: "HAR"` and unknown coverage. Zero counters mean no declared counts for that file. Each `http` entry keeps only the aligned start, duration rounded to the nearest millisecond (0–3,600,000) and HTTP status (100–599 or unknown). The start needs an explicit time zone. The source archive is never bundled.

### Local review and interrupted captures

`.cluetape-review.json` holds the session ID, playhead, selected marker ID, unshared context draft and local event filters. Treat the entire folder as private. This file is excluded from all handoffs. The startup setting `reserveMb` defaults to 1000.

New recordings set `fragmented` in the session. A pending session remains unverified until the video index, duration and two frame samples pass. A separate recovered copy sets `recovered`, uses a new session ID and keeps only markers strictly inside the playable prefix. It has no input log. Recipients should check timing. The original, including later notes, stays intact.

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

The recorder can report fewer updates than the target frame rate. A completed recording with a positive callback count, at least eight seconds of active time (`durationMs - eventOffsetMs`) and fewer than one quarter of the target updates carries a warning. A static source can also produce this result. The clip index includes `fewUpdates: true` only in that case. This derived flag does not change the session schema. It is absent from imported, protected and pending recordings. A callback count of zero in an older manifest is not evidence that the video is static.

## Short summaries

Text-only ZIPs contain `REVIEW.md`. Visual summaries add an annotated PNG per included marker with a maximum long edge of 1,024 pixels. Times refer to the full video. Selecting one ID for copying retains shared context. Regular summaries allow up to five highlighted IDs, 600 context characters and, per marker, 900 note characters, three shapes in percentage coordinates, six diagnostic groups and 500 caption characters.

For overlapping windows, events are assigned to the nearest included marker. Subtitle matching uses the cue midpoint and breaks ties in favor of the first marker. The nearest cues are selected first and displayed chronologically. Diagnostic groups are ordered by severity and maximum duration, using the timestamp of the longest event. Omissions are shown in the text.

## Smart Review Package

RC6 uses the same relative paths in the folder and ZIP. `START-HERE.md` links the workflow to `REVIEW.md` and its numbered continuation pages. Cards live under `observations/`. Optional files use `screenshots/`, `clips/` and `diagnostics/TRACES.md`. A duplicate image refers to an earlier file. A clip has its own source start and marker offset. The full recording stays local.

`timeline.json` version 1 records the time basis and chronological items. Each item contains its display ID, original marker time in milliseconds and relative card path. Optional fields link the source interval, selected SRT cue numbers, up to three recent click times, representative diagnostic times, images and clips. Image times identify the nearest source presentation timestamp (PTS) used for the Windows thumbnail request when supported. Otherwise they identify the requested time only. Decoding can round to a nearby frame. The timeline never infers time from the nominal capture rate.

`transcript.srt` holds only excerpts selected by the same budget as the cards. With a single ID and explicit word detail, `transcript.words.json` records estimates for available words. A missing boundary means unknown. Local `speech-*.local.srt` and `.cluetape-speech.json` stay beside the original. The latter binds local speech to the session and marker IDs. Excluded markers cannot give automatic captions to an overlapping neighbor. Text masks suppress word details. Protected sessions omit speech, media, click and trace data.

## Assistant handoff

The [assistant workflow](CODEX-CLAUDE.md) creates a separate export. `REVIEW.md` is an index, with `INDEX-02.md` and later pages as needed. Index pages and the independent chat draft are bounded in UTF-8 bytes. The draft is for copying only. In the flat format each selected ID gets a file such as `R002.md` pointing to its own evidence. A narrow selection retains its ID and assigned observations. `CONTEXT.md` and `TRACES.md` are optional. No raw event log, technical clip index or full video is included in an assistant handoff.

A PNG may share the filename of an earlier marker when its encoded bytes are identical. A cropped image covers only the inward-rounded first box. Its card preserves the marker time and coordinates in the original frame. Clip positions are relative to the beginning of each clip. Optional mouse summaries contain assigned counts and at most three left clicks per marker.

A complete, unmasked text handoff can become a baseline on request. The private file stores the session ID, a digest of shared settings and evidence, and a mapping from stable marker IDs to display codes and card digests. The short identifier is a reference for the recipient. A changes-only export includes new and visibly changed cards, counts unmatched earlier markers and can refer to context in the explicit baseline. It cannot replace that baseline. Never infer a fix from a missing card. The local hashes are private metadata and should stay in the session folder.

## Full clip archive

| Entry | Contents |
| --- | --- |
| `REVIEW.md` | Human-readable context, IDs, original and clip times, notes, diagnostics and available captions |
| `index.json` | Structured index with an `items` array and export settings |
| `R001.mp4` | Interval around the first included marker |
| `R001.png` | Annotated frame for the same marker |
| `R001.jsonl` | Clip-relative events when available and selected |
| `full.mp4` | Optional complete recording, requiring explicit confirmation |

Export IDs such as R001 are reassigned chronologically. The index includes optional `sessionId` and `items[].markerId` GUIDs for matching revisions of the same session. Briefs omit these identifiers.

For `sourceMs=14320`, `fromMs=6320` and `untilMs=26320` the marker occurs at `clipMs=8000`. Intervals include the first instant and exclude the last. Add `fromMs` to a clip event's `ms` to recover original time. Overlapping clips may contain the same event. SRT timings are clamped to the clip while overlapping cue text stays intact.

`observations` reports callback count, maximum interval and exported mouse input count. `diagnosticsLost` reports losses declared by attached traces. Optional `detail` and `mouseUnavailable` describe capture coverage. `web[].track` identifies the source within that export only. For compatibility, `web` also contains consoleLog, consoleWarn, consoleError, fetch, xhr, terminalLine, terminalError and terminalWarning. Events are included by start time and retain their original duration.

Disabling events omits JSONL files. Remove attached traces and SRT separately. Excluding audio or even one marker blocks inclusion of the entire original. Excluding a marker alone cannot censor visible content or speech in overlapping clips. Review labels and notes as carefully as the media.
