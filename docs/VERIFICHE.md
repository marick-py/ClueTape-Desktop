# OrmaLoop Desktop · Collaudo Windows della V1

**29 dicembre 2026 · 1.0.0-rc.4 · Windows x64**

La candidata è utilizzabile per acquisire una finestra, annotare, riaprire la sessione ed esportare clip e immagini. Per iniziare usa **Avvia.cmd**, scegli una finestra e lascia **30 fps con encoder hardware**. Microfono e audio del PC partono spenti. Prima di affidarle un commento importante, attiva il microfono scelto, registra 30 secondi e riascolta sia l’originale sia la clip. La prova vocale resta il principale controllo aperto per dichiarare stabile la V1.

L’ambiente di prova comprende Windows 11 x64 build 26200, scala 100%, RTX 4070 SUPER con driver 621.47, SDK .NET 10.0.405, runtime .NET e Windows Desktop 10.0.16, ScreenRecorderLib 7.0.1 e FFmpeg/ffprobe 9.0.1. Solo contenuti sintetici locali. Nessuna sessione personale aperta, nessuna acquisizione del microfono, dell’uscita audio del PC o dell’intero monitor.

## Quarta candidata · OrmaLoop

- Build Release senza avvisi. 71 verifiche portabili e 8 su MP4 e PNG con FFmpeg. Test JavaScript, Chrome isolato con fetch 503 e XHR 204, pipeline PowerShell con 20.006 righe in 280 ms, 6 oltre soglia segnalate e interruzione anticipata.
- Nuova elaborazione della prova congiunta della RC3. Sette eventi, errore HTTP 503 e terminale su R002, nessun URL o testo grezzo automatico. ZIP testuale di 574 byte in 29 ms e tre clip FFmpeg per 126.987 byte in 451 ms. Nella prova precedente il tempo per le clip era 387 ms. Sono misure singole che includono l’avvio dei processi esterni. Nessun vantaggio di velocità deducibile per il video. Confermata la lettura del campione 0.1.0.

- Apertura nell’editor di una copia della prova sintetica della RC3. Due segni, durata 31.000 ms e offset 988 ms conservati. Test dello schema 2, del rifiuto del secondo editor, di intervalli sovrapposti, della deselezione e dell’esclusione di dati sensibili direttamente nello ZIP.
- Quattro registrazioni consecutive, stop immediato e prova automatica da cinque secondi. Il filmato della prova dura 6.100 ms circa incluso l’avvio WGC. Verificati la riapertura protetta, la riduzione del PNG, i tre campioni di luminosità sul filmato a barre, il salto a clic ed errore e i limiti di consegna.
- Sul campione offline con 120 richieste di disturbo l’errore HTTP 500 per R002 a 17,950 s compare dopo 247 byte UTF-8. La copia si ferma a 2.000 caratteri e segnala le omissioni. Testato l’export testuale con log mouse bloccato e renderer che fallirebbe se chiamato.
- Confronto di due indici dopo la rinumerazione degli ID e fra prove con note univoche o ambigue. La verifica della ripetizione dei clic copre correzione temporale, scarto di eventi futuri e perdite.

| Scena sintetica a 640×360 | CPU processo sul totale | RAM a 5 s | Callback | Eventi persi | Scarto inizio / fine |
| --- | ---: | ---: | ---: | ---: | ---: |
| RC3 · 15 fps, hardware richiesto | 2,67% | 198 MiB | 92 | 0 | non confrontato |
| RC4 · 15 fps, hardware richiesto | 2,53% | 196 MiB | 91 | 0 | +32 / +29 ms |
| RC3 · 30 fps, software | 1,39% | 255 MiB | 899 | 0 | +42 / +21 ms |
| RC4 · 30 fps, software | 1,45% | 255 MiB | 899 | 0 | −17 / +27 ms |

Singole esecuzioni su questo PC, rispettivamente di 6 e 30 secondi. Il processo comprende anche la scena sintetica. Decodificati 104 e 930 fotogrammi nella RC4. Nessuna attribuzione del carico GPU al singolo encoder. I test lunghi a 1440p e di dieci minuti sono risultati delle versioni precedenti.

## Terza candidata

- Compilazione Release e pubblicazione Windows x64. La suite contiene 49 controlli portabili e 8 multimediali. Restano separati i test WPF, JavaScript e PowerShell.
- Verificata visivamente la presenza di tre miniature DWM contemporanee nel video della sola finestra di test. Scorrimento di 17 righe, ricerca, disattivazione, cambio scheda e rilascio delle miniature. Per gli schermi sono state sostituite immagini sintetiche nel test del selettore. Il prelievo dal desktop fisico via GDI e la resa su più monitor restano da verificare.
- Prova a 15 fps con encoder hardware richiesto, 4 Mbit/s e cursore disattivato. 92 callback, 0 eventi rifiutati. Prova di 30 s a 30 fps software con 899 callback, 930 fotogrammi, scarti di +42 e +21 ms, 0 eventi rifiutati. Confermati quattro angoli e annullamento senza perdita della sessione. Superate le quattro catture consecutive e lo stop immediato.
- Chrome con profilo isolato su pagina locale e terminale Node in parallelo alla scena sintetica. Sette eventi coincidenti, fra cui fetch 503 e XHR 204. L’errore 503 e l’errore terminale sono comparsi su R002. Nessun testo di prova libero o URL nei dati automatici. In un test separato 20.006 righe hanno prodotto 20.000 eventi e 6 omissioni segnalate. Verificata la chiusura anticipata. Gli orari di ricezione restano approssimativi.
- Esportazione di tre segni con un secondo per lato. Sul campione, ZIP testuale di 572 byte prodotto in 31 ms contro 126.817 byte in 387 ms per le clip FFmpeg. Sono osservazioni singole, non stime di token o crediti. Con 120 richieste di rumore il primo HTTP 500 compare dopo 248 byte UTF-8. Controllati il limite di 2.000 caratteri, la scelta per ID, il caso SRT lungo con sovrapposizione, l’esclusione di dati privati e la generazione del PNG ridotto.

## Storico della seconda candidata

L’app ora ha un’icona integrata e un collegamento personale facoltativo per Start. I controlli Video e Audio sono separati, il pulsante di avvio rimane visibile, la barra del tempo ha segni selezionabili e il pannello offre comandi testuali. Le prove lunghe e le misure 1440p sono state eseguite durante lo sviluppo della prima candidata. Il percorso di acquisizione, l’encoder e l’allineamento sono invariati nella seconda. I controlli di compilazione, interfaccia e acquisizione breve sono specifici della nuova versione.

## Risultati precedenti fino alla RC2

| Prova | Esito ed evidenza |
| --- | --- |
| Consegna iniziale 0.1.0 | Hash verificati, controllo nativo PASS, 40 controlli .NET e FFmpeg, modulo web superato. Confermati i due ZIP e la freccia sul campione. |
| Build della candidata | Restore bloccato della soluzione, Release senza errori o avvisi, **46 controlli su 46** di cui 38 sul dominio e 8 multimediali, test Node superato. Pubblicazione autonoma x64. |
| Avvio e diagnostica | Collegamento personale confermato da Get-StartApps. Avvio dal collegamento, finestra iniziale reattiva e chiusura con codice 0. Verifica.cmd e controllo della pubblicazione PASS. Caricati libreria nativa e componenti multimediali. Enumerati due ingressi senza aprire flussi. |
| Export nativo | Campione H.264 640×360 a 30 fps, durata 5 s. Due clip da 2,000 s con video H.264. Prima traccia AAC da 2,005 s, seconda clip senza audio. Immagine 640×360 con freccia confermata anche visivamente. |
| Audio sintetico | Un tono a 850 Hz aggiunto a una copia del campione ha prodotto un segnale misurabile nella clip con audio, livello medio −24,1 dB e picco −20,8 dB. Nessuna traccia audio nell’altra. Nessun ascolto umano. |
| Editor WPF | Copia del campione, lettura, seek a 2 s, nota italiana su due righe, categoria, freccia e riquadro, annullamento tratto, spostamento a 2,050 s, riapertura, SRT e contesto. Due ZIP con nota privata esclusa e segno all’ultimo ms. Provata anche la finestra ridotta a 910×470 unità logiche. |
| Cattura WGC con audio spento | Prova di 30 s a 640×360 in software. Nell’ultima esecuzione 900 callback, 930 fotogrammi decodificati, 0 eventi rifiutati, scarto di −2 ms all'inizio e −5 ms alla fine. Verificati i quattro riferimenti verdi sul PNG. Annullamento durante la transcodifica con sessione riapribile, dimensione originale invariata e precedente ZIP conservato. |
| Pannello e ciclo di vita | Stop prima del primo fotogramma e quattro acquisizioni consecutive. Stop dal pannello, WM_HOTKEY inviato alla sola finestra di test, stop durante il disegno, minimizzazione, ripristino, ridimensionamento e chiusura della sorgente. Revisione e segni salvati. Windows ha accettato l’esclusione del pannello. |
| Input e riservatezza | Verificato il filtro con due handle WPF. Il decodificatore ha registrato 8.000 spostamenti sintetici e 8 eventi fra pulsanti e rotelle con 0 perdite. Verificati intervalli sovrapposti, esclusione dei campi di testo dai log e rifiuto dell’originale con audio spento o segni esclusi. |
| Sessione precedente e web | Aperto il manifesto 0.1.0 con offset zero. Chrome 159 in profilo isolato ha generato due clic etichettati e un cambio pagina locale. La traccia, associata per orario alla sessione sintetica contemporanea, è comparsa solo nella seconda delle tre clip FFmpeg. Il browser non era la finestra registrata. |
| Prove negative | DLL assente e campione assente in prove separate. Codice 1 e FAIL in entrambi i casi, categoria corretta e HRESULT 0x80070002. Un ID microfono inesistente è stato respinto prima dell’apertura. |

I test WPF usano i controlli dell’app e chiamano direttamente alcuni gestori. La selezione file, i gesti fisici e il layout di tastiera richiedono ancora una prova manuale. I conteggi della suite portabile non includono i controlli WPF.

## Sincronizzazione e stabilità

Un avvio su finestra statica poteva inserire circa un secondo di nero prima della prima callback. In una registrazione di dieci minuti precedente alla correzione, il cambio di colore arrivava **987 ms** dopo il primo segno e **1.027 ms** dopo l’ultimo. Con contenuto animato sin dall’avvio, in prove brevi lo scarto scendeva sotto 10 ms. La durata del nero varia.

La correzione stima il tratto iniziale dalla durata finale dell’MP4, dall’istante dello stop e dall’attesa prima della prima callback. Allinea segni, eventi e origine UTC senza riscrivere il filmato. Il nero iniziale può restare visibile. Il file privato può contenere il campo facoltativo `eventOffsetMs`. Le sessioni precedenti usano zero. Vedi [formato](FORMATO.md) e [architettura](ARCHITETTURA.md).

Nella prova corretta di **10 minuti** a 30 fps hardware con attività intermittente, lo scarto è stato **61 ms all’inizio e 62 ms alla fine**. La differenza fra i due punti è 1 ms. Il filmato dura 600,968 s. Il processo ha occupato da 187 a 195 MiB nei campioni osservati. Sono state registrate 8.014 callback e decodificati 6.939 fotogrammi, con 0 eventi rifiutati. I tre riavvii successivi hanno mostrato scarti iniziale/finale di 23/28, 0/9 e 24/2 ms. Soglia adottata per ciascun punto, 150 ms. Le due prove lunghe avevano attività diverse. Misurano la sincronizzazione visiva del test, senza qualificare la deriva audio.

## Misure a 2560×1440

Quattro prove con una finestra sintetica di dimensioni fisiche verificate, più grande del desktop disponibile. Contatore attivo per 60 secondi dopo la prima callback, due cambi di colore, nessun audio. I filmati includono circa un secondo iniziale. Scarto positivo quando il cambio di colore compare dopo il segno.

| Richiesta | MP4 decodificati | Callback | Pausa max tra callback | CPU | GPU Video Encode | Scarto inizio / fine |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 30 fps software | 1.830 | 1.796 | 244 ms | 2,52% | 0% | +22 / +40 ms |
| 30 fps hardware | 1.830 | 1.797 | 64 ms | 0,92% | 13,3% | −6 / +24 ms |
| 60 fps software | 3.597 | 2.695 | 167 ms | 3,72% | 0% | +23 / +39 ms |
| 60 fps hardware | 3.479 | 3.542 | 49 ms | 1,24% | 29,1% | +20 / +7 ms |

CPU del processo di prova inclusa la scena WPF, normalizzata sul numero di processori logici. GPU media del motore Video Encode del processo, 12–13 campioni per configurazione. NVIDIA ha riportato sessioni H.264 sul PID del test hardware. Il nome interno del trasformatore Media Foundation non è stato rilevato. Le prove hanno condiviso la macchina con altri test. Il numero di immagini dell’app, le callback del registratore e i fotogrammi decodificati sono misure distinte. Sui 60 fps la frequenza effettiva non è garantita, specialmente con scene statiche.

## Problemi riprodotti e correzioni

- **Stop immediato.** La libreria poteva completare senza errori con un MP4 da zero byte. Ora la sessione resta disponibile e il pannello segnala l’assenza di fotogrammi senza tentare la riproduzione.
- **Cambio di proporzioni.** Ingrandendo in larghezza una finestra, le bande nere alteravano le coordinate. La trasformazione è condivisa da mouse e disegno. Su 344 righe, il contenuto è stato osservato fra le righe 59 e 282 comprese, contro l’intervallo previsto da 59 a 285 escluso. Scarto massimo 2 pixel.
- **Microfono.** La libreria lasciava disattivata l’anteprima dei pacchetti audio. Ora il pannello esplicita la sorgente, abilita i dati di livello quando richiesti e segnala a fine acquisizione una traccia assente o un mix senza segnale rilevato. Un ingresso mancante non viene sostituito automaticamente.
- **Risoluzione e input.** La prima finestra di prova 1440p era stata limitata da Windows a 1940×1100. La prova è stata interrotta e ripetuta con dimensioni verificate, senza modificare il desktop. L’editor ora scorre sulle aree ridotte. Il log esclude anche finestre sovrapposte al target.
- **Pubblicazione.** La prima prova di pubblicazione bloccata restituiva NU1004 perché il parametro globale di piattaforma cambiava il ripristino di Core. Lo script usa ora il target x64 già dichiarato da Desktop. La pubblicazione pulita è riuscita.

## Prove ancora aperte

1. **Voce e mix**, solo con consenso. Scegliere il microfono, parlare all’inizio e alla fine, verificare livello e ascoltare originale e clip. Ripetere con il mix solo se richiesto. Un segnale nel mix può provenire interamente dal PC.
2. **Interazione fisica.** Provare scorciatoie, drag, rotelle, cambio di focus, frequenza di polling reale, passaggio fra monitor e DPI al 150%. La prova a finestra ridotta non modifica la scala di Windows.
3. **Integrazioni facoltative.** Verificare su una build di sviluppo del sito e su telefono autorizzato con scrcpy. Nessuna modifica a progetti esterni e nessun accesso al telefono.

La precisione dei PNG dipende anche da MediaComposition. Sul campione il segno a 2,000 s ha prodotto l’immagine a 1,933 s. Per un evento molto breve controllare la clip ed eventualmente regolare il segno di 50 ms.

[Comandi di collaudo](COLLAUDO.md) · [Esiti dei controlli](risultati.txt) · [Guida iniziale](../README.md)
