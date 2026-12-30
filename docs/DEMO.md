# Twelve ways to try ClueTape

[Home](../README.md) · [Guide](GUIDE.md) · [Media tracker](https://github.com/marick-py/ClueTape-Desktop/issues/4)

**Video and screenshot slots are reserved for the finished interface.** Until then, try these scenarios with the bundled sample, a test window and fictional data. Durations are targets for the planned videos.

## Capture

| Scene | Try this | Check the result | Video | Screenshot |
| --- | --- | --- | --- | --- |
| 01 · First launch | Start ClueTape, press F1 and choose the sample | The video opens without recording your desktop | 20 s · planned | Pending |
| 02 · Right source | Search with Ctrl+F, enlarge thumbnails with Ctrl+L and switch between windows and displays on a test desktop | The preview follows your selection. Turn off thumbnails and verify they disappear | 25 s · planned | Pending |
| 03 · Quick test | Choose a synthetic window and start the five-second test | Recording stops automatically and opens in the editor. Startup can add time | 15 s · planned | Pending |
| 04 · Point it out | Pause the sample at two seconds, add a marker and draw an arrow at the counter | The PNG shows the arrow. The source video stays intact | 25 s · planned | Pending |

## Investigate

| Scene | Try this | Check the result | Video | Screenshot |
| --- | --- | --- | --- | --- |
| 05 · Late marker | Enable mouse events for a test recording. Mark the problem two seconds after clicking | Find the earlier click, inspect the video and move the marker | 30 s · planned | Pending |
| 06 · Save failed | Attach a development trace with a labeled click and an HTTP 500 response | Find the request status and duration without sharing its content | 40 s · planned | Pending |
| 07 · Terminal and video | Pipe three fictional lines into the PowerShell trace tool. Attach the JSONL file | Find the warning and error on the timeline without their raw text | 35 s · planned | Pending |
| 08 · Quality checks | Compare two test recordings, including a dark scene | Read the lost-event count and inspect any dark-frame warning visually | 25 s · planned | Pending |

## Share and verify

| Scene | Try this | Check the result | Video | Screenshot |
| --- | --- | --- | --- | --- |
| 09 · A single ticket | Select one ID in the AI preview. Switch from a ticket to a checklist | The copied text changes. The ZIP selection stays the same | 25 s · planned | Pending |
| 10 · Three images, two slots | Choose three markers with PNGs and apply the two-image limit | Export stops and identifies the limit. Select two markers and try again | 30 s · planned | Pending |
| 11 · A private moment | In a test copy, protect an interval and keep one marker outside it | Inspect the new text-only ZIP. Media, traces and captions are absent | 35 s · planned | Pending |
| 12 · Before and after | Export clips and details. Repeat the path with the same unique notes and categories. Load the earlier index | Copy the differences and verify the outcome on video | 45 s · planned | Pending |

Scenes 05–07 require events collected during a test. An imported MP4 alone lacks the capture clock needed for automatic trace alignment. [Configure integrations](INTEGRATIONS.md).

Future media contributions should include a fictional example, descriptive alt text, a short transcript and the tested version. Check previews and exported files for notifications, usernames and local paths.
