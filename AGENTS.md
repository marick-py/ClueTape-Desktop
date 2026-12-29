# ReviewKit Desktop

Il passaggio di consegne si trova in [HANDOFF.md](HANDOFF.md). Consulta [README.md](README.md) per i comandi e [docs/VERIFICHE.md](docs/VERIFICHE.md) per la distinzione tra prove completate e test Windows ancora aperti.

Il codice è in src, i test sono in tests. La cartella portable è inclusa solo nello ZIP della release. Dopo le modifiche esegui la copia appena pubblicata in artifacts/win-x64. I controlli portabili si eseguono con `dotnet run --project tests/ReviewKit.Tests -c Release`. Per il modulo web usa `node integrations/web/test.mjs`.

Usa il campione sintetico incluso per le prove di export. Mantieni separati filmati personali e codice sorgente. Conserva gli originali, evita credenziali e contenuti HTTP nei log e segnala eventuali cambiamenti nel formato di sessione. Scrivi la documentazione per l'utente in italiano.
