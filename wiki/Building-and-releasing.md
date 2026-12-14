[Italiano](Compilare-e-rilasciare) · **English**

# Building and releasing

No Visual Studio or .NET SDK needed: it uses the C# compiler of .NET Framework 4.x that ships with Windows (`csc.exe`). The code is therefore **C# 5** (no `$"..."`, `?.`, expression-bodied members, `nameof`). The UI is WinForms, the 3D view is WPF (`Viewport3D` inside an `ElementHost`).

## Files
| File | Contents |
|---|---|
| `Corbol3D.cs` | startup, settings, main window, chat, files, Printer window, slicing, language switch |
| `Viewer3D.cs` | 3D view, build plate, camera, 4-view images for the assistant |
| `Model.cs` | from JSON to solid: shapes, text (GDI+), transforms, groups |
| `Csg.cs` | geometry engine: polygons, BSP trees, union/difference/intersection (csg.js style) |
| `Hull.cs` | 3D convex hull |
| `Print.cs` | print settings, materials, printer classes, time and filament estimate |
| `Slicer.cs` | printer profiles, PrusaSlicer download (SHA-256), config, G-code |
| `NetPrint.cs` | sending the G-code over Wi-Fi (stock Creality, Moonraker for Klipper, OctoPrint) |
| `Printers.cs` | several saved printers (printers.N.* in settings.txt), copied into the active printer's keys |
| `PrinterForm.cs` | Printers window: auto-sizing layout panels, no fixed positions |
| `Bambu.cs` | Bambu Lab: 3MF opened in Bambu Studio, settings with Bambu Studio's names |
| `Export.cs` | binary STL and 3MF |
| `Assistant.cs` | assistant instructions, reply parsing, readable JSON |
| `Ai.cs` | AI services: Claude Code, Claude API, OpenAI-compatible; settings and keys (DPAPI) |
| `AiLocal.cs` | local assistant: model catalogue, downloads (SHA-256, resume), llama-server on the PC |
| `Updater.cs` | update check on GitHub |
| `Setup.cs` | the installer, which carries `Corbol3D.exe` as a resource |
| `Version.cs` | version, author and repository, shared by app and installer |
| `Lang.cs` | UI language (`L.T`, `L.F`), shared by app and installer |
| `lang\*.txt` | translations; see [[Languages and translations|Languages-and-translations]] |
| `lang-check.ps1` | regenerates `lang\_template.txt` and checks translations |
| `make-icon.ps1` | generates `corbol3d.ico` and `icon-preview.png` |
| `build.bat` | builds `Corbol3D.exe` |
| `build-installer.bat` | builds app + installer into `dist\Corbol3D-Setup-X.Y.Z.exe` and prints the SHA-256 |
| `bump-version.ps1` | updates the version in `Version.cs` |
| `wiki\*.md`, `docs\` | wiki pages and images |

## Build
```bat
build.bat
build-installer.bat
```
Close Corbol3D before building, otherwise the exe is locked.

Every visible text must be written as `L.T("italiano", "english")` (or `L.F(...)` with `{0}` placeholders); after adding or changing texts, run `lang-check.ps1`.

## New version
```bat
build-installer.bat patch     :: 0.2.0 -> 0.2.1
build-installer.bat minor     :: 0.2.0 -> 0.3.0
build-installer.bat 1.0.0     :: explicit version
```

## Publishing a release
```bat
git commit -am "Corbol3D 0.2.1: ..."
git tag v0.2.1
git push --follow-tags
gh release create v0.2.1 dist\Corbol3D-Setup-0.2.1.exe --title "Corbol3D 0.2.1" --notes-file notes.md
```

The release notes **must** contain the line with the installer hash, printed by `build-installer.bat`, which the update check uses to verify the download:
```
SHA-256: `<lowercase hash>`
```
Without this line, or with a different hash, the in-app update is refused.

## Publishing the wiki
The wiki pages are in the repository's `wiki\` folder (images in `docs\`). On GitHub the wiki is a separate repository: the first time, enable it in *Settings → Features → Wikis* and create any page from the website, then:
```bat
git clone https://github.com/corbolma/Corbol3D.wiki.git ..\Corbol3D.wiki
copy /y wiki\*.md ..\Corbol3D.wiki\
cd ..\Corbol3D.wiki
git add -A && git commit -m "Update the wiki" && git push
```

## Updating PrusaSlicer
`Slicer.cs` downloads a **fixed** PrusaSlicer version (`Url` and `Sha256`). To move to a new one: take from the [release](https://github.com/prusa3d/PrusaSlicer/releases) the Windows zip URL and its SHA-256 (GitHub shows it next to the file), update them in `Slicer.cs`, run a slice for each printer type (Marlin and Klipper) and check the start and end of the G-code.

## Commands
| Command | Effect |
|---|---|
| `Corbol3D.exe` | opens the app with the current work |
| `Corbol3D.exe project.c3d` | opens the project (or a `.json` model) |
| `Corbol3D-Setup-X.Y.Z.exe /silent [/force]` | install or update with no windows |
| `Uninstall.exe /uninstall [/silent]` | uninstall |
