[Italiano](Stampa-e-G-code) · **English**

# Printing and G-code

## Recommended settings
With every model the assistant picks the settings that suit **that object and its use**:

| Setting | Examples |
|---|---|
| **Material** | PLA (indoor), PETG (outdoor, heat up to ~70 °C), ASA/ABS (sun, cars), TPU (flexible) |
| **Layer height** | 0.12 mm fine detail and small text, 0.16–0.2 standard, 0.24–0.28 big simple parts |
| **Walls** | 2 decorative, 3–4 functional, 5+ under load or screwed |
| **Infill** | 0–10% decorative, 15–20% general, 30–50% mechanical; gyroid, grid, cubic, lightning... |
| **Speed** | slow (detail, tall thin parts, TPU), normal, fast (drafts) |
| **Supports**, **brim** | only where needed |
| **Orientation** and **notes** | how to lay the part, ironing, pauses for magnets, colour change... |

You can change them in plain words: *print it in PETG*, *make it stronger*, *no supports*.

## Time estimate
The bottom bar shows, for example:

`PLA · layer 0.16 mm · 20% gyroid · 3 walls · supports no · ~38 min · 7 g`

Corbol3D computes it **without slicing**: from the surface (walls, top and bottom layers) and the volume (infill) it works out the material, then divides it by the printer speed. It also checks **overhangs beyond 45°**: if there are some, supports are counted and, if the assistant said *no supports*, the details show a warning. It is an estimate (about ±25%): after **Print** it is replaced by the time computed by PrusaSlicer, marked *(PrusaSlicer)*.

Click the bar for the details: nozzle and bed temperatures, grams split into walls, top/bottom, infill and supports, metres of filament, number of layers.

## The printer
Menu **⋯ → Printer → Set up printers…**

**Several printers**: at the top of the window there is the list of saved printers, with **New**, **Rename** and **Delete**. Each has its own model, bed, speed, .ini profile and Wi-Fi sending; without a name, it takes the model's. **OK** saves the list and uses the printer shown. To switch printer quickly just pick it in **⋯ → Printer**: bed, estimate and G-code follow the ticked one.

![The Printer window](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/stampante.png)

- **Printer model**: fills in the bed and speed and provides the start and end code for the G-code.

  | Model | Bed | Firmware |
  |---|---|---|
  | Creality Ender-3 / Pro / V2 / V2 Neo | 220 × 220 × 250 | Marlin, Bowden |
  | Creality Ender-3 S1 / S1 Pro | 220 × 220 × 270 | Marlin, direct drive, bed mesh |
  | Creality Ender-3 V3 SE | 220 × 220 × 250 | Marlin, direct drive, bed mesh |
  | Creality Ender-3 V3 KE | 220 × 220 × 240 | Klipper |
  | Creality K1 / K1C | 220 × 220 × 250 | Klipper |
  | Creality K1 Max | 300 × 300 × 300 | Klipper |
  | Creality CR-10 / V2 | 300 × 300 × 400 | Marlin, Bowden |
  | Alfawise U30 / U30 Pro | 220 × 220 × 250 | Marlin, Bowden |
  | Bambu Lab A1 mini | 180 × 180 × 180 | sliced in Bambu Studio |
  | Bambu Lab A1, P1S / P1P, X1 Carbon / X1E / P2S | 256 × 256 × 256 | sliced in Bambu Studio |
  | Bambu Lab H2D | 325 × 320 × 325 | sliced in Bambu Studio |
  | Other printer with Marlin | your sizes | Marlin |
  | Other printer with Klipper | your sizes | Klipper, `START_PRINT` / `END_PRINT` macros |

- **Speed** (slow, normal, fast): used for the time estimate.
- **Custom PrusaSlicer profile (.ini)**: if you already use PrusaSlicer, export its configuration (*File → Export → Export Config*) and choose it here: the G-code will use your printer exactly as you configured it, with Corbol3D's print settings.

## Print (G-code)
**Print** (Ctrl+G) creates the file to send to the printer:

1. If you have not chosen a printer yet, the **Printer** window opens.
2. Corbol3D uses [PrusaSlicer](https://github.com/prusa3d/PrusaSlicer) (free, open source, works with printers of every brand). If it is installed on the PC it uses that; otherwise, **after asking**, it downloads version 2.9.7 from the official GitHub release (about 102 MB, once only), checks its SHA-256 and puts it in `%LOCALAPPDATA%\Corbol3D\prusaslicer` (about 250 MB).
3. Choose where to save the `.gcode`.
4. In a second or two you get the G-code, with **time, grams and metres of filament** computed by PrusaSlicer. Copy it to the printer's **SD card** or **USB stick**, or, if you set up sending over Wi-Fi, choose **Send and print** or **Send only**.

The part is placed at the centre of the bed. If it does not fit, Corbol3D says so before starting.

### Sending over Wi-Fi
In **⋯ → Printer**, section **Send over Wi-Fi**:

| Type | Printers | What you need |
|---|---|---|
| **Creality, stock firmware** | Creality K1, K1C, K1 Max, Ender-3 V3 KE as they come from the factory | just the IP address (on the printer's screen, *Settings → Network*). Corbol3D sends the file like Creality Print: no root, no API key |
| **Klipper / Moonraker** | Klipper with Mainsail or Fluidd, rooted K1 with Moonraker installed | the IP address; port 7125 is added automatically |
| **OctoPrint** | Marlin printers (Ender-3, CR-10...) connected to a Raspberry Pi running OctoPrint | OctoPrint's address and API key (*OctoPrint → Settings → API*) |

**Test** checks the connection. The API key is stored encrypted (DPAPI) like the assistant's keys. After **Print** Corbol3D asks whether to send the file: **Send and print** uploads it and starts the print right away (check the bed is clear first), **Send only** puts it in the printer's file list. Spaces and accents are removed from the file name. If **Test** with Moonraker finds a Creality with the stock firmware instead, it says so and suggests the right type. Marlin printers without a network (Ender-3, CR-10, Ender-3 V3 SE) cannot be reached directly: use OctoPrint or the SD card.

### What the G-code contains
- **Marlin** (Ender, CR-10): bed and nozzle heating, homing (`G28`), saved bed mesh (`M420 S1`) where there is a probe, purge line on the left edge, then the print; at the end, retraction, nozzle up and bed forward.
- **Klipper** (K1, V3 KE, generic): `START_PRINT EXTRUDER_TEMP=... BED_TEMP=...` and `END_PRINT`, i.e. the printer's own macros, which do heating, homing and levelling as for prints from Creality's slicer.
- Temperatures, fan and retraction according to the **material** and the extruder type.

### The first print
The start and end codes are the standard ones for each model, but every printer is a little different (modified firmware, probes, nozzles). **Stay close for the first print**: check that the nozzle homes, the purge line is on the bed and the first layer sticks. If something is wrong, use the custom PrusaSlicer profile or export the STL for your own slicer.

**Creality K1 / K1C / K1 Max / Ender-3 V3 KE**: the nozzle height is not set by Corbol3D's G-code (the first layer is at 0.2 mm, with no offset) but by the printer's `START_PRINT` macro and its own calibration, as for Creality Print jobs. At the start it is normal for the nozzle to **touch the bed at a few points** (the K1 measures the bed by pressing on it with the nozzle) and to wipe at the back. If instead the nozzle **drags** during the first layer and the filament comes out see-through or not at all, raise the **Z offset** from the printer's screen during the print, in steps of 0.02–0.05 mm, until the lines are flat and stuck; if it happens with every print, run the printer's **auto-levelling** again from its settings.

## Bambu Lab printers
For Bambu Lab printers Corbol3D **does not create the G-code**: the start code (nozzle wipe, levelling, calibrations) and sending to the printer belong to Bambu, and since 2025 outside programs can talk to the printer only in developer mode. So, with a Bambu chosen in **⋯ → Printer**, the **Print** button:

1. saves the model as **3MF**, centred on the plate and resting on it;
2. opens it in **Bambu Studio** (if it is not found, it offers to download it, to locate it or to save the 3MF only);
3. shows the **recommended settings** with the names of Bambu Studio's tabs (Quality, Strength, Support, Others), with a **Copy settings** button.

In Bambu Studio pick printer, plate and filament, set the values, **slice** and press **Print**: sending works through the cloud or the local network as usual. The time in the bottom bar stays a Corbol3D estimate; Bambu Studio gives the exact one.

## Exporting for another slicer
**Export STL** (Ctrl+E) or **Export 3MF** save the model in millimetres for Cura, OrcaSlicer, Bambu Studio, Creality Print, PrusaSlicer... The recommended settings are in the bottom bar details, ready to copy.
