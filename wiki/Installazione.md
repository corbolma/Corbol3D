**Italiano** · [English](Installation)

# Installazione

## Installare
1. Scarica `Corbol3D-Setup-X.Y.Z.exe` dalla pagina [Releases](https://github.com/corbolma/Corbol3D/releases/latest).
2. Avvialo. Se compare *Windows ha protetto il PC*, vedi [[Domande frequenti|Domande-frequenti]].
3. Scegli le opzioni e clicca **Installa**:
   - **Apri i progetti Corbol3D (.c3d) con un doppio clic**
   - **Crea un collegamento sul desktop**
   - **Avvia Corbol3D al termine**

![L'installer](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/installer.png)

Corbol3D si installa **solo per il tuo utente**, senza permessi di amministratore, in `%LOCALAPPDATA%\Programs\Corbol3D`, con il collegamento nel menu Start e la voce in *Impostazioni → App*.

## Primo avvio
1. Menu **⋯** (in alto a destra) → **Assistente IA...**: scegli il servizio. Con [Claude Code](https://claude.com/claude-code) installato e collegato al tuo account non serve nessuna chiave. Vedi [[Assistente IA|Assistente-IA]].
2. Menu **⋯ → Stampante → Configura le stampanti…**: scegli il **modello della stampante**. Serve per il piano, la stima del tempo e il G-code. Vedi [[Stampa e G-code|Stampa-e-G-code]].
3. Scrivi la prima richiesta nel riquadro **Assistente** e premi **Chiedi**.

## Aggiornare
Corbol3D controlla **una volta al giorno** se su GitHub c'è una versione nuova. Se c'è:
- nella chat compare un avviso e il pulsante **⋯** diventa arancione;
- nel menu ⋯ compare **Aggiorna a Corbol3D X.Y.Z...**: Corbol3D scarica l'installer, controlla che lo SHA-256 sia quello pubblicato nelle note della release e lo avvia. Impostazioni e lavoro in corso restano.

Nulla viene scaricato senza conferma. Dal menu ⋯ si può anche **Controlla aggiornamenti** a mano o togliere **Controlla automaticamente (una volta al giorno)**.

Si può anche scaricare il nuovo installer e avviarlo: riconosce la versione installata e la aggiorna.

## Disinstallare
*Impostazioni → App → App installate → Corbol3D → Disinstalla*.

Vengono tolti il programma, i collegamenti, l'associazione dei file `.c3d`, le impostazioni, il **lavoro non salvato** e PrusaSlicer se l'aveva scaricato Corbol3D. **I progetti `.c3d`, gli STL e i G-code che hai salvato restano dove sono.**

## Installazione silenziosa (per l'IT)
```bat
Corbol3D-Setup-X.Y.Z.exe /silent
Corbol3D-Setup-X.Y.Z.exe /silent /force      :: consente di tornare a una versione più vecchia
"%LOCALAPPDATA%\Programs\Corbol3D\Uninstall.exe" /uninstall /silent
```
In silenzio l'installer mantiene le scelte di un'installazione precedente (collegamento sul desktop, file `.c3d`). Codici di uscita: `0` riuscito, `3` versione installata più recente (senza `/force`), `2` errore.

## Dove sono i file
| Cosa | Dove |
|---|---|
| Programma | `%LOCALAPPDATA%\Programs\Corbol3D` |
| Impostazioni e lavoro in corso | `%APPDATA%\Corbol3D` (`settings.txt`, `autosave.c3d`) |
| PrusaSlicer scaricato da Corbol3D | `%LOCALAPPDATA%\Corbol3D\prusaslicer` |
| Chiavi API | in `settings.txt`, cifrate con DPAPI di Windows (le legge solo il tuo utente su questo PC) |
