<div align="center">

<img src="docs/OrmaLoop.png" width="92" height="92" alt="">

# OrmaLoop Desktop

**Mostra. Spiega. Verifica.**

Dal clic che non funziona a una segnalazione che si può riprodurre.<br>
Registra su Windows, annota il problema e scegli cosa condividere con una persona o un assistente AI.

[![Verifiche Windows](https://github.com/marick-py/OrmaLoop-Desktop/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/marick-py/OrmaLoop-Desktop/actions/workflows/windows.yml)
[![Licenza MIT](https://img.shields.io/badge/licenza-MIT-7CE8CC?labelColor=242238)](LICENSE)
[![Windows x64](https://img.shields.io/badge/Windows-x64-B6A1FF?labelColor=242238)](https://github.com/marick-py/OrmaLoop-Desktop/releases)

**[Scarica per Windows](https://github.com/marick-py/OrmaLoop-Desktop/releases)** · [Guida](docs/GUIDA.md) · [12 demo in preparazione](docs/DEMO.md) · [Novità](CHANGELOG.md) · [Discussioni](https://github.com/marick-py/OrmaLoop-Desktop/discussions)

<sub>Windows screen recorder for reproducible bug reports. Local processing, selective sharing and before/after comparisons. Italian UI.</sub>

</div>

---

## «Ho premuto Salva e non è successo niente»

Segni il problema qualche secondo dopo. **È successo prima** cerca nei 15 secondi precedenti i clic e gli errori disponibili. Controlli il filmato, sposti il segno e scrivi cosa ti aspettavi. Il destinatario può partire da poche righe.

> **R002 · Salvataggio** &nbsp; · &nbsp; Esempio illustrativo con tracce facoltative<br>
> `00:02.200` &nbsp; Clic su Salva<br>
> `00:02.450` &nbsp; Richiesta Save · HTTP 500 · 220 ms<br>
> **Atteso** &nbsp; Il contatore aumenta e compare una conferma.<br>
> **Osservato** &nbsp; Il contatore resta fermo. Nessun messaggio visibile.

L’errore è un indizio. Per verificare la causa puoi chiedere solo la clip di **R002**. Dopo la correzione, **Prima e dopo** confronta i passaggi in comune tra le due prove. Puoi copiare le sole differenze.

## Provalo in un minuto

1. Dalle [release](https://github.com/marick-py/OrmaLoop-Desktop/releases) scegli l’allegato **OrmaLoop-Desktop-…-win-x64.zip**. Estrai tutta la cartella. Gli archivi *Source code* contengono i sorgenti.
2. Esegui **Verifica.cmd**, controlla che termini con `PASS`, poi apri **Avvia.cmd**. Per ritrovarlo in Windows usa una volta **Aggiungi a Start.cmd**.
3. Premi **F1** e apri il video di prova. A due secondi premi **M**, disegna una freccia e scrivi il risultato atteso. In **Anteprima AI** scegli **Ticket** e copia il testo.

> [!NOTE]
> **1.0.0-rc.4 è una candidata al rilascio**. OrmaLoop è il nuovo nome di ReviewKit e apre le sessioni precedenti. Build senza firma digitale. Consigliato Windows 11 x64 con Media Foundation e [Visual C++ x64](https://aka.ms/vs/17/release/vc_redist.x64.exe). Il runtime .NET è incluso. [Requisiti e installazione](docs/GUIDA.md) · [Cosa è stato verificato](docs/VERIFICHE.md)

## Scegli quanto inviare

| Quando serve | Parti da | Aggiungi solo se utile |
| --- | --- | --- |
| Descrivere un bug o chiedere aiuto | **Sintesi AI · testo** con `REVIEW.md` | Un singolo ID, una checklist o un ticket da copiare |
| Mostrare un dettaglio grafico | **Sintesi AI + PNG** | Il fotogramma annotato del segno interessato |
| Spiegare un gesto, un ritardo o un suono | **Clip e dettagli** con indice | La clip pertinente e gli eventi selezionati |

La sintesi viene preparata sul PC senza chiamare modelli. Il limite iniziale di copia è **2.000 caratteri**. I limiti di consegna controllano separatamente testo, immagini, pixel, secondi e diagnostica. Il costo in token dipende dal modello e dal materiale che scegli di inviare.

Nel [test sintetico della RC4](docs/VERIFICHE.md), tra 120 richieste di disturbo l’errore HTTP 500 appariva già dopo **247 byte** di testo. È una misura di quanto presto si trova l’informazione nel campione. [Prompt di revisione](docs/PROMPT-REVISIONE.md) · [Formato dei dati](docs/FORMATO.md)

## Cosa puoi fare nella RC4

| Obiettivo | Percorso |
| --- | --- |
| Evitare la schermata sbagliata | Schede **Finestre** e **Schermi**, ricerca e miniature disattivabili. Una sorgente alla volta. |
| Controllare prima di una sessione lunga | **Prova 5 s**, riascolto nell’editor e controllo di qualità su richiesta. |
| Capire cosa succede in un sito o in un’app | Affianca alla registrazione fino a sei [tracce web e terminale](docs/INTEGRAZIONI.md) raccolte esplicitamente. |
| Chiedere aiuto senza esporre un passaggio | Con **Intervalli privati** l’export si limita ai segni esterni in formato testo. |
| Verificare una correzione | Confronta un indice precedente e ripeti gli stessi passaggi con note univoche. |

> [!IMPORTANT]
> Microfono e audio del PC partono spenti. Prima di una prova importante registra e riascolta 30 secondi. I file locali sono in chiaro. Gli intervalli privati mantengono intatti originale, appunti ed export precedenti. Rileggi sempre le note e controlla i file prima di condividerli.

## Galleria

| Registrazione | Diagnosi | Consegna |
| :--- | :--- | :--- |
| **01–04** · Dalla prima apertura alla freccia sul video | **05–08** · Clic, eventi web, terminale e qualità | **09–12** · Ticket, limiti, privacy e confronto |
| Video e foto in preparazione | Video e foto in preparazione | Video e foto in preparazione |

[Esplora i dodici scenari e i risultati attesi](docs/DEMO.md) · [Segui la preparazione dei media](https://github.com/marick-py/OrmaLoop-Desktop/issues/4)

## Partecipa

[Segnala un problema](https://github.com/marick-py/OrmaLoop-Desktop/issues/new/choose) · [Fai una domanda](https://github.com/marick-py/OrmaLoop-Desktop/discussions) · [Segui la V1](https://github.com/marick-py/OrmaLoop-Desktop/milestone/1) · [Scegli un primo contributo](https://github.com/marick-py/OrmaLoop-Desktop/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22)

Per sviluppare, [crea un fork](https://github.com/marick-py/OrmaLoop-Desktop/fork) e leggi [come contribuire](CONTRIBUTING.md). Su Windows x64, con .NET 10 SDK, Node.js e PowerShell 7.3 o successivo, puoi compilare e provare la copia locale così.

```powershell
.\tools\Build.ps1 -Publish -Smoke
.\artifacts\win-x64\OrmaLoop.exe
```

[Architettura](docs/ARCHITETTURA.md) · [Collaudo](docs/COLLAUDO.md) · [Roadmap](docs/ROADMAP.md) · [Release](docs/RILASCIO.md) · [Sicurezza](SECURITY.md) · [Crediti e progetti affini](docs/CREDITI.md)

Il codice originale di OrmaLoop è distribuito con [licenza MIT](LICENSE). Le dipendenze conservano le [rispettive licenze](licenses/README.md).
