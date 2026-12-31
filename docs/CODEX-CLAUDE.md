# Share a review with Codex or Claude

[Back to the guide](GUIDE.md) · [Capture traces](INTEGRATIONS.md) · [Read an export](REVIEW-PROMPT.md) · [File format](FORMAT.md)

Start with **one problem**. Choose a window, mark the problem, then describe what happened and what you expected. ClueTape assembles the evidence on this PC. It does not open a chat, call a hosted model or upload your session.

## Smart Review Package in RC6

Choose **Codex and Claude** or press **Ctrl+Enter** in the editor. Smart Review Package starts checked. Use **Quick** to limit the first index page to 1 KiB. Choose an ID to reduce the scope. **Copy for chat** still works in text mode. Clear the Smart switch for a flat handoff.

After **Create folder and ZIP**, check **Preview ZIP**. For a local agent, copy the request and point it only at the new export folder. For a chat, attach the ZIP or selected files yourself. No chat integration is required.

- Start with `START-HERE.md` and `REVIEW.md`. Follow one link such as `observations/R002.md`. Use the referenced PNG only for a visual question.
- Read `timeline.json` when sequence matters. The times refer to the original recording. Look up individual cue numbers in `transcript.srt`, which contains selected excerpts. To include word estimates, select a single ID, enable speech and choose **Estimated word times** when available. Unknown boundaries have no time values.
- Use **Review** or **Technical** for more speech and diagnostic detail. Check omissions. Logs, the source movie, local captions and runtime metadata stay out of this package. The separate technical clip export still offers explicit full video when allowed.
- Automatic preparation uses important images for bugs and drawings and summarizes logged left clicks. Connect external web or terminal traces in the editor and rebuild the handoff when needed. Every ZIP is a snapshot of its own selection.

**Watch a handoff** · [Create a ticket for one ID](https://marick-py.github.io/ClueTape-Desktop/#ticket) · [Limit images](https://marick-py.github.io/ClueTape-Desktop/#limits) · [Send only changes](https://marick-py.github.io/ClueTape-Desktop/#changes)

If the recipient can only read your chat, start with **Copy for chat**. If an assistant has access to a local folder, create the export and use **Copy request**. Pick the attachment option when sharing a ZIP so local paths stay on your machine.

## Try it in under a minute

1. Open the **Quick guide** with **F1** and load the sample. Pause near two seconds and press **M**.
2. Write “The counter stopped after Save” and set the expected result to “One more item in the cart”. These are fictional test notes. Set a result only when you have checked it.
3. Open **Codex and Claude**. Leave **Quick**, **Text only** and **Analyze the issue** selected.
4. Read **Chat message · copy only**. Choose **Copy for chat** and paste the text into your assistant. A chat draft stands on its own. It may abbreviate cards and report omitted IDs. Shortened cards prioritize the error, observation, expected result and nearby actions when available. The upper right shows the size of the selected page in UTF-8 bytes. Adjusting detail keeps that page selected if it is still available.
5. If the recipient needs a picture, select just that marker and **PNG for each marker**. Pick its card under **Preview**, choose **View PNG**, check the picture and choose **Copy PNG**. Paste it if your chat accepts images.

## Before recording

Under **Data and AI**, choose the extra information to keep. Every profile records video. Enable voice or PC audio separately. Turning off event logs leaves any visible cursor and text in the video. Keystrokes are never logged.

| Events to record | Use it for | Local log |
| --- | --- | --- |
| Markers only | A narrated walkthrough or visual notes | None |
| Clicks and scroll · default | Finding the action before a bug | Mouse buttons, scrolling and positions |
| Pointer path at 10 Hz | A drag or hover issue | Same actions and up to ten sampled moves per second |
| Frame times only | Checking a pause in capture | Recorder callback times without mouse events |
| Mouse and frame times | Investigating precise input and timing | Full mouse events and callback times, including available cursor positions |

The **For Codex and Claude** list sets a starting point for the assistant window. You can change it after recording. For a test site, command or application log, prepare [Traces](INTEGRATIONS.md) before the test. An export can omit anything you collected. It cannot reconstruct missing events.

## After recording

- Use **Analysis and privacy → Look back → Search local data** if you marked a problem late. Select a click, choose **Check response** and inspect the four local thumbnails. Select any of them to jump to that point in the video. **Add to context** includes that observation in the review only when you ask.
- Uncheck irrelevant markers. Use **Private ranges** for sensitive intervals. A private range disables media, captions, context, traces, click summaries and revision comparisons across the handoff. Outside markers can still contain sensitive notes, expectations, reported results and coordinates.
- In **Codex and Claude**, select a single ID, a group or all included markers. Use **Choose…** to search by ID, time, note or expected result and filter by category. Click a row or press Space to toggle it. Turn on **Show frames** for a small local picture next to each visible marker. These previews include drawings and do not change the export. Private ranges, a failed recording or active text masks disable them. **Clear shown** and **Select shown** affect matching rows only. Check the total and press **Use selection**. The editor keeps its original choices. Captions and signals assigned to a hidden ID stay out of the other cards. If you have several included markers, **Only R002** (or the active ID) focuses the one you selected in the editor. **All included** restores the full selection. Choose an analysis, checklist, ticket, support request or proposed test. A checklist follows the original order. Other requests prioritize errors and bugs. IDs stay chronological within the selection.
- Start with **Text only**. Review context and SRT excerpts are optional if already attached. **Summarize left clicks** reads the local log on request and keeps counts and the last three assigned click positions and times. It excludes the raw movement stream.
- Use **Ctrl+F**, type a phrase, and press **Enter** or **F3** to search the preview pages. **Hide text** replaces the literal phrase, ignoring case, before making text excerpts. Up to 12 single-line phrases are allowed. A conflict with shared report metadata can block the export. Check alternate spellings and split lines. **Reset masks** removes all replacements. Masks apply only in the current text handoff. Originals and earlier copies stay intact.

| Detail | Maximum UTF-8 bytes per index page or standalone chat | Note or expectation per ID | SRT excerpt | Diagnostic groups | Prior actions in context mode |
| --- | ---: | ---: | ---: | ---: | ---: |
| Quick | 1,024 | 400 | 200 | 2 | 1 |
| Review | 2,048 | 900 | 500 | 5 | 2 |
| Technical | 4,096 | 5,000 | 900 | 10 | 3 |

Each row sets an initial diagnostic choice when traces are attached. A manual selection overrides that choice. “No matching errors” refers only to the assigned trace data. Other events may have been filtered or lost. Include errors only, add preceding actions, use grouped events or exclude diagnostics. Context contains actions before or at the same timestamp as the highest-priority error. Equal timestamps are marked as uncertain. HTTP timings refer to the request start. Clocks may differ. The app cannot determine a cause from event order.

For a site without custom code, attach a [sanitized browser network log](INTEGRATIONS.md#network-requests-without-changing-a-website) to the editor. A code like H1 means the first file was a HAR. It can show a slow or failed request near a marker without identifying the endpoint. Keep the original file private. If needed, add a short generic step name to the marker.

The page limit controls the first read. **Export limit** separately caps all Markdown characters, image count, pixels, clip duration and diagnostic events across the folder. See [the limit table](GUIDE.md#keep-the-report-small). The independent chat draft also respects a smaller active text budget. A folder may exceed its budget even when its chat draft fits. These measurements do not predict model charges.

If the draft says **Few video updates**, check the original video before describing a click as unresponsive. A still scene or a slow capture can produce the same warning. An error near a click helps narrow the search. Confirm the connection in the application before recommending a fix.

## Choose evidence

| Choice | Result |
| --- | --- |
| Text only | An index, relevant details per ID and optional shared context or trace coverage. No renderer runs. |
| PNG for bugs, errors or drawings | Images only for bugs, observed errors or markers with drawings. |
| PNG for each marker | Annotated images. Choose a 512, 768 or 1,024 px long edge. Smaller inputs keep their size. |
| PNG · first box only | Just the interior of the first rectangle, without its border or drawings. A marker without a rectangle gets text only. Check the crop before sharing. |
| Clip and PNG per marker | Clips at source size and full-size annotated PNGs. Explicitly enable clip audio if needed. The time before and after each marker comes from the editor. |

Identical PNG files share one copy in the handoff. Each marker keeps its own time and reference. Limits use the count **before** deduplication so oversized selections can be rejected without rendering. Overlapping clips can expose nearby speech and actions even when a neighboring marker is unchecked.

### Compare the same area

Draw a box, select one marker and choose **Before and after · first box**. Open the ID card. **Before** and **After** show the first box without its border, up to two seconds on each side inside your selected interval. The card includes both sample times. Identical images share a file. No clip or sound is included. This option requires a usable interval on both sides of the marker.

Watch the change line as you adjust your selection. It compares UTF-8 bytes of the Markdown pages, planned PNG count and megapixels, and seconds of clips with the last valid preview. The text count excludes attachments and the standalone chat draft. It does not predict ZIP size or model charges.

## Share a folder or attach files

Use **Preview ZIP** after creating the handoff. It lists exactly what is in the saved archive, including file sizes. Read pages and inspect PNGs directly. Selecting a video checks it against the ZIP before allowing local playback. Check the scope for omitted markers, audio and logs. Inspect the separate request before you paste it.

Use **Create folder and ZIP**. It produces a new export and opens sharing instructions. Choose one route.

- **Codex or Claude Code · local folder**. Use **Copy request** when the assistant has access to that folder. The text includes its local path. By default the request asks for analysis only. Check **Ask the assistant to fix and test the issue** only if you want project changes.
- **Chat · attach files**. This request omits the local path. Use **Copy ZIP**, paste the attachment, then **Copy request** and paste the text. If your chat cannot read ZIP files, use **Open folder** and attach `REVIEW.md` followed by just the relevant ID files. Check each attachment before sending.

Keep the private session folder on your PC. Sharing both the archive and all its contents duplicates the evidence. A recipient can start with `REVIEW.md`, follow the index only if needed and request additional context using a marker ID.

## Share only what changed

After creating a complete, unmasked text handoff, choose **Use as baseline** only if the recipient has that export. The session keeps a local reference containing IDs and hashes. The short code identifies the version of the review.

After editing this session, choose **Changes only** if the recipient has the matching code. The update lists new or changed visible cards, with a count of earlier markers that no longer match. Unmatched markers may have been excluded. They do not prove a fix. Shared context is omitted when unchanged. An update requires the original baseline and cannot become the next baseline. If in doubt, create a complete text handoff.

To compare **different recordings**, use **Analysis and privacy → Before and after** with an earlier clips export and repeat the same unique note and category for each step. The app compares observed evidence. Verify the actual outcome separately.
