[Italiano](Installazione) · **English**

# Installation

## Install
1. Download `Corbol3D-Setup-X.Y.Z.exe` from the [Releases](https://github.com/corbolma/Corbol3D/releases/latest) page.
2. Run it. If *Windows protected your PC* appears, see the [[FAQ]].
3. Choose the options and click **Install**:
   - **Open Corbol3D projects (.c3d) with a double-click**
   - **Create a desktop shortcut**
   - **Launch Corbol3D when finished**

![The installer](https://raw.githubusercontent.com/corbolma/Corbol3D/main/docs/installer.png)

Corbol3D is installed **for your user only**, without administrator rights, in `%LOCALAPPDATA%\Programs\Corbol3D`, with a Start menu shortcut and an entry in *Settings → Apps*.

## First launch
1. Menu **⋯** (top right) → **AI assistant...**: choose the service. With [Claude Code](https://claude.com/claude-code) installed and signed in, no key is needed. See [[AI assistant|AI-assistant]].
2. Menu **⋯ → Printer → Set up printers…**: choose your **printer model**. It is used for the bed, the time estimate and the G-code. See [[Printing and G-code|Printing-and-G-code]].
3. Type your first request in the **Assistant** panel and press **Ask**.

## Update
Corbol3D checks **once a day** whether a new version is on GitHub. If there is one:
- a notice appears in the chat and the **⋯** button turns orange;
- the ⋯ menu shows **Update to Corbol3D X.Y.Z...**: Corbol3D downloads the installer, checks that its SHA-256 matches the one published in the release notes and runs it. Settings and current work are kept.

Nothing is downloaded without your confirmation. From the ⋯ menu you can also **Check for updates** by hand or turn off **Check automatically (once a day)**.

You can also download the new installer and run it: it detects the installed version and updates it.

## Uninstall
*Settings → Apps → Installed apps → Corbol3D → Uninstall*.

This removes the program, shortcuts, the `.c3d` file association, settings, **unsaved work** and PrusaSlicer if Corbol3D downloaded it. **The `.c3d` projects, STL and G-code files you saved stay where they are.**

## Silent install (for IT)
```bat
Corbol3D-Setup-X.Y.Z.exe /silent
Corbol3D-Setup-X.Y.Z.exe /silent /force      :: allows going back to an older version
"%LOCALAPPDATA%\Programs\Corbol3D\Uninstall.exe" /uninstall /silent
```
In silent mode the installer keeps the choices of a previous installation (desktop shortcut, `.c3d` files). Exit codes: `0` success, `3` a newer version is installed (without `/force`), `2` error.

## Where files are
| What | Where |
|---|---|
| Program | `%LOCALAPPDATA%\Programs\Corbol3D` |
| Settings and current work | `%APPDATA%\Corbol3D` (`settings.txt`, `autosave.c3d`) |
| PrusaSlicer downloaded by Corbol3D | `%LOCALAPPDATA%\Corbol3D\prusaslicer` |
| API keys | in `settings.txt`, encrypted with Windows DPAPI (only your user on this PC can read them) |
