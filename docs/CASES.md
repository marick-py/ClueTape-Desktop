# A review in two screenshots

**RC7 is a Windows test candidate.** The published RC5 download shows the earlier [timeline workflow](GUIDE.md). For RC7 use a verified candidate build or follow the [build steps](TESTING.md). Use a synthetic window and leave sensitive apps closed for a first test.

## Start with one window

1. Open ClueTape, select **Windows** and check the thumbnail. **Screens** captures everything visible on a display, including notifications.
2. Keep the microphone and PC audio off for a silent trial. **Start review** opens the review library. If you skip source selection, only notes, imports and any explicitly enabled voice input are available.
3. Pick a project name. Accept or change the session name and choose **Start Manual review**. To return to saved cases, select a session on the right instead. Changing the library folder leaves old reviews where they are. Use a private local folder outside cloud sync.
4. Move the floating card by its top edge. Recording is off. Use **Expand** to see a case or **+ Case** to begin with text.

## Capture and explain

| Default shortcut | Action |
| --- | --- |
| Ctrl+Alt+P | Freeze the selected source. Press Enter for the full view or drag a crop. |
| Ctrl+Alt+V | Choose a video region, start recording, then press again to stop. |
| Ctrl+Alt+M | Start or stop a private voice note if you selected a microphone. |
| Ctrl+Alt+S | Stop active capture. The review stays open. |
| Ctrl+Alt+B | Save a recent interval while History is active. |

Change the five letters in the library or disable global shortcuts in the main window. The card buttons remain available when a shortcut conflicts. The timeline recorder has its own shortcuts.

Capture an overview of a form. Select **Arrow**, **Box** or **Pen**, point to a detail and accept. Capture a second view of the same form after pressing Save. You now have **@1** and **@2**. Type “The status in @1 should remain visible after saving in @2.” Type `@`, browse with ↑ and ↓ and press Tab to complete. Ctrl+Enter saves the note. The latest attachment is a suggestion.

- Click a photo to change its crop or masks. Use **Show full source** to correct the crop, Ctrl+Z to undo and **Redact** for a solid mask. The private library keeps the original. Check the flat PNG in the package preview.
- Click **Edit** or **Delete** below a comment. Undo restores the last deleted comment in the open review. A draft stays local until you post it. **Finish case** posts a nonempty draft. End leaves a draft unposted.
- Click **Finish case** and start another one. Expand the card and choose a previous case from the list to add evidence. Switches stop that case’s voice note and manual clip. Explicitly armed History continues across cases. Check the saved interval for unrelated work.
- Use **Attach** for PNG, JPEG, WAV or MP4 files. Imported media is timed at import. Approved imported movies and audio are rendered into new files during export.
- **Folder** opens the private archive. Never give that directory to an agent or recipient.

## Video and voice

Manual video records the selected area. The PC audio setting applies to manual clips. The microphone is separate. During recording, choose an arrow, box or pen and draw once. Drawing commands carry video-relative geometry and timing in the exported timeline. The clean MP4 does not contain the drawing layer. Cursor emphasis, click indicators, spotlight and laser are temporary presentation aids. Brief clicks may escape sampling. Live zoom is pending. Photo crop zoom is available.

For a voice note, select the microphone before starting the session. Press **Voice**, speak and press again. One voice note can span several captures of the same case. Open it for playback and select any attachments it describes. Save the links explicitly. Saying an attachment number does not create a reference.

**Speech** on the voice tile starts optional local transcription. First use can download the checked engine and model with permission. Review the result in the voice note. Correct a phrase and save. Edited phrases keep their range and lose word estimates. A failed or canceled run leaves the original audio intact. Check technical names yourself. Selecting a voice file for export can include audible private details independent of its transcript.

## Save a moment that just happened

Use **History** *before* reproducing the issue. Choose 10, 30 or 60 seconds and explicitly start one of two experimental silent modes.

- **Replay** retains encoded fragments in memory, up to 96 MiB of payload. A save can temporarily pin one more interval. Stopping releases unsaved history.
- **Continuous** also writes a full private MP4. **Save last** makes a separate clip. The full recording stays local.

The capture is the entire selected source. These modes do not require a microphone. The encoder can delay completed fragments. Save waits briefly and uses complete decodable frames inside the available interval. A byte limit, a keyframe boundary or encoder delay can shorten it. Check the start and end shown after saving. An unsupported stream stops with a warning. Manual mode cannot recover earlier events. Choose **Record timeline** for the separate long-form workflow with markers and optional mixed audio.

## Optional diagnostics

After stopping capture, select **Trace** to attach a summary from a compatible [web, terminal or HAR file](INTEGRATIONS.md). Use the same clock and current review. ClueTape looks for warnings and errors from ten seconds before to five seconds after the most recent eligible capture in the active case. Review the suggested signals first. Up to twelve remain, with severe failures prioritized. Timing is approximate. Proximity does not prove a cause. No raw terminal text, payloads, headers or URLs are required. The session can have only one current summary per case.

## Deliver deliberately

1. Choose **Review & share**. Pick the cases and files. Audio and video start unchecked each time. Enable transcripts and trace summaries only if needed. Type private intervals in milliseconds, one `start-end` per line. Any overlapping file is omitted as a whole. A private range disables diagnostics. Review free text, titles, project instructions, narration and every visual derivative for details a time range cannot remove.
2. Select a request preset or write your own, then set the reply language. Pick Quick, Review or Technical. Control image count, media seconds and text-only delivery. Click **Build preview**. Check **REVIEW.md**, the case reports and every file you intend to send. The figures measure bytes, pixels and media time. Billing varies by model and provider.
3. Change the selection and rebuild to see the difference. **Save folder and ZIP** creates matching verified copies. Prior exports remain unchanged. Review those separately after a privacy edit.
4. For a local agent, use **Copy local request** after saving. For chat, use **Copy for chat** and attach only the verified ZIP. ClueTape does not contact the recipient. Start with **START-HERE.md** and **REVIEW.md**. Read individual reports before larger media.

## Validation boundary

See [verification](VERIFICATION.md) for what has run. Check source selection, covering windows, display scaling, native shortcuts, device loss, voice quality, timing and long-session behavior on your own test system before relying on this candidate. Interrupted files remain private. Inspect recoverable files on reopen. Never overwrite your working installation or old library to try this version.
