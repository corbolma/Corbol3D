<h1 align="center">Corbol3D</h1>

<p align="center">
  Disegno 3D per stampanti, con un assistente IA. Per Windows.<br>
  Scrivi cosa vuoi stampare, l'assistente lo disegna, tu lo guardi in 3D e lo esporti in STL o 3MF per lo slicer.
</p>

<p align="center">
  <a href="https://github.com/corbolma/Corbol3D/releases/latest"><b>⬇ Scarica l'ultima versione</b></a> ·
  <a href="https://github.com/corbolma/Corbol3D/wiki">Wiki</a> ·
  <a href="https://github.com/corbolma/Corbol3D/issues">Segnala un problema</a>
</p>

---

## Come funziona
1. Scrivi nel riquadro **Assistente** cosa ti serve, con le misure se le conosci: *«un portapenne esagonale alto 10 cm, pareti 2 mm»*, *«una staffa a L 40×40, spessa 4, con due fori per M4»*. Puoi allegare una foto o uno schizzo (graffetta o Ctrl+V) e dettare la richiesta (🎤, dettatura di Windows).
2. L'assistente descrive l'oggetto come un **albero di solidi** (cubi, cilindri, sfere, testo, estrusioni di profili, rivoluzioni, unioni, differenze e inviluppi) e Corbol3D lo costruisce sul PC, lo mostra sul piano di stampa e indica dimensioni, volume e grammi di PLA.
3. Chiedi le modifiche (*«più alto»*, *«arrotonda gli angoli»*, *«aggiungi un foro sul fondo»*): a ogni richiesta l'assistente riceve il modello attuale e **4 viste** (prospettiva, fronte, alto, destra), così controlla il proprio lavoro. Se un modello non si costruisce, Corbol3D gli manda l'errore e lui lo corregge (fino a 2 volte).
4. **Impostazioni di stampa**: insieme al modello l'assistente consiglia materiale, altezza dello strato, pareti, riempimento, velocità, supporti, brim e orientamento. Corbol3D calcola dalla geometria il **tempo di stampa**, i **grammi** e i metri di filamento, controlla le sporgenze oltre 45° (supporti) e mostra tutto nella barra in basso; un clic apre il dettaglio. Si possono chiedere altre impostazioni (*«stampalo in PETG»*, *«più resistente»*). La stima è indicativa: dipende dalla velocità della stampante (⋯ → *Stampante*: lenta, normale, veloce) e il valore esatto lo dà lo slicer.
5. **Stampa** (Ctrl+G): Corbol3D crea il G-code per la tua stampante con **PrusaSlicer** (gratuito e open source), usando le impostazioni consigliate. Scegli prima il modello in ⋯ → *Stampante*: Creality Ender-3 / V2 / S1 / V3 SE / V3 KE, K1 / K1C / K1 Max, CR-10, Alfawise U30 / U30 Pro, oppure una stampante generica Marlin o Klipper; in alternativa usa il tuo profilo PrusaSlicer esportato (.ini). Se PrusaSlicer non è installato, Corbol3D lo scarica una volta, dopo averlo chiesto (~102 MB, versione 2.9.7, SHA-256 verificato), in `%LOCALAPPDATA%\Corbol3D\prusaslicer`. Dopo lo slice la barra in basso mostra il **tempo e i grammi calcolati da PrusaSlicer** al posto della stima. Controlla la prima stampa: il codice di inizio e fine dei profili è generico per ogni modello.
6. **Esporta STL** (Ctrl+E) o **Esporta 3MF** e apri il file nello slicer.

La scheda **Modello (JSON)** mostra il modello: si può modificare a mano e premere *Applica* (Ctrl+Invio).

### Vista 3D
Trascina con il tasto sinistro per ruotare, con il destro per spostare, rotellina per lo zoom, doppio clic per inquadrare. Tasti 1-4: prospettiva, fronte, alto, destra. **Misure** (tasto M) mostra le quote del pezzo: larghezza, profondità e altezza in mm. Il piano (220×220×250 mm, modificabile dal menu ⋯ → *Stampante*) ha una griglia di 10 mm; l'asse X è rosso, l'Y verde. Le facce rosse sono rovesciate (errore nel modello). La barra in basso avvisa se il modello esce dal piano o non è appoggiato.

**Pezzi**: un clic su un pezzo lo seleziona (blu, il resto trasparente); la scheda *Pezzi* mostra il modello ad albero e permette di chiedere all'assistente di cambiare solo quel pezzo, vederlo da solo, esportarlo in STL o eliminarlo. **Montato** (tasto A): i pezzi stampati separatamente si vedono montati come nell'oggetto finito, uno per colore (il montaggio lo indica l'assistente). **GIF**: anteprima animata dell'oggetto montato che gira, aperta in CorbolImg.

### Servizi IA
**Claude Code** (abbonamento Claude, nessuna chiave: predefinito), **Claude** (API Anthropic, con chiave), oppure l'**assistente locale sul PC** come nelle altre app Corbol: **Ministral 3 8B** (Mistral AI) o **Qwen3.5 9B** (Alibaba) con llama.cpp, gratis e senza che i dati escano dal computer (circa 6 GB da scaricare, almeno 16 GB di RAM; meno preciso di Claude nel progettare oggetti 3D). Altrimenti un servizio **compatibile OpenAI** (OpenAI, OpenRouter, Ollama, LM Studio…; per vedere le viste serve un modello con visione). Le chiavi sono cifrate con DPAPI di Windows. Si sceglie dal menu ⋯ → *Assistente IA*.

### File
- **Salva** (Ctrl+S) crea un progetto `.c3d` (JSON con il modello), **Salva con nome...** (Ctrl+Maiusc+S) lo salva con un altro nome; **Apri** legge anche un modello `.json`.
- Il lavoro in corso si salva da solo in `%APPDATA%\Corbol3D\autosave.c3d` e si ritrova alla riapertura.
- **Distinta in CorbolCalc** (menu ⋯): un foglio con un pezzo per riga (misure, volume, peso, filamento, tempo stimati) e le formule per quantità, costo dal prezzo al kg e totali.
- **Annulla / Ripeti** (Ctrl+Z / Ctrl+Y) tornano alle versioni precedenti del modello.

### Limiti attuali
- Niente raccordi su spigoli qualsiasi e *minkowski*: l'assistente li approssima (con `hull`, `rounded_cube`, coni per gli smussi) o lo dice.
- Le operazioni booleane (BSP, come csg.js) possono lasciare spigoli a T nella mesh: gli slicer li gestiscono senza problemi, ma alcuni programmi di verifica li segnalano.

## Installazione
1. Scarica `Corbol3D-Setup-X.Y.Z.exe` dalle [Releases](https://github.com/corbolma/Corbol3D/releases/latest) e avvialo.
2. Si installa **solo per il tuo utente**, senza permessi di amministratore, in `%LOCALAPPDATA%\Programs\Corbol3D`: collegamento nel menu Start, sul desktop (a scelta) e progetti `.c3d` aperti con un doppio clic.
3. Al primo avvio scegli il servizio dell'assistente (menu ⋯ → *Assistente IA*); con Claude Code installato non serve nessuna chiave.

Lo stesso installer aggiorna una versione già installata mantenendo impostazioni e lavoro in corso.
Installazione silenziosa (per l'IT): `Corbol3D-Setup-X.Y.Z.exe /silent` · Disinstallazione: Impostazioni → App, oppure `"%LOCALAPPDATA%\Programs\Corbol3D\Uninstall.exe" /uninstall /silent` (toglie anche impostazioni e lavoro non salvato; i progetti `.c3d` salvati restano).

### Aggiornamenti
Corbol3D controlla una volta al giorno se su GitHub c'è una versione nuova (si può disattivare: menu ⋯ → *Controlla automaticamente*). Se c'è, lo dice nella chat e nel menu ⋯ compare **Aggiorna a Corbol3D X.Y.Z…**: niente viene scaricato senza conferma, e l'installer scaricato viene confrontato con lo SHA-256 pubblicato nelle note della release.

### Lingua
Italiano e inglese; menu ⋯ → *Lingua / Language*. La lingua cambia subito, senza riavviare e senza perdere il modello, la chat o la richiesta che stai scrivendo. *Automatica* usa la lingua di Windows. Altre lingue si aggiungono con un file di testo: vedi [lang/README.md](lang/README.md).

## Il modello
Un albero JSON in stile OpenSCAD, in millimetri, Z verso l'alto, piano a z = 0 centrato sull'origine:

```json
{ "type": "difference", "children": [
    { "type": "cylinder", "d": 60, "h": 80 },
    { "type": "cylinder", "d": 56, "h": 80, "translate": [0, 0, 3] } ] }
```

| Tipo | Parametri |
|---|---|
| `cube` | `size` [x,y,z] o numero, `center` |
| `cylinder` | `h`, `r`/`d`, oppure `r1`/`r2` (cono), `center`, `fn` = lati (6 = esagono) |
| `sphere` | `r`/`d` |
| `torus` | `R` (anello), `r` (tubo) |
| `rounded_box` | `size`, `r` (spigoli verticali arrotondati), `center` |
| `rounded_cube` | `size`, `r` (tutti gli spigoli e gli angoli arrotondati), `center` |
| `linear_extrude` | `points` [[x,y],…], `height`, `top_scale`, `center` |
| `rotate_extrude` | `points` [[r,z],…], `angle` |
| `text` | `text`, `size` (altezza delle maiuscole in mm), `height`, `font` (installato in Windows), `bold`, `italic`, `halign`, `valign` |
| `union` / `group`, `difference`, `intersection` | `children` |
| `linear_array` | `count`, `step` [dx,dy,dz], `children` |
| `polar_array` | `count`, `angle`, `children` (attorno all'asse Z) |
| `hull` | `children`: il solido convesso più piccolo che li avvolge tutti, come una pellicola tesa |
| `translate` / `rotate` / `scale` / `mirror` | `v`, `children` (come OpenSCAD) |

Su ogni nodo: `translate`, `rotate` (gradi, X poi Y poi Z), `scale`, `mirror`, `fn`, `name`.

## Compilare
Serve solo Windows: `build.bat` usa il compilatore C# del .NET Framework 4.x (`csc.exe`) e crea `Corbol3D.exe`.

- `build-installer.bat` compila l'app e crea `dist\Corbol3D-Setup-X.Y.Z.exe`, e stampa lo SHA-256 da mettere nelle note della release. Con un argomento cambia anche la versione: `build-installer.bat patch` (0.2.0 → 0.2.1), `minor`, `major` o `1.0.0`.
- `make-icon.ps1` rigenera `corbol3d.ico` (e l'anteprima `icon-preview.png`).
- `lang-check.ps1` rigenera `lang\_template.txt` e controlla le traduzioni.

### Pubblicare una versione
1. `build-installer.bat patch` (o `minor`, `major`).
2. Su GitHub crea la release con tag `vX.Y.Z`, allega `dist\Corbol3D-Setup-X.Y.Z.exe` e scrivi nelle note la riga `SHA-256: <hash>` stampata dallo script: le installazioni esistenti la propongono come aggiornamento entro un giorno.

| File | Contenuto |
|---|---|
| `Corbol3D.cs` | finestra principale, chat, file, impostazioni |
| `Viewer3D.cs` | vista 3D (WPF in WinForms) e immagini per l'assistente |
| `Model.cs` | dal JSON al solido: primitive, trasformazioni, gruppi |
| `Csg.cs` | motore geometrico: poligoni, alberi BSP, unione/differenza/intersezione |
| `Hull.cs` | inviluppo convesso (hull) |
| `Print.cs` | impostazioni di stampa consigliate e stima di tempo e filamento |
| `Slicer.cs` | profili stampante, download di PrusaSlicer e creazione del G-code |
| `NetPrint.cs` | invio del G-code alla stampante via Wi-Fi (Creality originale, Moonraker, OctoPrint) |
| `Printers.cs` | elenco delle stampanti salvate e cambio della stampante attiva |
| `PrinterForm.cs` | finestra Stampanti (layout che si adatta a testi e caratteri) |
| `Bambu.cs` | stampanti Bambu Lab: 3MF aperto in Bambu Studio con le impostazioni consigliate |
| `Export.cs` | STL binario e 3MF |
| `Assistant.cs` | istruzioni per l'assistente e lettura delle risposte |
| `Ai.cs` | servizi IA (Claude Code, API Claude, compatibile OpenAI) e impostazioni |
| `AiLocal.cs` | assistente locale: download di modelli e llama.cpp (SHA-256), llama-server sul PC |
| `Lang.cs` | italiano/inglese e traduzioni da `lang\*.txt` |
| `Updater.cs` | controllo degli aggiornamenti su GitHub |
| `Setup.cs` | installer e disinstallazione |

## Privacy

**Assistente IA e dati personali.** Verso i servizi in rete (Claude, Claude Code, OpenAI, Mistral...) nome del PC e dell'utente, email, telefoni, IBAN, codici fiscali e chiavi partono come segnaposti e tornano veri solo sul PC. Con **Stesse impostazioni in tutte le app Corbol** servizio, chiavi, modelli e dati personali sono in comune con le altre app (`%APPDATA%\Corbol\ai.txt`, chiavi cifrate); si possono scegliere anche da CorbolSuite, pulsante **Assistente IA**. L'interruttore **Memoria** è comune a tutte le app: per ora la memoria la usa CorbolPrompt.
Corbol3D lavora sul PC e non raccoglie dati. Le connessioni sono solo: le richieste all'**assistente** scelto, che riceve il testo che scrivi, il modello attuale con le impostazioni di stampa, le viste del modello (si può disattivare) e le immagini che alleghi; il controllo degli aggiornamenti (`api.github.com`, una volta al giorno, disattivabile), con il download dell'installer solo dopo la tua conferma; e, se lo accetti, il download di PrusaSlicer da GitHub per creare il G-code (lo slicing poi avviene sul PC).

---
Copyright © 2026 Mauro Corboli · MIT License
