# OrmaLoop roadmap

[Follow progress toward 1.0](https://github.com/marick-py/OrmaLoop-Desktop/issues/6) · [Suggest an idea](https://github.com/marick-py/OrmaLoop-Desktop/discussions/categories/ideas)

The baseline below is RC4. Proposed work should preserve explicit selection, local processing and text-only export without decoding video frames.

| Need | Available in RC4 | Next step to evaluate |
| --- | --- | --- |
| I marked a problem late | Find a recent click, labeled web click or error in the preceding 15 seconds and move the marker manually | Check performance on long logs |
| I clicked repeatedly | Flag three nearby clicks in two seconds or clicks on the same web label. Warn about losses and missing data | Limit optional visual analysis to the chosen interval and distinguish waiting from a missed response |
| Did the fix work? | Compare timing, notes and compatible events with a previous export | Add explicit expected outcomes and action sequence alignment |
| Reduce AI input | Copy by ID. Choose from three formats. Limit text, PNGs, pixels, duration and diagnostics | [Measure exact PNG reuse](https://github.com/marick-py/OrmaLoop-Desktop/issues/3) while preserving IDs, timestamps and annotations |
| Avoid repeating context | Stable marker identifiers and copyable differences | Optional local delivery history and verified baseline reuse. A missing marker alone cannot prove a fix |
| Check recording quality | Five-second trial, playback, event losses and dark-frame sampling | Validate voice and audio mixing on physical devices |
| Keep a moment private | Persistent intervals block all media and attachments. Only outside markers can leave as text | Consider selective media only after verifying masking, audio and overlapping metadata |
| Get help | F1, a sample video and a plain-language support request | Guide occasional users through review before sharing |
| Reuse a report | Ticket, checklist and test proposal templates | Generate instructions with only the requested frames |
| Combine evidence | One video source, up to six web or terminal traces and optional Android mirroring with scrcpy | Align additional authorized clocks only with explicit offset and uncertainty |

Compare losses, timing and resource use for recording changes. For reports, measure bytes before the first useful evidence, characters, images, pixels, seconds and omissions. Keep capture user-initiated and local.
