**Italiano** · [English](User-guide)

# Guida utente

![La finestra di Corbol3D](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/finestra.png)

La finestra ha tre parti: la **vista 3D** a sinistra, l'**assistente** a destra e la **barra in basso** con misure e stampa.

## Vista 3D
| Azione | Come |
|---|---|
| Ruotare | trascina con il tasto **sinistro** |
| Spostare | trascina con il tasto **destro** o con la rotellina premuta (oppure Maiusc + sinistro) |
| Zoom | **rotellina** |
| Inquadrare il modello | **doppio clic**, o il pulsante **Inquadra** |
| Viste pronte | **Prospettiva**, **Fronte**, **Alto**, **Destra** (tasti **1**–**4**) |
| Quote del pezzo | **Misure** (tasto **M**) |
| Griglia sulle facce, per indicare un punto preciso | **Griglia** (tasto **G**) |
| Oggetto finito / pezzi da stampare | **Montato** (tasto **A**) |
| Selezionare un pezzo | **clic** sul pezzo (clic fuori dal modello o **Esc** per deselezionare) |

Il **piano di stampa** ha una griglia di 10 mm (righe più marcate ogni 50 mm) ed è centrato sull'origine. L'asse **X** è la linea **rossa**, l'asse **Y** quella **verde**, nell'angolo davanti a sinistra. Il **davanti** del piano è verso −Y.

### Misure (quote)
Il pulsante **Misure** (tasto **M**) mostra le **quote** del pezzo, come in un disegno tecnico: **larghezza** (X, rossa), **profondità** (Y, verde) e **altezza** (Z, blu) in millimetri, con le frecce e le linee di richiamo. Le quote si spostano da sole sugli spigoli del lato che stai guardando; quelle che puntano verso di te (per esempio la profondità vista di fronte) vengono nascoste, e guardando dall'alto larghezza e profondità vanno sulla faccia superiore. La scelta viene ricordata.

![Le quote: 82 × 60 × 80 mm](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/quote.png)

Il modello è arancione e **sfuma con l'altezza**: più scuro in basso, più chiaro in alto, così si vedono bene testi e incisioni anche dall'alto. Le facce **rosse** sono rovesciate: c'è un errore nel modello.

**Copia immagine** copia la vista negli appunti.

### Griglia (indicare un punto preciso)
Il pulsante **Griglia** (tasto **G**) disegna sul pezzo una **scacchiera**, come la Griglia IA di CorbolImg: **colonne A, B, C…** da sinistra a destra e **righe 1, 2, 3…** dall'alto in basso, sempre come si vede la faccia da fuori. La griglia sta sulla faccia **più rivolta verso di te**, con il suo nome: **Fronte**, **Retro**, **Destra**, **Sinistra** o **Alto**. Girando il pezzo passa sulla faccia che guardi; con **Fronte**, **Alto** e **Destra** (tasti 2–4) la vedi dritta. Se un pezzo è selezionato, la griglia sta su di lui.

Così puoi dire all'assistente il punto esatto: *«un foro da 5 mm in Fronte B3»*, *«sposta la presa d'aria in Alto C2»*, *«una scritta tra le colonne B e D della riga 1»*. Con la griglia accesa l'assistente riceve le misure in millimetri di ogni colonna e riga di tutte le facce, e la vede anche nelle 4 viste. «In B3» vuol dire **al centro della casella**, dentro quella faccia (un foro va dritto nella faccia), se non dici diversamente.

Come si divide la griglia lo scegli scrivendo nella chat (Corbol3D lo fa subito, senza l'assistente):
| Scrivi | Griglia |
|---|---|
| *fai la griglia 10x8* (o *griglia 6 per 4*) | 10 colonne × 8 righe su ogni faccia |
| *griglia da 5 mm* | caselle quadrate da 5 mm |
| *griglia automatica* | caselle di una misura tonda (1, 2, 5, 10, 20, 50 mm…), circa 10 sul lato più lungo: è quella di partenza |
| *accendi la griglia* / *spegni la griglia* | come il pulsante |

La griglia scelta viene ricordata.

### Oggetto montato e anteprima animata (GIF)
Quando l'oggetto è fatto di **più pezzi stampati separatamente** (un robot, una scatola con il coperchio…), sul piano li vedi stesi uno accanto all'altro, come si stampano. Il pulsante **Montato** (tasto **A**) mostra invece l'**oggetto finito**: ogni pezzo al suo posto e di un colore diverso. Le quote misurano l'oggetto montato. Premi di nuovo **Montato** (o **A**) per tornare ai pezzi da stampare.

Come si montano i pezzi lo dice l'**assistente** (per ogni pezzo: rotazione e posizione nell'oggetto finito). Se non l'ha ancora detto, Corbol3D glielo chiede da solo la prima volta che premi **Montato** o **GIF**. Il montato serve solo per vedere: non cambia il modello e non si stampa.

Il pulsante **GIF** crea una **GIF animata** dell'oggetto che fa un giro completo su se stesso (48 fotogrammi, circa 3 secondi, si ripete all'infinito) e la apre in **CorbolImg** se è installato (altrimenti con il visualizzatore di Windows). Se l'oggetto è fatto di più pezzi, la GIF lo mostra **montato**. Con la freccia accanto:
- **Anteprima dell'oggetto montato** / **Anteprima dei pezzi come si stampano**;
- **Salva la GIF animata…** per sceglierne nome e cartella;
- **Mostra montato nella vista (A)**.

### Pezzi
Un **clic** su un pezzo nella vista 3D lo **seleziona**: diventa **blu** e il resto del modello diventa trasparente, così si vede anche ciò che sta dentro. Le **quote** misurano il pezzo selezionato. Cliccando la parete di un foro si seleziona il pezzo che fa il foro (quello che viene tolto). Un clic fuori dal modello, o **Esc**, deseleziona.

La scheda **Pezzi** (accanto ad *Assistente*) mostra il modello come un elenco ad albero: gruppi, pezzi con il loro nome e le misure principali; in **rosso con il segno −** i pezzi che vengono tolti (fori, scassi, incisioni). Un clic nell'elenco seleziona il pezzo. I pulsanti:
| Pulsante | Cosa fa |
|---|---|
| **Chiedi all'assistente** | passa alla chat: la richiesta riguarda il pezzo selezionato («fallo più alto», «sposta questo foro di 5 mm») |
| **Solo questo pezzo** | nasconde il resto del modello |
| **Gruppo superiore** | seleziona il gruppo che contiene il pezzo |
| **Esporta STL…** | salva solo questo pezzo in STL |
| **Nascondi** / **Mostra** | nasconde il pezzo nella vista, o lo rimette in vista |
| **Mostra tutti** | rimette in vista tutti i pezzi nascosti |
| **Elimina** | toglie il pezzo dal modello (**Annulla** lo rimette) |
| **Deseleziona** | come Esc |

#### Nascondere un pezzo
Per lavorare su un pezzo che sta dietro o dentro un altro puoi **nascondere** quello che dà fastidio: con il pulsante **Nascondi**, oppure scrivendo nella chat *«nascondi il coperchio»*, *«nascondi la scatola»*, *«nascondi questo»* (il pezzo selezionato). *«mostra il coperchio»* e *«mostra tutto»* lo rimettono in vista.
- Se il nome che scrivi corrisponde a **un solo pezzo**, Corbol3D lo nasconde subito; altrimenti la richiesta va all'assistente, che capisce dal modello di quale pezzo parli (per esempio che «la scatola» è il pezzo chiamato *corpo*).
- Nascondere vale **solo per la vista**: il pezzo resta nel modello, nello **STL**, nel **3MF**, nello **slice** e nella stima di tempo e grammi.
- Nell'elenco i pezzi nascosti sono **grigi**, con scritto *(nascosto)*; la barra in basso dice quanti sono.
- Se l'assistente cambia il modello i pezzi nascosti restano nascosti (li ritrova per nome); aprendo un file si vede tutto.
- Nascondere il pezzo principale di una differenza (quello pieno con i fori) nasconde tutta la differenza, così i fori non restano in vista come pezzi pieni.

Quando un pezzo è selezionato, in cima alla chat compare **Pezzo selezionato: …** (clic per deselezionare) e l'assistente riceve il suo percorso nel modello, il suo JSON e le sue misure: parole come «questo» o «questo pezzo» si riferiscono a lui.

## La barra in basso
- **Misure** del modello (X × Y × Z in mm).
- **Stampa**: materiale, strato, riempimento, pareti, supporti, **tempo** e **grammi**. Clic per il dettaglio (temperature, grammi per parti, orientamento, note), che si può copiare. Vedi [[Stampa e G-code|Stampa-e-G-code]].
- **Volume**, numero di triangoli e quanto tempo hanno richiesto l'assistente e la costruzione; quanti **pezzi nascosti** ci sono.
- In rosso gli avvisi: **esce dal piano di stampa**, **sotto il piano**, **sollevato dal piano**.

## Barra degli strumenti
| Pulsante | Tasti | Cosa fa |
|---|---|---|
| **Nuovo** | Ctrl+N | scheda nuova, con scena vuota e chat nuova |
| **Apri...** | Ctrl+O | apre uno o più progetti `.c3d` o modelli `.json`, ognuno nella sua scheda |
| **Salva** | Ctrl+S | salva il progetto `.c3d` (modello e impostazioni di stampa) |
| **Salva con nome...** | Ctrl+Maiusc+S | salva il progetto con un altro nome o in un'altra cartella |
| **Esporta STL** | Ctrl+E | file per qualsiasi slicer |
| **Esporta 3MF** | | file 3MF (in millimetri) |
| **Stampa** | Ctrl+G | crea il G-code per la tua stampante con PrusaSlicer |
| **Annulla / Ripeti** | Ctrl+Z / Ctrl+Y | torna alle versioni precedenti del modello (fino a 100) |
| **⋯** | | Assistente IA, Stampante, Lingua, aggiornamenti, pagina del progetto, Informazioni |

## Schede
Come in CorbolPad, puoi tenere aperti più progetti, ognuno nella sua **scheda** sopra la vista 3D. Ogni scheda ha il suo modello, la sua chat con l'assistente, il suo Annulla/Ripeti e la sua inquadratura.
- **+**, **Ctrl+N** o doppio clic sullo spazio vuoto della barra: scheda nuova
- **Ctrl+Tab** / **Ctrl+Maiusc+Tab** (o Ctrl+PagGiù / Ctrl+PagSu): scheda successiva / precedente
- **×**, clic con la rotellina o **Ctrl+W**: chiude la scheda (chiede di salvare se ci sono modifiche)
- trascinando una scheda si cambia l'ordine; tasto destro per *Chiudi le altre*, *Chiudi le schede a destra*, *Copia percorso*, *Apri la cartella del file*
- il pallino **●** al posto della × indica modifiche non salvate, la riga arancione sotto il nome che l'assistente sta lavorando o il modello si sta costruendo: puoi intanto lavorare in un'altra scheda, la risposta arriva in quella giusta
- aprendo un file già aperto si passa alla sua scheda
- a destra, sulla stessa riga delle schede, c'è **📎 Allega** (vedi sotto)
- l'assistente vede i nomi di tutte le schede aperte. Se nella richiesta nomini una scheda ("usa il coperchio di *Scatola*"), o parli delle schede in generale ("unisci le altre schede"), riceve anche il loro modello e può riprenderne dei pezzi. Cambia sempre e solo il modello della scheda in cui scrivi

## L'assistente
Nel riquadro **Assistente**: scrivi la richiesta e premi **Invio** o **Chiedi** (Maiusc+Invio va a capo). Sotto, come in CorbolPrompt:
- **🎤 Detta**: dettatura vocale di Windows (Win+H)
- **🕘 Recenti**: le richieste già fatte (vedi sotto)
- **Nuova chat**: dimentica la conversazione, il modello resta
- **Chiedi**, che mentre l'assistente lavora diventa **Ferma**

**📎 Allega** sta in alto a destra, sulla riga delle schede: una o più foto o schizzi (anche **Ctrl+V** nella casella con un'immagine copiata); clic sulla riga *Allegati* per toglierli.

### Richieste recenti e richieste del disegno
- **↑** / **↓** nella casella (sulla prima o sull'ultima riga) sfogliano le richieste già fatte, come in CorbolPrompt.
- **🕘 Recenti** apre il menu delle richieste. In cima, **Richieste di questo disegno**: quelle scritte per fare il disegno della scheda, dalla prima all'ultima; **Copia tutte le richieste di questo disegno** le copia negli appunti, numerate, per rifare l'oggetto o passarlo a qualcuno. Sotto, le **Richieste recenti** di tutte le schede (le ultime 25), e **Cancella le richieste recenti**.
- Un clic su una richiesta la rimette nella casella, da modificare o rimandare.
- Le richieste del disegno si salvano **nel progetto `.c3d`**; le recenti (fino a 200) in `requests.txt` nella cartella delle impostazioni, e restano tra un avvio e l'altro.
- Comandi come *griglia 10x8* o *nascondi il coperchio*, che Corbol3D esegue da solo, finiscono tra le recenti ma non tra le richieste del disegno.

Vedi [[Assistente IA|Assistente-IA]].

## Modello (JSON)
La scheda **Modello (JSON)** mostra il modello come lo descrive l'assistente. Puoi modificarlo a mano e premere **Applica** (Ctrl+Invio): se non si costruisce, compare l'errore e la vista non cambia. Vedi [[Il modello JSON|Modello-JSON]].

## File e lavoro in corso
- Il **progetto `.c3d`** contiene modello, nome, impostazioni di stampa e le **richieste** scritte per fare il disegno (è un file JSON leggibile). Con l'associazione dell'installer si apre con un doppio clic.
- Il lavoro in corso si **salva da solo** e si ritrova alla riapertura, con tutte le schede; **Nuovo** apre una scheda vuota. Il pallino **●** nel titolo indica modifiche non salvate.
- La conversazione con l'assistente non viene salvata nel progetto: si salvano solo le tue richieste (vedi *Richieste recenti e richieste del disegno*).
