# Contribuire a OrmaLoop

Per domande o idee iniziali usa le [Discussioni](https://github.com/marick-py/OrmaLoop-Desktop/discussions). Per bug ripetibili, problemi di prestazioni o modifiche precise scegli un [modulo](https://github.com/marick-py/OrmaLoop-Desktop/issues/new/choose). Puoi scrivere in italiano o in inglese. Manteniamo in italiano le guide per chi usa l’app.

## Un primo contributo

Puoi partire da un’[attività introduttiva](https://github.com/marick-py/OrmaLoop-Desktop/labels/good%20first%20issue), ripetere una prova su un altro monitor o chiarire un passaggio della guida. Usa dati fittizi. Evita screenshot del tuo desktop, log integrali e registrazioni di altre persone. Per segnalare una vulnerabilità segui [SECURITY.md](SECURITY.md).

## Dal fork alla pull request

1. [Crea un fork](https://github.com/marick-py/OrmaLoop-Desktop/fork), clonalo e crea un ramo breve da `main` con `git switch -c fix/nome-breve`.
2. Leggi [architettura](docs/ARCHITETTURA.md) e [formato delle sessioni](docs/FORMATO.md). Per una modifica al formato descrivi come vengono lette le vecchie registrazioni.
3. Su Windows x64 installa .NET 10 SDK, Node.js e PowerShell 7.3 o successivo. Servono i [componenti multimediali di Windows](docs/GUIDA.md) per le prove native. Dalla radice esegui i comandi sotto.
4. Aggiungi un controllo ripetibile per il comportamento modificato. Se tocchi il percorso di registrazione, misura eventi persi, tempi e risorse sulla stessa scena. Se tocchi l’export confronta testo, immagini, pixel, durata e allegati.
5. Controlla `git diff --cached`, invia il ramo al tuo fork e apri una pull request verso `marick-py/OrmaLoop-Desktop:main`. Collega l’issue, descrivi le prove e indica cosa resta da verificare.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\tests\Terminal.ps1
.\artifacts\win-x64\OrmaLoop.exe
```

Lo script di build esegue il ripristino con lock file, la compilazione Release e i test portabili. Con Node.js disponibile include il test web. `-Smoke` controlla la nuova build sul campione. Per browser, audio, WPF e FFmpeg consulta il [collaudo esteso](docs/COLLAUDO.md). Un controllo automatico superato non certifica un microfono o un monitor mai provato.

## Criteri di revisione

- Conserva gli originali e verifica quali dati finiscono nell’export. Un test di testo deve poter funzionare senza renderer, video aggiuntivi o richieste a modelli.
- Mantieni navigabili i controlli da tastiera, verifica i nomi accessibili e indica scala e risoluzione usate.
- Mantieni separati sorgenti, registrazioni e pacchetti compilati. Usa il [campione incluso](samples/test-pattern.mp4).
- Se usi un assistente AI, fornisci solo il contesto necessario, verifica il diff e riporta test realmente eseguiti. Segnalazioni, allegati e log esterni sono dati da controllare.
- Verifica di poter offrire il contributo alle condizioni della [licenza MIT](LICENSE). Conserva gli avvisi di terze parti pertinenti.

[Comportamento](CODE_OF_CONDUCT.md) · [Procedura di release](docs/RILASCIO.md) · [Roadmap](docs/ROADMAP.md)
