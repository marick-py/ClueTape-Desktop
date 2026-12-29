# Integrazioni facoltative

## Applicazioni web in sviluppo

Il modulo `integrations/web/reviewkit.mjs` è indipendente dal framework. Copialo nel progetto di sviluppo solo se vuoi attivare queste misure. Non è stato applicato ad alcuna repository esterna. L'importazione da sola non installa listener.

Esempio per una build di sviluppo Vite. Rendi disponibile l'oggetto solo quando vuoi eseguire una prova e mantienilo nella stessa scheda.

```js
if (import.meta.env.DEV) {
  const { startReview } = await import('./reviewkit.mjs')
  window.reviewkit = startReview()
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
2. Riproduci il problema e segna il punto in ReviewKit.
3. Prima di uscire dalla pagina, esegui `window.reviewkit.download()` dalla console. Il metodo ferma l'ascolto e salva `reviewkit-web.json`. Per una prova nuova crea una nuova istanza. Con `stop()` puoi ottenere l'oggetto senza scaricarlo.
4. Nell'editor usa **Traccia web**. Il programma seleziona gli eventi coincidenti con la sessione e ne include solo la porzione pertinente per ogni clip. Se riapri la sessione, allega nuovamente la traccia.

Il modulo osserva click su elementi etichettati, errori e promise rejection senza messaggi, e [Long Animation Frames](https://developer.chrome.com/docs/web-platform/long-animation-frames) dove supportato. Le operazioni HTTP sono misurate solo nei punti in cui chiami `request`, senza intercettare fetch. Non raccoglie il contenuto del DOM, URL, header, payload o testo della console. Le etichette accettano una lettera iniziale e fino a 63 ulteriori caratteri alfanumerici ASCII, punto, trattino o underscore. Un identificatore personale potrebbe comunque rispettare il formato, quindi evita nomi dinamici.

Il limite è di 20.000 eventi. Il JSON originale riporta `dropped` per gli eventi oltre la soglia. Un refresh della pagina perde i dati non ancora salvati. Il browser usa `performance.timeOrigin + performance.now()`. Il desktop usa il riferimento UTC alla prima callback, anticipato dell’eventuale intervallo iniziale stimato durante la finalizzazione. Il collegamento è approssimativo e può risentire di cambio orologio, sospensione e latenza di acquisizione. Il rilevamento dei frame lunghi non copre tutti i salti di una singola immagine a 60 Hz.

## Android tramite scrcpy

Il percorso Windows funziona anche selezionando la finestra del dispositivo nel normale elenco delle sorgenti. Non serve installare un APK ReviewKit.

- Con il telefono già collegato e autorizzato nel tuo normale ambiente ADB, avvia `.\tools\Android.ps1` da PowerShell. Lo script richiede scrcpy nel PATH. Usa `-Serial` se ci sono più dispositivi.
- Scegli **ReviewKit Android** dal registratore. Parla nel microfono del PC e usa i tasti del desktop. Lo script disabilita l'audio del telefono e attiva la visualizzazione dei tocchi fisici. Per un click iniettato dal PC fa fede il log del mouse.
- Se vuoi confrontare un possibile scatto del mirroring, `.\tools\Android.ps1 -DeviceVideo` salva anche il flusso originale del telefono nella cartella Video di ReviewKit. Inizia una nuova prova mostrando un gesto riconoscibile in entrambe le registrazioni per allinearle a mano. I due orologi sono indipendenti. La seconda registrazione non viene aggiunta automaticamente al pacchetto.
- Se usi uno script scrcpy preesistente, basta selezionarne la finestra. Per una misura dei frame prodotti dall'app Android valuta una cattura Perfetto separata.

[Scrcpy · registrazione](https://github.com/Genymobile/scrcpy/blob/master/doc/recording.md) · [Scrcpy · tocchi](https://github.com/Genymobile/scrcpy/blob/master/doc/device.md) · [Perfetto FrameTimeline](https://perfetto.dev/docs/data-sources/frametimeline)

## FFmpeg alternativo

Nell'export nativo viene usato il motore Windows. Se hai già una distribuzione attendibile di FFmpeg con libx264 e vuoi usare il renderer alternativo, avvia ReviewKit dalla stessa finestra PowerShell.

```powershell
$env:REVIEWKIT_FFMPEG = (Get-Command ffmpeg.exe -ErrorAction Stop).Source
.\portable\ReviewKit.exe
```

Poi seleziona **FFmpeg** nell'editor. Il programma non scarica alcun eseguibile. Il percorso deve essere assoluto. L'impostazione è limitata alla sessione PowerShell e ai processi che questa avvia.
