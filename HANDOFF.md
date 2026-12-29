# Handoff operativo · OrmaLoop Desktop 1.0.0-rc.4

## RC4 · da ReviewKit a OrmaLoop

Il prodotto usa OrmaLoop in Start, nell’eseguibile e nei progetti. Mantieni compatibili l’archivio ReviewKit già presente, le cartelle RK-, gli input web e terminale e la variabile preesistente del renderer. Per i prossimi interventi consulta [funzioni e sviluppi](docs/ROADMAP.md). La prova automatica da cinque secondi usa esattamente le sorgenti scelte. Il materiale di prova resta locale.

Tutti i controlli aggiuntivi lavorano dopo lo stop. Le regole private bloccano i formati multimediali anche in presenza di sovrapposizioni. La prova di regressione deve esaminare direttamente lo ZIP. Conserva la separazione fra limiti della copia e limiti dell’export.

## RC3

Il selettore mostra miniature effimere delle righe visibili. Prima di aprire Schermi spegni le miniature se il desktop contiene materiale riservato. In revisione si possono allegare metadati del browser e del terminale. Gli export brevi sono locali e non richiedono un LLM. Confronta la [guida ai formati](docs/FORMATO.md) e i test aggiunti alla [procedura di collaudo](docs/COLLAUDO.md). Verifica su monitor reali la qualità dell’anteprima GDI con DPI misti. Il collaudo automatico fornisce immagini sintetiche per gli schermi.

## Ripresa dopo il collaudo Windows del 29 dicembre 2026

Nella release Windows la cartella `portable` contiene la candidata V1. Avvia con `Avvia.cmd` o crea il collegamento personale tramite `Aggiungi a Start.cmd`. Il repository contiene soltanto i sorgenti, le prove e i materiali di esempio. Sono stati verificati il controllo nativo, l’editor, la cattura di finestre sintetiche senza audio, la matrice 1440p e la sincronizzazione su dieci minuti. Consulta [VERIFICHE](docs/VERIFICHE.md) per condizioni e limiti. I test automatizzati sono in [COLLAUDO](docs/COLLAUDO.md). Le sessioni sono in schema 1, oppure 2 se protette, con [offset facoltativo](docs/FORMATO.md). Evita correzioni temporali fisse.

**Prima attività ancora aperta**. Concordare con chi usa il programma una breve sessione interattiva su contenuto di test. Servono permesso esplicito per registrare il microfono, scelta del dispositivo, verifica del livello, ascolto e confronto tra originale e clip. Provare il mix del PC solo se richiesto. Verificare anche i gesti fisici e il passaggio a un monitor al 150%. Il telefono resta facoltativo. Conservare ogni registrazione in locale. Non usare sessioni personali per il collaudo.

Le sezioni seguenti conservano i requisiti e le priorità della consegna iniziale. Per gli esiti aggiornati vale il rapporto Windows.

## Obiettivo del prodotto

Rivedere siti, applicazioni desktop e dispositivi Android via scrcpy parlando mentre si usa l'interfaccia. Un tasto evidenzia un bug o un cambiamento da richiedere. Il risultato deve permettere a un agente di ricostruire il problema e verificare una modifica senza riscrivere manualmente il contesto. La priorità attuale è rendere affidabile la prova su Windows.

## Da incollare in Codex o Claude Code

> Sei nella radice di OrmaLoop Desktop. Leggi HANDOFF.md, README.md, docs/VERIFICHE.md e docs/COLLAUDO.md. Continua dai sorgenti esistenti. Fai il controllo nativo con il campione, identifica eventuali errori, correggili e verifica la nuova build. Sviluppa sulla base dei problemi riprodotti. Dai priorità a cattura, allineamento, microfono e pacchetto per gli agenti. Non accedere alle sessioni personali. Per la prova interattiva concorda con me una finestra di test e l'eventuale registrazione del microfono. Mantieni locale tutto il materiale. Documenta ogni verifica come eseguita, fallita o ancora da fare. Riconsegna una cartella avviabile e uno ZIP con codice e documentazione aggiornati.

## Da dove partire

La precedente 0.1.0 resta la baseline di confronto. Modifica i sorgenti in `src` e verifica la nuova pubblicazione in `artifacts\win-x64`. La build in `portable` cambia solo quando viene preparata una consegna.

```powershell
dotnet --list-sdks
dotnet restore src/OrmaLoop.Desktop --locked-mode
dotnet build OrmaLoop.slnx -c Release -warnaserror
dotnet run --project tests/OrmaLoop.Tests -c Release
.\tools\Build.ps1 -Publish -Smoke
```

Se sul PC manca l'SDK usa prima la build inclusa con **Verifica.cmd**. Per compilare serve .NET SDK 10. Se il sistema impedisce l'esecuzione di script, usa i comandi espliciti del README e la sequenza PowerShell in docs/COLLAUDO.md. Evita modifiche alle policy di sistema. FFmpeg è un backend alternativo. Non è necessario per l'export normale.

## Sequenza di lavoro e criteri di chiusura

### P0 · Apertura ed export nativo

- Verificare dai log del controllo che la DLL x64 di ScreenRecorderLib si carichi insieme alle dipendenze Visual C++ e Media Foundation. Distinguere DLL mancante, errore del runtime e fallimento di un dispositivo.
- Provare il controllo sia nella baseline sia nella nuova build. Un log PASS deve corrispondere a due export nel percorso indicato. Aprire il PNG e confermare la freccia. Controllare le tracce e la durata con ffprobe se disponibile.
- Avviare la finestra e importare il campione. Provare lettura, seek, chiusura, riapertura, SRT e secondo export. Verificare a 100% e 150% DPI. In caso di problemi di transcodifica confrontare `MediaWriter` con `FfmpegWriter`. Conservare nel report HRESULT, durata e proprietà video prive di percorsi privati.

### P0 · Cattura reale

- Prima prova con contenuto di test e audio spento. Controllare `CaptureJob`, `InputSession`, callback, scorciatoie, arresto, scrittura di session.json e riproduzione. Verificare che il cambio di focus non registri input di un'altra finestra nei log della finestra scelta.
- Seconda prova con microfono scelto e voce di test. Controllare visivamente il livello, ascoltare la clip, provare anche il mix facoltativo del desktop. Non scambiare l'esistenza della traccia AAC per la presenza di voce.
- Verificare stop manuale, chiusura della sorgente e tre avvii consecutivi. Se il completamento nativo resta sospeso, indagare la sequenza delle callback prima di introdurre un timeout distruttivo. Evitare di eliminare una sessione incompleta.

### P1 · Precisione e performance

- Rilevare il modello di GPU e la risoluzione disponibile. Misurare a 30 e 60 fps, GPU e CPU. Identificare quale encoder viene utilizzato. Tenere separati frame dell'app, callback di registrazione e frame MP4.
- Verificare offset e deriva con un'azione visibile sincronizzata a un segno all'inizio e alla fine di una sessione di 10 minuti. Se l'offset varia, investigare la relazione fra PTS codificati e primo callback. Evitare di compensare con una costante arbitraria.
- Confrontare i quattro angoli della finestra registrata con le UV salvate, soprattutto quando si cambia monitor. Se emerge un errore, verificare bordi invisibili, rettangoli DWM e trasformazioni dell'encoder.
- Su mouse ad alta frequenza misurare latenza e `eventsLost`. Valutare lettura Raw Input su thread dedicato se il dispatcher WPF è un collo di bottiglia. Distinguere la coalescenza del sistema dai rifiuti del canale.

### P2 · Integrazioni successive

Convalidare il modulo web in una build di sviluppo, con etichette statiche e senza sessioni personali. Provare scrcpy con il telefono. Se il workflow è valido, valutare scorciatoie personalizzabili, trascrizione locale facoltativa, audio multitraccia, mascheramento di aree sensibili e recupero dopo crash. Queste estensioni non fanno parte del criterio di passaggio della prima build.

## Rischi e decisioni da rispettare

- Cattura esplicita, indicatori visibili, arresto accessibile, nessun invio automatico. Nessun fallback dalla finestra all'intero monitor. Gli appunti testuali devono derivare da input esplicito nell'editor o nell'apposita finestra.
- Le forme sono coordinate vettoriali riproducibili sullo screenshot. L'originale rimane pulito. La nota live congela il riferimento temporale, non la UI sottostante.
- Il salvataggio dei segni avviene indipendentemente dal video. Non riscrivere il file originale. Conservare il test degli intervalli sovrapposti, l'esclusione dell'originale in caso di note escluse o audio disattivato e la rimozione dei campi testuali non ammessi dai log.
- L'interfaccia è in italiano. Le chiavi JSON restano stabili. Se il formato cambia, aggiungere migrazione e test di caricamento di una sessione precedente.

## Consegna della prossima build

Aggiornare docs/VERIFICHE.md con le versioni e i risultati reali. Annotare problemi residui, test falliti e la loro riproduzione minima. Pubblicare in una cartella pulita, controllare che siano presenti le dipendenze native e gli avvisi di licenza, poi confezionare la build verificata in `portable` con sorgenti, test e guide. Tenere fuori da Git e dall'archivio log privati, filmati reali, bin, obj e risultati temporanei. L'unico MP4 distribuito con i sorgenti è il campione sintetico. Rigenerare SHA256SUMS.txt dopo ogni modifica ai file distribuiti.
