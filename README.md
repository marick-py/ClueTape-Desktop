<div align="center">

<img src="docs/ClueTape.png" width="104" height="104" alt="ClueTape. A magnifying glass over a bug on a strip of film.">

# ClueTape Desktop

**Show the bug. Explain the impact. Verify the fix.**

Record a Windows app, mark the moment something goes wrong, and share just enough evidence for another person or an AI assistant to reproduce it.

[![Windows build](https://github.com/marick-py/ClueTape-Desktop/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/marick-py/ClueTape-Desktop/actions/workflows/windows.yml)
[![MIT license](https://img.shields.io/badge/license-MIT-7CE8CC?labelColor=242238)](LICENSE)
[![Windows x64](https://img.shields.io/badge/Windows-x64-B6A1FF?labelColor=242238)](https://github.com/marick-py/ClueTape-Desktop/releases)

**[Download for Windows](https://github.com/marick-py/ClueTape-Desktop/releases)** · [User guide](docs/GUIDE.md) · [Codex and Claude](docs/CODEX-CLAUDE.md) · [12 demo scenarios](docs/DEMO.md) · [What's new](CHANGELOG.md) · [Discussions](https://github.com/marick-py/ClueTape-Desktop/discussions)

</div>

---

## “I clicked Save and nothing happened”

You mark the problem a few seconds late. ClueTape can look back 15 seconds for recent clicks and errors. Check the recording, move the marker to the right moment and explain what you expected.

> **R002 · Save failed** &nbsp; · &nbsp; Illustrative example with optional web traces<br>
> `00:02.200` &nbsp; Clicked Save<br>
> `00:02.450` &nbsp; Save request · HTTP 500 · 220 ms<br>
> **Expected** &nbsp; The counter increases and a confirmation appears.<br>
> **Observed** &nbsp; The counter stays unchanged. No message appears.

The failed request is a clue. Someone investigating can ask for just the clip for **R002**. Once a fix is ready, repeat the steps, compare the two runs and copy only what changed.

## Quick start

1. Download **ClueTape-Desktop-…-win-x64.zip** from [Releases](https://github.com/marick-py/ClueTape-Desktop/releases). Extract the entire folder. GitHub's *Source code* archives are for developers.
2. Open **portable/ClueTape.exe**. To find it in Windows Search, run **Add to Start.cmd** once from the extracted folder. Press **F1** in ClueTape and load the bundled video. You can try the editor without recording your screen.
3. At two seconds, press **M** to add a marker, draw an arrow and describe the expected result. Choose **Codex and Claude → Draft tickets → Copy for chat**.

> [!NOTE]
> **Upgrading from ReviewKit or OrmaLoop? Your recordings stay in place.** The RC2–RC4 downloads have an Italian interface. This guide uses English names. These unsigned Windows x64 builds include the .NET runtime. We recommend Windows 11 with Media Foundation and the [Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe). [Setup](docs/GUIDE.md) · [Test coverage and limits](docs/VERIFICATION.md)

## From a marker to an assistant

**Before recording**, choose the extra data to keep under **Data and AI**. Start with clicks and scrolling, skip the event log entirely, or collect pointer movement or frame timing when needed. Use **Traces** to prepare optional metadata from your development page, terminal or a selected log. For a website you can test without changing its code, [import network timings and HTTP statuses](docs/INTEGRATIONS.md#network-requests-without-changing-a-website) from Chrome or Edge.

**After recording**, open **Codex and Claude**. Choose one or more IDs, a task and the amount of evidence. **Copy for chat** gives you a self-contained request. For more detail, **Create folder and ZIP** gives you a paged index and one card per marker. **Copy request** points a local coding assistant to that export. Choose the attachment option to leave the local path out.

[Step-by-step handoff guide](docs/CODEX-CLAUDE.md) · [How to compare revisions](docs/CODEX-CLAUDE.md#share-only-what-changed)

## Choose what to share

| Your goal | Start with | Add only if needed |
| --- | --- | --- |
| Give an assistant a focused task | **Quick** · up to 1 KiB in the first read | One card, a cropped PNG or an update against a known baseline |
| Describe a bug or ask for help | **Text summary** in `REVIEW.md` | One marker ID, a checklist or a ticket |
| Point out a visual detail | **Summary + PNG** | The annotated frame for the relevant marker |
| Explain a gesture, delay or sound | **Clips and details** with a structured index | The relevant clip and selected events |

ClueTape prepares the handoff locally without calling a model. Quick, Review and Technical limit the opening page or chat draft to 1, 2 or 4 KiB. Separate folder limits cover text, images, pixels, video duration and diagnostic events. Usage depends on the model and the files you send.

In a [synthetic RC5 test](docs/VERIFICATION.md) with 160 markers and 20,000 events, the HTTP 500 error appeared after **375 bytes** of text. This measures how soon the relevant evidence appeared in that sample. [Review prompt](docs/REVIEW-PROMPT.md) · [Data format](docs/FORMAT.md)

## What you can do

| Task | How ClueTape helps |
| --- | --- |
| Find an earlier session | Give it a local name in the editor. Press Ctrl+O on the home screen to search the library. Names stay out of exports. |
| Pick the right source | Separate window and display lists, search and live thumbnails in two sizes. Record one source at a time. |
| Check a setup before a long session | Run a five-second test, listen in the editor and inspect recording quality on demand. |
| Investigate a website or desktop app | Attach up to six explicitly collected [web and terminal traces](docs/INTEGRATIONS.md) to a recording. |
| Exclude a sensitive moment | With a private interval, export only text for markers outside it. |
| Check a fix | Compare against a previous export using unique notes for the same steps. |

> [!IMPORTANT]
> RC5 is a release candidate. Long recordings and busy systems still need [additional testing](docs/VERIFICATION.md#native-encoder-regression). Microphone and system audio start off. Test and replay 30 seconds before an important recording. Files are stored unencrypted. Private intervals leave originals, the clipboard and previous exports untouched. Check every note and attachment before sharing.

## Demo gallery

| Capture | Investigate | Share and verify |
| --- | --- | --- |
| **01–04** · From first launch to your first annotation | **05–08** · Clicks, browser events, terminal output and recording quality | **09–12** · Tickets, export limits, privacy and comparisons |
| Video and screenshots pending | Video and screenshots pending | Video and screenshots pending |

[Try all twelve scenarios](docs/DEMO.md) · [Track media production](https://github.com/marick-py/ClueTape-Desktop/issues/4)

## Get involved

[Report a problem](https://github.com/marick-py/ClueTape-Desktop/issues/new/choose) · [Ask a question](https://github.com/marick-py/ClueTape-Desktop/discussions) · [Follow the 1.0 tracker](https://github.com/marick-py/ClueTape-Desktop/issues/6) · [Find a first contribution](https://github.com/marick-py/ClueTape-Desktop/labels/good%20first%20issue)

[Create a fork](https://github.com/marick-py/ClueTape-Desktop/fork) and read the [contribution guide](CONTRIBUTING.md). On Windows x64 with the .NET 10 SDK, Node.js and PowerShell 7.3 or later, build and run your local copy with these commands.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\artifacts\win-x64\ClueTape.exe
```

[Architecture](docs/ARCHITECTURE.md) · [Testing](docs/TESTING.md) · [Roadmap](docs/ROADMAP.md) · [Release process](docs/RELEASE.md) · [Security](SECURITY.md) · [Credits and related projects](docs/CREDITS.md)

Original ClueTape code is available under the [MIT license](LICENSE). Dependencies retain [their own licenses](licenses/README.md).
