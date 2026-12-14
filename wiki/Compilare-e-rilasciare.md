**Italiano** · [English](Building-and-releasing)

# Compilare e rilasciare

Non serve Visual Studio né l'SDK .NET: si usa il compilatore C# di .NET Framework 4.x incluso in Windows (`csc.exe`). Il codice è quindi in **C# 5** (niente `$"..."`, `?.`, `=>` nei membri, `nameof`). L'interfaccia è in WinForms, la vista 3D in WPF (`Viewport3D` dentro un `ElementHost`).

## File
| File | Contenuto |
|---|---|
| `Corbol3D.cs` | avvio, impostazioni, finestra principale, chat, file, finestra Stampante, slicing, cambio di lingua |
| `Viewer3D.cs` | vista 3D, piano di stampa, telecamera, immagini con 4 viste per l'assistente |
| `Model.cs` | dal JSON al solido: forme, testo (GDI+), trasformazioni, gruppi |
| `Csg.cs` | motore geometrico: poligoni, alberi BSP, unione/differenza/intersezione (stile csg.js) |
| `Hull.cs` | inviluppo convesso 3D |
| `Print.cs` | impostazioni di stampa, materiali, classi di stampante, stima di tempo e filamento |
| `Slicer.cs` | profili delle stampanti, download di PrusaSlicer (SHA-256), configurazione, G-code |
| `NetPrint.cs` | invio del G-code via Wi-Fi (Creality originale, Moonraker per Klipper, OctoPrint) |
| `Printers.cs` | più stampanti salvate (printers.N.* in settings.txt), copiate nelle chiavi della stampante attiva |
| `PrinterForm.cs` | finestra Stampanti: layout con pannelli automatici, niente posizioni fisse |
| `Bambu.cs` | Bambu Lab: 3MF aperto in Bambu Studio, impostazioni con i nomi di Bambu Studio |
| `Export.cs` | STL binario e 3MF |
| `Assistant.cs` | istruzioni per l'assistente, lettura delle risposte, JSON leggibile |
| `Ai.cs` | servizi IA: Claude Code, API Claude, compatibile OpenAI; impostazioni e chiavi (DPAPI) |
| `AiLocal.cs` | assistente locale: catalogo dei modelli, download (SHA-256, ripresa), llama-server sul PC |
| `Updater.cs` | controllo degli aggiornamenti su GitHub |
| `Setup.cs` | l'installer, che contiene `Corbol3D.exe` come risorsa |
| `Version.cs` | versione, autore e repository, condivisi da app e installer |
| `Lang.cs` | lingua dell'interfaccia (`L.T`, `L.F`), condiviso da app e installer |
| `lang\*.txt` | traduzioni; vedi [[Lingue e traduzioni|Lingue-e-traduzioni]] |
| `lang-check.ps1` | rigenera `lang\_template.txt` e controlla le traduzioni |
| `make-icon.ps1` | genera `corbol3d.ico` e `icon-preview.png` |
| `build.bat` | compila `Corbol3D.exe` |
| `build-installer.bat` | compila app + installer in `dist\Corbol3D-Setup-X.Y.Z.exe` e stampa lo SHA-256 |
| `bump-version.ps1` | aggiorna la versione in `Version.cs` |
| `wiki\*.md`, `docs\` | pagine della wiki e immagini |

## Compilare
```bat
build.bat
build-installer.bat
```
Chiudi Corbol3D prima di compilare, altrimenti l'exe è bloccato.

Ogni testo visibile va scritto con `L.T("italiano", "english")` (o `L.F(...)` con segnaposto `{0}`); dopo aver aggiunto o cambiato testi, lancia `lang-check.ps1`.

## Nuova versione
```bat
build-installer.bat patch     :: 0.2.0 -> 0.2.1
build-installer.bat minor     :: 0.2.0 -> 0.3.0
build-installer.bat 1.0.0     :: versione esplicita
```

## Pubblicare una release
```bat
git commit -am "Corbol3D 0.2.1: ..."
git tag v0.2.1
git push --follow-tags
gh release create v0.2.1 dist\Corbol3D-Setup-0.2.1.exe --title "Corbol3D 0.2.1" --notes-file note.md
```

Le note della release **devono** contenere la riga con l'impronta dell'installer, stampata da `build-installer.bat`, che il controllo aggiornamenti usa per verificare il download:
```
SHA-256: `<hash in minuscolo>`
```
Senza questa riga, o con un hash diverso, l'aggiornamento dall'app viene rifiutato.

## Pubblicare la wiki
Le pagine della wiki sono nella cartella `wiki\` del repository (le immagini in `docs\`). Su GitHub la wiki è un repository a parte: la prima volta attivala in *Settings → Features → Wikis* e crea una pagina qualsiasi dal sito, poi:
```bat
git clone https://github.com/corbolma/Corbol3D.wiki.git ..\Corbol3D.wiki
copy /y wiki\*.md ..\Corbol3D.wiki\
cd ..\Corbol3D.wiki
git add -A && git commit -m "Aggiorna la wiki" && git push
```

## Aggiornare PrusaSlicer
`Slicer.cs` scarica una versione **fissa** di PrusaSlicer (`Url` e `Sha256`). Per passare a una versione nuova: prendi dalla [release](https://github.com/prusa3d/PrusaSlicer/releases) l'URL dello zip per Windows e il suo SHA-256 (GitHub lo mostra accanto al file), aggiornali in `Slicer.cs`, prova uno slice per ogni tipo di stampante (Marlin e Klipper) e controlla inizio e fine del G-code.

## Comandi
| Comando | Effetto |
|---|---|
| `Corbol3D.exe` | apre l'app con il lavoro in corso |
| `Corbol3D.exe progetto.c3d` | apre il progetto (o un modello `.json`) |
| `Corbol3D-Setup-X.Y.Z.exe /silent [/force]` | installazione o aggiornamento senza finestre |
| `Uninstall.exe /uninstall [/silent]` | disinstallazione |
