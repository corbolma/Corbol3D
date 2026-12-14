// Più stampanti salvate (⋯ → Stampante): ognuna ha modello, piano, velocità, profilo .ini e invio in rete.
// In settings.txt stanno come printers.N.<chiave>; quella attiva è copiata nelle chiavi di sempre
// (printer.model, bed.w, ... printer.net.key), che il resto di Corbol3D legge senza sapere dell'elenco.
// La chiave API resta cifrata (DPAPI) anche nella copia dell'elenco.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Corbol3D
{
    static class SavedPrinters
    {
        public static readonly string[] Keys =
            { "printer.model", "bed.w", "bed.d", "bed.h", "printer.speed", "printer.ini", "printer.net.kind", "printer.net.host", "printer.net.key" };

        public static int Active { get { return Settings.Get("printers.active", 0); } }

        // L'elenco salvato. La prima volta lo crea dalla stampante configurata con le versioni precedenti.
        public static List<Dictionary<string, string>> Load()
        {
            var list = new List<Dictionary<string, string>>();
            int n = Settings.Get("printers.count", 0);
            for (int i = 0; i < n; i++)
            {
                var d = new Dictionary<string, string> { { "name", Settings.Get(Prefix(i) + "name", "") } };
                foreach (var k in Keys) d[k] = Settings.Get(Prefix(i) + k, "");
                list.Add(d);
            }
            if (list.Count == 0 && (Settings.Get("printer.model", "").Length > 0 || Settings.Get("printer.net.host", "").Length > 0))
                list.Add(FromCurrent());
            return list;
        }

        public static Dictionary<string, string> FromCurrent()
        {
            var d = new Dictionary<string, string> { { "name", "" } };
            foreach (var k in Keys) d[k] = Settings.Get(k, "");
            return d;
        }

        // Scrive l'elenco e rende attiva la stampante active (le sue impostazioni diventano quelle in uso)
        public static void Store(List<Dictionary<string, string>> list, int active)
        {
            Settings.RemovePrefix("printers.");
            Settings.Set("printers.count", list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                string v;
                Settings.Set(Prefix(i) + "name", list[i].TryGetValue("name", out v) ? v : "");
                foreach (var k in Keys) Settings.Set(Prefix(i) + k, list[i].TryGetValue(k, out v) ? v : "");
            }
            if (list.Count > 0) Activate(list, Math.Max(0, Math.Min(active, list.Count - 1)));
        }

        public static void Activate(List<Dictionary<string, string>> list, int i)
        {
            string v;
            foreach (var k in Keys)
            {
                if (list[i].TryGetValue(k, out v) && v.Length > 0) Settings.Set(k, v);
                else Settings.Remove(k);   // vuoto = valore predefinito (es. piano 220 mm)
            }
            Settings.Set("printers.active", i);
        }

        // Nome da mostrare: quello dato dall'utente, altrimenti il modello
        public static string Name(Dictionary<string, string> d, int index)
        {
            string v;
            if (d.TryGetValue("name", out v) && v.Trim().Length > 0) return v.Trim();
            var p = d.TryGetValue("printer.model", out v) ? PrinterPreset.All.FirstOrDefault(x => x.Id == v) : null;
            if (p != null) return p.DisplayName;
            return L.F("Stampante {0}", "Printer {0}", index + 1);
        }

        static string Prefix(int i) { return "printers." + i.ToString(CultureInfo.InvariantCulture) + "."; }
    }
}
