# ClueTape demo library

[Open the video gallery](https://marick-py.github.io/ClueTape-Desktop/) · [User guide](GUIDE.md) · [Windows downloads](https://github.com/marick-py/ClueTape-Desktop/releases)

**Start with a live review.** [Choose your window](https://marick-py.github.io/ClueTape-Desktop/#source), then [use the recording shortcuts](GUIDE.md#record-and-annotate) to speak, draw and mark issues while working. The sample and arrow videos demonstrate optional editing after capture.

Twelve short, silent walkthroughs recorded from the Windows RC5 interface with scripted interactions. All examples use synthetic data. Harbor is a fictional test app. Demo 03 cuts from the test button to a five-second window recording made separately with the RC5 capture engine. Browser and terminal events are examples for the same recording. The mint pointer and instructions are presentation aids. No microphone or system audio was captured.

Select a screenshot for the full-size image or watch in the gallery to jump between steps. Each video has English instructions, captions and a transcript.

## Capture

### 01 · Your first review

Use the built-in sample to create your first marker. You can try it without recording your desktop.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#first-review) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/01-first-review.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/01-first-review.vtt) · 19 seconds

[![The ClueTape quick guide with a button to try the sample video.](https://marick-py.github.io/ClueTape-Desktop/media/01-first-review.png)](https://marick-py.github.io/ClueTape-Desktop/media/01-first-review.png)

<details>
<summary>Transcript</summary>

- **0:00** — Press F1 or open Quick guide. You can try the editor without recording.
- **0:03** — Choose Try sample video to open the bundled five-second clip.
- **0:06** — Play the sample and watch the frame counter.
- **0:09** — Pause at two seconds and press M to add a marker.
- **0:11** — Describe the change you want to see.
- **0:15** — Your first marker is ready. Open AI preview to review the text.

</details>

### 02 · Choose the right window

Find the right app by title, inspect the live preview and control what is visible when you switch to Screens.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#source) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/02-source.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/02-source.vtt) · 19 seconds

[![The Windows picker showing three synthetic app windows and a larger Harbor preview.](https://marick-py.github.io/ClueTape-Desktop/media/02-source.png)](https://marick-py.github.io/ClueTape-Desktop/media/02-source.png)

<details>
<summary>Transcript</summary>

- **0:00** — Start with Windows to keep other apps out of the recording.
- **0:02** — Select Harbor. Check the larger preview before recording.
- **0:05** — Select Large or press Ctrl+L to make window thumbnails easier to read.
- **0:09** — Press Ctrl+F and filter by window title.
- **0:11** — Turn off thumbnails before switching to a shared display.
- **0:14** — Screens lists whole displays. Nothing is selected automatically.
- **0:17** — Back on Windows, confirm just one source.

</details>

### 03 · Run a five-second test

Run the short recording check with audio off. Review the result before committing to a longer session.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#test-capture) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/03-test-capture.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/03-test-capture.vtt) · 15 seconds

[![The review editor playing back the five-second Harbor test recording.](https://marick-py.github.io/ClueTape-Desktop/media/03-test-capture.png)](https://marick-py.github.io/ClueTape-Desktop/media/03-test-capture.png)

<details>
<summary>Transcript</summary>

- **0:00** — Choose a test window. Leave microphone and system audio off.
- **0:02** — Select Test 5 s. The trial stays in your local library.
- **0:05** — After the five-second check, look for the test window in Review.
- **0:08** — The recording opens in Review. Play it back before a longer session.
- **0:11** — Check that the right window and the entire action are visible.

</details>

### 04 · Point to the problem

Add a marker to a failed save, explain what should have happened and point directly to the error.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#annotation) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/04-annotation.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/04-annotation.vtt) · 18 seconds

[![A red arrow in the ClueTape editor points to the failed save message in the Harbor test app.](https://marick-py.github.io/ClueTape-Desktop/media/04-annotation.png)](https://marick-py.github.io/ClueTape-Desktop/media/04-annotation.png)

<details>
<summary>Transcript</summary>

- **0:00** — Find the moment when saving fails.
- **0:02** — Pause on the error. Add a marker with M.
- **0:04** — Describe what actually happened.
- **0:08** — Add the expected result so someone else can test it.
- **0:12** — Select Arrow and drag toward the error message.
- **0:14** — Export the annotated PNG. The original video stays untouched.

</details>

## Investigate

### 05 · Recover a late marker

Find an earlier click, compare four nearby frames and move a late marker back to the action.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#look-back) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/05-look-back.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/05-look-back.vtt) · 20 seconds

[![Look back results with the selected click and a local response check.](https://marick-py.github.io/ClueTape-Desktop/media/05-look-back.png)](https://marick-py.github.io/ClueTape-Desktop/media/05-look-back.png)

<details>
<summary>Transcript</summary>

- **0:00** — Marked the bug late? Open Analysis and privacy.
- **0:03** — Look back through the last 15 seconds of local events.
- **0:05** — Pick the click that came before the error.
- **0:08** — Check response compares four frames. Review the evidence yourself.
- **0:11** — Go to the selected instant to review the action.
- **0:14** — Check the video before moving the marker.
- **0:17** — The marker now points back to the click.

</details>

### 06 · Trace a failed request

Set up the development module and attach a web trace. Follow a synthetic HTTP 500 response to its place in the video.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#web) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/06-web.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/06-web.vtt) · 27 seconds

[![Web trace setup with controls for action filtering and the event limit.](https://marick-py.github.io/ClueTape-Desktop/media/06-web.png)](https://marick-py.github.io/ClueTape-Desktop/media/06-web.png)

<details>
<summary>Transcript</summary>

- **0:00** — Open Traces and choose the web module for your development page.
- **0:03** — Collect actions and errors. Set a small event limit.
- **0:06** — Use the snippet in development. Download the trace before reloading.
- **0:10** — After recording, attach the saved web JSON to the matching review.
- **0:13** — Check the overlap. Only adjust timing when you have a known reference.
- **0:16** — Search for HTTP 500 and choose Go to event.
- **0:19** — The playhead moves to the start of the failed request.
- **0:22** — R002 includes the HTTP status and timing without a request body.

</details>

### 07 · Pair terminal output with video

Choose a PowerShell filter and attach timestamped severity events without copying the terminal text into a report.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#terminal) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/07-terminal.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/07-terminal.vtt) · 27 seconds

[![Terminal setup showing a PowerShell suffix and selectable event limits.](https://marick-py.github.io/ClueTape-Desktop/media/07-terminal.png)](https://marick-py.github.io/ClueTape-Desktop/media/07-terminal.png)

<details>
<summary>Transcript</summary>

- **0:00** — Open Traces and choose a PowerShell command that emits plain text.
- **0:03** — Start with errors only and cap the number of events.
- **0:06** — To include warnings, change the filter. Append the suffix to your test command.
- **0:10** — Attach the matching JSONL file. This example uses synthetic events.
- **0:13** — Check the overlap. Only adjust timing when you have a known reference.
- **0:16** — Search for error and choose Go to event.
- **0:19** — The playhead moves to the approximate time of the error.
- **0:22** — Review the event time and severity. Raw terminal lines stay out of the report.

</details>

### 08 · Check a recording before sharing

See how a dark opening triggers a warning. Compare three samples with a deliberately black clip.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#quality) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/08-quality.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/08-quality.vtt) · 22 seconds

[![Quality check results for the test window and its three sampled frames.](https://marick-py.github.io/ClueTape-Desktop/media/08-quality.png)](https://marick-py.github.io/ClueTape-Desktop/media/08-quality.png)

<details>
<summary>Transcript</summary>

- **0:00** — Start in Review and open Analysis and privacy.
- **0:02** — Check the recording dimensions, audio settings and event losses.
- **0:05** — Run the three-frame brightness check on this PC.
- **0:08** — One sample is dark. Replay the start to see when the window appears.
- **0:12** — Here the opening is black. Replay the action to check what was captured.
- **0:15** — Compare that result with a deliberately black test clip.
- **0:18** — All three samples are dark. Check the source before recording again.

</details>

## Share and verify

### 09 · Turn one marker into a ticket

Turn one marker into a ticket or checklist. Find and hide a phrase before sharing the text.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#ticket) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/09-ticket.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/09-ticket.vtt) · 26 seconds

[![AI preview showing a focused ticket for marker R002.](https://marick-py.github.io/ClueTape-Desktop/media/09-ticket.png)](https://marick-py.github.io/ClueTape-Desktop/media/09-ticket.png)

<details>
<summary>Transcript</summary>

- **0:00** — Select the failed save in Review and open AI preview.
- **0:03** — Start with a short summary. The default copy limit is 2,000 characters.
- **0:06** — Narrow the text to R002. Other markers remain in the local session.
- **0:09** — Choose Ticket to package the observed and expected results.
- **0:13** — Switch to Checklist for repeatable steps. This only changes copied text.
- **0:16** — In Codex and Claude, choose Only R002 to keep the handoff focused.
- **0:19** — Find the phrase you want to hide. All included restores the other markers.
- **0:23** — Hide text removes that phrase from the handoff and blocks media.

</details>

### 10 · Fit the evidence into a budget

See why three screenshots exceed the Small limit. Keep the two useful images and inspect one before sharing.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#limits) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/10-limits.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/10-limits.vtt) · 19 seconds

[![The handoff dialog showing a preview of the selected PNG and the report limits.](https://marick-py.github.io/ClueTape-Desktop/media/10-limits.png)](https://marick-py.github.io/ClueTape-Desktop/media/10-limits.png)

<details>
<summary>Transcript</summary>

- **0:00** — In Codex and Claude, start with a local text preview.
- **0:03** — One image per marker produces three PNGs. Check the totals below.
- **0:06** — The Small profile allows two images. Export stops before rendering.
- **0:09** — Keep images for bugs, errors or drawings. The text keeps all three markers.
- **0:13** — Choose the R002 detail page and check its evidence.
- **0:15** — Inspect the small PNG before sending anything. No model was called.

</details>

### 11 · Keep a moment private

Protect a time range, reopen the session and verify that the next export contains only text from outside the range.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#privacy) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/11-privacy.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/11-privacy.vtt) · 20 seconds

[![A saved private range in the analysis dialog and its export restrictions.](https://marick-py.github.io/ClueTape-Desktop/media/11-privacy.png)](https://marick-py.github.io/ClueTape-Desktop/media/11-privacy.png)

<details>
<summary>Transcript</summary>

- **0:00** — Protect a time range when a recording includes a sensitive moment.
- **0:03** — Choose Private ranges and check both boundaries.
- **0:05** — Here the range covers the failed save and leaves two markers outside.
- **0:09** — Protect range saves the rule. Older exports and the original stay intact.
- **0:13** — Reopen the review. Only text from outside the interval can be exported.
- **0:16** — Review the remaining notes. This test ZIP contains only REVIEW.md.

</details>

### 12 · Share only what changed

Save the first handoff as a baseline. After a separate retest, update one outcome and preview only the difference.

[Watch in browser](https://marick-py.github.io/ClueTape-Desktop/#changes) · [MP4](https://marick-py.github.io/ClueTape-Desktop/media/12-changes.mp4) · [Captions](https://marick-py.github.io/ClueTape-Desktop/media/12-changes.vtt) · 20 seconds

[![The changes-only report showing one updated outcome and two unchanged markers.](https://marick-py.github.io/ClueTape-Desktop/media/12-changes.png)](https://marick-py.github.io/ClueTape-Desktop/media/12-changes.png)

<details>
<summary>Transcript</summary>

- **0:00** — Create a text handoff with all three markers for the first review.
- **0:03** — Use the shared report as your baseline. Choose it explicitly.
- **0:06** — After a separate retest, update the outcome for R002.
- **0:09** — Fixed is a reviewer decision. A missing marker alone cannot prove a fix.
- **0:12** — Return to Codex and Claude and switch on changes only.
- **0:15** — One marker changed. Two are unchanged. Share this with the baseline recipient.

</details>

[Back to the project](../README.md) · [Report a problem](https://github.com/marick-py/ClueTape-Desktop/issues/new/choose)
