**Italiano** · [English](FAQ)

# Domande frequenti

### Windows dice "Windows ha protetto il PC"
È SmartScreen: compare perché l'installer **non è firmato digitalmente**. Clicca **Ulteriori informazioni → Esegui comunque**. Puoi verificare che il file sia quello originale confrontando l'hash SHA-256 riportato nelle note della [release](https://github.com/corbolma/Corbol3D/releases):
```powershell
Get-FileHash .\Corbol3D-Setup-X.Y.Z.exe -Algorithm SHA256
```

### "Claude Code non è installato su questo PC"
Il servizio predefinito è Claude Code: installalo da [claude.com/claude-code](https://claude.com/claude-code) e fai il login una volta da un terminale (`claude`). Oppure, dal menu **⋯ → Assistente IA...**, scegli **Claude** con una chiave API o un servizio **compatibile OpenAI**.

### "Claude Code si è chiuso senza rispondere"
Di solito non è stato fatto il login, o l'abbonamento ha raggiunto il limite. Apri un terminale, scrivi `claude` e controlla che risponda.

### L'assistente dice che non può leggere un sito internet
Di base l'assistente non naviga. Con **Claude Code** puoi permetterglielo: **⋯ → Assistente IA...** → **Permetti di cercare e leggere siti internet**. Vedi [[Assistente IA|Assistente-IA]] per cosa cambia (privacy, tempi). Con gli altri servizi non è possibile.

### Come dico all'assistente il punto esatto dove mettere un foro?
Accendi la **Griglia** (tasto **G**), guarda la faccia giusta (**Fronte**, **Alto**, **Destra**...) e nomina la casella: *un foro da 5 mm in Fronte B3*. Per caselle più fitte o più larghe scrivi *fai la griglia 10x8* o *griglia da 5 mm*. Vedi [[Guida utente|Guida-utente]].

### Un pezzo copre quello su cui voglio lavorare
Scrivi *nascondi il coperchio* (o il nome del pezzo), oppure selezionalo e premi **Nascondi** nella scheda **Pezzi**. Resta nel modello e nella stampa; *mostra tutto* lo rimette in vista.

### Dove ritrovo le richieste che ho scritto per un disegno?
In **🕘 Recenti**, sotto *Richieste di questo disegno*: si salvano nel progetto `.c3d`. Da lì puoi anche copiarle tutte.

### L'assistente ci mette tanto
Una richiesta richiede di solito 15–60 secondi: l'assistente scrive tutto il modello. Nel riquadro dell'assistente vedi i secondi che passano; **Ferma** interrompe. Con Claude Code puoi scegliere un modello più veloce (Sonnet o Haiku) in **⋯ → Assistente IA...**.

### Le misure non sono quelle che volevo
Scrivi le misure nella richiesta e correggi a parole: *la larghezza deve essere 45 mm esatti*. La barra in basso mostra sempre le misure reali; i numeri esatti si leggono anche nella scheda **Modello (JSON)**.

### "Il modello non si costruisce"
Corbol3D ha trovato un errore nel modello (per esempio un raggio negativo) e l'ha rimandato all'assistente, che di solito lo corregge da solo. Se dopo 2 tentativi non ci riesce, il messaggio dice dove è l'errore: chiedi all'assistente di semplificare, o premi **Annulla**.

### Facce rosse nella vista
Sono facce rovesciate: un errore del modello. Chiedi all'assistente di sistemarlo, o esporta e lascia che lo slicer lo ripari.

### Serve per forza la stampa con i supporti?
Corbol3D segnala le sporgenze oltre 45°. Spesso basta **girare il pezzo** o aggiungere uno **smusso** al posto di un arrotondamento verso il basso: chiedilo all'assistente (*fallo stampabile senza supporti*).

### Il tempo stimato è diverso da quello dello slicer
La stima senza slicing è indicativa (±25%) e dipende dalla **velocità** scelta in **⋯ → Stampante**. Dopo lo **Stampa** la barra mostra il tempo calcolato da PrusaSlicer.

### La mia stampante non è nell'elenco
Scegli **Altra stampante con Marlin** o **con Klipper** e scrivi le misure del piano. Meglio ancora, se usi PrusaSlicer, indica il tuo **profilo personalizzato (.ini)**. Oppure esporta l'**STL** per il tuo slicer. Vedi [[Stampa e G-code|Stampa-e-G-code]].

### Lo slicer non parte / "PrusaSlicer non ha creato il G-code"
Il messaggio riporta l'errore di PrusaSlicer. Il più comune è *outside of the print volume*: il pezzo non entra nel piano scelto. Se il download era stato interrotto, alla prossima **Stampa** Corbol3D lo ripropone.

### Ho una stampante Bambu Lab o Prusa
Il G-code dei profili Creality non va bene per loro. Per Prusa usa il tuo profilo PrusaSlicer (.ini); per Bambu Lab scegli il tuo modello in **⋯ → Stampante**: **Stampa** apre il pezzo in Bambu Studio con le impostazioni consigliate (vedi [Stampa e G-code](Stampa-e-G-code)).

### Come aggiorno Corbol3D?
Menu **⋯ → Controlla aggiornamenti**, oppure aspetta l'avviso automatico (una volta al giorno). Vedi [[Installazione]].

### Dove finisce il mio lavoro se chiudo senza salvare?
Viene salvato da solo e lo ritrovi alla riapertura. Per tenerlo davvero salvalo come progetto `.c3d` (Ctrl+S).
