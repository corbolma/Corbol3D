[Italiano](Domande-frequenti) · **English**

# FAQ

### Windows says "Windows protected your PC"
That is SmartScreen: it appears because the installer is **not digitally signed**. Click **More info → Run anyway**. You can check that the file is the original by comparing the SHA-256 hash in the [release](https://github.com/corbolma/Corbol3D/releases) notes:
```powershell
Get-FileHash .\Corbol3D-Setup-X.Y.Z.exe -Algorithm SHA256
```

### "Claude Code is not installed on this PC"
The default service is Claude Code: install it from [claude.com/claude-code](https://claude.com/claude-code) and sign in once from a terminal (`claude`). Or, from the menu **⋯ → AI assistant...**, choose **Claude** with an API key or an **OpenAI-compatible** service.

### "Claude Code closed without answering"
Usually you are not signed in, or the subscription has reached its limit. Open a terminal, type `claude` and check that it answers.

### The assistant says it cannot read a website
By default the assistant does not browse. With **Claude Code** you can allow it: **⋯ → AI assistant...** → **Allow searching and reading websites**. See [[AI assistant|AI-assistant]] for what changes (privacy, timing). With the other services it is not possible.

### How do I tell the assistant the exact spot for a hole?
Turn on the **Grid** (key **G**), look at the right face (**Front**, **Top**, **Right**...) and name the cell: *a 5 mm hole in Front B3*. For finer or coarser cells type *make the grid 10x8* or *grid 5 mm*. See [[User guide|User-guide]].

### A part covers the one I want to work on
Type *hide the lid* (or the part's name), or select it and press **Hide** in the **Parts** tab. It stays in the model and the print; *show all* brings it back.

### Where do I find the requests I wrote for a design?
In **🕘 Recent**, under *Requests of this design*: they are saved in the `.c3d` project. From there you can also copy them all.

### The assistant takes a long time
A request usually takes 15–60 seconds: the assistant writes the whole model. The assistant panel shows the seconds going by; **Stop** cancels. With Claude Code you can choose a faster model (Sonnet or Haiku) in **⋯ → AI assistant...**.

### The sizes are not what I wanted
Write the sizes in the request and correct them in plain words: *the width must be exactly 45 mm*. The bottom bar always shows the real size; exact numbers are also in the **Model (JSON)** tab.

### "The model does not build"
Corbol3D found an error in the model (a negative radius, for example) and sent it back to the assistant, which usually fixes it on its own. If it cannot after 2 attempts, the message says where the error is: ask the assistant to simplify, or press **Undo**.

### Red faces in the view
They are inside-out faces: an error in the model. Ask the assistant to fix it, or export and let the slicer repair it.

### Do I really need supports?
Corbol3D flags overhangs beyond 45°. Often it is enough to **turn the part** or use a **chamfer** instead of a downward fillet: ask the assistant (*make it printable without supports*).

### The estimated time differs from my slicer
The estimate without slicing is approximate (±25%) and depends on the **speed** chosen in **⋯ → Printer**. After **Print** the bar shows the time computed by PrusaSlicer.

### My printer is not in the list
Choose **Other printer with Marlin** or **with Klipper** and enter the bed size. Better still, if you use PrusaSlicer, choose your **custom profile (.ini)**. Or export the **STL** for your own slicer. See [[Printing and G-code|Printing-and-G-code]].

### The slicer fails / "PrusaSlicer did not create the G-code"
The message shows PrusaSlicer's error. The most common is *outside of the print volume*: the part does not fit the chosen bed. If the download was interrupted, Corbol3D offers it again at the next **Print**.

### I have a Bambu Lab or Prusa printer
The G-code of the Creality profiles is not right for them. For Prusa use your PrusaSlicer profile (.ini); for Bambu Lab choose your model in **⋯ → Printer**: **Print** opens the part in Bambu Studio with the recommended settings (see [Printing and G-code](Printing-and-G-code)).

### How do I update Corbol3D?
Menu **⋯ → Check for updates**, or wait for the automatic notice (once a day). See [[Installation]].

### Where does my work go if I close without saving?
It is saved automatically and comes back when you reopen. To keep it for good, save it as a `.c3d` project (Ctrl+S).
