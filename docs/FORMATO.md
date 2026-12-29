# Formato della sessione e della consegna

I JSON usano UTF-8, nomi camelCase e numeri in millisecondi interi. Per i tipi canonici consulta Model.cs, Timeline.cs, Export.cs e WebTrace.cs. La versione corrente dello schema è 1.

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

## Archivio condivisibile review.zip

| File | Destinazione |
| --- | --- |
| `REVIEW.md` | Punto di ingresso leggibile. Include contesto, ID, tempi di origine e locali, note, eventi web sintetici, frasi disponibili |
| `index.json` | Indice strutturato, array `items` e opzioni di esportazione |
| `R001.mp4` | Intervallo richiesto attorno al primo segno incluso |
| `R001.png` | Immagine annotata corrispondente al segno |
| `R001.jsonl` | Eventi relativi alla clip, solo quando richiesti e disponibili |
| `full.mp4` | Originale integrale facoltativo, previa conferma |

Gli ID sono riassegnati cronologicamente a ogni esportazione. Per un elemento con `sourceMs=14320`, `fromMs=6320` e `untilMs=26320`, il segno è a `clipMs=8000`. Il primo istante è incluso, l'ultimo è escluso. Per riportare un evento al video originale aggiungi `fromMs` al suo `ms`. Le finestre sovrapposte possono contenere copie dello stesso evento. I tempi delle frasi SRT sono limitati alla clip. Il testo di ogni battuta sovrapposta resta intero.

`observations` contiene il numero di callback, il massimo intervallo in millisecondi e il numero di input mouse esportati. `web` contiene gli eventi con istante di inizio compreso nella clip. La durata originale dell'evento viene conservata. Le frasi e i nomi delle funzioni web sono dati da trattare con la stessa attenzione delle immagini.

La disattivazione degli eventi esclude i JSONL. Una traccia web o un SRT allegati manualmente si rimuovono con il pulsante relativo. La disattivazione dell'audio impedisce l'inclusione dell'originale. Anche un solo segno escluso impedisce la copia integrale. L'esclusione non censura l'immagine o il parlato delle clip sovrapposte.
