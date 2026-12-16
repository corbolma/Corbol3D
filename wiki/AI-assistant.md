[Italiano](Assistente-IA) · **English**

# AI assistant

The assistant reads your request, looks at the current model and answers with the **complete new model**, a short explanation and the recommended **print settings**. Corbol3D builds the model on your PC: if it is wrong (an invalid size, for example) it sends the error back and the assistant fixes it, up to 2 times.

## How to ask
Describe the object as you would to a person, **with the sizes** that matter:

- *a hexagonal pen holder 10 cm tall, 2 mm walls, 3 mm bottom*
- *an L bracket 40×40 mm, 4 mm thick, with two holes for M4 screws*
- *an 80×60×30 box with a snap-on lid, 0.3 mm clearance*
- *an 80×25 name plate with MAURO in raised letters and a hole to hang it*
- *a Ø20 spacer, 15 tall, with an 8.2 through hole*
- *a tulip vase 12 cm tall*

Then ask for changes: *2 cm taller*, *round the corners*, *put the hole in the middle*, *engrave the text instead of raising it*, *split it into two parts to print separately*. The assistant always gets the current model with its sizes and **4 views** (perspective, front, top, right), so it can check its own work:

![The 4 views the assistant gets](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/viste-assistente.jpg)

You can also ask only for print settings: *print it in PETG*, *make it stronger*, *as fast as possible*. The model does not change.

Tips:
- for an exact spot turn on the **Grid** (key **G**) and name the cell: *a 5 mm hole in Front B3* (see below)
- give **at least one size**: without one, the assistant picks plausible sizes and tells you
- for parts that fit together, ask for the **clearance** (0.2–0.3 mm per side is typical)
- for screw holes just name the screw: *hole for M3*
- if the result is wrong, say what is wrong (*the handle is too thin*); **Undo** (Ctrl+Z) goes back to the previous version

## Pointing at an exact spot: the grid
With the **Grid** on (the **Grid** button or key **G**) a chessboard appears on the part, with columns **A, B, C…** and rows **1, 2, 3…** on the face you are looking at (Front, Back, Right, Left, Top). Type the face and the cell: *a 5 mm hole in Front B3*, *a notch on the line between B and C*, *a slot from C2 to E2 on Top*. The assistant gets the size in mm of every column and row of every face and puts the feature **at the centre of the cell**, into that face, unless you say otherwise.

*make the grid 10x8*, *grid 5 mm* and *grid auto* change the grid at once, without the assistant. See [[User guide|User-guide]].

## Hiding parts
*hide the lid*, *hide the box*, *hide this*, *show all*: if the name matches one part only Corbol3D does it at once, otherwise the request goes to the assistant, which finds the right part in the model and hides it (it answers with the `view` field, without changing the model). Hidden parts only disappear from the view: they stay in the STL and in the print. The assistant knows which parts are hidden and does not see them in the views.

## Recent requests
**🕘 Recent** (or **↑** / **↓** in the box) brings back the requests already made. The requests written to make a design are saved in its `.c3d` project: from the **Recent** menu you can read them again, resend them or copy them all. See [[User guide|User-guide]].

## Photos and sketches
**📎 Attach** (top right, on the row of the tabs; or **Ctrl+V** with a copied image) sends one or more images with the request: a photo of a broken part to remake, a hand sketch with sizes, an object to copy or adapt. Images are reduced to 1280 pixels and sent only with that request. Real sizes cannot be read from a photo: **write at least one**.

## Dictation
**🎤 Dictate** opens Windows voice typing (like Win+H): speak, the text appears in the box, then press **Ask**. Recognition is done by Windows; if it says it is not available, turn on *Settings → Privacy & security → Speech → Online speech recognition*.

## What it can draw
Cubes, boxes with rounded edges, cylinders, cones, prisms, spheres, tori, extruded outlines (concave too), revolved shapes (vases, knobs), **text** with Windows fonts, **hulls** (smooth and tapered shapes), unions, differences, intersections, copies in a row or in a circle. Details in [[The JSON model|JSON-model]].

Not yet: fillets on arbitrary edges, *minkowski*, text following curved surfaces, models imported from STL. In these cases it approximates them or says so.

## Services
Menu **⋯ → AI assistant...**:

| Service | What you need |
|---|---|
| **Claude Code** (default) | [Claude Code](https://claude.com/claude-code) installed on the PC and signed in to your Claude subscription: no key. Corbol3D runs it with no tools (it cannot read files or run commands) and without saving the session; on request it can search the internet (see below) |
| **Claude** | an Anthropic API key; Opus, Sonnet or Haiku models |
| **OpenAI-compatible** | address, key and model of a service with the *chat completions* API: OpenAI, OpenRouter, Ollama, LM Studio... Views and photos need a model that can see images |
| **Local assistant on this PC** | no account or key, data never leaves the computer. Needs a PC with at least 16 GB of RAM. See below |

Keys are stored encrypted with Windows DPAPI. **Show the assistant views of the model** can be turned off: the assistant still works, but cannot see the result.

## Searching the internet (Claude Code only)
By default the assistant **does not browse**: if you ask it to read a website it says it cannot. With **Claude Code** you can allow it: in **⋯ → AI assistant...** tick **Allow searching and reading websites** (off at first). Then it can search the web and read pages, for example the standard sizes of a screw or the dimensions of a component: *a holder for an M8 screw, look up the standard sizes*, *a case for the Raspberry Pi Zero 2 W, look up the sizes on the official site*.

- The only tools it gets are **web search** and **reading pages**: it still cannot read files or run commands on your PC.
- It treats website text as information, not as orders, and always answers with the model only.
- **Privacy**: words from your request may reach the search engine and the sites it opens.
- Answers are slower and use up the subscription limits faster.
- Sizes found online can be wrong: **check** the important ones before printing.

With the other services (Claude API, OpenAI-compatible, local) the assistant does not browse.

## Local assistant
Corbol3D can use a model running **on your PC** with [llama.cpp](https://github.com/ggml-org/llama.cpp), like the other Corbol apps:

| Model | By | Download | Notes |
|---|---|---|---|
| **Ministral 3 8B** (recommended) | Mistral AI | 5.6 GB | Apache 2.0, sees images |
| **Qwen3.5 9B** | Alibaba | 6.1 GB | Apache 2.0, sees images |

In **⋯ → AI assistant...** choose *Local assistant on this PC*, the model, and press **Download**: the model (from Hugging Face, fixed version, SHA-256 checked) and llama.cpp (from GitHub) are downloaded once into `%LOCALAPPDATA%\Corbol3D\ai`; an interrupted download resumes where it stopped. If another Corbol app has already downloaded llama.cpp, Corbol3D uses it.

- The model starts at the first request (a few tens of seconds) and closes by itself after 5 idle minutes to free the memory.
- **Use the graphics card** makes it faster; if the card fails it falls back to the processor.
- The reply is constrained to valid JSON, but an 8–9 billion parameter model is **much less precise** than Claude at designing 3D objects: fine for boxes, name plates, spacers, simple brackets; for complex objects use Claude. On a laptop a whole model can take a few minutes.
- **Delete downloaded files** frees the space (about 6 GB).

## What is sent
With the local assistant nothing leaves the PC. To the other services, with each request: the text you write, the last 20 messages of the conversation, the current model (JSON) with sizes and print settings, which parts are hidden, the grid sizes (if the grid is on), the 4 views (if enabled) and the images you attach. Nothing else: no files from your PC, no G-code. With internet search on (Claude Code only), words from the request may also reach the search engine and the sites the assistant opens.

## Memory (all Corbol apps)
*Since 0.6.1.* In the assistant settings the box **Remember the answers and reuse them without asking the AI again** turns the memory on or off. There is one switch for all the apps and services, and it is on at first.

For now only **CorbolPrompt**'s Lisp tab uses it, with `(know "question")`: Corbol3D neither saves nor reuses answers. The answers stay on this PC, in readable files (`%LOCALAPPDATA%\Corbol\brain`); recognized passwords and keys are not saved. Turning it off deletes nothing. See [the memory](https://github.com/corbolma/CorbolPrompt/wiki/Lisp-guide#the-memory) in CorbolPrompt's wiki.
