# Componenti, crediti e progetti affini

[Home](../README.md) · [Licenze distribuite](../licenses/README.md) · [Architettura](ARCHITETTURA.md)

## Cosa usa il programma

| Componente | Ruolo in OrmaLoop |
| --- | --- |
| [ScreenRecorderLib](https://github.com/sskodje/ScreenRecorderLib) | Cattura nativa della sorgente selezionata |
| [.NET Runtime](https://github.com/dotnet/runtime) e [WPF](https://github.com/dotnet/wpf) | Runtime e interfaccia Windows |
| [C#/WinRT](https://github.com/microsoft/CsWinRT) e [Windows SDK](https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/) | Accesso alle API multimediali e di sistema |

[FFmpeg e ffprobe](https://ffmpeg.org/) servono per controlli facoltativi. [scrcpy](https://github.com/Genymobile/scrcpy) permette di mostrare un dispositivo Android autorizzato in una finestra. Questi strumenti si installano separatamente. La [licenza MIT di OrmaLoop](../LICENSE) riguarda il codice originale. Ogni dipendenza mantiene il proprio avviso.

## Idee che abbiamo studiato

Questi progetti hanno offerto spunti per il flusso di revisione. La tabella indica il tema comune e come lo affrontiamo qui. Non implica integrazioni, codice condiviso o approvazione da parte degli autori.

| Progetto | Spunto | Scelta di OrmaLoop |
| --- | --- | --- |
| [MarkuprPlus](https://github.com/hashfunction/MarkuprPlus) · hashfunction | Dalla registrazione a una consegna Markdown per assistenti AI | Un ID lega nota, fotogramma e clip. Si può partire dal solo testo |
| [dev3000](https://github.com/vercel-labs/dev3000) · Vercel Labs | Eventi di sviluppo su una linea temporale | Fino a sei tracce facoltative sincronizzate con la registrazione sul PC |
| [OpenJam](https://github.com/SaintPepsi/openjam) · SaintPepsi | Collegare un bug visivo a eventi del browser e richieste | L’integrazione di sviluppo raccoglie metadati e usa etichette scelte da chi sviluppa |
| [FeedbackRecorder](https://github.com/magnuslandahl/FeedbackRecorder) · Magnus Landahl | Preparare sul dispositivo una sintesi utile a chi corregge | Limiti separati per la copia, le immagini e i secondi di filmato |
| [Pointframe](https://github.com/dimitar-radenkov/Pointframe) · dimitar-radenkov | Cattura e annotazione sul desktop Windows | Finestre e schermi separati, anteprime disattivabili e disegni sul PNG |

La combinazione che vogliamo rendere semplice è **ritrovare il gesto, restringere i dati da condividere e ripetere la prova dopo la modifica**. La [roadmap](ROADMAP.md) distingue ciò che esiste già dalle idee in valutazione.
