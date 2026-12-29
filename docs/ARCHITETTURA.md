# Architettura e scelte di progetto

## Confini

| Componente | Responsabilità | Test principale |
| --- | --- | --- |
| OrmaLoop.Core | Dominio, selezione, finestre temporali, eventi, SRT, web e archivio | Console su .NET 10 |
| OrmaLoop.Desktop | Ciclo di vita WPF, P/Invoke, sorgenti Windows, annotazioni e transcodifica | Compilazione win-x64 e controllo nativo |
| integrations/web | Eventi diagnostici volontari da una pagina in sviluppo | Node e controllo browser |
| tools/Android.ps1 | Avvio di scrcpy con titolo distinguibile | PC e telefono collegati |

Il percorso predefinito non dipende da Python, OBS, Node, FFmpeg o da API a pagamento. L'app non avvia agenti e non gestisce le loro credenziali.

## Selettore e risorse

Solo le righe visibili usano le [miniature DWM](https://learn.microsoft.com/windows/win32/dwm/thumbnail-ovw) delle finestre. Il compositore le posiziona in pixel fisici nelle righe e nella vista grande. Per gli schermi si riduce l’area del monitor selezionato con StretchBlt in memoria, nella scheda dedicata. L’aggiornamento periodico dello schermo richiede il primo piano. Nessun ripiego da una finestra sul desktop. Le anteprime si spengono alla registrazione e con la finestra nascosta. Possono essere nere per superfici protette.

La sintesi, il raggruppamento e la selezione delle immagini avvengono dopo lo stop. Le tracce facoltative vengono correlate tramite UTC in revisione. La modalità testo salta lettura del log mouse e transcodifica. La modalità visiva usa solo la parte di MediaWriter che genera il PNG.

## Dal pulsante di avvio al filmato

1. `Native.Sources` enumera finestre visibili di altri processi e monitor. Le finestre minimizzate o nascoste dal compositore sono escluse. Il titolo serve alla scelta e non entra nel manifesto. Si verifica l'associazione fra handle e PID prima dell'avvio.
2. `MainWindow.StartClick` crea una cartella univoca, una sessione iniziale e il pannello mobile. `InputSession` associa i comandi e, se abilitato, registra il solo dispositivo mouse Raw Input. `Hide` lascia attivo l'handle che riceve gli eventi. Il programma prova a restituire il focus alla finestra scelta.
3. `CaptureJob` configura ScreenRecorderLib per una sola sorgente Windows Graphics Capture. Richiede H.264 Main a 30 fps e 10 Mbit/s per impostazione iniziale oppure 15 fps e 4 Mbit/s, 60 fps e 18 Mbit/s o combinazione personalizzata. L'hardware è preferito per impostazione iniziale. Il fallback software si seleziona dalla schermata iniziale. L’audio è disattivato all’avvio. Se richiesto, il formato è AAC stereo 128 kbit/s. La selezione esplicita di un dispositivo scomparso blocca l’avvio finché non viene aggiornata. L’indicatore richiede IsAudioPacketPreviewEnabled. La presenza di segnale nel mix non garantisce che una singola sorgente sia udibile. Con entrambe le sorgenti attive, l'uscita del PC è attenuata a 0,35 per lasciare spazio alla voce. Il file è un MP4 classico finalizzato al termine.
4. `OnFrameRecorded` osserva il primo fotogramma, fissa un riferimento monotono e campiona la posizione del cursore per ciascuna callback. Non richiede una copia del frame video in RAM. `OnAudioPacketRecorded` aggiorna un indicatore di picco complessivo. La chiusura del flusso è segnalata da una TaskCompletionSource con continuazioni asincrone per non disporre il recorder all'interno di una callback nativa.
5. Con un tasto o un pulsante il thread UI crea un Marker. Gli strumenti di disegno e la nota testuale mantengono l'istante di apertura. `DrawWindow` usa una finestra trasparente sulle coordinate fisiche del target, con richiesta di esclusione dalla cattura e disegno in unità WPF normalizzate. `StrokeView` usa la stessa geometria per anteprima e PNG.
6. Allo stop si attende il completamento nativo, si scollegano gli input, si svuota la coda eventi e si ispeziona il file con `MediaClip`. La durata del file prevale sulla stima del timer. L'editor salva periodicamente dopo 350 ms di inattività e di nuovo in chiusura.

## Tempi, prestazioni e precisione

Lo zero del log locale corrisponde alla ricezione della prima callback del recorder. Da quel momento `Stopwatch` fornisce i tempi relativi dei callback, degli input e dei segni. La proprietà UTC serve solo a correlare la diagnostica web. I timestamp arrivano dal processo che osserva gli eventi e non rappresentano necessariamente i PTS dell'encoder. Input e callback possono arrivare in ordine diverso nello stesso millisecondo.

Con una finestra statica il file può contenere fotogrammi neri prima della prima callback. Dopo uno stop con tempo noto, `CaptureJob.AlignToVideo` calcola la differenza tra la durata MP4 e il tempo trascorso dalla prima callback alla richiesta di arresto. Accetta solo un anticipo maggiore di un fotogramma e contenuto nel tempo misurato tra Record e la prima callback. Sposta in avanti i segni e anticipa l’origine UTC. Registra la differenza in `eventOffsetMs`. `Exporter.Slice` la applica al log locale prima di selezionare gli eventi delle clip. La riapertura di una sessione non ricalcola la correzione. L’operazione stima un anticipo iniziale, senza correggere derive interne o riscrivere il video. Una finalizzazione spontanea senza richiesta di stop non fornisce questa misura.

La registrazione a frame rate fisso può ripetere una superficie statica. Il picco nei tempi fra callback riflette anche il carico dell'encoder e dello scheduler. Non dedurre automaticamente che l'app sia rimasta bloccata. Per misurare il ritardo fra input e presentazione serve un riferimento nel processo sotto esame, una traccia di rendering o un evento osservabile comune. Le coordinate del mouse usano i bordi DWM estesi, con ripiego su GetWindowRect. Durante la cattura di una finestra, il cursore viene accettato soltanto se la sorgente è in primo piano e la finestra radice sotto il puntatore coincide con il target. I controlli usano lo stato osservato all’elaborazione del messaggio. Con ridimensionamento proporzionale e bande nere, `Bounds.InFrame` converte sia il cursore sia le forme nella superficie iniziale del video. Una finestra minimizzata non ha coordinate utilizzabili. Durante un cambio di scala o dimensione tra l’apertura del disegno e la sua conclusione può restare un errore. Il monitor selezionato viene ricontrollato per nome e geometria, senza ripiego su un altro monitor.

`TraceWriter` usa un canale limitato a 16.384 eventi e un unico lettore. I produttori non attendono l'I/O. Un evento rifiutato incrementa il contatore di perdita. Il file JSONL viene scritto progressivamente e chiuso allo stop. È possibile che due righe consecutive abbiano tempi scambiati. I calcoli sugli intervalli ordinano i tempi. Il conteggio delle perdite riguarda il canale interno. Non misura pacchetti già aggregati o scartati da Windows.

## Export

`Timeline.Plan` costruisce un intervallo semiaperto per ogni segno incluso, in ordine temporale. `Exporter.RunAsync` crea una cartella temporanea accanto alla registrazione. Il log viene percorso una volta e ridistribuito nelle finestre attive. Il costo cresce con il numero di segni, fino al limite operativo di 200 per esportazione. Per numerosi segni su sessioni di ore valutare un indice per blocchi temporali. Le clip sono elaborate in serie per contenere l'uso di memoria e GPU.

- `MediaWriter` usa Windows.Media.Editing. Ricrea una composizione per intervallo, imposta TrimTimeFromStart ed End, estrae un fotogramma vicino al segno, rende il PNG e transcodifica con preferenza Precise. Controlla la durata con tolleranza 500 ms e la presenza o l'assenza di audio. Il limite è una guardia di integrità, non una misura dell'errore effettivo.
- `FfmpegWriter` è facoltativo. Attivalo impostando `REVIEWKIT_FFMPEG` sul percorso assoluto dell'eseguibile prima dell'avvio. Il file selezionato viene eseguito in locale tramite ArgumentList. L'editor passa al renderer un delegato WPF per le forme. La preview e l'ispezione del file usano ancora i componenti multimediali Windows. Il test Linux verifica i tagli FFmpeg e i PNG senza disegno WPF.

Il file ZIP viene chiuso prima di rinominare la cartella temporanea. In caso di errore o annullamento si tenta di eliminare solamente quella cartella. Una terminazione forzata può lasciare file `.partial` o un originale privo dell'indice MP4. I JSON già finalizzati possono essere recuperabili. Prevedere un formato resistente ai crash come attività futura.

## Analisi locale dopo lo stop

`Disk.BeginReview` usa un file esclusivo a durata limitata per impedire che due editor OrmaLoop salvino versioni diverse della stessa sessione. Le versioni precedenti vanno chiuse prima dell’aggiornamento. `Session.Shared` applica inclusione e intervalli privati prima della pianificazione. `Brief` e `Exporter` controllano anche il formato e gli allegati.

`ReviewTools.Earlier` scorre una sola volta il log su richiesta, fuori dal thread grafico, conservando i clic pertinenti. `ReviewTools.Compare` usa il modello dell’indice e non rilegge il video. `Delivery` misura gli elementi pianificati prima del rendering. Il profilo Standard evita il calcolo preventivo se la sessione è ordinaria. Il controllo della luminosità decodifica tre campioni da 96×54 nel lettore Windows. Nessuna di queste operazioni viene eseguita nel callback di cattura.

## Fonti tecniche

- [ScreenRecorderLib su NuGet, versione fissata](https://www.nuget.org/packages/ScreenRecorderLib/7.0.1) e [guida API 7](https://github.com/sskodje/ScreenRecorderLib/wiki/Quickstart-guide-v7.x.x-and-newer)
- [MediaComposition](https://learn.microsoft.com/windows/apps/develop/media-authoring-processing/media-compositions-and-editing) e [RenderToFileAsync](https://learn.microsoft.com/uwp/api/windows.media.editing.mediacomposition.rendertofileasync)
- [Raw Input](https://learn.microsoft.com/windows/win32/inputdev/about-raw-input), [registrazione scorciatoie](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-registerhotkey) e [esclusione delle finestre](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity)

## Vincoli da conservare

La selezione della finestra è esplicita. Un errore non deve mai causare il passaggio automatico alla cattura completa. Evita hook della tastiera, invio automatico di dati, URL completi, cookie e contenuti HTTP nei log. Ogni futura acquisizione di dati aggiuntivi deve essere chiaramente indicata nel flusso di registrazione e nell'export.
