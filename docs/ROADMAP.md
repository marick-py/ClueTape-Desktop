# ClueTape roadmap

[Follow progress toward 1.0](https://github.com/marick-py/ClueTape-Desktop/issues/6) · [Suggest an idea](https://github.com/marick-py/ClueTape-Desktop/discussions/categories/ideas)

**[See the 10 priorities for 1.0 and 65 ideas for later](https://github.com/marick-py/ClueTape-Desktop/issues/9)** · Use the CT number to discuss a proposal. Approval and verification are tracked separately.

## Review as you work

The goal for 1.0 is to document a problem while using an app and leave a teammate enough evidence to reproduce it. Open **Start review**. Move or collapse the floating card to keep the app in view. Finish a case and keep going, or reopen it later to edit or share it.

| RC7 mode | When to use it | What stays on your PC |
| --- | --- | --- |
| **Manual · default** | Take a screenshot, mark it up and write a comment such as “Compare @1 with @2”. A case can contain just text. | Recording is off until you start a clip or independent voice note. The library keeps the originals. |
| **Replay · experimental** | Turn on **History** before a hard-to-repeat problem. Use **Save last** to attach a recent moment. | A silent rolling buffer holds up to 96 MiB of encoded video. A save can temporarily retain one additional interval. Stopping releases unsaved history. |
| **Continuous · experimental** | Keep a full private recording while saving individual moments to cases. | The same silent buffer plus a private MP4 on disk. Only selected clips can enter the package. |

### Smart Review Package

Select cases and attachments, then review the preview. Voice transcription runs locally on request. **Trace** can add selected diagnostic summaries. Audio and video start unchecked each time you open **Review & share**.

Save a folder and matching ZIP. A teammate or assistant starts with `START-HERE.md` and `REVIEW.md`, opens a case by ID and follows its references to the selected evidence. The exported `timeline.json` links evidence and timestamps. Keep original sessions private.

### Version status

| Version | Status and scope |
| --- | --- |
| **RC5** | The Windows timeline build shown in the [12 demos](https://marick-py.github.io/ClueTape-Desktop/#gallery). Speech excerpts require an external SRT. |
| **RC6** | Earlier [review and recovery branch](https://github.com/marick-py/ClueTape-Desktop/tree/v1/review-and-recovery) for local post-stop speech, timeline alignment, recovery and Smart Review packages. |
| **RC7** | [Windows pre-release](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.7) with [case review](https://github.com/marick-py/ClueTape-Desktop/blob/v1.0.0-rc.7/docs/CASES.md) and the existing timeline workflow. Physical capture and device checks are pending. |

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
