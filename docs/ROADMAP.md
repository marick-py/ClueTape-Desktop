# ClueTape roadmap

[Follow progress toward 1.0](https://github.com/marick-py/ClueTape-Desktop/issues/6) · [Suggest an idea](https://github.com/marick-py/ClueTape-Desktop/discussions/categories/ideas)

**[See the 10 priorities for 1.0 and 65 ideas for later](https://github.com/marick-py/ClueTape-Desktop/issues/9)** · Use the CT number to discuss a proposal. Approval and verification are tracked separately.

## Review as you work

The goal for 1.0 is to document a problem while using the app and leave a teammate enough evidence to reproduce it. Open **Start review**, capture what matters, and write the case as you go. The default manual mode starts with recording off.

| Version | Status and scope |
| --- | --- |
| **RC5** | Published Windows x64 candidate. Record and mark a timeline, attach an SRT, and select evidence for a handoff. |
| **RC6** | Earlier validation build for local post-stop speech, timeline alignment, recovery and Smart Review packages. |
| **RC7** | [Case review candidate](https://github.com/marick-py/ClueTape-Desktop/blob/v1/case-review/docs/CASES.md) on `v1/case-review`. Preserves the timeline workflow. Physical capture and device checks are pending. |

### Case review in RC7

- **Manual capture.** Use the floating card to capture a still, a region clip or an independent voice note. Edit a photo with crop, arrow, pen, box and mask tools. Add a comment and cite numbered attachments with `@mentions`.
- **Optional history.** Experimental Replay holds recent silent video in a buffer of up to 96 MiB. Continuous also keeps a full private silent MP4 on disk. Save a separate moment to a case on request.
- **Optional context.** Transcribe a voice note locally on request. Use **Trace** to attach selected diagnostic summaries. Recording and transcription are separate operations.
- **Review and share.** Choose cases and attachments, preview the exact handoff, copy a request for a teammate or assistant, and save a folder and ZIP. Originals stay local. The recipient can start with the index and open the relevant reports and evidence as needed.

## Release checks and improvements

Before a stable release, verify case recovery after an interrupted save, photo crops and masks in the exported pixels, source changes and the actual intervals in clips. Exercise microphone input, long recordings, mixed-DPI displays and device loss on physical hardware with consent. Check that the folder and ZIP contain the same approved evidence and that text-only review can be prepared without decoding video or scanning raw input logs.

The [earlier 1.0 tracker](https://github.com/marick-py/ClueTape-Desktop/issues/9) records ongoing improvements to the timeline workflow.

| Need | Available in the RC5 timeline | Next check |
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
