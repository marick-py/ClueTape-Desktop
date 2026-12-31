# ClueTape Desktop maintainer handoff

## RC7 case review candidate

Read [case review](docs/CASES.md), [case storage](docs/FORMAT.md) and [the candidate results](docs/VERIFICATION.md). Keep the established timeline download available while qualifying the new manual and history workflows. Current screen, keyboard, voice and long-duration behavior need live checks with consent. Use a separate installation and leave all legacy sessions untouched. Keep the release marked as a candidate while verification is incomplete.

[Quick start](README.md) · [Test plan](docs/TESTING.md) · [Verification record](docs/VERIFICATION.md) · [Release process](docs/RELEASE.md) · [Open work](https://github.com/marick-py/ClueTape-Desktop/issues/6)

## RC6 validation branch

Keep the published RC5 baseline until live validation is complete. RC6 prepares Smart Review Packages and supports offline speech after Stop. Test setup, cancellation and reattachment with synthetic files before requesting device access. Keep the private video and local speech files outside every assistant handoff. Verify actual media timing, filtered contents and folder/ZIP parity. Review [the current results](docs/VERIFICATION.md) before repeating a long test.

## Product

Help people review websites, desktop applications and mirrored Android devices while using them. A shortcut marks an issue or suggested change. A recipient should be able to reproduce the problem and check a fix without watching an entire session. Start with the smallest useful report. Preserve the option to add a screenshot, clip or trace deliberately.

English is the primary language for the app, generated reports, accessibility labels, documentation and GitHub. Film Detective is the official logo. Keep the executable, shortcut and README icon consistent. The [RC5 gallery](docs/DEMO.md) links to a standalone GitHub Pages site on the gh-pages branch. Keep raw recordings and personal data out of the repository. Check captions and links when replacing a walkthrough.

## Where to start

1. Read [AGENTS.md](AGENTS.md), then inspect the current version in Directory.Build.props and the [changelog](CHANGELOG.md). Check the remote branch before integrating work from a staging directory. Preserve uncommitted changes.
2. Keep the downloaded Windows ZIP as a baseline. Its `portable` folder contains a ready-to-run build. A source checkout requires compilation. Always test the new copy under `artifacts/win-x64` after edits.
3. Check native startup, the chat draft and all three sample exports before recording anything. Verify ScreenRecorderLib x64, Visual C++ and Windows media dependencies. Review exit code, check.txt and the actual files.
4. Reproduce one failure at a time using a fictional test window. Record environment, exact steps, expected behavior, result and relevant measurements. Add a regression test before closing a defect. Keep personal sessions, account details and raw logs outside the repository.

## Current validation branch

`v1/review-and-recovery` starts at RC5. Version 1.0.0-rc.6 identifies the test build. The ten [approved changes](https://github.com/marick-py/ClueTape-Desktop/issues/9) are subject to validation before stable release. Do not copy candidate results from a previous encoder configuration. Test the final package with the current recording format.

## Baseline and next checks

RC5 adds configurable event logging, short chat drafts, per-ID evidence, preview and masking, revision updates, response sampling, trace filtering and manual alignment. See [the handoff guide](docs/CODEX-CLAUDE.md). A pending video keeps its saved markers available independently of native finalization. A release must pass the no-window checkpoint test and the low-motion regression before any long-run claim.

RC5 renamed OrmaLoop to ClueTape. RC4 renamed ReviewKit to OrmaLoop and retained compatibility with older sessions. It added a short trial recording, quality checks, recent click and error search, private intervals, export budgets and comparison against earlier indexes. RC3 introduced the visual picker, capture profiles, short summaries and optional browser and terminal traces. The [verification record](docs/VERIFICATION.md) distinguishes results by candidate.

Before 1.0, repeat the static, animated, long and restart window tests with the pinned recording library. The synthetic file tests exercise the encoder separately. Check frame delivery as well as file readability. A **real voice test with explicit consent** remains open. Choose the intended input, record test speech and listen to both the original and a clip. Test PC mixing only when authorized. Verify physical gestures and multi-monitor transitions at 150% scaling separately. Android mirroring requires an authorized device and remains optional.

## Acceptance checks

- Import the sample and test playback, seeking, annotation, undo, reopening, SRT and another export. Inspect the archive for excluded fields and private material.
- Start with a synthetic window and audio off. Check capture lifecycle, input filtering, hotkeys, overlay placement, cancellation, manual stop, source closure and three consecutive restarts. If finalization stalls, preserve the session and collect precise timing before changing the lifecycle.
- Measure CPU, memory, callback counts, losses and decoded frames at the actual source resolution. Compare 30 and 60 fps, hardware requested and software. Only attribute a hardware encoder when independent evidence identifies it.
- Compare visible reference changes near both ends. Measure voice sync separately. Never apply a fixed time correction to all recordings.
- Use only authorized development pages and test logs. Keep traces opt-in and metadata-only. Record uncertainty and dropped events. Avoid implying that nearby events prove a cause.

## Invariants

Window selection must never silently become desktop capture. Mouse logging and cursor visibility are independent. Annotation geometry is normalized. Drawings belong on exported PNGs and the source video stays clean. A live note retains its opening time. Preserve marker saves even when rendering fails.

Maintain existing JSON keys and trace identifiers. For incompatible changes, document migration and compatibility tests. Ordinary sessions remain schema 1. A private range requires schema 2 and blocks media for the entire export. Refer to [the format](docs/FORMAT.md) before changing offsets or privacy rules.

## Ship

Keep the GitHub repository public under MIT and preserve third-party notices. Follow [release instructions](docs/RELEASE.md). Select one publishing path per version. A normal push runs checks. A matching version tag or an explicit publish run on main creates a release. Verify the archive, checksum and Start menu shortcut on the extracted copy. Keep release candidates clearly identified while physical checks remain open.
