// Stampanti Bambu Lab: Corbol3D non crea il G-code (codice di inizio, calibrazioni e protocollo di rete sono di Bambu)
// ma salva il modello in 3MF e lo apre in Bambu Studio, che fa lo slicing con i profili ufficiali e lo manda
// alla stampante (cloud o LAN). Le impostazioni consigliate si mostrano con i nomi delle schede di Bambu Studio.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace Corbol3D
{
    static class Bambu
    {
        public const string DownloadUrl = "https://bambulab.com/download/studio";

        // bambu-studio.exe: quello scelto a mano, quello in Programmi o quello registrato dall'installazione; null se non c'è
        public static string FindExe()
        {
            var cands = new List<string> { Settings.Get("bambu.exe", "") };
            foreach (var pf in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetEnvironmentVariable("ProgramW6432") ?? "" })
                if (pf.Length > 0) cands.Add(Path.Combine(pf, "Bambu Studio", "bambu-studio.exe"));
            cands.AddRange(FromRegistry());
            return cands.FirstOrDefault(p => !string.IsNullOrEmpty(p) && File.Exists(p));
        }

        static IEnumerable<string> FromRegistry()
        {
            var found = new List<string>();
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                try
                {
                    using (var k = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\bambu-studio.exe"))
                        if (k != null) { var v = k.GetValue("") as string; if (v != null) found.Add(v.Trim('"')); }
                    using (var un = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                        if (un != null)
                            foreach (var name in un.GetSubKeyNames())
                                using (var k = un.OpenSubKey(name))
                                {
                                    var dn = k == null ? null : k.GetValue("DisplayName") as string;
                                    if (dn == null || dn.IndexOf("Bambu Studio", StringComparison.OrdinalIgnoreCase) < 0) continue;
                                    var loc = k.GetValue("InstallLocation") as string;
                                    if (!string.IsNullOrEmpty(loc)) found.Add(Path.Combine(loc.Trim('"'), "bambu-studio.exe"));
                                    var icon = k.GetValue("DisplayIcon") as string;
                                    if (!string.IsNullOrEmpty(icon)) found.Add(icon.Split(',')[0].Trim('"'));
                                }
                }
                catch { }
            }
            return found;
        }

        static string Pattern(string p, int infill)
        {
            if (infill >= 100) return L.T("Rettilineo", "Rectilinear");
            switch ((p ?? "").ToLowerInvariant())
            {
                case "grid": return L.T("Griglia", "Grid");
                case "cubic": return L.T("Cubico", "Cubic");
                case "adaptivecubic": case "adaptive cubic": return L.T("Cubico adattivo", "Adaptive Cubic");
                case "lines": case "line": case "rectilinear": return L.T("Rettilineo", "Rectilinear");
                case "honeycomb": return L.T("Nido d'ape", "Honeycomb");
                case "triangles": return L.T("Triangoli", "Triangles");
                case "lightning": return "Lightning";
                case "concentric": return L.T("Concentrico", "Concentric");
                default: return "Gyroid";
            }
        }

        // Le impostazioni consigliate, scheda per scheda come in Bambu Studio
        public static string SettingsText(PrintProfile p, PrintEstimate est, PrinterPreset pr)
        {
            var c = CultureInfo.CurrentCulture;
            var mat = Material.Find(p.Material);
            var sb = new StringBuilder();
            sb.AppendLine(L.F("Bambu Studio, per {0}:", "Bambu Studio, for {0}:", pr.DisplayName.Replace(" (Bambu Studio)", "")));
            sb.AppendLine(L.F("• Filamento: {0} generico (o il tuo {0} Bambu)", "• Filament: Generic {0} (or your Bambu {0})", mat.Name));
            sb.AppendLine(string.Format(c, L.T("• Qualità → Altezza strato: {0:0.##} mm", "• Quality → Layer height: {0:0.##} mm"), p.LayerHeight));
            sb.AppendLine(string.Format(c, L.T("• Resistenza → Pareti: {0} · strati superiori e inferiori: {1}", "• Strength → Wall loops: {0} · top and bottom shell layers: {1}"), p.Walls, p.TopBottomLayers));
            sb.AppendLine(string.Format(c, L.T("• Resistenza → Riempimento: {0}% · motivo {1}", "• Strength → Sparse infill density: {0}% · pattern {1}"), p.Infill, Pattern(p.Pattern, p.Infill)));
            bool sup = est != null ? est.UseSupports : p.Supports == true;
            sb.AppendLine(L.T("• Supporto → Abilita supporto: ", "• Support → Enable support: ") + (sup ? L.T("sì (tree, auto)", "yes (tree, auto)") : L.T("no", "no")));
            sb.AppendLine(L.T("• Altro → Brim: ", "• Others → Brim type: ") + (p.Brim ? L.T("solo esterno", "outer brim only") : L.T("auto", "auto")));
            if (p.Speed == "slow") sb.AppendLine(L.T("• Velocità: profilo «Silenzioso» sulla stampante, o velocità più basse", "• Speed: \"Silent\" mode on the printer, or lower speeds"));
            if (p.Orientation.Length > 0) sb.AppendLine(L.T("• Orientamento: ", "• Orientation: ") + p.Orientation);
            if (p.Notes.Length > 0) sb.AppendLine(L.T("• Note: ", "• Notes: ") + p.Notes);
            return sb.ToString().TrimEnd();
        }
    }
}
