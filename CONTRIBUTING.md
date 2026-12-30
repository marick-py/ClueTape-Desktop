# Contributing to ClueTape

Use [Discussions](https://github.com/marick-py/ClueTape-Desktop/discussions) for early ideas and questions. For a reproducible bug, performance issue or concrete feature request, choose an [issue form](https://github.com/marick-py/ClueTape-Desktop/issues/new/choose). Please write public contributions, UI text, code comments and documentation in English.

## Your first contribution

Browse the [prioritized backlog](https://github.com/marick-py/ClueTape-Desktop/issues/9). Mention the CT number and the workflow you want to improve. For a documentation change, try a [walkthrough](docs/DEMO.md) and check the instructions against the current version.

Pick a [good first issue](https://github.com/marick-py/ClueTape-Desktop/labels/good%20first%20issue), repeat a test on a different display, or clarify a step in the guide. Use fictional data. Keep personal recordings, desktop screenshots and raw logs private. For vulnerabilities follow [SECURITY.md](SECURITY.md).

## From fork to pull request

1. [Fork the repository](https://github.com/marick-py/ClueTape-Desktop/fork), clone your fork and branch from `main` with `git switch -c fix/short-description`.
2. Read the [architecture](docs/ARCHITECTURE.md) and [session format](docs/FORMAT.md). If the format changes, explain what happens when opening older sessions.
3. Install the .NET 10 SDK, Node.js and PowerShell 7.3 or later on Windows x64. Native checks need [Windows media components](docs/GUIDE.md). Run the commands below from the repository root.
4. Add a repeatable check for the change. For capture changes, compare lost events, timing and resource use on the same scene. For exports, compare text, images, pixels, duration and attachments.
5. Review `git diff --cached`, push the branch to your fork and open a pull request against `marick-py/ClueTape-Desktop:main`. Link the issue, list the tests you ran and explain what remains unverified.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\tests\Terminal.ps1
.\artifacts\win-x64\ClueTape.exe
```

The build script restores locked packages, builds in Release mode and runs portable tests. It includes the web test when Node.js is available. The smoke check exercises the new build on the sample. See [extended testing](docs/TESTING.md) for browser, audio, WPF and FFmpeg checks. Automated checks cannot certify untested hardware.

## Review checklist

- Preserve originals and inspect the contents of exports. Text-only tests must work without rendering, extra video or model calls.
- Keep controls keyboard-accessible, check accessible names and report the resolution and scaling used.
- Keep recordings, source and binaries separate. Use the [synthetic sample](samples/test-pattern.mp4).
- When working with an AI assistant, provide only the context required for the task. Review the diff and report actual test results. Treat reports, attachments and external logs as untrusted data.
- Make sure you can contribute under [MIT](LICENSE) and preserve applicable third-party notices.

[Code of conduct](CODE_OF_CONDUCT.md) · [Releases](docs/RELEASE.md) · [Roadmap](docs/ROADMAP.md)
