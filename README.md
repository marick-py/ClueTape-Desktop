# ReviewKit Desktop

**V1 candidata 1.0.0-rc.3 · Windows x64 · interfaccia italiana**

Registra una finestra di Windows, un intero monitor o importa un MP4. Aggiungi commenti, frecce e riquadri nei punti da rivedere. Per ogni segnalazione ReviewKit prepara una clip, un’immagine annotata e, su richiesta, gli eventi del mouse. Un indice aiuta chi riceve il pacchetto a riprodurre il problema.

[Scarica la versione Windows x64](https://github.com/marick-py/ReviewKit-Desktop/releases/tag/v1.0.0-rc.3) · [Guida al collaudo](docs/COLLAUDO.md) · [Web, terminale e Android](docs/INTEGRAZIONI.md)

![Schermata iniziale di ReviewKit](docs/home.png)

Per avviare senza compilare, scegli lo ZIP **ReviewKit-Desktop-1.0.0-rc.3-win-x64.zip** fra gli allegati della release. Il download automatico dei sorgenti di GitHub contiene solo il progetto .NET 10. La cattura di finestre e l’esportazione sono state collaudate su Windows 11 con contenuti sintetici. Prima di una sessione importante fai una prova di 30 secondi e riascolta la voce. Il microfono parte spento. La qualità della voce e del mix sul tuo dispositivo resta da verificare. [Stato delle verifiche](docs/VERIFICHE.md) · [Passaggio di consegne](HANDOFF.md).

## Scelta rapida

Premi **F1** per aprire la guida e provare il video incluso senza registrare. Con **Ctrl + F** cerca la finestra per titolo. Nel selettore puoi riconoscerla dalla miniatura prima di fare clic. La scelta evidenziata viene ingrandita. Si registra una sola sorgente alla volta.

| Profilo | Quando usarlo | Video stimato per minuto |
| --- | --- | ---: |
| Leggero · 15 fps | Testo, documenti e problemi statici | 30 MB |
| Bilanciato · 30 fps | Uso quotidiano, siti e app | 75 MB |
| Fluido · 60 fps | Animazioni e transizioni | 135 MB |
| Personalizzato | Da 4 a 30 Mbit/s, 15, 30 o 60 fps | Da 30 a 225 MB |

La stima esclude audio e file accessori. In **Altre impostazioni** puoi nascondere il cursore nel video e scegliere separatamente se salvare gli eventi del mouse. Le miniature si disattivano prima della cattura.

## Primo utilizzo

1. Estrai la cartella integralmente. Apri **Verifica.cmd** per una prova del motore nativo sul filmato sintetico incluso. Il test enumera i dispositivi audio e crea due esportazioni temporanee. Non avvia il registratore. In caso di errore consulta [Collaudo](docs/COLLAUDO.md).
2. Per trovarlo dal menu Start, apri **Aggiungi a Start.cmd** una volta dopo avere estratto la cartella nella sua posizione definitiva. Premi il tasto Windows, cerca **ReviewKit** e premi Invio. Il collegamento personale avvia direttamente **portable/ReviewKit.exe**. In alternativa usa **Avvia.cmd**. Il runtime .NET è già nella cartella. Mantieni i file insieme. Serve un sistema Windows x64 con Media Foundation, i componenti multimediali e [Microsoft Visual C++ Redistributable x64](https://aka.ms/vs/17/release/vc_redist.x64.exe). Usa preferibilmente Windows 11 aggiornato. Il target minimo di compilazione è Windows 10 build 19041. La build è priva di firma digitale.
3. In **Finestre** scegli un’app aperta e non minimizzata. In **Schermi** puoi scegliere un intero monitor. Aprendo questa scheda con **Miniature** attivo vedrai le immagini degli schermi, aggiornate circa ogni secondo quando l’app è in primo piano. Spegni **Miniature** prima di aprirla se sei in condivisione. Le immagini del selettore restano in memoria. **Aggiorna** rilegge l'elenco. Per le prime prove scegli una finestra. Su un intero monitor vengono catturate anche notifiche e altre applicazioni.
4. Per parlare durante la prova, spunta **Registra il microfono** e scegli il dispositivo. Se sparisce dall’elenco, scegline un altro esplicitamente. L’audio del PC è disattivato inizialmente. Se lo abiliti, l'uscita predefinita viene miscelata con la voce. L'indicatore nel pannello mostra il livello del mix. Per verificare la voce, riascolta la prova.
5. Parti da **30 fps con encoder hardware**. I 60 fps sono disponibili per transizioni rapide. La frequenza effettiva dipende dalla scena e dal carico. L'opzione hardware richiede accelerazione a Media Foundation. Il driver sceglie l'encoder. In caso di errore prova a disattivarla.
6. Premi **Inizia registrazione**. Attendi che il pannello mostri il tempo trascorso. Verifica che indichi la sorgente audio desiderata. Se la finestra rimane statica, il video può iniziare con un breve tratto nero. Riproduci l'azione prima di segnalarla e descrivi l'esito desiderato. Trascina il pannello dalla riga superiore se copre l'app.
7. Termina con il pulsante **Stop**. Aspetta la chiusura del file MP4. La finestra di revisione si apre al termine.

Per provare direttamente il montaggio seleziona **Importa MP4** e apri `samples/test-pattern.mp4`. L'app ne crea una copia nell'archivio. Il campione dura cinque secondi, contiene un contatore video e una traccia AAC silenziosa. Aggiungi un segno a 2 secondi, traccia una freccia e imposta 1 secondo prima e dopo.

## Comandi durante la prova

Le scorciatoie sono globali solo per la durata della registrazione. Se un'altra app ha occupato un comando, usa il pulsante corrispondente sul pannello.

| Tasti | Effetto |
| --- | --- |
| Ctrl + Alt + 1 | Bug |
| Ctrl + Alt + 2 | Modifica dell'interfaccia |
| Ctrl + Alt + 3 | Prestazioni |
| Ctrl + Alt + 4 | Promemoria vocale. Segna il punto nell'audio continuo |
| Ctrl + Alt + A | Freccia. Trascina dalla coda verso il dettaglio |
| Ctrl + Alt + R | Riquadro. Trascina fra due angoli |
| Ctrl + Alt + N | Nota di testo. Ctrl + Invio salva |
| Esc | Annulla disegno o nota aperta |
| Ctrl + Alt + S | Arresta e passa alla revisione |

Durante il disegno **Stop** resta disponibile anche in alto a destra. Il disegno intercetta il trascinamento, così il gesto non viene inoltrato all'app. Ogni comando di disegno crea un nuovo segno di tipo Interfaccia. Il punto temporale coincide con l'attivazione dello strumento. L'interfaccia continua ad animarsi mentre disegni. Puoi correggere il tempo in revisione. Il tratto viene applicato al PNG. L'originale e le clip restano senza tratti incorporati. Windows può mostrare un bordo di cattura.

## Condividere meno dati con un modello AI

Dopo lo stop, scrivi il problema e il risultato atteso. In **Anteprima AI** controlla il testo e premi **Copia testo**. Scegli tutte le segnalazioni o un solo ID. Il limite iniziale di 2.000 caratteri vale per la copia. Puoi aumentarlo a 6.000 o 12.000 oppure disattivarlo. La sintesi è prodotta localmente senza chiamare modelli. Il costo del servizio a cui invierai il materiale dipende dal modello e dalle modalità di elaborazione.

![Sintesi con errore di rete ed eventi sincronizzati](docs/brief.png)

| Formato di export | Cosa condividere |
| --- | --- |
| Sintesi AI · testo | Il solo `REVIEW.md`. Nessun video, audio, log grezzo o lettura del registro mouse. |
| Sintesi AI + PNG | Aggiunge un’immagine annotata per segnalazione con lato maggiore fino a 1024 px. Invia solo quelle richieste. |
| Clip e dettagli | Formato originale con filmati e indice. Per un gesto o un problema audio allega la clip dell’ID interessato. |

Lo ZIP comprende tutti gli ID spuntati. I due formati sintetici limitano i dettagli per ID e segnalano i tagli. Il testo non trascrive la voce. Puoi aggiungere un SRT. In una registrazione desktop usa **Allega tracce** per scegliere insieme JSON web e JSONL del terminale. Apri l’elenco degli eventi per saltare al relativo istante. [Istruzioni ed esempi](docs/INTEGRAZIONI.md).

## Rivedere e consegnare

![Editor di ReviewKit con tre segnalazioni di esempio](docs/editor.png)

- Premi **M** o **Segnala** per aggiungere un punto. Usa la barra del tempo e i pulsanti ±50 ms per regolarlo, poi **Sposta segno qui**. L'avanzamento è temporale, senza garanzia di un singolo frame.
- Seleziona una riga o il rombo sulla barra del tempo per raggiungere la segnalazione. Quando la riproduzione è ferma sul segno, trascina sul filmato per aggiungere frecce e riquadri. **Annulla tratto** rimuove l'ultimo. La categoria e il testo si possono modificare.
- Togli **Includi questa segnalazione** per conservarla in locale. Sono esclusi la scheda e i suoi disegni. Le immagini e le parole presenti in intervalli sovrapposti possono restare visibili o udibili.
- Aggiungi nel contesto progetto, build, commit e ambiente, se utili. Puoi allegare un SRT UTF-8 relativo alla registrazione completa e le [tracce diagnostiche](docs/INTEGRAZIONI.md). Queste opzioni valgono per la revisione corrente. Riaprendo la sessione devi riselezionarle. L'app non trascrive automaticamente.
- Regola la finestra temporale fra 1 e 60 secondi per lato. I valori iniziali sono 8 prima e 12 dopo. Se il commento è lungo aumenta il secondo valore. Se due note sono vicine le clip si sovrappongono.
- **Esporta clip e ZIP** genera la cartella `Export-…` nella sessione e la apre. Gli MP4 e i PNG sono presenti sia come file singoli sia all'interno di `review.zip`. Verifica il contenuto prima della condivisione. L'originale completo viene copiato solo selezionando l'opzione relativa e confermandola.
- Per riprendere una revisione usa **Apri sessione** e seleziona `session.json`. Mantieni accanto ad esso `recording.mp4` e l'eventuale `events.jsonl`. Per un video esistente privo di sessione usa **Importa MP4**. Il lettore nativo non importa capitoli OBS.

Con ChatGPT Work o Codex puoi allegare direttamente gli MP4 necessari con `REVIEW.md` e i PNG. Per un agente che lavora sulla repository indica una cartella di export già estratta. Parti dall'indice e consulta i log solo dove servono. Trovi un [prompt pronto](docs/PROMPT-REVISIONE.md).

## Privacy e risorse

Il programma funziona sul PC. Nessun account, servizio in background, server locale o invio automatico. I tasti digitati nelle altre applicazioni non vengono memorizzati. Restano visibili nel filmato se l'interfaccia li mostra. La casella del mouse riguarda il log di posizione ed eventi. Il cursore si controlla con un’opzione separata. L'audio del PC comprende l'uscita di altre app. SRT e dati web sono selezioni indipendenti dalle caselle Audio ed Eventi.

La cartella predefinita è `Video\ReviewKit`, tramite la cartella di sistema Windows, con ripiego su `%LOCALAPPDATA%\ReviewKit\Sessions`. La sincronizzazione cloud eventualmente configurata per quella cartella si applica ai file. I filmati sono in chiaro e restano sul disco fino alla tua cancellazione.

A 18 Mbit/s video, dieci minuti sono circa 1,35 GB decimali prima di audio, log e copie. Mantieni spazio per la cartella di export e il relativo ZIP. Su una sessione breve la clip può contenere l'intero video. I file non sono oscurati automaticamente.

## Collegamento a Start e aggiornamenti

La creazione del collegamento non richiede privilegi di amministratore e non imposta l’avvio automatico. Se sposti la cartella, elimina il vecchio collegamento **ReviewKit** da `shell:Programs` e ripeti **Aggiungi a Start.cmd** dalla nuova posizione. Conserva le sessioni separatamente. Per rimuovere l’app basta eliminare collegamento e cartella del programma.

## Ricompilare

Serve l'SDK .NET 10 con accesso a NuGet per il primo ripristino. La dipendenza diretta ScreenRecorderLib è fissata alla versione 7.0.1. Da PowerShell nella cartella del progetto puoi usare questi comandi.

```powershell
dotnet restore ReviewKit.slnx --locked-mode
dotnet build ReviewKit.slnx -c Release --no-restore -warnaserror
dotnet run --project tests/ReviewKit.Tests -c Release
dotnet publish src/ReviewKit.Desktop -c Release --self-contained true -p:RestoreLockedMode=true -o artifacts/win-x64
```

Il comando `.\tools\Build.ps1 -Publish -Smoke` compila, esegue i test portabili, pubblica e controlla la build appena creata su Windows. Per includere gli otto controlli multimediali facoltativi aggiungi `-FFmpeg "C:\percorso\ffmpeg.exe"` con ffprobe nella stessa cartella. L'eseguibile avviato dalla radice resta la copia consegnata in `portable`. Dopo una modifica usa la nuova build in `artifacts\win-x64`.

## Mappa del progetto

| Percorso | Contenuto |
| --- | --- |
| `ReviewKit.slnx` | Soluzione per IDE compatibili con .NET 10 |
| `src/ReviewKit.Core` | Formato, log, tempi, sottotitoli, diagnostica web, export e renderer alternativo |
| `src/ReviewKit.Desktop` | Finestre WPF, cattura nativa, Win32, annotazione e montaggio |
| `tests/ReviewKit.Tests` | Controlli ripetibili da terminale, senza framework di test esterni |
| `tests/ReviewKit.WindowsTests` | Prove WPF e cattura di finestre sintetiche senza audio. Vedi [Collaudo](docs/COLLAUDO.md) |
| `tools`, `samples`, `integrations` | Build, supporto scrcpy, campione e integrazione web |
| `docs` | [Architettura](docs/ARCHITETTURA.md) · [Dati](docs/FORMATO.md) · [Verifiche](docs/VERIFICHE.md) · [Collaudo](docs/COLLAUDO.md) |
| `licenses` | Avvisi delle dipendenze distribuite |
