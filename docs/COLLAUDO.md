# Collaudo Windows

Il controllo automatico e la prova interattiva verificano parti diverse. Ripeti almeno i punti 1–4 dopo modifiche alla cattura o all'export. Per i test usa esclusivamente contenuti di prova. Registra le impostazioni e i risultati, evitando di allegare contenuti personali ai bug report.

## 1. Controllo automatico senza registrazione

Apri `Verifica.cmd` nella cartella estratta. Se stai testando una nuova compilazione, usa `.\tools\Build.ps1 -Publish -Smoke`. Il controllo esegue `OrmaLoop.exe --check <mp4> <cartella-risultati>`, attende la fine del processo e legge `check.txt`. Per automatizzarlo da PowerShell puoi usare il seguente esempio.

```powershell
$sample = (Resolve-Path .\samples\test-pattern.mp4).Path
$out = Join-Path $env:TEMP ('RK-' + [guid]::NewGuid().ToString('N'))
$argsRK = '--check "' + $sample + '" "' + $out + '"'
$proc = Start-Process .\portable\OrmaLoop.exe -ArgumentList $argsRK -Wait -PassThru
Get-Content (Join-Path $out 'check.txt') -Encoding UTF8
$proc.ExitCode
```

**Criterio di passaggio** — codice 0, ultima riga PASS, caricamento della libreria di cattura, enumerazione dei device, durata del campione vicina a 5 secondi, due archivi con una clip e una freccia. Controlla il PNG visivamente. La prima clip deve avere la traccia AAC silenziosa e la seconda deve essere priva di tracce audio. L'enumerazione può riuscire anche se il numero di microfoni è zero. Questo test non verifica l'accesso effettivo al microfono né l'acquisizione GPU.

## Prove automatiche Windows della candidata V1

Dalla radice del progetto, con .NET SDK 10 e desktop Windows attivo, scegli la singola prova. I test scrivono in sottocartelle univoche di `artifacts` e mostrano il percorso a terminale. Nessuna prova apre un flusso microfono o audio del PC. Le opzioni di cattura creano e registrano solo una finestra di test. Lascia libero il desktop durante le prove. Il percorso `--workflow` registra temporaneamente le scorciatoie globali dell’app.

```powershell
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --editor
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --preview
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --workflow
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --capture
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --probe
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --matrix
dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --long
```

| Opzione | Che cosa verifica |
| --- | --- |
| `--editor` | Avvio senza cattura, opzioni audio, filtro delle finestre, pacchetti mouse sintetici, riproduzione, seek, segni, riapertura, SRT, due ZIP |
| `--preview` | Verifica sorgenti ed editor con valori sintetici e scrive i rendering delle finestre in `artifacts` senza catturare il desktop |
| `--workflow` | Stop immediato, poi quattro catture con pannello, WM_HOTKEY interno al test, arresto durante il disegno e chiusura della sorgente dopo minimizzazione e cambio dimensione. Controlla le bande nere sull’immagine esportata |
| `--capture` | Finestra sintetica per 30 s, encoder software, riferimenti ai quattro angoli, clip, eventi e annullamento durante il rendering |
| `--probe` | Due prove brevi a 30 e 60 fps |
| `--matrix` | Quattro catture da 60 s a 2560×1440, software e hardware. Interrompi con Stop se occupa il desktop quando ti serve |
| `--long` | Dieci minuti a 30 fps, modifiche intermittenti del contenuto e tre riavvii brevi |

Dopo `--capture`, `--probe`, `--matrix` o `--long`, passa a `.\tools\CheckTiming.ps1 -Folder` la cartella `artifacts\windows-…` stampata all’inizio della prova. Serve FFmpeg sul PATH. Lo script decodifica il filmato, cerca i due cambi di colore e confronta i tempi di presentazione relativi al primo fotogramma con i segni salvati. Lo scarto deve restare entro 150 ms in entrambi i punti. Un PASS del registratore da solo non comprende questo confronto. Usa solo cartelle create da queste prove.

## Controlli RC4

- Ripeti `--workflow` per l’arresto automatico dopo cinque secondi dal primo fotogramma. L’MP4 può includere il tempo di avvio WGC. Il test usa una sorgente sintetica senza audio.
- `--editor` verifica l’analisi su tre fotogrammi e il blocco dei media alla riapertura di una sessione protetta. Se disponibile, per la verifica di migrazione metti solo la copia del filmato e del manifesto del test RC3 da 31.000 ms con offset 988 ms in `artifacts/legacy-rc3`. Non usare registrazioni personali. L’editor salva il manifesto.
- `--preview` verifica anche il limite di due immagini, la ricerca di un errore e la checklist di un solo ID. I test portabili verificano direttamente il contenuto dello ZIP protetto, la sovrapposizione di clip e SRT, i criteri delle soglie e il confronto con segni rinumerati o ambigui.
- Prima della consegna controlla il nome in Start, il percorso dell’eseguibile e la conservazione del vecchio archivio. Estrai lo ZIP in una cartella separata e verifica i file con SHA256SUMS.txt.

## Controlli RC3

- `dotnet run --project tests/OrmaLoop.WindowsTests -c Release -- --light` registra una scena di test a 15 fps senza audio e con cursore nascosto. Il test di anteprima usa tre finestre sintetiche e una lista di 17 voci. Registra solo il selettore di prova, con immagini sintetiche per lo schermo.
- `pwsh -File tests/Terminal.ps1` prova il limite di righe, la chiusura anticipata e la protezione del file esistente. Richiede PowerShell 7.3 o successivo.
- `node tests/Browser.mjs "C:\Program Files\Google\Chrome\Application\chrome.exe"` usa una pagina temporanea su loopback e un profilo di test separato in artifacts. Verifica console, fetch 503, XHR 204 e assenza di testo libero e URL. A fine prova il server termina.
- Manualmente controllare le miniature su più monitor con scale diverse, lo scorrimento e il ritorno dallo stato ridotto. Evitare contenuti riservati. Confrontare in revisione il risultato testuale, il pacchetto visivo e quello completo con un ID escluso.

## 2. Editor senza acquisizione

1. Avvia la build oggetto della prova. Importa `samples/test-pattern.mp4` e raggiungi 2 secondi. Il contatore dovrebbe mostrare circa il fotogramma 60.
2. Crea una nota con M, inserisci accenti e due righe. Disegna una freccia e un rettangolo, annulla il rettangolo. Sposta il segno con i pulsanti di 50 ms, chiudi l'editor e riapri la sessione. Controlla posizione, categoria, testo e freccia.
3. Imposta 1 secondo prima e 1 dopo. Allega `samples/test-pattern.srt`, aggiungi un contesto e crea lo ZIP. Confronta PNG, clip e indice. Le frasi di esempio sono testi sintetici e non una trascrizione del suono.
4. Crea una seconda nota e disattiva la sua inclusione. Verifica che il suo testo e i suoi disegni non entrino nel pacchetto. Il tentativo di aggiungere il video integrale in queste condizioni deve essere respinto.
5. Con un video di prova più lungo, annulla un'esportazione in corso. Controlla che l'originale e gli export precedenti siano intatti, e che la sessione sia riapribile.

## 3. Prima prova sul desktop

Apri un'app di test senza dati sensibili. Per ridurre le variabili usa una sola finestra già visibile, 30 fps, encoder software e audio disattivato. Registra per 30 secondi. Produci un trascinamento, almeno tre click, una rotazione della rotella, un segno per tipo, una freccia e una nota. Ferma dal pannello. Verifica che nel filmato si veda la finestra scelta. Apri una nuova registrazione e ferma con Ctrl+Alt+S. Controlla che le scorciatoie siano rilasciate al termine.

Per la seconda prova, su esplicita scelta dell'utente, attiva il microfono. Pronuncia «inizio», premi un pulsante ben visibile e marca il momento. Ripeti verso la fine dicendo «fine». Riascolta la registrazione e le clip. Con l'audio del PC attivo verifica che la voce sia comprensibile. Evita casse e microfono vicini che possano creare eco.

**Criterio iniziale proposto** — voce comprensibile, target corretto, marker e disegni presenti, evento associato entro circa 150 ms dalla risposta visiva di un controllo locale immediato. Se il valore è maggiore, separa ritardo del controllo, callback video e offset del muxing. Ripeti con la stessa azione all'inizio e alla fine per evidenziare eventuale deriva.

## 4. Matrice hardware e robustezza

| Caso | Prova | Evidenza da raccogliere |
| --- | --- | --- |
| 1440p a 60 fps | Accelerazione attiva e disattiva, stessa scena per 60 s | FPS richiesti, fotogrammi decodificati, massimo intervallo fra callback, CPU e motore GPU Video Encode |
| Monitor e DPI | 100%, 125%, 150%, monitor secondario a sinistra | Frecce su quattro angoli e centro, coordinate normalizzate e bordi DWM |
| Target modificato | Ridimensiona, minimizza, ripristina, chiudi | Nessun passaggio implicito all'intero schermo. Segnala frame fermi o mappatura errata |
| Mouse | Drag, rotella, pulsanti laterali e perdita del focus | Coppie Down/Up, assenza di eventi fuori dalla finestra scelta, `eventsLost` |
| Interfaccia | 1366×768 e schermi ad alto DPI | Controlli raggiungibili, pannello spostabile, finestre accessorie escluse ove supportato |
| Sessione lunga | 10 minuti con attività intermittente, poi 3 registrazioni brevi consecutive | Crescita memoria, ritardo audio a inizio e fine, spazio libero, rilascio tasti e file |
| Microfono indisponibile | Scollega solo un dispositivo di prova o scegli una sorgente non più disponibile | Errore leggibile, possibilità di riprovare, assenza di un falso successo |
| scrcpy | Touch fisico e click dal PC, confronto col video del device | Separa effetti del mirroring, della rete e dell'app |
| Traccia web | Due click etichettati e un cambio pagina in una SPA locale | Dati presenti nella clip prevista, con tempi relativi e senza input testuale |

## 5. Diagnosi rapida

| Sintomo | Primo controllo |
| --- | --- |
| Avvio impossibile o errore di libreria | Estrazione completa, architettura x64, runtime Microsoft VC++ x64, componenti multimediali di Windows. Preserva il messaggio esatto |
| File nero o statico | Verifica visibilità del target, contenuti protetti e compatibilità dell'app. Riprova a 30 fps con hardware disattivato |
| Anteprima muta | Verifica che la traccia esista e che il dispositivo corretto sia stato selezionato. Il campione distribuito è intenzionalmente silenzioso |
| Video valido ma export fallito | Riprova sul campione. Confronta renderer Windows e FFmpeg. Registra HRESULT o messaggio preciso, formato, risoluzione e fps |
| Il contatore resta in attesa | Verifica l'arrivo della prima callback e il supporto di Windows Graphics Capture. Dopo 15 s senza frame viene richiesto lo stop |
| Finalizzazione lenta | Non terminare forzatamente il processo mentre il muxer scrive l'indice. Raccogli tempi, CPU, eventuali errori nativi e spazio libero |
| Scorciatoia indisponibile | Controlla l'avviso nel pannello e usa il pulsante. Alcuni layout trattano AltGr come Ctrl+Alt |

Per un file di prova e con FFmpeg disponibile, `ffprobe -v error -show_streams -show_format -of json R001.mp4` mostra le tracce. Per i confronti temporali usa anche i timestamp dei singoli frame del filmato originale. Non condividere registrazioni o percorsi personali senza averli esaminati.
