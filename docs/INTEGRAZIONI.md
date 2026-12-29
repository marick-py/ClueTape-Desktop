# Integrazioni facoltative

## Applicazioni web in sviluppo

Per chi aggiorna da ReviewKit rimangono validi il nome del modulo, i formati `reviewkit-web/1` e `reviewkit-terminal/1`, i nomi dei file di traccia e la variabile `REVIEWKIT_FFMPEG`. La nuova `ORMALOOP_FFMPEG` ha precedenza.

Il modulo `integrations/web/reviewkit.mjs` è indipendente dal framework. Copialo nel progetto di sviluppo solo se vuoi attivare queste misure. Non è stato applicato ad alcuna repository esterna. L'importazione da sola non installa listener.

Esempio per una build di sviluppo Vite. Rendi disponibile l'oggetto solo quando vuoi eseguire una prova e mantienilo nella stessa scheda.

```js
if (import.meta.env.DEV) {
  const { startReview } = await import('./reviewkit.mjs')
  window.reviewkit = startReview({ consoleLevels: true, network: true })
}
```

Etichetta soltanto i comandi che vuoi riconoscere e usa nomi fissi che non contengano dati degli utenti.

```html
<button data-review="OpenConversation">Apri</button>
```

Nel codice di sviluppo puoi associare route e tempi di richiesta. La chiamata effettiva resta sotto il controllo dell'app. L'esempio presuppone che `loadConversation` restituisca una Response.

```js
window.reviewkit?.route('Conversation')
const done = window.reviewkit?.request('GetConversation')
try {
  const response = await loadConversation()
  done?.(response.status)
} finally {
  done?.()
}
window.reviewkit?.mark('ConversationRendered')
```

1. Avvia la sessione desktop sulla finestra corretta. Usa il browser sullo stesso PC.
2. Riproduci il problema e segna il punto in OrmaLoop.
3. Prima di uscire dalla pagina, esegui `window.reviewkit.download()` dalla console. Il metodo ferma l'ascolto e salva `reviewkit-web.json`. Per una prova nuova crea una nuova istanza. Con `stop()` puoi ottenere l'oggetto senza scaricarlo.
4. Nell'editor usa **Allega tracce**. Il programma seleziona gli eventi coincidenti con la sessione e ne include solo la porzione pertinente per ogni clip. Se riapri la sessione, allega nuovamente la traccia.

Il modulo osserva click su elementi etichettati, errori e promise rejection senza messaggi, e [Long Animation Frames](https://developer.chrome.com/docs/web-platform/long-animation-frames) dove supportato. Con `startReview()` l’HTTP resta manuale tramite `request`. I due interruttori dell’esempio sono indipendenti.

- `consoleLevels` registra istante e livello delle chiamate a console.error, warn, log, info e debug. Gli ultimi tre sono raggruppati. I metodi originali continuano a ricevere gli argomenti, senza inserirli nella traccia. Chiama `stop()` per rimuovere gli osservatori e ripristinare i metodi. Non intercetta la cronologia, altri tab o messaggi interni del browser.
- `network` osserva le richieste fetch e XHR completate tramite [Resource Timing](https://www.w3.org/TR/resource-timing/). Riporta tipo, inizio, durata e stato HTTP se esposto dal browser. Richieste bloccate o opache possono mancare o non avere stato. Un evento manuale e uno automatico possono descrivere la stessa richiesta. Usa etichette statiche solo se ti servono.

Il modulo funziona nella pagina su cui lo attivi. Non raccoglie il contenuto del DOM, URL, header, payload o testo della console. Le etichette accettano una lettera iniziale e fino a 63 ulteriori caratteri alfanumerici ASCII, punto, trattino o underscore. Un identificatore personale potrebbe comunque rispettare il formato, quindi evita nomi dinamici.

Il limite è di 20.000 eventi. Il JSON originale riporta `dropped` per gli eventi oltre la soglia. Un refresh della pagina perde i dati non ancora salvati. Il browser usa `performance.timeOrigin + performance.now()`. Il desktop usa il riferimento UTC alla prima callback, anticipato dell’eventuale intervallo iniziale stimato durante la finalizzazione. Il collegamento è approssimativo e può risentire di cambio orologio, sospensione e latenza di acquisizione. Il rilevamento dei frame lunghi non copre tutti i salti di una singola immagine a 60 Hz.

## Terminale locale

In PowerShell 7.3 o successivo, avvia un comando che espone un flusso di righe di testo. Adatta il percorso dello script alla tua cartella.

```powershell
node server.js 2>&1 | & 'D:\OrmaLoop-Desktop\tools\Traccia-Terminale.ps1'
```

Per una prova dalla cartella di OrmaLoop esegui il seguente comando mentre registri la finestra di prova.

```powershell
'info test', 'warning test', 'error test' | .\tools\Traccia-Terminale.ps1
```

Il programma rimanda l’output al terminale. Crea un nuovo `reviewkit-terminal-*.jsonl` nella cartella corrente, oppure usa `-Path` con un nuovo nome. Conserva solo l’ora di ricezione e una classe approssimativa per riga. Riconosce parole come error, failed, fatal e warning. Una riga di errore può non essere riconosciuta e una frase normale può contenere queste parole. Il buffering del processo può ritardare la comparsa. La traccia si ferma a 20.000 eventi e riporta il conteggio oltre soglia alla chiusura. Non usare la pipeline per dati binari o programmi interattivi che richiedono un terminale diretto.

Una finestra grafica non espone necessariamente uno standard output. OrmaLoop non si aggancia ad altri processi e non legge la cronologia di terminali già aperti. Se l’app scrive su file, puoi seguire un log di prova scelto da te con `Get-Content -LiteralPath .\app.log -Tail 0 -Wait | .\tools\Traccia-Terminale.ps1`. Ferma la pipeline con Ctrl + C prima di allegare il file. Evita di registrare lo schermo contenente il testo privato del terminale.

## Collegare le tracce

Registra sullo stesso PC durante l’attività. Seleziona in un’unica volta **Allega tracce** e i file desiderati con Ctrl + clic, fino a 6 file da 8 MB ciascuno e 20.000 eventi coincidenti in totale. Puoi raccoglierli in una cartella prima della selezione. Ogni file deve sovrapporsi alla registrazione. Un MP4 importato non ha l’origine temporale necessaria. Gli orari sono approssimativi e non dimostrano un rapporto causale. Controlla l’elenco e salta a un evento prima di esportare. Con **Rimuovi tracce** escludi tutte le tracce dalla consegna.

## Android tramite scrcpy

Il percorso Windows funziona anche selezionando la finestra del dispositivo nel normale elenco delle sorgenti. Non serve installare un APK OrmaLoop.

- Con il telefono già collegato e autorizzato nel tuo normale ambiente ADB, avvia `.\tools\Android.ps1` da PowerShell. Lo script richiede scrcpy nel PATH. Usa `-Serial` se ci sono più dispositivi.
- Scegli **OrmaLoop Android** dal registratore. Parla nel microfono del PC e usa i tasti del desktop. Lo script disabilita l'audio del telefono e attiva la visualizzazione dei tocchi fisici. Per un click iniettato dal PC fa fede il log del mouse.
- Se vuoi confrontare un possibile scatto del mirroring, `.\tools\Android.ps1 -DeviceVideo` salva anche il flusso originale del telefono nella cartella Video di OrmaLoop. Inizia una nuova prova mostrando un gesto riconoscibile in entrambe le registrazioni per allinearle a mano. I due orologi sono indipendenti. La seconda registrazione non viene aggiunta automaticamente al pacchetto.
- Se usi uno script scrcpy preesistente, basta selezionarne la finestra. Per una misura dei frame prodotti dall'app Android valuta una cattura Perfetto separata.

[Scrcpy · registrazione](https://github.com/Genymobile/scrcpy/blob/master/doc/recording.md) · [Scrcpy · tocchi](https://github.com/Genymobile/scrcpy/blob/master/doc/device.md) · [Perfetto FrameTimeline](https://perfetto.dev/docs/data-sources/frametimeline)

## FFmpeg alternativo

Nell'export nativo viene usato il motore Windows. Se hai già una distribuzione attendibile di FFmpeg con libx264 e vuoi usare il renderer alternativo, avvia OrmaLoop dalla stessa finestra PowerShell.

```powershell
$env:ORMALOOP_FFMPEG = (Get-Command ffmpeg.exe -ErrorAction Stop).Source
.\portable\OrmaLoop.exe
```

Poi seleziona **FFmpeg** nell'editor. Il programma non scarica alcun eseguibile. Il percorso deve essere assoluto. L'impostazione è limitata alla sessione PowerShell e ai processi che questa avvia.
