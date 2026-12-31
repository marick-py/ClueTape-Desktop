# Changelog

Versions ending in `-rc.N` are release candidates. [Windows downloads](https://github.com/marick-py/ClueTape-Desktop/releases) · [Release process](docs/RELEASE.md)

## 1.0.0-rc.7 · Case review candidate

- Add manual sessions, a floating case card, numbered attachments, inline mentions and editable comments.
- Keep original photos private and export flattened crops, masks and drawings. Record a clip or independent voice note on demand.
- Add experimental silent Replay and Continuous history, opt-in local speech and selected trace summaries.
- Preview a verified case package and copy a request for a local agent or chat. Keep existing timeline sessions and startup defaults.
- Physical device qualification is pending. See [the case review guide](docs/CASES.md).

## In progress · 1.0 validation

- Prepare an optional local handoff on Stop. Use guided CPU speech setup, timed voice notes, targeted images and restore local speech without rerunning recognition.
- Start assistant reviews with the Smart Review Package. Read a bounded index, follow relative card links and inspect selected speech, presentation timestamps, clicks and diagnostics on one timeline.
- Enable scroll commands on menu opening, decode image previews from the ZIP and point local review requests at the exported folder.
- Use the finalized movie duration for new fragmented captures so Windows can seek through the last fragment and compensate for the initial lead-in.
- Estimate remaining time, choose a low-space warning and track updates, disk writes and saved notes independently.
- Verify a new video on read-back. Offer a separate recovery copy for incomplete fragmented recordings.
- Resume review locally with sharing off. Use Ctrl+L to loop around a marker.
- Compare the first box at two labeled times, see incremental evidence sizes and inspect the actual ZIP before sharing.

## [1.0.0-rc.5](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.5) · ClueTape and focused handoffs

- OrmaLoop is now ClueTape. Launch `portable/ClueTape.exe` or use `Add to Start.cmd`. Existing recordings stay in place.
- Choose a capture log and starting detail level before recording. Clicks and scrolling are the default. Markers only skips the event file.
- [Codex and Claude](docs/CODEX-CLAUDE.md) adds standalone messages, a paged index, ID-specific exports, search, text masking, local prompts, ZIP attachments and optional changes against an explicit baseline.
- Start with text. Set a limit directly in the editor. Clip audio, raw events and the full recording require explicit choices.
- Choose visual evidence by need. Preview marker frames locally, crop the first box or share error markers only. Reuse identical PNGs.
- Record expected and reported results. Sample four frames around a click and inspect nearby events before adding an observation to the review.
- Check frame timing in the bundled video. With FFmpeg configured, try an optional lossless timing adjustment when importing MP4 files that show early frames.
- Press Ctrl+J to search events by source, time, status or label. Jump to the video or place a marker at the match.
- Import network timings and HTTP statuses from a local Chrome or Edge HAR file without modifying the website.
- Configure browser and terminal traces, check dropped and filtered events, align clocks by reference and attach traces to imported videos.
- On Stop, save events and markers independently of final video encoding. Recover saved notes when the video fails verification.
- See separate microphone and PC audio meters. Enabled devices stay fixed during recording. A disconnection stops the session.
- Detect long gaps and infrequent video updates. Pin ScreenRecorderLib to 6.6.0 and add file-only encoder checks. Review the [known limitations](docs/VERIFICATION.md#native-encoder-regression) before longer recordings.
- [Keyboard-only sample review](docs/GUIDE.md#keyboard-only-sample-review) and compact layouts that keep the preview readable. Compare labeled action sequences and limit the copied differences.
- **More settings → Save setup** remembers optional capture preferences without saving audio devices or sources. A refreshed five-second test pattern uses the Film Detective logo and keeps its silent stereo track.
- Keep global keyboard shortcuts free for other apps with an optional panel-only mode. See the time of a live note while typing.
- Browse local sessions with Ctrl+O and filter by date, name, source or status. The editor keeps the library label separate from shared context.
- The source list expands with the window. Larger live thumbnails with Ctrl+L, searchable multi-selection for handoffs, themed scrolling, menus and confirmations. Destructive confirmations default to Cancel.
- English interface, commands, accessibility labels and generated reports. Existing libraries and legacy trace formats remain readable.
- Film Detective is the ClueTape logo. The repository and community resources now use English.
- Contribution guides and issue forms. [Watch the 12 RC5 walkthroughs](docs/DEMO.md).
- Automated Windows checks and ZIP packaging with an internal manifest and external SHA-256 checksum.

[Verification record and remaining hardware checks](docs/VERIFICATION.md)

## [1.0.0-rc.4](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.4) · OrmaLoop

- ReviewKit became OrmaLoop. Existing sessions remain readable.
- Five-second test recordings, recording quality checks and recent click and error search.
- Compare reviews and copy the differences.
- Persistent private intervals block media export. Sessions with active rules use schema 2, which older versions cannot open.
- Export limits and text templates for tickets, checklists, support requests and proposed tests.

Voice quality, optional audio mixing and mixed-DPI displays still need real-device checks. [Measurements and limitations](docs/VERIFICATION.md)

## [1.0.0-rc.3](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.3) · ReviewKit

- Window and display previews, search and recording profiles.
- Selective export of text, screenshots or clips. Optional web and terminal traces.

## [1.0.0-rc.2](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.2) · ReviewKit

- Windows x64 build with recording, review, annotation and per-marker export.
- Synthetic sample video, local verification and Start menu shortcut.
