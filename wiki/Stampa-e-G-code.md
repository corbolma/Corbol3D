**Italiano** · [English](Printing-and-G-code)

# Stampa e G-code

## Impostazioni consigliate
Con ogni modello l'assistente sceglie le impostazioni adatte **a quell'oggetto e al suo uso**:

| Impostazione | Esempi |
|---|---|
| **Materiale** | PLA (interni), PETG (esterno, calore fino a ~70 °C), ASA/ABS (sole, auto), TPU (flessibile) |
| **Altezza strato** | 0,12 mm dettagli e testi piccoli, 0,16–0,2 standard, 0,24–0,28 pezzi grandi e semplici |
| **Pareti** | 2 decorativi, 3–4 funzionali, 5+ sotto sforzo o avvitati |
| **Riempimento** | 0–10% decorativi, 15–20% generale, 30–50% meccanici; gyroid, griglia, cubico, lightning... |
| **Velocità** | lenta (dettagli, pezzi alti e sottili, TPU), normale, veloce (bozze) |
| **Supporti**, **brim** | solo dove servono |
| **Orientamento** e **note** | come appoggiare il pezzo, stiratura, pause per magneti, cambio colore... |

Si possono cambiare a parole: *stampalo in PETG*, *più resistente*, *senza supporti*.

## Stima del tempo
La barra in basso mostra, per esempio:

`PLA · strato 0,16 mm · 20% gyroid · 3 pareti · supporti no · ~38 min · 7 g`

Corbol3D la calcola **senza fare lo slicing**: dalla superficie (pareti, strati sopra e sotto) e dal volume (riempimento) ricava il materiale, poi lo divide per la velocità della stampante. Controlla anche le **sporgenze oltre 45°**: se ce ne sono, conta i supporti e, se l'assistente aveva detto *senza supporti*, nel dettaglio compare un avviso. È una stima (±25% circa): dopo **Stampa** al suo posto compare il tempo calcolato da PrusaSlicer, con la scritta *(PrusaSlicer)*.

Clic sulla barra: il dettaglio con temperature di ugello e piano, grammi divisi in pareti, sopra/sotto, riempimento e supporti, metri di filamento, numero di strati.

## La stampante
Menu **⋯ → Stampante → Configura le stampanti…**

**Più stampanti**: in cima alla finestra c'è l'elenco delle stampanti salvate, con **Nuova**, **Rinomina** ed **Elimina**. Ognuna ha il suo modello, piano, velocità, profilo .ini e invio via Wi-Fi; senza un nome, prende quello del modello. **OK** salva l'elenco e usa la stampante mostrata. Per cambiare stampante al volo basta sceglierla in **⋯ → Stampante**: piano, stima e G-code seguono quella spuntata.

![La finestra Stampante](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/stampante.png)

- **Modello della stampante**: compila piano e velocità e dà il codice di inizio e fine per il G-code.

  | Modello | Piano | Firmware |
  |---|---|---|
  | Creality Ender-3 / Pro / V2 / V2 Neo | 220 × 220 × 250 | Marlin, bowden |
  | Creality Ender-3 S1 / S1 Pro | 220 × 220 × 270 | Marlin, diretto, mappa del piano |
  | Creality Ender-3 V3 SE | 220 × 220 × 250 | Marlin, diretto, mappa del piano |
  | Creality Ender-3 V3 KE | 220 × 220 × 240 | Klipper |
  | Creality K1 / K1C | 220 × 220 × 250 | Klipper |
  | Creality K1 Max | 300 × 300 × 300 | Klipper |
  | Creality CR-10 / V2 | 300 × 300 × 400 | Marlin, bowden |
  | Alfawise U30 / U30 Pro | 220 × 220 × 250 | Marlin, bowden |
  | Bambu Lab A1 mini | 180 × 180 × 180 | slice in Bambu Studio |
  | Bambu Lab A1, P1S / P1P, X1 Carbon / X1E / P2S | 256 × 256 × 256 | slice in Bambu Studio |
  | Bambu Lab H2D | 325 × 320 × 325 | slice in Bambu Studio |
  | Altra stampante con Marlin | misure a scelta | Marlin |
  | Altra stampante con Klipper | misure a scelta | Klipper, macro `START_PRINT` / `END_PRINT` |

- **Velocità** (lenta, normale, veloce): usata per la stima del tempo.
- **Profilo PrusaSlicer personalizzato (.ini)**: se usi già PrusaSlicer, esporta la configurazione (*File → Esporta → Esporta configurazione*) e indicala qui: il G-code userà la tua stampante esattamente come l'hai configurata, con le impostazioni di stampa di Corbol3D.

## Stampa (G-code)
**Stampa** (Ctrl+G) crea il file da mandare alla stampante:

1. Se non hai ancora scelto la stampante, si apre la finestra **Stampante**.
2. Corbol3D usa [PrusaSlicer](https://github.com/prusa3d/PrusaSlicer) (gratuito, open source, funziona con stampanti di tutte le marche). Se è installato sul PC usa quello; altrimenti, **dopo averlo chiesto**, scarica la versione 2.9.7 dalla release ufficiale su GitHub (circa 102 MB, una volta sola), ne controlla lo SHA-256 e la mette in `%LOCALAPPDATA%\Corbol3D\prusaslicer` (circa 250 MB).
3. Scegli dove salvare il `.gcode`.
4. In un secondo o due arriva il G-code, con **tempo, grammi e metri di filamento** calcolati da PrusaSlicer. Copialo sulla **scheda SD** o sulla **chiavetta** della stampante, oppure, se hai configurato l'invio via Wi-Fi, scegli **Invia e stampa** o **Solo invia**.

Il pezzo viene messo al centro del piano. Se non ci sta, Corbol3D lo dice prima di iniziare.

### Invio via Wi-Fi
In **⋯ → Stampante**, sezione **Invio via Wi-Fi**:

| Tipo | Stampanti | Cosa serve |
|---|---|---|
| **Creality, firmware originale** | Creality K1, K1C, K1 Max, Ender-3 V3 KE così come escono dalla fabbrica | solo l'indirizzo IP (sullo schermo della stampante, *Impostazioni → Rete*). Corbol3D manda il file come Creality Print: niente root, niente chiave API |
| **Klipper / Moonraker** | Klipper con Mainsail o Fluidd, K1 con il root e Moonraker installato | l'indirizzo IP; la porta 7125 si aggiunge da sola |
| **OctoPrint** | stampanti Marlin (Ender-3, CR-10...) collegate a un Raspberry Pi con OctoPrint | indirizzo di OctoPrint e chiave API (*OctoPrint → Impostazioni → API*) |

**Prova** controlla il collegamento. La chiave API è salvata cifrata (DPAPI) come quelle dell'assistente. Dopo **Stampa** Corbol3D chiede se mandare il file: **Invia e stampa** lo carica e avvia subito la stampa (prima controlla che il piano sia libero), **Solo invia** lo mette nell'elenco dei file della stampante. Il nome del file viene ripulito da spazi e accenti. Se **Prova** con Moonraker trova invece una Creality col firmware originale, lo dice e suggerisce il tipo giusto. Le stampanti Marlin senza rete (Ender-3, CR-10, Ender-3 V3 SE) non si possono raggiungere direttamente: serve OctoPrint o la scheda SD.

### Cosa contiene il G-code
- **Marlin** (Ender, CR-10): riscaldamento del piano e dell'ugello, home (`G28`), mappa del piano salvata (`M420 S1`) dove c'è il sensore, linea di spurgo sul bordo sinistro, poi la stampa; alla fine ritrazione, testina in alto e piano in avanti.
- **Klipper** (K1, V3 KE, generica): `START_PRINT EXTRUDER_TEMP=... BED_TEMP=...` e `END_PRINT`, cioè le macro della stampante, che fanno riscaldamento, home e livellamento come per le stampe dello slicer Creality.
- Temperature, ventola e retrazione secondo il **materiale** e il tipo di estrusore.

### La prima stampa
I codici di inizio e fine sono quelli standard per ogni modello, ma ogni stampante è un po' diversa (firmware modificati, sensori, ugelli). **Alla prima stampa resta vicino**: controlla che la testina vada a casa, che la linea di spurgo sia sul piano e che il primo strato attacchi. Se qualcosa non va, usa il profilo PrusaSlicer personalizzato o esporta l'STL per il tuo slicer.

**Creality K1 / K1C / K1 Max / Ender-3 V3 KE**: l'altezza dell'ugello non la decide il G-code di Corbol3D (il primo strato è a 0,2 mm, senza correzioni), ma la macro `START_PRINT` della stampante con la sua taratura, come per le stampe di Creality Print. All'inizio è normale che l'ugello **tocchi il piano in alcuni punti** (le K1 misurano il piano premendoci sopra con l'ugello) e si pulisca sul retro. Se invece durante il primo strato l'ugello **striscia** e il filamento esce trasparente o non esce, alza lo **Z offset** dallo schermo della stampante durante la stampa, a passi di 0,02–0,05 mm, fino a vedere linee piatte e attaccate; se succede con tutte le stampe, rifai il **livellamento automatico** dalle impostazioni della stampante.

## Stampanti Bambu Lab
Per le Bambu Lab Corbol3D **non crea il G-code**: codice di inizio (pulizia dell'ugello, livellamento, calibrazioni) e invio alla stampante sono di Bambu, e dal 2025 i programmi esterni possono parlare con la stampante solo in modalità sviluppatore. Così, con una Bambu scelta in **⋯ → Stampante**, il pulsante **Stampa**:

1. salva il modello in **3MF**, al centro del piatto e appoggiato;
2. lo apre in **Bambu Studio** (se non lo trova propone di scaricarlo, di indicare dov'è o di salvare solo il 3MF);
3. mostra le **impostazioni consigliate** con i nomi delle schede di Bambu Studio (Qualità, Resistenza, Supporto, Altro), con il pulsante **Copia impostazioni**.

In Bambu Studio scegli stampante, piatto e filamento, imposta i valori, fai lo **slice** e premi **Stampa**: l'invio funziona via cloud o in rete locale, come sempre. Il tempo nella barra in basso resta una stima di Corbol3D; quello esatto lo dà Bambu Studio.

## Esportare per un altro slicer
**Esporta STL** (Ctrl+E) o **Esporta 3MF** salvano il modello in millimetri per Cura, OrcaSlicer, Bambu Studio, Creality Print, PrusaSlicer... Le impostazioni consigliate le trovi nel dettaglio della barra in basso, da copiare.
