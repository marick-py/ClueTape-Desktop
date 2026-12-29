# Formato della sessione e della consegna

I JSON usano UTF-8, nomi camelCase e numeri in millisecondi interi. Per i tipi canonici consulta Model.cs, Timeline.cs, Export.cs e WebTrace.cs. L’indice usa lo schema 1. La sessione usa lo schema 1 finché non vengono applicati intervalli privati.

## Protezione della sessione

La presenza di almeno un intervallo in `privateRanges` richiede lo schema 2, che i lettori precedenti rifiutano. Ogni intervallo deve rispettare `0 <= from < until <= durationMs`. L’inizio è incluso e la fine esclusa. Le sovrapposizioni contano come unione. La regola prevale su `include`. Si possono esportare solo note, tempi, categorie e coordinate dei segni esterni nel file REVIEW.md. Contesto, SRT, diagnostica, log, indice, immagini, audio e video sono bloccati per tutta la sessione. Il file originale resta integro. Le copie già diffuse non cambiano. Rimuovere l’ultima regola ripristina lo schema 1 senza reincludere i segni in automatico. Chiudere prima eventuali editor precedenti.

## Cartella privata RK-data-ora-id

| Nome | Semantica |
| --- | --- |
| `recording.mp4` | Originale della registrazione o copia dell'MP4 importato |
| `session.json` | Sessione e segni inclusi o esclusi, modificabile dall'editor |
| `events.jsonl` | Una riga per callback e, se richiesti, eventi mouse. Assente per video importati |
| `Export-data-ora-id` | Risultato di un'esportazione riuscita. Ogni export usa un nome nuovo |

Il manifesto include `id`, `startUtc`, `durationMs`, `source`, `targetFps`, `microphone`, `systemAudio`, `pointer`, `hardwareRequested`, dimensioni dopo l'analisi del file, `framesObserved`, `eventsLost` e `markers`. I flag descrivono le opzioni richieste per la registrazione. I file importati non attestano quali dispositivi audio siano stati usati. L'orario di importazione non permette l'allineamento web.

Un segno ha un'identità GUID stabile soltanto nella sessione. `atMs` è relativo alla registrazione. `kind` vale `bug`, `interface`, `performance` o `note`. Le forme sono associate al segno e memorizzate come estremi normalizzati fra 0 e 1. L'origine è l'angolo superiore sinistro. Per una freccia `to` è la punta. Per un riquadro gli estremi sono angoli opposti.

### Compatibilità delle sessioni

I campi facoltativi `videoMbps` (4, 10, 18 o 30) e `hideCursor` descrivono il profilo richiesto dalla RC3. Se assenti, restano il comportamento precedente del bitrate e il cursore visibile. Il file di sessione non contiene anteprime o titoli del selettore.

Lo schema 1 accetta il nuovo campo facoltativo `eventOffsetMs` fra zero e `durationMs`. Una sessione 0.1.0 si apre con valore zero, senza riscrivere video o log. Se il valore è zero il salvataggio omette la proprietà. Su una sessione nuova con anticipo rilevato, `startUtc` e `markers[].atMs` includono già la correzione. Solo per leggere direttamente il file privato `events.jsonl` somma `eventOffsetMs` a `ms` prima del confronto con il video. Le clip, l’indice e i log esportati hanno tempi già corretti. Evita di salvare una sessione nuova con la vecchia app perché perderebbe il campo facoltativo.

## Log

Esempio illustrativo di righe di una sessione.

```jsonl
{"ms":501,"event":"frame","cursor":{"x":0.41,"y":0.52},"frame":31}
{"ms":504,"event":"leftDown","cursor":{"x":0.41,"y":0.52}}
{"ms":516,"event":"move","cursor":{"x":0.42,"y":0.52}}
{"ms":537,"event":"leftUp","cursor":{"x":0.42,"y":0.52}}
{"ms":570,"event":"wheel","cursor":{"x":0.42,"y":0.52},"delta":-120}
```

Gli eventi riconosciuti sono `frame`, `move`, `wheel`, `hWheel` e le coppie Down/Up per `left`, `middle`, `right`, `x1`, `x2`. La posizione associata a una callback può essere assente. I pulsanti sono eventi indipendenti. Se un trascinamento esce dal bersaglio si può perdere il rilascio. Il delta della rotella è il valore con segno fornito da Windows. Il campo `frame` è il contatore della libreria di cattura e rimane quello dell'originale anche nei file di una clip.

## Sintesi per la prima lettura

In **Sintesi AI · testo** lo ZIP contiene solo `REVIEW.md`. **Sintesi AI + PNG** aggiunge un PNG annotato per segno incluso, lato massimo 1024 px. I tempi sono relativi al filmato originale. Nell’anteprima il limite globale riguarda solo la copia. La selezione di un singolo ID conserva il contesto condiviso. Ogni sintesi riporta fino a cinque ID con anomalie, 600 caratteri di contesto e, per ID, 900 caratteri di nota, tre forme in coordinate percentuali, sei gruppi diagnostici e 500 caratteri SRT.

Gli eventi nelle sovrapposizioni sono assegnati al segno incluso più vicino. Per ciascuna frase SRT si considera il punto medio, con precedenza per il primo segno a pari distanza. Entrano prima le frasi più vicine, ripresentate in ordine cronologico. I gruppi diagnostici sono ordinati per gravità e durata massima. Lo stesso gruppo mostra il momento dell’evento più lungo. Le omissioni sono indicate nel testo. Un segno escluso non elimina i contenuti di un intervallo sovrapposto.

## Archivio condivisibile review.zip con clip

| File | Destinazione |
| --- | --- |
| `REVIEW.md` | Punto di ingresso leggibile. Include contesto, ID, tempi di origine e locali, note, eventi web sintetici, frasi disponibili |
| `index.json` | Indice strutturato, array `items` e opzioni di esportazione |
| `R001.mp4` | Intervallo richiesto attorno al primo segno incluso |
| `R001.png` | Immagine annotata corrispondente al segno |
| `R001.jsonl` | Eventi relativi alla clip, solo quando richiesti e disponibili |
| `full.mp4` | Originale integrale facoltativo, previa conferma |

I codici R001, R002 e successivi sono riassegnati cronologicamente a ogni esportazione. Dalla RC4 l’indice delle clip include anche i GUID facoltativi `sessionId` e `items[].markerId`. Sono stabili fra revisioni e possono collegare due consegne della stessa sessione. Le sintesi non li includono. Per un elemento con `sourceMs=14320`, `fromMs=6320` e `untilMs=26320`, il segno è a `clipMs=8000`. Il primo istante è incluso, l'ultimo è escluso. Per riportare un evento al video originale aggiungi `fromMs` al suo `ms`. Le finestre sovrapposte possono contenere copie dello stesso evento. I tempi delle frasi SRT sono limitati alla clip. Il testo di ogni battuta sovrapposta resta intero.

`observations` contiene il numero di callback, il massimo intervallo in millisecondi e il numero di input mouse esportati. `diagnosticsLost` indica le perdite dichiarate dalle tracce allegate. `web` contiene per compatibilità anche i tipi consoleLog, consoleWarn, consoleError, fetch, xhr, terminalLine, terminalError e terminalWarning. Include gli eventi con istante di inizio compreso nella clip. La durata originale dell'evento viene conservata. Le frasi e i nomi delle funzioni web sono dati da trattare con la stessa attenzione delle immagini.

La disattivazione degli eventi esclude i JSONL. Una traccia web o un SRT allegati manualmente si rimuovono con il pulsante relativo. La disattivazione dell'audio impedisce l'inclusione dell'originale. Anche un solo segno escluso impedisce la copia integrale. L'esclusione non censura l'immagine o il parlato delle clip sovrapposte.
