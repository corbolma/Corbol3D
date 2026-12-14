// Distinta del disegno per CorbolCalc: un pezzo per riga con misure, volume, peso, filamento e tempo stimati,
// più le colonne con le formule (peso per quantità, costo dal prezzo al kg, totali), così nel foglio basta
// cambiare il prezzo del filamento o le quantità. CSV con la virgola: numeri col punto, formule con ";".
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace Corbol3D
{
    static class Bom
    {
        public const double DefaultPrice = 20;   // €/kg, si cambia nel foglio

        // parts: i pezzi stampati a parte (null o vuota = il modello è un pezzo solo, whole)
        public static string Csv(string title, Solid whole, List<TopPart> parts, PrintProfile prof, PrinterClass printer)
        {
            var list = new List<KeyValuePair<string, Solid>>();
            if (parts != null && parts.Count > 1)
                foreach (var p in parts) list.Add(new KeyValuePair<string, Solid>(string.IsNullOrWhiteSpace(p.Name) || p.Name.StartsWith("#") ? L.F("Pezzo {0}", "Part {0}", p.Index + 1) : p.Name, p.Solid));
            else if (whole != null && whole.Polygons.Count > 0) list.Add(new KeyValuePair<string, Solid>(string.IsNullOrWhiteSpace(title) ? L.T("Modello", "Model") : title, whole));
            if (list.Count == 0) throw new Exception(L.T("Non c'è un modello da mettere in distinta", "There is no model for the bill of materials"));

            var mat = Material.Find(prof.Material);
            var sb = new StringBuilder();
            Action<object[]> row = cells => sb.Append(string.Join(",", cells.Select(Cell))).Append("\r\n");
            row(new object[] { L.T("Distinta: ", "Bill of materials: ") + (string.IsNullOrWhiteSpace(title) ? L.T("modello", "model") : title) });
            row(new object[] { L.T("Materiale", "Material"), mat.Name, L.T("densità (g/cm³)", "density (g/cm³)"), mat.Density });
            row(new object[] { L.T("Stampa", "Print"), string.Format(CultureInfo.CurrentCulture, L.T("strato {0:0.##} mm, riempimento {1}% {2}, {3} pareti, stampante {4}", "layer {0:0.##} mm, infill {1}% {2}, {3} walls, printer {4}"),
                prof.LayerHeight, prof.Infill, prof.Pattern, prof.Walls, printer.Label.Split('(')[0].Trim()) });
            row(new object[] { L.T("Prezzo filamento (€/kg)", "Filament price (€/kg)"), DefaultPrice });
            row(new object[0]);
            const int first = 7;   // la prima riga dei pezzi nel foglio (1 = intestazione sopra)
            row(new object[] { L.T("Pezzo", "Part"), L.T("Quantità", "Quantity"), "X (mm)", "Y (mm)", "Z (mm)", L.T("Volume (cm³)", "Volume (cm³)"),
                L.T("Peso (g)", "Weight (g)"), L.T("Filamento (m)", "Filament (m)"), L.T("Tempo (min)", "Time (min)"),
                L.T("Peso totale (g)", "Total weight (g)"), L.T("Costo (€)", "Cost (€)"), L.T("Tempo totale (min)", "Total time (min)") });
            int r = first;
            foreach (var kv in list)
            {
                var e = PrintEstimate.Compute(kv.Value, prof, printer);
                var size = kv.Value.Bounds.Size;
                row(new object[] { kv.Key, 1, R(size.X, 1), R(size.Y, 1), R(size.Z, 1), R(e.Volume / 1000, 2), R(e.Grams, 1), R(e.Meters, 2), R(e.Seconds / 60, 0),
                    "=B" + r + "*G" + r, "=ROUND(J" + r + "/1000*$B$4;2)", "=B" + r + "*I" + r });
                r++;
            }
            int last = r - 1;
            row(new object[] { L.T("Totale", "Total"), "=SUM(B" + first + ":B" + last + ")", "", "", "", "", "", "", "",
                "=SUM(J" + first + ":J" + last + ")", "=SUM(K" + first + ":K" + last + ")", "=SUM(L" + first + ":L" + last + ")" });
            row(new object[] { L.T("Tempo totale (ore)", "Total time (hours)"), "=ROUND(L" + r + "/60;1)" });
            row(new object[0]);
            row(new object[] { L.T("Stime di Corbol3D senza slicing: il tempo e i grammi esatti li dà lo slicer.", "Corbol3D estimates without slicing: the slicer gives the exact time and grams.") });
            return sb.ToString();
        }

        static double R(double v, int digits) { return Math.Round(v, digits); }

        static string Cell(object v)
        {
            if (v is double) return ((double)v).ToString("0.######", CultureInfo.InvariantCulture);
            if (v is int) return ((int)v).ToString(CultureInfo.InvariantCulture);
            string s = Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
            return s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }
    }
}
