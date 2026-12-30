<div align="center">

<img src="docs/ClueTape.png" width="104" height="104" alt="ClueTape. A magnifying glass over a bug on a strip of film.">

# ClueTape Desktop

**Talk through an app. Point to what needs changing.**

Review a Windows app as you use it. Record your voice, draw arrows and flag bugs without leaving the app. Share selected moments with a teammate, Codex or Claude.

[![Windows build](https://github.com/marick-py/ClueTape-Desktop/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/marick-py/ClueTape-Desktop/actions/workflows/windows.yml)
[![MIT license](https://img.shields.io/badge/license-MIT-7CE8CC?labelColor=242238)](LICENSE)
[![Windows x64](https://img.shields.io/badge/Windows-x64-B6A1FF?labelColor=242238)](https://github.com/marick-py/ClueTape-Desktop/releases)

**[Download for Windows x64 · RC5](https://github.com/marick-py/ClueTape-Desktop/releases/download/v1.0.0-rc.5/ClueTape-Desktop-1.0.0-rc.5-win-x64.zip)** &nbsp; · &nbsp; **[Live review shortcuts](docs/GUIDE.md#record-and-annotate)** &nbsp; · &nbsp; [12 short demos](https://marick-py.github.io/ClueTape-Desktop/) &nbsp; · &nbsp; [User guide](docs/GUIDE.md)

[Release notes](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.5) · [SHA-256](https://github.com/marick-py/ClueTape-Desktop/releases/download/v1.0.0-rc.5/ClueTape-Desktop-1.0.0-rc.5-win-x64.zip.sha256) · [Discussions](https://github.com/marick-py/ClueTape-Desktop/discussions)

</div>

## Quick start

> “This button is hard to spot.” Draw an arrow. “And when I click Save, the name disappears.” Mark the bug and keep going.

1. **Start talking.** Choose a window or screen, enable your microphone and start recording. Wait for the timer. Before an important review, record and play back 30 seconds to check your voice.
2. **Point as you go.** Use the floating panel or the shortcuts below while you work. Each mark keeps its time in the recording.
3. **Stop and share.** Jump straight to a marker. Choose a note, an annotated screenshot or a short clip. Check what it contains before sharing. You can edit later if you want.

| During recording | Shortcut |
| --- | --- |
| Draw an arrow or a box | `Ctrl+Alt+A` or `Ctrl+Alt+R`, then drag |
| Flag a bug, a UI idea or a slowdown | `Ctrl+Alt+1`, `2` or `3` with the same modifiers |
| Bookmark what you’re saying | `Ctrl+Alt+4` |
| Type a note | `Ctrl+Alt+N`, then `Ctrl+Enter` |
| Stop recording | `Ctrl+Alt+S` |

**What gets saved in RC5?** Your voice stays in the recording when the mic is on. A voice bookmark marks the time. For written excerpts, [attach an external SRT transcript](docs/GUIDE.md#review-a-recording). Drawings appear on exported PNGs. The original video and clips stay clean.

**[The V1 goal](docs/ROADMAP.md#review-as-you-work)** is to prepare a compact report locally after Stop, matching speech to the moments you marked. RC5 still requires manual selection and has no built-in transcription.

[![ClueTape showing live window thumbnails and a preview of the selected Harbor app](https://marick-py.github.io/ClueTape-Desktop/media/02-source.png)](https://marick-py.github.io/ClueTape-Desktop/#source)

<p align="center"><a href="https://marick-py.github.io/ClueTape-Desktop/#source">▶ Watch the window picker · 19 seconds</a></p>

### Optional editing and practice

Import an existing MP4 or [try the built-in sample](https://marick-py.github.io/ClueTape-Desktop/#first-review) without recording your desktop. In the editor, press **M** to add a marker, draw an arrow or revise a note. [Keyboard walkthrough](docs/GUIDE.md#keyboard-only-sample-review) · [Upgrade guide](docs/GUIDE.md#share-store-and-upgrade)

## From a failed save to a useful ticket

You click **Save**. Nothing seems to happen. Press **Ctrl+Alt+1** to mark the bug. Missed it? ClueTape can look back 15 seconds for the click or a nearby error. Move the marker, point to the result and explain what you expected.

> **R002 · Save failed** &nbsp; · &nbsp; Example from the Harbor demo<br>
> **Action** · Renamed the project and clicked Save.<br>
> **Expected** · The new name should survive a reload.<br>
> **Observed** · “Could not save your changes. Try again.”<br>
> **Optional web trace** · A nearby request returned HTTP 500 after 342 ms.

That request is a lead to investigate. [Watch the trace](https://marick-py.github.io/ClueTape-Desktop/#web) or [turn R002 into a ticket](https://marick-py.github.io/ClueTape-Desktop/#ticket).

## Demo gallery

[All 12 videos in your browser](https://marick-py.github.io/ClueTape-Desktop/) · [Screenshots, MP4s and transcripts](docs/DEMO.md)

| [Point to a problem](https://marick-py.github.io/ClueTape-Desktop/#annotation) | [Find a missed click](https://marick-py.github.io/ClueTape-Desktop/#look-back) | [Fit the report to a limit](https://marick-py.github.io/ClueTape-Desktop/#limits) |
| :---: | :---: | :---: |
| [![Arrow on the failed save message](https://marick-py.github.io/ClueTape-Desktop/media/04-annotation.cover.png)](https://marick-py.github.io/ClueTape-Desktop/#annotation) | [![Four frames around a click](https://marick-py.github.io/ClueTape-Desktop/media/05-look-back.cover.png)](https://marick-py.github.io/ClueTape-Desktop/#look-back) | [![An image selected for a limited report](https://marick-py.github.io/ClueTape-Desktop/media/10-limits.cover.png)](https://marick-py.github.io/ClueTape-Desktop/#limits) |

All clips use the Windows RC5 interface with scripted interactions, fictional content, English captions and a clickable transcript. Total viewing time is about four minutes.

## Pick a workflow

| I want to… | Start here |
| --- | --- |
| Record a desktop bug | [Choose one window](https://marick-py.github.io/ClueTape-Desktop/#source), run **Test 5 s** and [check the recording](https://marick-py.github.io/ClueTape-Desktop/#quality). |
| Investigate a website | Attach [Chrome or Edge HAR timings](docs/INTEGRATIONS.md#network-requests-without-changing-a-website) or [development page events](docs/INTEGRATIONS.md#development-websites). |
| Compare the video with a terminal | [Pair a PowerShell trace with the recording](https://marick-py.github.io/ClueTape-Desktop/#terminal) or [follow an app log](docs/INTEGRATIONS.md#terminal-output). |
| Keep a moment private | [Protect an interval](https://marick-py.github.io/ClueTape-Desktop/#privacy). New exports are limited to text from outside the interval. |
| Ask an AI assistant for help | [Start with one ID](docs/CODEX-CLAUDE.md). Add a crop or clip only when it answers a specific question. |
| Check a fix | [Compare two recordings](docs/GUIDE.md#find-the-relevant-moment) or [share changes against an earlier report](https://marick-py.github.io/ClueTape-Desktop/#changes). |

## Before you record

> [!IMPORTANT]
> RC5 is a release candidate. Long recordings and busy systems still need [additional testing](docs/VERIFICATION.md#native-encoder-regression). Microphone and system audio start off. Test and replay 30 seconds before an important recording. Files are stored unencrypted. Private intervals leave originals, the clipboard and previous exports untouched. Check every note and attachment before sharing.

This is an unsigned Windows x64 release candidate. Windows 11 is recommended. [Install and verify](docs/GUIDE.md#install-and-start) · [Release history](CHANGELOG.md) · [Known limits](docs/VERIFICATION.md)

## Choose what to share

| Your goal | Start with | Add only if needed |
| --- | --- | --- |
| Give an assistant a focused task | **Quick** · up to 1 KiB in the first read | One card, a cropped PNG or an update against a known baseline |
| Describe a bug or ask for help | **Text summary** in `REVIEW.md` | One marker ID, a checklist or a ticket |
| Point out a visual detail | **Summary + PNG** | The annotated frame for the relevant marker |
| Explain a gesture, delay or sound | **Clips and details** with a structured index | The relevant clip and selected events |

ClueTape prepares the handoff locally without calling a model. Quick, Review and Technical limit the opening page or chat draft to 1, 2 or 4 KiB. Separate folder limits cover text, images, pixels, video duration and diagnostic events. Usage depends on the model and the files you send.

In a [synthetic RC5 test](docs/VERIFICATION.md) with 160 markers and 20,000 events, the HTTP 500 error appeared after **375 bytes** of text. This measures how soon the relevant evidence appeared in that sample. [Review prompt](docs/REVIEW-PROMPT.md) · [Data format](docs/FORMAT.md)

## What's new in RC5

Search recordings by local name with **Ctrl+O**. Press **Ctrl+J** in a review to find a status, time or label in attached traces. Use **Only R002** to focus on the selected marker. The number follows your selection. [Full changelog](CHANGELOG.md)

## Get involved

Which step took too many clicks? [Tell us what happened](https://github.com/marick-py/ClueTape-Desktop/discussions) or [suggest a priority](https://github.com/marick-py/ClueTape-Desktop/issues/9). If ClueTape helped you explain a bug, star the repo to keep it handy.

[Report a problem](https://github.com/marick-py/ClueTape-Desktop/issues/new/choose) · [Ask a question](https://github.com/marick-py/ClueTape-Desktop/discussions) · [Follow the 1.0 tracker](https://github.com/marick-py/ClueTape-Desktop/issues/6) · [Find a first contribution](https://github.com/marick-py/ClueTape-Desktop/labels/good%20first%20issue)

[Create a fork](https://github.com/marick-py/ClueTape-Desktop/fork) and read the [contribution guide](CONTRIBUTING.md). On Windows x64 with the .NET 10 SDK, Node.js and PowerShell 7.3 or later, build and run your local copy with these commands.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\artifacts\win-x64\ClueTape.exe
```

[Architecture](docs/ARCHITECTURE.md) · [Testing](docs/TESTING.md) · [Roadmap](docs/ROADMAP.md) · [Release process](docs/RELEASE.md) · [Security](SECURITY.md) · [Credits and related projects](docs/CREDITS.md)

Original ClueTape code is available under the [MIT license](LICENSE). Dependencies retain [their own licenses](licenses/README.md).
