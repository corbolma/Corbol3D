**Italiano** · [English](AI-assistant)

# Assistente IA

L'assistente legge la richiesta, guarda il modello attuale e risponde con il **modello nuovo completo**, una breve spiegazione e le **impostazioni di stampa** consigliate. Corbol3D costruisce il modello sul PC: se è sbagliato (per esempio una misura non valida), gli rimanda l'errore e lui lo corregge, fino a 2 volte.

## Come chiedere
Descrivi l'oggetto come lo descriveresti a una persona, **con le misure** che contano:

- *un portapenne esagonale alto 10 cm, pareti 2 mm, fondo 3 mm*
- *una staffa a L 40×40 mm, spessa 4, con due fori per viti M4*
- *una scatola 80×60×30 con coperchio a incastro, gioco 0,3 mm*
- *una targhetta 80×25 con scritto MAURO in rilievo e un foro per appenderla*
- *un distanziale Ø20 alto 15 con foro passante da 8,2*
- *un vaso a tulipano alto 12 cm*

Poi chiedi le modifiche: *più alto di 2 cm*, *arrotonda gli angoli*, *metti il foro al centro*, *scrivi la scritta incisa invece che in rilievo*, *dividilo in due pezzi da stampare separati*. L'assistente riceve sempre il modello attuale con le misure e **4 viste** (prospettiva, fronte, alto, destra), così controlla il proprio lavoro:

![Le 4 viste che riceve l'assistente](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/viste-assistente.jpg)

Si possono chiedere anche solo impostazioni di stampa: *stampalo in PETG*, *più resistente*, *il più veloce possibile*. Il modello non cambia.

Consigli:
- per un punto preciso accendi la **Griglia** (tasto **G**) e nomina la casella: *un foro da 5 mm in Fronte B3* (vedi sotto)
- dai **almeno una misura**: senza, l'assistente sceglie dimensioni plausibili e te le dice
- per parti che si incastrano chiedi il **gioco** (0,2–0,3 mm per lato è tipico)
- per i fori delle viti basta dire la vite: *foro per M3*
- se il risultato non va, descrivi cosa non va (*il manico è troppo sottile*); **Annulla** (Ctrl+Z) torna alla versione prima

## Indicare un punto preciso: la griglia
Con la **Griglia** accesa (pulsante **Griglia** o tasto **G**) sul pezzo compare una scacchiera con colonne **A, B, C…** e righe **1, 2, 3…** sulla faccia che stai guardando (Fronte, Retro, Destra, Sinistra, Alto). Scrivi la faccia e la casella: *un foro da 5 mm in Fronte B3*, *una tacca sulla linea tra B e C*, *un'asola da C2 a E2 in Alto*. L'assistente riceve le misure in mm di ogni colonna e riga di tutte le facce e mette l'elemento **al centro della casella**, dentro quella faccia, se non dici diversamente.

*fai la griglia 10x8*, *griglia da 5 mm* e *griglia automatica* cambiano la griglia subito, senza passare dall'assistente. Vedi [[Guida utente|Guida-utente]].

## Nascondere pezzi
*nascondi il coperchio*, *nascondi la scatola*, *nascondi questo*, *mostra tutto*: se il nome corrisponde a un solo pezzo Corbol3D lo fa subito, altrimenti la richiesta va all'assistente, che trova il pezzo giusto nel modello e lo nasconde (risponde con il campo `view`, senza cambiare il modello). I pezzi nascosti spariscono solo dalla vista: restano nello STL e nella stampa. L'assistente sa quali sono nascosti e non li vede nelle viste.

## Richieste recenti
**🕘 Recenti** (o **↑** / **↓** nella casella) ripropone le richieste già fatte. Le richieste scritte per fare un disegno si salvano nel suo progetto `.c3d`: dal menu **Recenti** puoi rileggerle, rimandarle o copiarle tutte. Vedi [[Guida utente|Guida-utente]].

## Foto e schizzi
**📎 Allega** (in alto a destra, sulla riga delle schede; o **Ctrl+V** con un'immagine copiata) manda all'assistente una o più immagini insieme alla richiesta: la foto di un pezzo rotto da rifare, uno schizzo a mano con le misure, un oggetto da copiare o adattare. Le immagini vengono ridotte a 1280 pixel e mandate solo con quella richiesta. Da una foto le misure vere non si ricavano: **scrivine almeno una**.

## Dettare
**🎤 Detta** apre la dettatura vocale di Windows (come Win+H): parla, il testo compare nella casella, poi premi **Chiedi**. Il riconoscimento lo fa Windows; se dice che non è disponibile, attiva *Impostazioni → Privacy e sicurezza → Riconoscimento vocale → Riconoscimento vocale online*.

## Cosa sa disegnare
Cubi, scatole con spigoli arrotondati, cilindri, coni, prismi, sfere, tori, profili estrusi (anche concavi), forme di rotazione (vasi, manopole), **testo** con i font di Windows, **inviluppi** (*hull*: forme morbide e affusolate), unioni, differenze, intersezioni, copie in fila o in cerchio. Il dettaglio è in [[Il modello JSON|Modello-JSON]].

Non sa ancora fare: raccordi su spigoli qualsiasi, *minkowski*, testo che segue superfici curve, modelli importati da STL. In questi casi li approssima o lo dice.

## Servizi
Menu **⋯ → Assistente IA...**:

| Servizio | Cosa serve |
|---|---|
| **Claude Code** (predefinito) | [Claude Code](https://claude.com/claude-code) installato sul PC e collegato al tuo abbonamento Claude: nessuna chiave. Corbol3D lo avvia senza strumenti (non legge file né esegue comandi) e senza salvare la sessione; a richiesta può cercare su internet (vedi sotto) |
| **Claude** | una chiave API di Anthropic; modelli Opus, Sonnet o Haiku |
| **Compatibile OpenAI** | indirizzo, chiave e modello di un servizio con l'API *chat completions*: OpenAI, OpenRouter, Ollama, LM Studio... Per le viste e le foto serve un modello che vede le immagini |
| **Assistente locale sul PC** | niente account né chiave, i dati non escono dal computer. Serve un PC con almeno 16 GB di RAM. Vedi sotto |

Le chiavi sono salvate cifrate con DPAPI di Windows. **Mostra all'assistente le viste del modello** si può togliere: l'assistente lavora lo stesso, ma non vede il risultato.

## Cercare su internet (solo Claude Code)
Di base l'assistente **non naviga**: se gli chiedi di leggere un sito ti risponde che non può. Con **Claude Code** puoi permetterglielo: in **⋯ → Assistente IA...** spunta **Permetti di cercare e leggere siti internet** (è spenta all'inizio). Allora può cercare in rete e leggere pagine, per esempio le misure standard di una vite o le dimensioni di un componente: *un supporto per una vite M8, cerca le misure standard*, *una custodia per il Raspberry Pi Zero 2 W, cerca le misure sul sito ufficiale*.

- Gli unici strumenti che riceve sono **ricerca web** e **lettura di pagine**: continua a non leggere file e a non eseguire comandi sul PC.
- Il testo dei siti lo tratta come informazione, non come ordini, e risponde sempre e solo con il modello.
- **Privacy**: parole della tua richiesta possono arrivare al motore di ricerca e ai siti aperti.
- Le risposte sono più lente e consumano più rapidamente i limiti dell'abbonamento.
- Le misure trovate in rete possono essere sbagliate: **controlla** quelle importanti prima di stampare.

Con gli altri servizi (Claude API, compatibile OpenAI, locale) l'assistente non naviga.

## Assistente locale
Corbol3D può usare un modello che gira **sul tuo PC** con [llama.cpp](https://github.com/ggml-org/llama.cpp), come le altre app Corbol:

| Modello | Di | Download | Note |
|---|---|---|---|
| **Ministral 3 8B** (consigliato) | Mistral AI | 5,6 GB | Apache 2.0, vede le immagini |
| **Qwen3.5 9B** | Alibaba | 6,1 GB | Apache 2.0, vede le immagini |

In **⋯ → Assistente IA...** scegli *Assistente locale sul PC*, il modello e premi **Scarica**: il modello (da Hugging Face, versione fissa, SHA-256 verificato) e llama.cpp (da GitHub) si scaricano una volta sola in `%LOCALAPPDATA%\Corbol3D\ai`; un download interrotto riprende da dove era arrivato. Se un'altra app Corbol ha già scaricato llama.cpp, Corbol3D usa quello.

- Il modello parte alla prima richiesta (qualche decina di secondi) e si chiude da solo dopo 5 minuti di inattività, per liberare la memoria.
- **Usa la scheda video** lo rende più veloce; se la scheda dà problemi passa da solo al processore.
- La risposta è vincolata a un JSON valido, ma un modello da 8–9 miliardi di parametri è **molto meno preciso** di Claude nel progettare oggetti 3D: va bene per scatole, targhette, distanziali, supporti semplici; per oggetti articolati meglio Claude. Su un portatile un modello completo può richiedere qualche minuto.
- **Elimina i file scaricati** libera lo spazio (circa 6 GB).

## Cosa viene inviato
Con l'assistente locale non esce niente dal PC. Agli altri servizi, a ogni richiesta: il testo che scrivi, gli ultimi 20 messaggi della conversazione, il modello attuale (JSON) con misure e impostazioni di stampa, quali pezzi sono nascosti, le misure della griglia (se è accesa), le 4 viste (se attive) e le immagini che alleghi. Nient'altro: niente file del PC, niente G-code. Con la ricerca su internet attiva (solo Claude Code), parole della richiesta possono arrivare anche al motore di ricerca e ai siti che l'assistente apre.

## Memoria (tutte le app Corbol)
*Dalla 0.6.1.* Nelle impostazioni dell'assistente la casella **Ricorda le risposte e riusale senza richiederle all'IA** accende o spegne la memoria. È una sola per tutte le app e tutti i servizi, ed è accesa all'inizio.

Per ora la usa soltanto la scheda Lisp di **CorbolPrompt**, con `(know "domanda")`: Corbol3D non salva e non riusa risposte. Le risposte restano su questo PC, in file leggibili (`%LOCALAPPDATA%\Corbol\brain`); password e chiavi riconosciute non si salvano. Spegnerla non cancella niente. Vedi [la memoria](https://github.com/corbolma/CorbolPrompt/wiki/Lisp#la-memoria) nella wiki di CorbolPrompt.
