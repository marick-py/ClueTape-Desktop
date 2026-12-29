# OrmaLoop Desktop

**V1 candidata 1.0.0-rc.4 · Windows x64 · interfaccia italiana**

**Mostra. Spiega. Verifica.** OrmaLoop è il nuovo nome di ReviewKit. Conserva le sessioni già registrate.

Registra una finestra di Windows, un intero monitor o importa un MP4. Aggiungi commenti, frecce e riquadri nei punti da rivedere. Per ogni segnalazione OrmaLoop prepara una clip, un’immagine annotata e, su richiesta, gli eventi del mouse. Un indice aiuta chi riceve il pacchetto a riprodurre il problema.

[Scarica la versione Windows x64](https://github.com/marick-py/OrmaLoop-Desktop/releases/tag/v1.0.0-rc.4) · [Guida al collaudo](docs/COLLAUDO.md) · [Web, terminale e Android](docs/INTEGRAZIONI.md)

![Schermata iniziale di OrmaLoop](docs/home.png)

Per avviare senza compilare, scegli lo ZIP **OrmaLoop-Desktop-1.0.0-rc.4-win-x64.zip** fra gli allegati della release. Il download automatico dei sorgenti di GitHub contiene solo il progetto .NET 10. La cattura di finestre e l’esportazione sono state collaudate su Windows 11 con contenuti sintetici. Prima di una sessione importante fai una prova di 30 secondi e riascolta la voce. Il microfono parte spento. La qualità della voce e del mix sul tuo dispositivo resta da verificare. [Stato delle verifiche](docs/VERIFICHE.md) · [Funzioni e sviluppi](docs/ROADMAP.md) · [Passaggio di consegne](HANDOFF.md).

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
2. Per trovarlo dal menu Start, apri **Aggiungi a Start.cmd** una volta dopo avere estratto la cartella nella sua posizione definitiva. Premi il tasto Windows, cerca **OrmaLoop** e premi Invio. Il collegamento personale avvia direttamente **portable/OrmaLoop.exe**. In alternativa usa **Avvia.cmd**. Il runtime .NET è già nella cartella. Mantieni i file insieme. Serve un sistema Windows x64 con Media Foundation, i componenti multimediali e [Microsoft Visual C++ Redistributable x64](https://aka.ms/vs/17/release/vc_redist.x64.exe). Usa preferibilmente Windows 11 aggiornato. Il target minimo di compilazione è Windows 10 build 19041. La build è priva di firma digitale.
3. In **Finestre** scegli un’app aperta e non minimizzata. In **Schermi** puoi scegliere un intero monitor. Aprendo questa scheda con **Miniature** attivo vedrai le immagini degli schermi, aggiornate circa ogni secondo quando l’app è in primo piano. Spegni **Miniature** prima di aprirla se sei in condivisione. Le immagini del selettore restano in memoria. **Aggiorna** rilegge l'elenco. Per le prime prove scegli una finestra. Su un intero monitor vengono catturate anche notifiche e altre applicazioni.
4. Per parlare durante la prova, spunta **Registra il microfono** e scegli il dispositivo. Se sparisce dall’elenco, scegline un altro esplicitamente. L’audio del PC è disattivato inizialmente. Se lo abiliti, l'uscita predefinita viene miscelata con la voce. L'indicatore nel pannello mostra il livello del mix. Per verificare la voce, riascolta la prova.
5. Parti da **30 fps con encoder hardware**. I 60 fps sono disponibili per transizioni rapide. La frequenza effettiva dipende dalla scena e dal carico. L'opzione hardware richiede accelerazione a Media Foundation. Il driver sceglie l'encoder. In caso di errore prova a disattivarla.
6. Per un controllo rapido premi **Prova 5 s**. La registrazione si ferma dopo circa cinque secondi dal primo fotogramma e si apre nell’editor. La prova è salvata nell’archivio. A seconda della sorgente, Windows può includere anche circa un secondo iniziale di avvio. Per registrare senza arresto automatico premi **Inizia registrazione**. Attendi che il pannello mostri il tempo trascorso. Verifica che indichi la sorgente audio desiderata. Se la finestra rimane statica, il video può iniziare con un breve tratto nero. Riproduci l'azione prima di segnalarla e descrivi l'esito desiderato. Trascina il pannello dalla riga superiore se copre l'app.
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

## Analisi e privacy

Dopo lo stop apri **Analisi e privacy** nell’editor. Le verifiche partono su richiesta e restano sul PC.

- **È successo prima** cerca l’ultimo clic sinistro, il clic web etichettato e l’ultimo errore nei 15 secondi precedenti la posizione attuale. Servono il registro del mouse o le tracce pertinenti. Scegli il momento, verifica il filmato e premi **Sposta segno qui** oppure **Segnala**. Tre clic ravvicinati in due secondi meritano un controllo. Da soli non dimostrano un blocco.
- **Controllo qualità** mostra sorgente, eventi persi e spazio disponibile. Analizza tre piccoli campioni per segnalare fotogrammi quasi neri. Situazioni brevi possono sfuggire. Con un tema scuro verifica visivamente. Il livello audio del mix non garantisce di sentire la voce.
- **Intervalli privati** conserva l’originale e impedisce l’export di tutti i media, degli eventi, del contesto e degli SRT. Restano esportabili solo i segni esterni in formato testo, con tempi, categorie, coordinate e note. Rileggi le note e condividi solo il nuovo export. Gli ZIP già creati, gli appunti e la cartella della sessione rimangono invariati. Nessun oscuramento automatico.
- **Prima e dopo** apre un `index.json` di un precedente export **Clip e dettagli**. Riconosce i segni della stessa sessione anche se rinumerati. Fra prove diverse usa una nota univoca identica e la stessa categoria per ogni passo. Mostra scarti temporali rispetto al primo segno comune, variazioni di clic, errori e durata massima per richieste HTTP etichettate. Con **Copia differenze** puoi fornire solo le variazioni a chi conosce già la base.

![Ricerca dell’ultimo clic e dell’errore precedente](docs/earlier.png)

### Limiti di consegna

Scegli il formato nell’editor, poi apri **Limiti di consegna** per valutare la selezione. Il profilo vale per questa revisione. Se superi un tetto, OrmaLoop ferma l’export e indica cosa ridurre. Il profilo Standard mantiene i normali controlli, compreso il massimo di 200 segni.

| Profilo | Caratteri in REVIEW.md | Immagini | Pixel totali dei PNG | Durata clip richiesta | Eventi diagnostici |
| --- | ---: | ---: | ---: | ---: | ---: |
| Essenziale | 2.000 | 2 | 2,5 milioni | 15 s | 50 |
| Intermedio | 6.000 | 6 | 12,5 milioni | 60 s | 300 |

I limiti non misurano il costo in token, i byte dell’indice JSON o le dimensioni dello ZIP. Con Essenziale o Intermedio disattiva **Eventi** e il video integrale. I tempi delle clip sovrapposte si sommano. La sintesi conta gli eventi pertinenti prima del raggruppamento. Il limite per **Copia testo** si sceglie separatamente.

![Stima con tre immagini selezionate e limite di due](docs/analysis.png)

## Condividere meno dati con un modello AI

Dopo lo stop, scrivi il problema e il risultato atteso. In **Anteprima AI** controlla il testo e premi **Copia testo**. Scegli tutte le segnalazioni o un solo ID. Nel terzo menu trovi **Revisione AI**, **Checklist**, **Ticket**, **Aiutami** e **Proposta di test**. Queste varianti adattano il testo da copiare, senza modificare lo ZIP. Il limite iniziale di 2.000 caratteri vale per la copia. Puoi aumentarlo a 6.000 o 12.000 oppure disattivarlo. La sintesi è prodotta localmente senza chiamare modelli. Il costo del servizio a cui invierai il materiale dipende dal modello e dalle modalità di elaborazione.

![Sintesi con errore di rete ed eventi sincronizzati](docs/brief.png)

| Formato di export | Cosa condividere |
| --- | --- |
| Sintesi AI · testo | Il solo `REVIEW.md`. Nessun video, audio, log grezzo o lettura del registro mouse. |
| Sintesi AI + PNG | Aggiunge un’immagine annotata per segnalazione con lato maggiore fino a 1024 px. Invia solo quelle richieste. |
| Clip e dettagli | Formato originale con filmati e indice. Per un gesto o un problema audio allega la clip dell’ID interessato. |

Lo ZIP comprende tutti gli ID spuntati. I due formati sintetici limitano i dettagli per ID e segnalano i tagli. Il testo non trascrive la voce. Puoi aggiungere un SRT. In una registrazione desktop usa **Allega tracce** per scegliere insieme JSON web e JSONL del terminale. Apri l’elenco degli eventi per saltare al relativo istante. [Istruzioni ed esempi](docs/INTEGRAZIONI.md).

## Rivedere e consegnare

![Editor di OrmaLoop con tre segnalazioni di esempio](docs/editor.png)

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

Se esiste il precedente archivio `ReviewKit` nella stessa posizione, OrmaLoop continua a usarlo. La cartella predefinita per le nuove installazioni è `Video\OrmaLoop`, tramite la cartella di sistema Windows, con ripiego su `%LOCALAPPDATA%\OrmaLoop\Sessions`. La sincronizzazione cloud eventualmente configurata per quella cartella si applica ai file. I filmati sono in chiaro e restano sul disco fino alla tua cancellazione.

A 18 Mbit/s video, dieci minuti sono circa 1,35 GB decimali prima di audio, log e copie. Mantieni spazio per la cartella di export e il relativo ZIP. Su una sessione breve la clip può contenere l'intero video. I file non sono oscurati automaticamente.

## Collegamento a Start e aggiornamenti

Chiudi l’editor precedente prima di aggiornare. Le sessioni normali rimangono in schema 1. La prima regola privata attiva lo schema 2 e impedisce l’apertura con le vecchie versioni. Rimuovendo l’ultima regola torni allo schema 1. I segni già esclusi restano deselezionati.

La creazione del collegamento non richiede privilegi di amministratore e non imposta l’avvio automatico. Se sposti la cartella, elimina il vecchio collegamento **OrmaLoop** da `shell:Programs` e ripeti **Aggiungi a Start.cmd** dalla nuova posizione. Conserva le sessioni separatamente. Per rimuovere l’app basta eliminare collegamento e cartella del programma.

## Ricompilare

Serve l'SDK .NET 10 con accesso a NuGet per il primo ripristino. La dipendenza diretta ScreenRecorderLib è fissata alla versione 7.0.1. Da PowerShell nella cartella del progetto puoi usare questi comandi.

```powershell
dotnet restore OrmaLoop.slnx --locked-mode
dotnet build OrmaLoop.slnx -c Release --no-restore -warnaserror
dotnet run --project tests/OrmaLoop.Tests -c Release
dotnet publish src/OrmaLoop.Desktop -c Release --self-contained true -p:RestoreLockedMode=true -o artifacts/win-x64
```

Il comando `.\tools\Build.ps1 -Publish -Smoke` compila, esegue i test portabili, pubblica e controlla la build appena creata su Windows. Per includere gli otto controlli multimediali facoltativi aggiungi `-FFmpeg "C:\percorso\ffmpeg.exe"` con ffprobe nella stessa cartella. L'eseguibile avviato dalla radice resta la copia consegnata in `portable`. Dopo una modifica usa la nuova build in `artifacts\win-x64`.

## Mappa del progetto

| Percorso | Contenuto |
| --- | --- |
| `OrmaLoop.slnx` | Soluzione per IDE compatibili con .NET 10 |
| `src/OrmaLoop.Core` | Formato, log, tempi, sottotitoli, diagnostica web, export e renderer alternativo |
| `src/OrmaLoop.Desktop` | Finestre WPF, cattura nativa, Win32, annotazione e montaggio |
| `tests/OrmaLoop.Tests` | Controlli ripetibili da terminale, senza framework di test esterni |
| `tests/OrmaLoop.WindowsTests` | Prove WPF e cattura di finestre sintetiche senza audio. Vedi [Collaudo](docs/COLLAUDO.md) |
| `tools`, `samples`, `integrations` | Build, supporto scrcpy, campione e integrazione web |
| `docs` | [Architettura](docs/ARCHITETTURA.md) · [Dati](docs/FORMATO.md) · [Verifiche](docs/VERIFICHE.md) · [Collaudo](docs/COLLAUDO.md) |
| `licenses` | Avvisi delle dipendenze distribuite |
