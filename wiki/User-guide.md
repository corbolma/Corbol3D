[Italiano](Guida-utente) · **English**

# User guide

![The Corbol3D window](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/finestra.png)

The window has three parts: the **3D view** on the left, the **assistant** on the right and the **bottom bar** with sizes and printing info.

## 3D view
| Action | How |
|---|---|
| Rotate | drag with the **left** button |
| Pan | drag with the **right** button or the pressed wheel (or Shift + left) |
| Zoom | **mouse wheel** |
| Fit the model | **double-click**, or the **Fit** button |
| Preset views | **Perspective**, **Front**, **Top**, **Right** (keys **1**–**4**) |
| Part dimensions | **Dimensions** (key **M**) |
| Grid on the faces, to point at an exact spot | **Grid** (key **G**) |
| Finished object / print layout | **Assembled** (key **A**) |
| Select a part | **click** the part (click outside the model or **Esc** to deselect) |

The **build plate** has a 10 mm grid (stronger lines every 50 mm) and is centred on the origin. The **X** axis is the **red** line, **Y** the **green** one, at the front-left corner. The **front** of the plate is towards −Y.

### Dimensions
The **Dimensions** button (key **M**) shows the part's **dimension lines**, as in a technical drawing: **width** (X, red), **depth** (Y, green) and **height** (Z, blue) in millimetres, with arrows and extension lines. They move by themselves to the edges on the side you are looking at; those pointing towards you (the depth seen from the front, for example) are hidden, and seen from above width and depth go on the top face. The choice is remembered.

![Dimension lines: 82 × 60 × 80 mm](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/quote.png)

The model is orange and **shaded by height**: darker at the bottom, lighter at the top, so text and engravings are visible even from above. **Red** faces are inside out: the model has an error.

**Copy image** copies the view to the clipboard.

### Grid (pointing at an exact spot)
The **Grid** button (key **G**) draws a **chessboard** on the part, like CorbolImg's AI grid: **columns A, B, C…** from left to right and **rows 1, 2, 3…** from top to bottom, always as the face is seen from outside. The grid is on the face **turned most towards you**, with its name: **Front**, **Back**, **Right**, **Left** or **Top**. Turning the part moves it to the face you are looking at; with **Front**, **Top** and **Right** (keys 2–4) you see it straight on. If a part is selected, the grid is on that part.

So you can tell the assistant the exact spot: *"a 5 mm hole in Front B3"*, *"move the vent to Top C2"*, *"text between columns B and D of row 1"*. With the grid on, the assistant gets the size in millimetres of every column and row of every face, and sees the grid in the 4 views too. "In B3" means **at the centre of the cell**, into that face (a hole goes straight into the face), unless you say otherwise.

You choose how the grid is divided by typing in the chat (Corbol3D does it at once, without the assistant):
| Type | Grid |
|---|---|
| *make the grid 10x8* (or *grid 6 by 4*) | 10 columns × 8 rows on every face |
| *grid 5 mm* | square 5 mm cells |
| *grid auto* | cells of a round size (1, 2, 5, 10, 20, 50 mm…), about 10 on the longest side: the starting one |
| *turn on the grid* / *turn off the grid* | like the button |

The chosen grid is remembered.

### Assembled object and animated preview (GIF)
When the object is made of **several parts printed separately** (a robot, a box with its lid…), the bed shows them laid out side by side, as they are printed. The **Assembled** button (key **A**) shows the **finished object** instead: every part in its place, each in a different colour. The dimension lines measure the assembled object. Press **Assembled** (or **A**) again to go back to the print layout.

How the parts go together is given by the **assistant** (for each part: rotation and position in the finished object). If it has not said it yet, Corbol3D asks it by itself the first time you press **Assembled** or **GIF**. The assembled view is only for looking: it does not change the model and is never printed.

The **GIF** button makes an **animated GIF** of the object turning once around itself (48 frames, about 3 seconds, looping forever) and opens it in **CorbolImg** if it is installed (otherwise in the Windows viewer). If the object is made of several parts, the GIF shows it **assembled**. With the arrow next to it:
- **Preview of the assembled object** / **Preview of the parts as printed**;
- **Save the animated GIF…** to choose name and folder;
- **Show assembled in the view (A)**.

### Parts
A **click** on a part in the 3D view **selects** it: it turns **blue** and the rest of the model becomes transparent, so you also see what is inside. The **dimension lines** measure the selected part. Clicking the wall of a hole selects the part that makes the hole (the one that is cut away). A click outside the model, or **Esc**, deselects.

The **Parts** tab (next to *Assistant*) shows the model as a tree: groups, parts with their name and main sizes; in **red with a − sign** the parts that are cut away (holes, pockets, engravings). A click in the list selects the part. The buttons:
| Button | What it does |
|---|---|
| **Ask the assistant** | goes to the chat: the request is about the selected part ("make it taller", "move this hole by 5 mm") |
| **This part only** | hides the rest of the model |
| **Parent group** | selects the group that contains the part |
| **Export STL…** | saves only this part as STL |
| **Hide** / **Show** | hides the part in the view, or brings it back |
| **Show all** | brings all hidden parts back into view |
| **Delete** | removes the part from the model (**Undo** brings it back) |
| **Deselect** | same as Esc |

#### Hiding a part
To work on a part that is behind or inside another one you can **hide** the one in the way: with the **Hide** button, or by typing in the chat *"hide the lid"*, *"hide the box"*, *"hide this"* (the selected part). *"show the lid"* and *"show all"* bring it back.
- If the name you type matches **one part only**, Corbol3D hides it at once; otherwise the request goes to the assistant, which works out from the model which part you mean (for example that "the box" is the part called *body*).
- Hiding is **only for the view**: the part stays in the model, the **STL**, the **3MF**, the **slice** and the time and weight estimate.
- In the list hidden parts are **grey**, marked *(hidden)*; the bottom bar says how many there are.
- If the assistant changes the model, hidden parts stay hidden (it finds them by name); opening a file shows everything.
- Hiding the main part of a difference (the solid one with the holes) hides the whole difference, so the holes do not stay in view as solid parts.

While a part is selected, **Selected part: …** appears at the top of the chat (click it to deselect) and the assistant receives its path in the model, its JSON and its size: words like "this" or "this part" refer to it.

## Bottom bar
- Model **size** (X × Y × Z in mm).
- **Printing**: material, layer, infill, walls, supports, **time** and **grams**. Click it for the details (temperatures, grams per part, orientation, notes), which you can copy. See [[Printing and G-code|Printing-and-G-code]].
- **Volume**, triangle count and how long the assistant and the build took; how many **hidden parts** there are.
- Warnings in red: **outside the build volume**, **below the bed**, **floating above the bed**.

## Toolbar
| Button | Keys | What it does |
|---|---|---|
| **New** | Ctrl+N | new tab, with an empty scene and a new chat |
| **Open...** | Ctrl+O | opens one or more `.c3d` projects or `.json` models, each in its own tab |
| **Save** | Ctrl+S | saves the `.c3d` project (model and print settings) |
| **Save as...** | Ctrl+Shift+S | saves the project under another name or in another folder |
| **Export STL** | Ctrl+E | file for any slicer |
| **Export 3MF** | | 3MF file (in millimetres) |
| **Print** | Ctrl+G | creates the G-code for your printer with PrusaSlicer |
| **Undo / Redo** | Ctrl+Z / Ctrl+Y | goes back to earlier versions of the model (up to 100) |
| **⋯** | | AI assistant, Printer, Language, updates, project page, About |

## Tabs
As in CorbolPad, you can keep several projects open, each in its own **tab** above the 3D view. Each tab has its own model, its own chat with the assistant, its own Undo/Redo and its own camera.
- **+**, **Ctrl+N** or double-click the empty part of the bar: new tab
- **Ctrl+Tab** / **Ctrl+Shift+Tab** (or Ctrl+PgDn / Ctrl+PgUp): next / previous tab
- **×**, middle click or **Ctrl+W**: closes the tab (asks to save if there are changes)
- drag a tab to reorder; right-click for *Close other tabs*, *Close tabs to the right*, *Copy path*, *Open containing folder*
- the **●** instead of the × means unsaved changes, the orange line under the name that the assistant is working or the model is building: meanwhile you can work in another tab, the answer lands in the right one
- opening a file that is already open switches to its tab
- on the right, on the same row as the tabs, is **📎 Attach** (see below)
- the assistant sees the names of all open tabs. If your request names a tab ("use the lid from *Box*") or speaks of the tabs in general ("merge the other tabs"), it also gets their model and can reuse parts of it. It always changes only the model of the tab you are writing in

## The assistant
In the **Assistant** panel: type the request and press **Enter** or **Ask** (Shift+Enter for a new line). Below, as in CorbolPrompt:
- **🎤 Dictate**: Windows voice typing (Win+H)
- **🕘 Recent**: the requests already made (see below)
- **New chat**: forgets the conversation, the model stays
- **Ask**, which becomes **Stop** while the assistant is working

**📎 Attach** is at the top right, on the row of the tabs: one or more photos or sketches (also **Ctrl+V** in the box with a copied image); click the *Attached* line to remove them.

### Recent requests and requests of the design
- **↑** / **↓** in the box (on the first or last line) browse the requests already made, as in CorbolPrompt.
- **🕘 Recent** opens the menu of requests. At the top, **Requests of this design**: the ones written to make the design of the tab, from first to last; **Copy all the requests of this design** copies them to the clipboard, numbered, to make the object again or pass it on. Below, the **Recent requests** of all tabs (the last 25), and **Clear the recent requests**.
- A click on a request puts it back in the box, to edit or send again.
- The requests of the design are saved **in the `.c3d` project**; the recent ones (up to 200) in `requests.txt` in the settings folder, and survive restarts.
- Commands like *grid 10x8* or *hide the lid*, which Corbol3D runs by itself, go into the recent requests but not into the requests of the design.

See [[AI assistant|AI-assistant]].

## Model (JSON)
The **Model (JSON)** tab shows the model as the assistant describes it. You can edit it by hand and press **Apply** (Ctrl+Enter): if it does not build, the error is shown and the view does not change. See [[The JSON model|JSON-model]].

## Files and current work
- The **`.c3d` project** holds the model, its name, the print settings and the **requests** written to make the design (it is a readable JSON file). With the installer's association it opens with a double-click.
- Current work is **saved automatically** and comes back when you reopen Corbol3D, with all its tabs; **New** opens an empty tab. The **●** in the title means unsaved changes.
- The conversation with the assistant is not saved in the project: only your requests are (see *Recent requests and requests of the design*).
