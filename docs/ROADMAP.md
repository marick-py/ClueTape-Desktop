# ClueTape roadmap

[Follow progress toward 1.0](https://github.com/marick-py/ClueTape-Desktop/issues/6) · [Suggest an idea](https://github.com/marick-py/ClueTape-Desktop/discussions/categories/ideas)

**[See the 10 priorities for 1.0 and 65 ideas for later](https://github.com/marick-py/ClueTape-Desktop/issues/9)** · Use the CT number to discuss a proposal. Approval and verification are tracked separately.

## Review as you work

The goal for 1.0 is a single pass through the app. Speak naturally, point at the screen and flag issues as they happen. Editing afterward stays optional.

**Available in RC5** — Record a microphone, bookmark speech, draw arrows and boxes, type notes and classify issues during capture. You can add an external SRT and choose evidence manually.

**Under validation in RC6** — Process speech locally, align it with markers, drawings and clicks, and keep useful observations even when there is no marker. Suggest a concise report with relevant screenshots and fewer duplicates. Let the reviewer inspect exclusions and choose what leaves the PC. Keep transcription and model calls out of the recording path.

A useful test is a 30-minute spoken review with several marked issues and one unmarked comment. Check recording quality, speech alignment, privacy and the size of the suggested handoff. The reviewer should be able to share the result without replaying the session or retyping comments.

## Release checks and improvements

The current candidate is RC5. The [approved 1.0 scope](https://github.com/marick-py/ClueTape-Desktop/issues/9) tracks ten improvements separately from the release checks. Preserve explicit selection and local processing. A normal text handoff should require no image decoding or scan of the mouse log.

| Need | Available in RC5 | Next check |
| --- | --- | --- |
| I marked a problem late | Find the last click, labeled web click or error in 15 seconds and move the marker manually | Validate responsiveness on long logs |
| I clicked repeatedly | Flag repeated clicks and compare four frames around a click on request | Check brief menus, animations and dark scenes. Never infer a cause from movement alone |
| Did the fix work? | Compare matched steps, timing, requests, errors, expectations and reported results | Validate different workflows and ambiguous action sequences |
| Reduce assistant input | Five recording log choices, three first-read limits, budgets, chosen IDs, cropping and exact PNG reuse | [Test additional image cases](https://github.com/marick-py/ClueTape-Desktop/issues/3) without losing drawings or timestamps |
| Avoid repeating context | Explicit baseline and changes-only text handoff | Evaluate multi-revision history against its storage and complexity |
| Check recording quality | Trial, playback, event losses, dark-frame sampling and text recovery after interruption | Check low-motion finalization, voice, mixing and physical displays |
| Keep a moment private | Private ranges block media and attachments. A text handoff can hide literal phrases | Verify masking and overlapping media before considering selective exports |
| Get help | F1, a sample video, chat draft and plain-language support request | Check with first-time users |
| Reuse a report | Tickets, chronological checklists and test proposals with optional evidence | Validate instructional steps from real workflows with permission |
| Combine evidence | One video source, six optional traces, manual synchronization, estimated uncertainty and optional scrcpy mirroring | Measure clock drift and device timing on authorized hardware |

Measure losses, timing and resource use for recording changes. For reports, track bytes before evidence, characters, images, pixels, seconds and omissions. The [demo gallery](DEMO.md) uses fictional data. Keep new examples reproducible and include the version, transcript and accessible images.
