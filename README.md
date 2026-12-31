<div align="center">

<img src="docs/ClueTape.png" width="104" height="104" alt="ClueTape. A magnifying glass over a bug on a strip of film.">

# ClueTape Desktop

**Capture the evidence. Explain what needs to change.**

Review a Windows app while you use it. Capture a screenshot, a short clip or an independent voice note, then keep the evidence and comments together in a case. Preview a focused handoff for a teammate, Codex or Claude.

[![Windows build](https://github.com/marick-py/ClueTape-Desktop/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/marick-py/ClueTape-Desktop/actions/workflows/windows.yml)
[![MIT license](https://img.shields.io/badge/license-MIT-7CE8CC?labelColor=242238)](LICENSE)
[![Windows x64](https://img.shields.io/badge/Windows-x64-B6A1FF?labelColor=242238)](https://github.com/marick-py/ClueTape-Desktop/releases)

**[Download for Windows x64 · RC5](https://github.com/marick-py/ClueTape-Desktop/releases/download/v1.0.0-rc.5/ClueTape-Desktop-1.0.0-rc.5-win-x64.zip)** &nbsp; · &nbsp; **[Roadmap](docs/ROADMAP.md)** &nbsp; · &nbsp; [RC5 demos](https://marick-py.github.io/ClueTape-Desktop/) &nbsp; · &nbsp; [User guide](docs/GUIDE.md)

[Release notes](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.5) · [SHA-256](https://github.com/marick-py/ClueTape-Desktop/releases/download/v1.0.0-rc.5/ClueTape-Desktop-1.0.0-rc.5-win-x64.zip.sha256) · [Discussions](https://github.com/marick-py/ClueTape-Desktop/discussions)

</div>

> **[Try case review on Windows · RC7 pre-release](https://github.com/marick-py/ClueTape-Desktop/releases/tag/v1.0.0-rc.7)** · [Two-screenshot guide](https://github.com/marick-py/ClueTape-Desktop/blob/v1.0.0-rc.7/docs/CASES.md) · [Test results and limits](https://github.com/marick-py/ClueTape-Desktop/blob/v1.0.0-rc.7/docs/VERIFICATION.md)
>
> Use a separate folder for RC7. Live capture, device and long-session checks are pending. The RC5 download above keeps the earlier timeline workflow available.

## Quick start

### Case review in RC7

| Step | What you do |
| --- | --- |
| **Start review** | Open or create a case session, and choose a window or screen when you need capture. The floating card opens with recording off. Notes and imports also work without a capture source. |
| **Capture** | Take a photo and crop it or add arrows, pen strokes, boxes and masks. Start and stop short clips and independent voice notes on their own controls. Transcribe a voice note locally on request. |
| **Explain** | Post a comment and type `@` to cite one or more numbered attachments, such as `@1` and `@2`. Use **Trace** to attach a selected diagnostic summary. |
| **Share** | Select cases and evidence, check the package preview and copy the request if needed. Save a local review folder and ZIP to share yourself. |

**History** is optional. Experimental **Replay** retains recent silent video in a buffer of up to 96 MiB and saves a selected moment on request. **Continuous** captures a private silent MP4 for choosing moments later. Review the [scope and remaining checks](docs/ROADMAP.md#review-as-you-work).

### Timeline review in RC5

Choose a source, record and add markers as you work. After stopping, jump straight to a marker and select a note, annotated PNG or clip. If you have a transcript, attach it as an SRT. The timeline workflow and existing recordings remain available in the candidate. [Recording shortcuts](docs/GUIDE.md#record-and-annotate) · [Review a recording](docs/GUIDE.md#review-a-recording) · [Watch the window picker](https://marick-py.github.io/ClueTape-Desktop/#source)

### Optional editing and practice

Import an existing MP4 or [try the built-in sample](https://marick-py.github.io/ClueTape-Desktop/#first-review) without recording your desktop. In the editor, press **M** to add a marker, draw an arrow or revise a note. [Keyboard walkthrough](docs/GUIDE.md#keyboard-only-sample-review) · [Upgrade guide](docs/GUIDE.md#share-store-and-upgrade)

## From a failed save to a useful ticket

You click **Save** and the name disappears. Take a screenshot, point to the failed save, and write what you expected. Cite the screenshot so the recipient can go straight to the evidence.

> **Save failed** &nbsp; · &nbsp; Example based on the fictional Harbor demo<br>
> **Action** · Renamed the project and clicked Save.<br>
> **Expected** · The new name should survive a reload.<br>
> **Observed** · “Could not save your changes. Try again.” See `@1`.<br>
> **Optional web trace** · A nearby request returned HTTP 500 after 342 ms.

That request is a lead to investigate. [Watch trace review in RC5](https://marick-py.github.io/ClueTape-Desktop/#web) or [see how RC5 turns a marker into a ticket](https://marick-py.github.io/ClueTape-Desktop/#ticket).

## Demo gallery

[12 RC5 timeline demos](https://marick-py.github.io/ClueTape-Desktop/) · [Media and transcripts](docs/DEMO.md) · [Point to a problem](https://marick-py.github.io/ClueTape-Desktop/#annotation) · [Find a missed click](https://marick-py.github.io/ClueTape-Desktop/#look-back) · [Fit a report to a limit](https://marick-py.github.io/ClueTape-Desktop/#limits)

The existing gallery uses RC5 and fictional data. Case-review walkthroughs are planned for capture, comments and mentions, and previewing a handoff.

## Pick a workflow

The links below demonstrate the published RC5 timeline workflow.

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
> Windows capture and device behavior vary. Microphone and system audio start off. Test the selected source and play it back before an important recording. Files are stored unencrypted. Check the preview and attachments before sharing. [Verification record](docs/VERIFICATION.md)

This is an unsigned Windows x64 release candidate. Windows 11 is recommended. [Install and verify](docs/GUIDE.md#install-and-start) · [Release history](CHANGELOG.md) · [Known limits](docs/VERIFICATION.md)

## Choose what to share

In case review, the opening index links to individual case reports and selected evidence. Preview text, images and media before handing over the folder or ZIP. ClueTape builds the package locally without model calls. The files the recipient reads determine their usage.

The published RC5 timeline offers these handoffs.

| Your goal | Start with | Add only if needed |
| --- | --- | --- |
| Give an assistant a focused task | **Quick** · up to 1 KiB in the first read | One card, a cropped PNG or an update against a known baseline |
| Describe a bug or ask for help | **Text summary** in `REVIEW.md` | One marker ID, a checklist or a ticket |
| Point out a visual detail | **Summary + PNG** | The annotated frame for the relevant marker |
| Explain a gesture, delay or sound | **Clips and details** with a structured index | The relevant clip and selected events |

Quick, Review and Technical limit the opening page or chat draft to 1, 2 or 4 KiB. Separate folder limits cover text, images, pixels, video duration and diagnostic events.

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
