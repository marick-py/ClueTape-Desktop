# Credits and related projects

[Home](../README.md) · [Third-party notices](../licenses/README.md) · [Architecture](ARCHITECTURE.md)

## Components in the app

| Component | Role |
| --- | --- |
| [ScreenRecorderLib](https://github.com/sskodje/ScreenRecorderLib) | Native capture of the selected source |
| [.NET Runtime](https://github.com/dotnet/runtime) and [WPF](https://github.com/dotnet/wpf) | Runtime and Windows interface |
| [C#/WinRT](https://github.com/microsoft/CsWinRT) and [Windows SDK](https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/) | Media and system APIs |

[FFmpeg and ffprobe](https://ffmpeg.org/) support optional checks. [scrcpy](https://github.com/Genymobile/scrcpy) displays an authorized Android device in a window. Install those tools separately. The [ClueTape MIT license](../LICENSE) covers the original code. Dependencies retain their respective notices.

## Projects we studied

These projects informed the review workflow. A shared idea does not imply code reuse, integration or endorsement.

| Project | Idea | How ClueTape approaches it |
| --- | --- | --- |
| [MarkuprPlus](https://github.com/hashfunction/MarkuprPlus) · hashfunction | Turn a recording into Markdown for coding assistants | A marker ID connects the note, screenshot and clip. Start with text alone |
| [dev3000](https://github.com/vercel-labs/dev3000) · Vercel Labs | Put development events on one timeline | Align up to six optional traces with a desktop recording |
| [OpenJam](https://github.com/SaintPepsi/openjam) · SaintPepsi | Connect visual bugs with browser events and requests | A development module collects metadata using developer-selected labels |
| [FeedbackRecorder](https://github.com/magnuslandahl/FeedbackRecorder) · Magnus Landahl | Prepare a useful brief on the user's own device | Separate limits for copied text, images and video duration |
| [Pointframe](https://github.com/dimitar-radenkov/Pointframe) · dimitar-radenkov | Capture and annotate a Windows desktop | Separate window and display lists, optional previews and annotations on PNGs |

Our goal is to help you **locate the action, narrow the evidence and repeat the test after a change**. The [roadmap](ROADMAP.md) separates current features from proposals.

## Visual identity

[Film Detective](ClueTape.png) is the ClueTape logo. A magnifying glass frames an orange bug on a strip of film. The icon was created for this project with OpenAI image generation and supplied in multiple sizes for Windows.
