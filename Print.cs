// Impostazioni di stampa consigliate e stima del tempo e del filamento, senza fare lo slicing.
// L'assistente sceglie le impostazioni adatte all'oggetto (materiale, strato, pareti, riempimento...);
// Corbol3D stima dalla geometria quanto materiale va in pareti, strati sopra/sotto, riempimento e supporti
// e lo divide per la portata della stampante. È una stima indicativa (±25% circa): il valore esatto lo dà lo slicer.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Corbol3D
{
    class PrintProfile
    {
        public string Material = "PLA";
        public double LayerHeight = 0.2;
        public int Walls = 2;
        public int Infill = 15;                 // %
        public string Pattern = "gyroid";
        public string Speed = "normal";         // slow | normal | fast
        public bool? Supports;                  // null = decide Corbol3D guardando le sporgenze
        public bool Brim;
        public string Orientation = "", Notes = "";
        public bool FromAi;

        public const double Nozzle = 0.4, LineWidth = 0.45;

        public static PrintProfile From(object o)
        {
            var p = new PrintProfile();
            var d = o as IDictionary<string, object>;
            if (d == null) return p;
            p.FromAi = true;
            p.Material = (Str(d, "material") ?? p.Material).Trim().ToUpperInvariant();
            p.LayerHeight = Clamp(Num(d, "layer_height", p.LayerHeight), 0.05, 0.4);
            p.Walls = (int)Clamp(Math.Round(Num(d, "walls", p.Walls)), 1, 10);
            p.Infill = (int)Clamp(Math.Round(Num(d, "infill", p.Infill)), 0, 100);
            p.Pattern = Str(d, "infill_pattern") ?? p.Pattern;
            p.Speed = (Str(d, "speed") ?? p.Speed).ToLowerInvariant();
            object v;
            if (d.TryGetValue("supports", out v) && v is bool) p.Supports = (bool)v;
            p.Brim = d.TryGetValue("brim", out v) && v is bool && (bool)v;
            p.Orientation = Str(d, "orientation") ?? "";
            p.Notes = Str(d, "notes") ?? "";
            return p;
        }

        static string Str(IDictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : null;
        }

        static double Num(IDictionary<string, object> d, string k, double def)
        {
            object v;
            if (!d.TryGetValue(k, out v) || v == null) return def;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return def; }
        }

        static double Clamp(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }

        public int TopBottomLayers { get { return Math.Max(3, (int)Math.Ceiling(0.8 / LayerHeight - 1e-9)); } }
    }

    class Material
    {
        public string Name;
        public double Density;      // g/cm³
        public int Nozzle, Bed;     // °C
        public double SpeedFactor;  // rispetto al PLA

        static readonly Material[] all =
        {
            new Material { Name = "PLA", Density = 1.24, Nozzle = 210, Bed = 60, SpeedFactor = 1.0 },
            new Material { Name = "PETG", Density = 1.27, Nozzle = 240, Bed = 80, SpeedFactor = 0.8 },
            new Material { Name = "ABS", Density = 1.04, Nozzle = 250, Bed = 100, SpeedFactor = 0.9 },
            new Material { Name = "ASA", Density = 1.07, Nozzle = 255, Bed = 100, SpeedFactor = 0.9 },
            new Material { Name = "TPU", Density = 1.21, Nozzle = 225, Bed = 50, SpeedFactor = 0.4 },
            new Material { Name = "PC", Density = 1.20, Nozzle = 270, Bed = 110, SpeedFactor = 0.8 },
            new Material { Name = "NYLON", Density = 1.14, Nozzle = 255, Bed = 80, SpeedFactor = 0.8 },
        };

        public static Material Find(string name)
        {
            name = (name ?? "").ToUpperInvariant();
            return all.FirstOrDefault(m => name.StartsWith(m.Name)) ?? all[0];
        }
    }

    // Classe di stampante (si sceglie in ⋯ → Stampante)
    class PrinterClass
    {
        public string Id;
        public double Outer, Inner, Infill, Top, Support;   // mm/s
        public double MaxFlow;                               // mm³/s
        public double LayerOverhead;                         // s per strato (cambio strato, retrazioni)
        public double TravelFactor;                          // spostamenti e accelerazioni

        public static readonly PrinterClass[] All =
        {
            new PrinterClass { Id = "slow", Outer = 25, Inner = 40, Infill = 50, Top = 30, Support = 45, MaxFlow = 8, LayerOverhead = 3, TravelFactor = 1.35 },
            new PrinterClass { Id = "normal", Outer = 30, Inner = 50, Infill = 80, Top = 40, Support = 60, MaxFlow = 12, LayerOverhead = 2.5, TravelFactor = 1.3 },
            new PrinterClass { Id = "fast", Outer = 120, Inner = 200, Infill = 250, Top = 120, Support = 180, MaxFlow = 22, LayerOverhead = 1.5, TravelFactor = 1.4 },
        };

        public static PrinterClass Find(string id) { return All.FirstOrDefault(p => p.Id == id) ?? All[1]; }

        public string Label
        {
            get
            {
                if (Id == "slow") return L.T("Lenta (es. Ender-3, Ender-3 S1, CR-10)", "Slow (e.g. Ender-3, Ender-3 S1, CR-10)");
                if (Id == "fast") return L.T("Veloce (es. Creality K1, Ender-3 V3 KE, Bambu Lab, Prusa MK4)", "Fast (e.g. Creality K1, Ender-3 V3 KE, Bambu Lab, Prusa MK4)");
                return L.T("Normale (es. Ender-3 V3 SE, Prusa MK3S)", "Normal (e.g. Ender-3 V3 SE, Prusa MK3S)");
            }
        }
    }

    class PrintEstimate
    {
        public PrintProfile Profile;
        public PrinterClass Printer;
        public Material Mat;
        public double Volume, WallVol, SkinVol, InfillVol, SupportVol, OverhangArea;
        public double Seconds, Grams, Meters;
        public int Layers, Triangles;
        public bool OverhangsDetected;
        public SliceResult Exact;   // risultato di PrusaSlicer per questo stesso modello, o null
        public bool UseSupports { get { return Profile.Supports ?? OverhangsDetected; } }

        public static PrintEstimate Compute(Solid s, PrintProfile p, PrinterClass printer)
        {
            var e = new PrintEstimate { Profile = p, Printer = printer, Mat = Material.Find(p.Material) };
            var tris = s.Triangles();
            e.Triangles = tris.Count;
            if (tris.Count == 0) return e;

            double zMin = double.MaxValue, zMax = double.MinValue;
            foreach (var t in tris) foreach (var v in t) { zMin = Math.Min(zMin, v.Z); zMax = Math.Max(zMax, v.Z); }

            // dalla superficie: parte laterale (diventa pareti), parti orizzontali (strati sopra/sotto), sporgenze
            double vol = 0, lateral = 0, up = 0, down = 0, overhang = 0, supportCol = 0;
            foreach (var t in tris)
            {
                var c = (t[1] - t[0]).Cross(t[2] - t[0]);
                vol += t[0].Dot(t[1].Cross(t[2]));
                double area = c.Length / 2;
                if (area <= 0) continue;
                double nz = c.Z / c.Length;
                lateral += area * Math.Sqrt(Math.Max(0, 1 - nz * nz));
                if (nz > 0) up += area * nz; else down += area * -nz;
                double lowZ = Math.Min(t[0].Z, Math.Min(t[1].Z, t[2].Z));
                // rivolta verso il basso più di 45° e non appoggiata sul piano: serve un supporto
                if (nz < -0.7072 && lowZ > zMin + 0.3)
                {
                    overhang += area * -nz;
                    supportCol += area * -nz * ((t[0].Z + t[1].Z + t[2].Z) / 3 - zMin);
                }
            }
            e.Volume = Math.Abs(vol) / 6;
            e.OverhangArea = overhang;
            e.OverhangsDetected = overhang > 30;   // qualche mm² si stampa a ponte senza problemi
            e.Layers = (int)Math.Ceiling((zMax - zMin) / p.LayerHeight - 1e-9);

            double lw = PrintProfile.LineWidth;
            double wall = lateral * p.Walls * lw;
            double skinT = p.TopBottomLayers * p.LayerHeight;
            double skinUp = up * skinT, skinDown = down * skinT;
            double shell = wall + skinUp + skinDown;
            if (shell > e.Volume)   // pezzo sottile: viene tutto pieno
            {
                double k = e.Volume / shell;
                wall *= k; skinUp *= k; skinDown *= k;
                shell = e.Volume;
            }
            e.WallVol = wall;
            e.SkinVol = skinUp + skinDown;
            e.InfillVol = (e.Volume - shell) * p.Infill / 100.0;
            e.SupportVol = e.UseSupports ? supportCol * 0.15 : 0;

            // tempo = volume / portata, con la portata limitata da quella massima dell'ugello
            double mod = (p.Speed == "slow" ? 0.7 : p.Speed == "fast" ? 1.25 : 1.0) * e.Mat.SpeedFactor;
            Func<double, double> flow = v => Math.Min(lw * p.LayerHeight * v * mod, printer.MaxFlow);
            double outer = wall / p.Walls, inner = wall - outer;
            double t0 = outer / flow(printer.Outer) + inner / flow(printer.Inner)
                      + skinUp / flow(printer.Top) + skinDown / flow(printer.Inner)
                      + e.InfillVol / flow(printer.Infill) + e.SupportVol / flow(printer.Support);
            e.Seconds = t0 * printer.TravelFactor + e.Layers * printer.LayerOverhead + 60;   // + primo strato più lento

            double extruded = e.WallVol + e.SkinVol + e.InfillVol + e.SupportVol;   // il brim è trascurabile
            e.Grams = extruded / 1000 * e.Mat.Density;
            e.Meters = extruded / (Math.PI * 0.875 * 0.875) / 1000;
            return e;
        }

        public static string Duration(double s)
        {
            int min = (int)Math.Round(s / 60);
            if (min < 1) return "< 1 min";
            if (min < 60) return min + " min";
            return (min / 60) + " h " + (min % 60).ToString("00") + " min";
        }

        // Sintesi per la barra in basso
        public string Short()
        {
            var p = Profile;
            bool exact = Exact != null && Exact.Seconds >= 0;
            string time = exact ? Duration(Exact.Seconds) + " (PrusaSlicer)" : "~" + Duration(Seconds);
            double grams = exact && Exact.Grams >= 0 ? Exact.Grams : Grams;
            return string.Format(CultureInfo.CurrentCulture, "{0} · {1} {2:0.##} mm · {3}% {4} · {5} {6} · {7} {8} · {9} · {10:0} g",
                Mat.Name, L.T("strato", "layer"), p.LayerHeight, p.Infill, p.Pattern, p.Walls, L.T("pareti", "walls"),
                L.T("supporti", "supports"), UseSupports ? L.T("sì", "yes") : L.T("no", "no"), time, grams);
        }

        // Dettaglio (clic sulla barra)
        public string Details()
        {
            var p = Profile;
            var c = CultureInfo.CurrentCulture;
            double mod = p.Speed == "slow" ? 0.7 : p.Speed == "fast" ? 1.25 : 1.0;
            var sb = new StringBuilder();
            sb.AppendLine(p.FromAi ? L.T("Impostazioni consigliate dall'assistente per questo oggetto:", "Settings recommended by the assistant for this object:")
                                   : L.T("Impostazioni standard (chiedi all'assistente quelle adatte all'oggetto):", "Standard settings (ask the assistant for ones suited to the object):"));
            sb.AppendLine();
            sb.AppendLine(string.Format(c, L.T("Materiale: {0} (ugello {1} °C, piano {2} °C)", "Material: {0} (nozzle {1} °C, bed {2} °C)"), Mat.Name, Mat.Nozzle, Mat.Bed));
            sb.AppendLine(string.Format(c, L.T("Altezza strato: {0:0.##} mm (ugello {1} mm)", "Layer height: {0:0.##} mm (nozzle {1} mm)"), p.LayerHeight, PrintProfile.Nozzle));
            sb.AppendLine(string.Format(c, L.T("Pareti: {0} · strati sopra e sotto: {1}", "Walls: {0} · top and bottom layers: {1}"), p.Walls, p.TopBottomLayers));
            sb.AppendLine(string.Format(c, L.T("Riempimento: {0}% {1}", "Infill: {0}% {1}"), p.Infill, p.Pattern));
            string speedName = p.Speed == "slow" ? L.T("lenta", "slow") : p.Speed == "fast" ? L.T("veloce", "fast") : L.T("normale", "normal");
            sb.AppendLine(string.Format(c, L.T("Velocità: {0} (parete esterna ~{1:0} mm/s, riempimento ~{2:0} mm/s)", "Speed: {0} (outer wall ~{1:0} mm/s, infill ~{2:0} mm/s)"),
                speedName, Printer.Outer * mod * Mat.SpeedFactor, Printer.Infill * mod * Mat.SpeedFactor));
            string sup;
            if (OverhangsDetected)
                sup = string.Format(c, L.T("sporgenze oltre 45°: {0:0} mm²", "overhangs beyond 45°: {0:0} mm²"), OverhangArea);
            else sup = L.T("nessuna sporgenza oltre 45°", "no overhangs beyond 45°");
            sb.AppendLine(L.T("Supporti: ", "Supports: ") + (UseSupports ? L.T("sì", "yes") : L.T("no", "no")) + " (" + sup + ")");
            if (p.Supports == false && OverhangsDetected)
                sb.AppendLine(L.T("   ⚠ l'assistente dice senza supporti, ma ci sono sporgenze: controlla nello slicer", "   ⚠ the assistant says no supports, but there are overhangs: check in the slicer"));
            sb.AppendLine(L.T("Brim: ", "Brim: ") + (p.Brim ? L.T("sì", "yes") : L.T("no", "no")));
            if (p.Orientation.Length > 0) sb.AppendLine(L.T("Orientamento: ", "Orientation: ") + p.Orientation);
            if (p.Notes.Length > 0) sb.AppendLine(L.T("Note: ", "Notes: ") + p.Notes);
            sb.AppendLine();
            sb.AppendLine(string.Format(c, L.T("Stima: ~{0} · {1:0} g · {2:0.0} m di filamento · {3} strati", "Estimate: ~{0} · {1:0} g · {2:0.0} m of filament · {3} layers"),
                Duration(Seconds), Grams, Meters, Layers));
            if (Exact != null && Exact.Seconds >= 0)
                sb.AppendLine(string.Format(c, L.T("PrusaSlicer (G-code creato): {0} · {1:0} g · {2:0.0} m di filamento", "PrusaSlicer (G-code created): {0} · {1:0} g · {2:0.0} m of filament"),
                    Duration(Exact.Seconds), Exact.Grams, Exact.Meters) + (Exact.Gcode != null ? "\n   " + Exact.Gcode : ""));
            double k = Mat.Density / 1000;
            sb.AppendLine(string.Format(c, L.T("   pareti {0:0} g · sopra/sotto {1:0} g · riempimento {2:0} g · supporti {3:0} g", "   walls {0:0} g · top/bottom {1:0} g · infill {2:0} g · supports {3:0} g"),
                WallVol * k, SkinVol * k, InfillVol * k, SupportVol * k));
            sb.AppendLine();
            sb.AppendLine(L.T("Stampante: ", "Printer: ") + Printer.Label + L.T(" (si cambia dal menu in alto a destra → Stampante).", " (change it from the menu at the top right → Printer)."));
            sb.Append(L.T("È una stima indicativa: il tempo esatto lo calcola lo slicer.", "This is a rough estimate: the slicer computes the exact time."));
            return sb.ToString();
        }
    }
}
