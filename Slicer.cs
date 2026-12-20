// Slicing: Corbol3D crea il G-code con PrusaSlicer (open source, AGPL) in modalità riga di comando,
// usando le impostazioni di stampa consigliate dall'assistente e il profilo della stampante scelta.
// PrusaSlicer non è incluso: se non è già installato sul PC, Corbol3D lo scarica una volta (con conferma)
// dalla release ufficiale su GitHub, ne verifica lo SHA-256 e lo mette in %LOCALAPPDATA%\Corbol3D\prusaslicer.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Corbol3D
{
    // Profilo di una stampante: piano, firmware, codice di inizio/fine, retrazione, velocità
    class PrinterPreset
    {
        public string Id, Name;
        public double W, D, H;
        public string Flavor;              // marlin2 | klipper | bambu (slicing in Bambu Studio)
        public bool IsBambu { get { return Flavor == "bambu"; } }
        public bool DirectDrive;
        public string SpeedClass;          // slow | normal | fast (per la stima in Print.cs)
        public double Perimeter, External, Infill, Travel, FirstLayer;   // mm/s
        public double Accel, MaxFeed;      // mm/s², mm/s
        public bool AutoLevelMesh;         // Marlin con sensore: M420 S1 dopo G28
        public bool Generic;               // misure del piano prese da ⋯ → Stampante

        public string DisplayName
        {
            get
            {
                if (Id == "generic-marlin") return L.T("Altra stampante con Marlin (generica)", "Other printer with Marlin (generic)");
                if (Id == "generic-klipper") return L.T("Altra stampante con Klipper (macro START_PRINT / END_PRINT)", "Other printer with Klipper (START_PRINT / END_PRINT macros)");
                return Name;
            }
        }

        public string StartGcode
        {
            get
            {
                if (Flavor == "klipper")
                    return "; Corbol3D - inizio (macro della stampante)\nSTART_PRINT EXTRUDER_TEMP=[first_layer_temperature] BED_TEMP=[first_layer_bed_temperature]";
                var c = CultureInfo.InvariantCulture;
                double y1 = Math.Min(D - 20, 150);
                return "; Corbol3D - inizio\n" +
                       "M140 S[first_layer_bed_temperature] ; piano\n" +
                       "M104 S150 ; ugello in preriscaldamento\n" +
                       "G28 ; home\n" +
                       (AutoLevelMesh ? "M420 S1 ; usa la mappa del piano salvata\n" : "") +
                       "M190 S[first_layer_bed_temperature]\n" +
                       "M109 S[first_layer_temperature]\n" +
                       "M82 ; estrusione assoluta per la linea di spurgo (poi PrusaSlicer passa a M83)\n" +
                       "G92 E0\n" +
                       "G1 Z2.0 F3000\n" +
                       "G1 X0.1 Y20 Z0.3 F5000 ; linea di spurgo\n" +
                       string.Format(c, "G1 X0.1 Y{0:0} Z0.3 F1500 E15\n", y1) +
                       string.Format(c, "G1 X0.4 Y{0:0} Z0.3 F5000\n", y1) +
                       "G1 X0.4 Y20 Z0.3 F1500 E30\n" +
                       "G92 E0\n" +
                       "G1 Z2.0 F3000";
            }
        }

        public string EndGcode
        {
            get
            {
                if (Flavor == "klipper") return "; Corbol3D - fine (macro della stampante)\nEND_PRINT";
                return "; Corbol3D - fine\n" +
                       "G91\n" +
                       "G1 E-2 F2700\n" +
                       "G1 E-2 Z0.2 F2400\n" +
                       "G1 X5 Y5 F3000\n" +
                       "G1 Z10\n" +
                       "G90\n" +
                       string.Format(CultureInfo.InvariantCulture, "G1 X0 Y{0:0} F3000 ; piano in avanti per staccare il pezzo\n", D - 10) +
                       "M106 S0\n" +
                       "M104 S0\n" +
                       "M140 S0\n" +
                       "M84 X Y E";
            }
        }

        public static readonly PrinterPreset[] All =
        {
            new PrinterPreset { Id = "ender3", Name = "Creality Ender-3 / Pro / V2 / V2 Neo", W = 220, D = 220, H = 250, Flavor = "marlin2", DirectDrive = false, SpeedClass = "slow",
                                Perimeter = 45, External = 25, Infill = 60, Travel = 150, FirstLayer = 20, Accel = 500, MaxFeed = 300 },
            new PrinterPreset { Id = "ender3s1", Name = "Creality Ender-3 S1 / S1 Pro", W = 220, D = 220, H = 270, Flavor = "marlin2", DirectDrive = true, SpeedClass = "slow", AutoLevelMesh = true,
                                Perimeter = 50, External = 30, Infill = 70, Travel = 150, FirstLayer = 20, Accel = 500, MaxFeed = 300 },
            new PrinterPreset { Id = "ender3v3se", Name = "Creality Ender-3 V3 SE", W = 220, D = 220, H = 250, Flavor = "marlin2", DirectDrive = true, SpeedClass = "normal", AutoLevelMesh = true,
                                Perimeter = 120, External = 80, Infill = 150, Travel = 250, FirstLayer = 30, Accel = 2500, MaxFeed = 250 },
            new PrinterPreset { Id = "ender3v3ke", Name = "Creality Ender-3 V3 KE (Klipper)", W = 220, D = 220, H = 240, Flavor = "klipper", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 200, External = 150, Infill = 250, Travel = 400, FirstLayer = 50, Accel = 5000, MaxFeed = 500 },
            new PrinterPreset { Id = "k1", Name = "Creality K1 / K1C (Klipper)", W = 220, D = 220, H = 250, Flavor = "klipper", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 250, External = 200, Infill = 270, Travel = 500, FirstLayer = 50, Accel = 8000, MaxFeed = 600 },
            new PrinterPreset { Id = "k1max", Name = "Creality K1 Max (Klipper)", W = 300, D = 300, H = 300, Flavor = "klipper", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 250, External = 200, Infill = 270, Travel = 500, FirstLayer = 50, Accel = 8000, MaxFeed = 600 },
            new PrinterPreset { Id = "cr10", Name = "Creality CR-10 / V2", W = 300, D = 300, H = 400, Flavor = "marlin2", DirectDrive = false, SpeedClass = "slow",
                                Perimeter = 45, External = 25, Infill = 60, Travel = 150, FirstLayer = 20, Accel = 500, MaxFeed = 300 },
            // Alfawise U30 / U30 Pro: Marlin 1.x originale, bowden, piano a livellamento manuale; niente rete (scheda microSD o USB)
            new PrinterPreset { Id = "alfawise-u30", Name = "Alfawise U30 / U30 Pro", W = 220, D = 220, H = 250, Flavor = "marlin2", DirectDrive = false, SpeedClass = "slow",
                                Perimeter = 40, External = 25, Infill = 50, Travel = 120, FirstLayer = 20, Accel = 500, MaxFeed = 200 },
            // Bambu Lab: niente G-code da Corbol3D (codice di inizio e protocollo sono loro): il 3MF si apre in Bambu Studio (Bambu.cs)
            new PrinterPreset { Id = "bambu-a1mini", Name = "Bambu Lab A1 mini (Bambu Studio)", W = 180, D = 180, H = 180, Flavor = "bambu", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 200, External = 150, Infill = 250, Travel = 500, FirstLayer = 50, Accel = 10000, MaxFeed = 500 },
            new PrinterPreset { Id = "bambu-a1", Name = "Bambu Lab A1 (Bambu Studio)", W = 256, D = 256, H = 256, Flavor = "bambu", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 200, External = 150, Infill = 250, Travel = 500, FirstLayer = 50, Accel = 10000, MaxFeed = 500 },
            new PrinterPreset { Id = "bambu-p1", Name = "Bambu Lab P1S / P1P (Bambu Studio)", W = 256, D = 256, H = 256, Flavor = "bambu", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 200, External = 200, Infill = 270, Travel = 500, FirstLayer = 50, Accel = 10000, MaxFeed = 500 },
            new PrinterPreset { Id = "bambu-x1", Name = "Bambu Lab X1 Carbon / X1E / P2S (Bambu Studio)", W = 256, D = 256, H = 256, Flavor = "bambu", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 200, External = 200, Infill = 270, Travel = 500, FirstLayer = 50, Accel = 10000, MaxFeed = 500 },
            new PrinterPreset { Id = "bambu-h2d", Name = "Bambu Lab H2D (Bambu Studio)", W = 325, D = 320, H = 325, Flavor = "bambu", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 200, External = 200, Infill = 270, Travel = 500, FirstLayer = 50, Accel = 10000, MaxFeed = 500 },
            new PrinterPreset { Id = "generic-marlin", Generic = true, W = 220, D = 220, H = 250, Flavor = "marlin2", DirectDrive = true, SpeedClass = "normal",
                                Perimeter = 60, External = 40, Infill = 80, Travel = 180, FirstLayer = 25, Accel = 1000, MaxFeed = 300 },
            new PrinterPreset { Id = "generic-klipper", Generic = true, W = 220, D = 220, H = 250, Flavor = "klipper", DirectDrive = true, SpeedClass = "fast",
                                Perimeter = 150, External = 100, Infill = 200, Travel = 300, FirstLayer = 40, Accel = 4000, MaxFeed = 500 },
        };

        // La stampante scelta in ⋯ → Stampante, o null se non è ancora stata scelta
        public static PrinterPreset Current
        {
            get
            {
                string id = Settings.Get("printer.model", "");
                var p = All.FirstOrDefault(x => x.Id == id);
                if (p == null) return null;
                if (p.Generic)
                {
                    p.W = Settings.Get("bed.w", 220); p.D = Settings.Get("bed.d", 220); p.H = Settings.Get("bed.h", 250);
                }
                return p;
            }
        }
    }

    class SliceResult
    {
        public string Gcode;               // file creato
        public double Seconds = -1, Grams = -1, Meters = -1;
        public string Error, Log;
        public bool Ok { get { return Error == null; } }
    }

    static class Slicer
    {
        public const string Version = "2.9.7";
        public const string Url = "https://github.com/prusa3d/PrusaSlicer/releases/download/version_2.9.7/PrusaSlicer-2.9.7.zip";
        const string Sha256 = "5d4f395aeb6c344b300e0e1be37a0e1931622b642c3c3085eb19cdae211bc008";
        public const long DownloadBytes = 106602381;
        public const string ProjectUrl = "https://github.com/prusa3d/PrusaSlicer";

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Corbol3D", "prusaslicer"); } }

        // prusa-slicer-console.exe: quello scaricato da Corbol3D o un PrusaSlicer già installato; null se non c'è
        public static string FindExe()
        {
            var cands = new List<string> { Path.Combine(Dir, "prusa-slicer-console.exe") };
            foreach (var pf in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetEnvironmentVariable("ProgramW6432") ?? "" })
                if (pf.Length > 0) cands.Add(Path.Combine(pf, "Prusa3D", "PrusaSlicer", "prusa-slicer-console.exe"));
            return cands.FirstOrDefault(File.Exists);
        }

        // Scarica ed estrae. Bloccante; progress riceve 0..100. Restituisce null o il messaggio d'errore.
        public static string Install(Action<int> progress, CancellationToken cancel)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "Corbol3D-prusaslicer-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".zip");
            try
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
                var req = (HttpWebRequest)WebRequest.Create(Url);
                req.UserAgent = "Corbol3D/" + AppVersion.Text;
                req.Timeout = 30000;
                req.ReadWriteTimeout = 60000;
                using (cancel.Register(delegate { try { req.Abort(); } catch { } }))
                using (var resp = req.GetResponse())
                using (var st = resp.GetResponseStream())
                using (var fs = File.Create(tmp))
                {
                    long total = resp.ContentLength > 0 ? resp.ContentLength : DownloadBytes, done = 0;
                    var buf = new byte[81920];
                    int n, last = -1;
                    while ((n = st.Read(buf, 0, buf.Length)) > 0)
                    {
                        fs.Write(buf, 0, n);
                        done += n;
                        int pct = (int)(done * 100 / total);
                        if (pct != last && progress != null) progress(last = Math.Min(100, pct));
                    }
                }
                return InstallZip(tmp, cancel);
            }
            catch (Exception ex)
            {
                if (cancel.IsCancellationRequested) return L.T("annullato.", "cancelled.");
                return ex.Message;
            }
            finally { try { File.Delete(tmp); } catch { } }
        }

        // Controlla lo SHA-256 dello zip e lo estrae (senza la cartella principale "PrusaSlicer-x.y.z/")
        public static string InstallZip(string zipPath, CancellationToken cancel)
        {
            try
            {
                using (var st = File.OpenRead(zipPath))
                using (var sha = SHA256.Create())
                    if (BitConverter.ToString(sha.ComputeHash(st)).Replace("-", "").ToLowerInvariant() != Sha256)
                        return L.T("il file scaricato non corrisponde a quello pubblicato (SHA-256 diverso).", "the downloaded file does not match the published one (SHA-256 mismatch).");
                string dir = Dir, stage = dir + ".new";
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
                Directory.CreateDirectory(stage);
                string root = Path.GetFullPath(stage) + Path.DirectorySeparatorChar;
                using (var zip = ZipFile.OpenRead(zipPath))
                    foreach (var e in zip.Entries)
                    {
                        cancel.ThrowIfCancellationRequested();
                        string name = e.FullName.Replace('\\', '/');
                        int slash = name.IndexOf('/');
                        if (slash < 0) continue;
                        name = name.Substring(slash + 1);   // toglie "PrusaSlicer-2.9.7/"
                        if (name.Length == 0 || name.Contains("..")) continue;
                        string target = Path.GetFullPath(Path.Combine(stage, name.Replace('/', Path.DirectorySeparatorChar)));
                        if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
                        if (name.EndsWith("/")) { Directory.CreateDirectory(target); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        e.ExtractToFile(target, true);
                    }
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.Move(stage, dir);
                return File.Exists(Path.Combine(dir, "prusa-slicer-console.exe")) ? null : L.T("l'archivio non contiene i file attesi.", "the archive does not contain the expected files.");
            }
            catch (OperationCanceledException) { return L.T("annullato.", "cancelled."); }
            catch (Exception ex) { return ex.Message; }
        }

        static string Fmt(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        static string FillPattern(string p, int infill)
        {
            if (infill >= 100) return "rectilinear";
            switch ((p ?? "").ToLowerInvariant())
            {
                case "grid": return "grid";
                case "cubic": return "cubic";
                case "adaptivecubic": case "adaptive cubic": return "adaptivecubic";
                case "lines": case "line": case "rectilinear": return "rectilinear";
                case "honeycomb": return "honeycomb";
                case "triangles": return "triangles";
                case "lightning": return "lightning";
                case "concentric": return "concentric";
                default: return "gyroid";
            }
        }

        static string FilamentType(string m)
        {
            switch (m)
            {
                case "TPU": return "FLEX";
                case "NYLON": return "PA";
                default: return m;   // PLA, PETG, ABS, ASA, PC
            }
        }

        // Configurazione di PrusaSlicer (formato .ini). printer = false quando il profilo stampante
        // arriva da un file .ini dell'utente: allora si scrivono solo le impostazioni di stampa.
        public static string Config(PrintProfile p, PrintEstimate est, PrinterPreset pr, bool printer)
        {
            var mat = Material.Find(p.Material);
            double mod = (p.Speed == "slow" ? 0.7 : p.Speed == "fast" ? 1.25 : 1.0) * mat.SpeedFactor;
            var c = new List<KeyValuePair<string, string>>();
            Action<string, string> set = (k, v) => c.Add(new KeyValuePair<string, string>(k, v));

            if (printer)
            {
                set("gcode_flavor", pr.Flavor);
                set("bed_shape", string.Format(CultureInfo.InvariantCulture, "0x0,{0}x0,{0}x{1},0x{1}", Fmt(pr.W), Fmt(pr.D)));
                set("max_print_height", Fmt(pr.H));
                set("nozzle_diameter", Fmt(PrintProfile.Nozzle));
                set("start_gcode", pr.StartGcode);
                set("end_gcode", pr.EndGcode);
                set("autoemit_temperature_commands", "0");   // le temperature le gestisce il codice di inizio
                set("retract_length", Fmt(mat.Name == "TPU" ? (pr.DirectDrive ? 0.5 : 2) : pr.DirectDrive ? 0.8 : 5));
                set("retract_speed", pr.DirectDrive ? "40" : "45");
                set("retract_lift", "0.2");
                set("use_relative_e_distances", "1");
                set("layer_gcode", "G92 E0");   // con l'estrusione relativa PrusaSlicer vuole l'azzeramento a ogni strato
                set("machine_limits_usage", "time_estimate_only");
                set("machine_max_acceleration_extruding", Fmt(pr.Accel));
                set("machine_max_acceleration_x", Fmt(pr.Accel));
                set("machine_max_acceleration_y", Fmt(pr.Accel));
                set("machine_max_acceleration_retracting", "1000");
                set("machine_max_feedrate_x", Fmt(pr.MaxFeed));
                set("machine_max_feedrate_y", Fmt(pr.MaxFeed));
                set("perimeter_speed", Fmt(Math.Round(pr.Perimeter * mod)));
                set("external_perimeter_speed", Fmt(Math.Round(pr.External * mod)));
                set("small_perimeter_speed", Fmt(Math.Round(pr.External * mod)));
                set("infill_speed", Fmt(Math.Round(pr.Infill * mod)));
                set("solid_infill_speed", Fmt(Math.Round(pr.Infill * mod * 0.8)));
                set("top_solid_infill_speed", Fmt(Math.Round(pr.External * mod)));
                set("support_material_speed", Fmt(Math.Round(pr.Infill * mod * 0.8)));
                set("bridge_speed", Fmt(Math.Round(Math.Min(pr.External, 40) * mod)));
                set("gap_fill_speed", Fmt(Math.Round(pr.External * mod)));
                set("travel_speed", Fmt(pr.Travel));
                set("first_layer_speed", Fmt(pr.FirstLayer));
            }

            set("filament_diameter", "1.75");
            set("filament_density", Fmt(mat.Density));   // senza, PrusaSlicer scrive 0 g
            set("filament_type", FilamentType(mat.Name));
            set("temperature", mat.Nozzle.ToString(CultureInfo.InvariantCulture));
            set("first_layer_temperature", (mat.Nozzle + 5).ToString(CultureInfo.InvariantCulture));
            set("bed_temperature", mat.Bed.ToString(CultureInfo.InvariantCulture));
            set("first_layer_bed_temperature", mat.Bed.ToString(CultureInfo.InvariantCulture));
            // ventola: piena per PLA, ridotta per PETG e TPU, quasi spenta per ABS/ASA/PC
            int fanMin = 100, fanMax = 100;
            if (mat.Name == "PETG") { fanMin = 30; fanMax = 50; }
            else if (mat.Name == "TPU") { fanMin = 50; fanMax = 100; }
            else if (mat.Name == "ABS" || mat.Name == "ASA" || mat.Name == "PC" || mat.Name == "NYLON") { fanMin = 0; fanMax = 15; }
            set("cooling", "1");
            set("min_fan_speed", fanMin.ToString(CultureInfo.InvariantCulture));
            set("max_fan_speed", fanMax.ToString(CultureInfo.InvariantCulture));
            set("disable_fan_first_layers", fanMax <= 15 ? "3" : "1");

            set("layer_height", Fmt(p.LayerHeight));
            set("first_layer_height", Fmt(Math.Max(0.2, p.LayerHeight)));
            set("perimeters", p.Walls.ToString(CultureInfo.InvariantCulture));
            set("top_solid_layers", p.TopBottomLayers.ToString(CultureInfo.InvariantCulture));
            set("bottom_solid_layers", p.TopBottomLayers.ToString(CultureInfo.InvariantCulture));
            set("fill_density", p.Infill.ToString(CultureInfo.InvariantCulture) + "%");
            set("fill_pattern", FillPattern(p.Pattern, p.Infill));
            set("support_material", est != null && est.UseSupports ? "1" : "0");
            set("support_material_auto", "1");
            set("brim_width", p.Brim ? "5" : "0");
            set("skirts", p.Brim ? "0" : "1");
            set("binary_gcode", "0");

            var sb = new StringBuilder("# Corbol3D " + AppVersion.Text + " - impostazioni per PrusaSlicer\n");
            foreach (var kv in c) sb.Append(kv.Key).Append(" = ").Append(kv.Value.Replace("\r", "").Replace("\n", "\\n")).Append('\n');
            return sb.ToString();
        }

        // Crea il G-code. Bloccante: da chiamare in un thread in background.
        public static SliceResult Slice(string exe, Solid solid, PrintProfile p, PrintEstimate est, PrinterPreset pr, string userIni, string output, CancellationToken cancel)
        {
            var res = new SliceResult();
            string dir = Path.Combine(Path.GetTempPath(), "Corbol3D-slice-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Process proc = null;
            try
            {
                Directory.CreateDirectory(dir);
                string stl = Path.Combine(dir, "model.stl"), ini = Path.Combine(dir, "corbol3d.ini"), tmpOut = Path.Combine(dir, "model.gcode");
                Export.Stl(solid, stl, "model");
                bool custom = !string.IsNullOrEmpty(userIni) && File.Exists(userIni);
                File.WriteAllText(ini, Config(p, est, pr, !custom), new UTF8Encoding(false));

                var args = new StringBuilder("--export-gcode");
                if (custom) args.Append(" --load \"").Append(userIni).Append('"');
                args.Append(" --load \"").Append(ini).Append('"');
                // il modello di Corbol3D è centrato sull'origine: va al centro del piano
                args.AppendFormat(CultureInfo.InvariantCulture, " --center {0},{1}", Fmt(pr.W / 2), Fmt(pr.D / 2));
                args.Append(" --output \"").Append(tmpOut).Append("\" \"").Append(stl).Append('"');

                var psi = new ProcessStartInfo(exe, args.ToString())
                {
                    UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                };
                var log = new StringBuilder();
                proc = Process.Start(psi);
                var pp = proc;
                proc.OutputDataReceived += (s, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                proc.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                using (cancel.Register(delegate { try { if (!pp.HasExited) pp.Kill(); } catch { } }))
                    proc.WaitForExit();
                if (cancel.IsCancellationRequested) { res.Error = L.T("annullato.", "cancelled."); return res; }
                lock (log) res.Log = log.ToString();

                if (proc.ExitCode != 0 || !File.Exists(tmpOut))
                {
                    var lines = res.Log.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                    var errs = lines.Where(l => l.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("outside", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                    res.Error = L.F("PrusaSlicer non ha creato il G-code (codice {0}).", "PrusaSlicer did not create the G-code (code {0}).", proc.ExitCode) +
                                "\n" + string.Join("\n", (errs.Count > 0 ? errs : lines).Skip(Math.Max(0, (errs.Count > 0 ? errs : lines).Count - 6)));
                    return res;
                }

                ReadStats(tmpOut, res);
                if (File.Exists(output)) File.Delete(output);
                File.Move(tmpOut, output);
                res.Gcode = output;
                return res;
            }
            catch (Exception ex)
            {
                res.Error = cancel.IsCancellationRequested ? L.T("annullato.", "cancelled.") : ex.Message;
                return res;
            }
            finally
            {
                try { if (proc != null && !proc.HasExited) proc.Kill(); } catch { }
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        // Tempo e filamento dai commenti che PrusaSlicer scrive in fondo al G-code
        static void ReadStats(string gcode, SliceResult r)
        {
            // i commenti sono negli ultimi KB del file
            string tail;
            using (var fs = File.OpenRead(gcode))
            {
                long len = fs.Length, start = Math.Max(0, len - 64 * 1024);
                fs.Seek(start, SeekOrigin.Begin);
                using (var sr = new StreamReader(fs, Encoding.UTF8)) tail = sr.ReadToEnd();
            }
            var m = Regex.Match(tail, @"estimated printing time \(normal mode\)\s*=\s*([^\r\n]+)");
            if (m.Success) r.Seconds = ParseDuration(m.Groups[1].Value);
            m = Regex.Match(tail, @"filament used \[g\]\s*=\s*([0-9.]+)");
            if (m.Success) r.Grams = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            m = Regex.Match(tail, @"filament used \[mm\]\s*=\s*([0-9.]+)");
            if (m.Success) r.Meters = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 1000;
        }

        // "1d 2h 3m 4s" -> secondi
        public static double ParseDuration(string s)
        {
            double t = 0;
            foreach (Match m in Regex.Matches(s, @"(\d+)\s*([dhms])"))
            {
                double v = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                switch (m.Groups[2].Value)
                {
                    case "d": t += v * 86400; break;
                    case "h": t += v * 3600; break;
                    case "m": t += v * 60; break;
                    default: t += v; break;
                }
            }
            return t;
        }
    }
}
