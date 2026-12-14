// Pezzi del modello: ogni nodo dell'albero JSON si indica con il percorso degli indici dei "children"
// (es. [0, 2] = terzo figlio del primo figlio; [] = tutto il modello). Serve per evidenziare un pezzo nella
// vista 3D, capire quale pezzo è stato cliccato, esportarlo da solo e dire all'assistente su cosa lavorare.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace Corbol3D
{
    // Una primitiva già messa al suo posto nel modello (con tutte le copie delle serie)
    class PartLeaf
    {
        public int[] Path;
        public Solid Solid;
        public Box3 Box;
        public double Size;   // diagonale del riquadro: a parità di distanza vince il pezzo più piccolo
    }

    // Un pezzo stampato a parte: figlio diretto del modello (unione), così com'è sul piano
    class TopPart
    {
        public string Name;
        public int Index;
        public Solid Solid;
        public Box3 Box;
    }

    static partial class ModelBuilder
    {
        // Più pezzi da stampare separatamente? (un'unione con almeno due figli)
        public static bool IsMultiPart(object root)
        {
            var t = TypeName(root);
            return (t == "union" || t == "group") && ChildrenOf(root).Count >= 2;
        }

        // I pezzi stampati separatamente (figli diretti dell'unione principale), al loro posto sul piano
        public static List<TopPart> BuildTopParts(object root, CancellationToken cancel)
        {
            return OnBigStack(() =>
            {
                var res = new List<TopPart>();
                var d = Dict(root);
                if (d == null) return res;
                var ctx0 = new Ctx { Fn = 0, Path = "model", Cancel = cancel };
                string type;
                var c = Enter(d, ctx0, out type);
                var kids = Children(d, c);
                if (!IsMultiPart(root)) return res;
                var worlds = Placements(d, type, c);
                for (int i = 0; i < kids.Count; i++)
                {
                    var kc = new Ctx { Fn = c.Fn, Path = c.Path + "[" + i + "]", Cancel = cancel };
                    Solid s;
                    try { s = Place(Node(kids[i], kc), worlds, int.MaxValue); }
                    catch (ModelException) { continue; }
                    if (s.Polygons.Count == 0) continue;
                    var kd = Dict(kids[i]);
                    string name = kd != null && Has(kd, "name") ? Convert.ToString(kd["name"], CultureInfo.InvariantCulture) : "#" + (i + 1);
                    res.Add(new TopPart { Name = name, Index = i, Solid = s, Box = s.Bounds });
                }
                return res;
            });
        }

        // Gruppi i cui figli formano la superficie del risultato (hull no: la sua pelle è nuova)
        static readonly HashSet<string> SurfaceGroups = new HashSet<string>
        {
            "union", "group", "difference", "intersection", "linear_array", "polar_array", "translate", "rotate", "scale", "mirror"
        };

        const int MaxPlacements = 2000;      // copie di uno stesso pezzo (serie dentro serie)
        const int MaxLeafPolygons = 1500000; // in tutto, per la ricerca del pezzo cliccato

        public static List<object> ChildrenOf(object node)
        {
            var d = Dict(node);
            if (d == null || !Has(d, "children")) return new List<object>();
            var a = d["children"] as IList;
            if (a == null) return new List<object> { d["children"] };
            return a.Cast<object>().ToList();
        }

        public static string TypeName(object node)
        {
            var d = Dict(node);
            return d == null ? "" : TypeOf(d);
        }

        // Il nodo al percorso indicato, o null se il percorso non esiste più
        public static object NodeAt(object root, int[] path)
        {
            if (root == null || path == null) return null;
            object n = root;
            foreach (int i in path)
            {
                var k = ChildrenOf(n);
                if (i < 0 || i >= k.Count) return null;
                n = k[i];
            }
            return Dict(n) != null ? n : null;
        }

        // Il pezzo costruito da solo e messo dove sta nel modello: trasformazioni dei gruppi sopra di lui e
        // tutte le copie delle serie. Un gruppo si costruisce intero (con le sue differenze). Bloccante.
        public static Solid BuildPart(object root, int[] path, CancellationToken cancel)
        {
            return OnBigStack(() =>
            {
                var ctx = new Ctx { Fn = 0, Path = "model", Cancel = cancel };
                var worlds = new List<Mat4> { Mat4.Identity };
                object node = root;
                foreach (int i in path)
                {
                    var d = Dict(node);
                    if (d == null) throw new ModelException(L.T("Il pezzo non esiste più.", "The part no longer exists."));
                    string type;
                    var c = Enter(d, ctx, out type);
                    worlds = Combine(worlds, Placements(d, type, c));
                    var kids = Children(d, c);
                    if (i < 0 || i >= kids.Count) throw new ModelException(L.T("Il pezzo non esiste più.", "The part no longer exists."));
                    ctx = new Ctx { Fn = c.Fn, Path = c.Path + "[" + i + "]", Cancel = cancel };
                    node = kids[i];
                }
                return Place(Node(node, ctx), worlds, int.MaxValue);
            });
        }

        // Tutte le primitive (foglie) al loro posto: la superficie del modello è fatta di pezzi delle loro superfici,
        // quindi il punto cliccato sta sulla superficie di una di loro (anche un foro: è la pelle del pezzo tolto).
        public static List<PartLeaf> BuildLeaves(object root, CancellationToken cancel)
        {
            return OnBigStack(() =>
            {
                var res = new List<PartLeaf>();
                int budget = MaxLeafPolygons;
                Leaves(root, new Ctx { Fn = 0, Path = "model", Cancel = cancel }, new int[0], new List<Mat4> { Mat4.Identity }, res, ref budget);
                return res;
            });
        }

        static void Leaves(object o, Ctx parent, int[] path, List<Mat4> worlds, List<PartLeaf> res, ref int budget)
        {
            parent.Cancel.ThrowIfCancellationRequested();
            var d = Dict(o);
            if (d == null || budget <= 0) return;
            string type;
            var c = Enter(d, parent, out type);
            var kids = Children(d, c);
            if (!SurfaceGroups.Contains(type) || kids.Count == 0)
            {
                Solid s;
                try { s = Node(o, parent); }
                catch (ModelException) { return; }
                var placed = Place(s, worlds, budget);
                budget -= placed.Polygons.Count;
                if (placed.Polygons.Count == 0) return;
                var box = placed.Bounds;
                res.Add(new PartLeaf { Path = path, Solid = placed, Box = box, Size = box.Size.Length });
                return;
            }
            var inner = Combine(worlds, Placements(d, type, c));
            for (int i = 0; i < kids.Count; i++)
            {
                var kc = new Ctx { Fn = c.Fn, Path = c.Path + "[" + i + "]", Cancel = c.Cancel };
                Leaves(kids[i], kc, path.Concat(new[] { i }).ToArray(), inner, res, ref budget);
            }
        }

        // Dove finiscono i figli di un nodo, rispetto al nodo che lo contiene (stesso ordine di Node: prima le
        // copie o la trasformazione del gruppo stile OpenSCAD, poi translate/rotate/... del nodo)
        static List<Mat4> Placements(IDictionary<string, object> d, string type, Ctx c)
        {
            var t = TransformOf(d, c);
            List<Mat4> inner;
            switch (type)
            {
                case "linear_array": inner = LinearCopies(d, c); break;
                case "polar_array": inner = PolarCopies(d, c); break;
                case "translate": case "rotate": case "scale": case "mirror": inner = new List<Mat4> { OpenScadMatrix(type, d, c) }; break;
                default: inner = new List<Mat4> { Mat4.Identity }; break;
            }
            return inner.Select(m => t * m).ToList();
        }

        static List<Mat4> Combine(List<Mat4> outer, List<Mat4> inner)
        {
            var res = new List<Mat4>();
            foreach (var a in outer)
                foreach (var b in inner)
                {
                    res.Add(a * b);
                    if (res.Count >= MaxPlacements) return res;
                }
            return res;
        }

        // Copie del solido nelle posizioni date (solo poligoni affiancati: per vedere e cliccare non serve unirle)
        static Solid Place(Solid s, List<Mat4> worlds, int budget)
        {
            if (worlds.Count == 1 && IsIdentity(worlds[0])) return s;
            var res = new Solid();
            foreach (var m in worlds)
            {
                if (res.Polygons.Count + s.Polygons.Count > budget) break;
                res.Polygons.AddRange(s.Transform(m).Polygons);
            }
            return res;
        }

        static bool IsIdentity(Mat4 m)
        {
            return m.M00 == 1 && m.M11 == 1 && m.M22 == 1 && m.M01 == 0 && m.M02 == 0 && m.M03 == 0 &&
                   m.M10 == 0 && m.M12 == 0 && m.M13 == 0 && m.M20 == 0 && m.M21 == 0 && m.M23 == 0;
        }
    }

    static class Parts
    {
        // Montaggio: "assembly" = [{"part":"testa", "rotate":[ax,ay,az], "at":[x,y,z]}, ...] (o {"parts":[...]}).
        // Ogni pezzo ruota attorno al centro del suo riquadro (com'è sul piano), poi quel centro va in "at".
        // Un pezzo nominato due volte = due copie; quelli non nominati restano fuori.
        public static List<Solid> Assemble(List<TopPart> parts, object assembly, out List<string> missing)
        {
            missing = new List<string>();
            var res = new List<Solid>();
            var list = assembly as IList;
            var ad = assembly as IDictionary<string, object>;
            if (list == null && ad != null && Has(ad, "parts")) list = ad["parts"] as IList;
            if (list == null || assembly is string) return res;
            foreach (var e in list)
            {
                var d = e as IDictionary<string, object>;
                if (d == null) continue;
                string key = (Str(d, "part") ?? Str(d, "name") ?? "").Trim();
                var part = parts.FirstOrDefault(x => string.Equals(x.Name.Trim(), key, StringComparison.OrdinalIgnoreCase));
                int n;
                if (part == null && int.TryParse(key.TrimStart('#'), out n)) part = parts.FirstOrDefault(x => x.Index == n - 1);
                if (part == null) { missing.Add(key.Length > 0 ? key : "?"); continue; }
                var c = (part.Box.Min + part.Box.Max) * 0.5;
                var at = V(d, "at") ?? V(d, "translate") ?? c;
                var r = V(d, "rotate") ?? new Vec3(0, 0, 0);
                var m = Mat4.Translate(at.X, at.Y, at.Z) * Mat4.RotZ(r.Z) * Mat4.RotY(r.Y) * Mat4.RotX(r.X) * Mat4.Translate(-c.X, -c.Y, -c.Z);
                res.Add(part.Solid.Transform(m));
            }
            return res;
        }

        static Vec3? V(IDictionary<string, object> d, string k)
        {
            var a = Has(d, k) ? d[k] as IList : null;
            if (a == null || a.Count < 2) return null;
            try
            {
                return new Vec3(Convert.ToDouble(a[0], CultureInfo.InvariantCulture), Convert.ToDouble(a[1], CultureInfo.InvariantCulture),
                                a.Count > 2 ? Convert.ToDouble(a[2], CultureInfo.InvariantCulture) : 0);
            }
            catch { return null; }
        }

        // La primitiva la cui superficie passa più vicino al punto cliccato (null se non ce ne sono)
        public static int[] Nearest(List<PartLeaf> leaves, Vec3 p)
        {
            PartLeaf best = null;
            double bestD = double.MaxValue;
            foreach (var l in leaves.OrderBy(x => BoxDistance(x.Box, p)))
            {
                double bd = BoxDistance(l.Box, p);
                if (bd > bestD + 0.01) break;   // i riquadri dopo sono tutti più lontani
                double d = double.MaxValue;
                foreach (var poly in l.Solid.Polygons)
                    for (int i = 2; i < poly.V.Length; i++)
                    {
                        double q = PointTriangle(p, poly.V[0], poly.V[i - 1], poly.V[i]);
                        if (q < d) d = q;
                    }
                // a parità (facce che coincidono) vince il pezzo più piccolo: di solito è il dettaglio che si voleva
                if (d < bestD - 0.01 || (d <= bestD + 0.01 && best != null && l.Size < best.Size))
                {
                    if (d < bestD) bestD = d;
                    best = l;
                }
            }
            return best != null ? best.Path : null;
        }

        static double BoxDistance(Box3 b, Vec3 p)
        {
            double dx = Math.Max(0, Math.Max(b.Min.X - p.X, p.X - b.Max.X));
            double dy = Math.Max(0, Math.Max(b.Min.Y - p.Y, p.Y - b.Max.Y));
            double dz = Math.Max(0, Math.Max(b.Min.Z - p.Z, p.Z - b.Max.Z));
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        // Distanza punto-triangolo (punto più vicino, Ericson, "Real-Time Collision Detection" 5.1.5)
        static double PointTriangle(Vec3 p, Vec3 a, Vec3 b, Vec3 c)
        {
            var ab = b - a; var ac = c - a; var ap = p - a;
            double d1 = ab.Dot(ap), d2 = ac.Dot(ap);
            if (d1 <= 0 && d2 <= 0) return (p - a).Length;
            var bp = p - b;
            double d3 = ab.Dot(bp), d4 = ac.Dot(bp);
            if (d3 >= 0 && d4 <= d3) return (p - b).Length;
            double vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) { double v = d1 / (d1 - d3); return (p - (a + ab * v)).Length; }
            var cp = p - c;
            double d5 = ab.Dot(cp), d6 = ac.Dot(cp);
            if (d6 >= 0 && d5 <= d6) return (p - c).Length;
            double vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) { double w = d2 / (d2 - d6); return (p - (a + ac * w)).Length; }
            double va = d3 * d6 - d5 * d4;
            if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) { double w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); return (p - (b + (c - b) * w)).Length; }
            double denom = 1 / (va + vb + vc);
            double vv = vb * denom, ww = vc * denom;
            return (p - (a + ab * vv + ac * ww)).Length;
        }

        // Percorso leggibile per l'assistente: model.children[0].children[2]
        public static string PathText(int[] path)
        {
            return "model" + string.Concat(path.Select(i => ".children[" + i + "]"));
        }

        static readonly Dictionary<string, string[]> TypeNames = new Dictionary<string, string[]>
        {
            { "cube", new[] { "cubo", "cube" } }, { "box", new[] { "cubo", "box" } },
            { "cylinder", new[] { "cilindro", "cylinder" } }, { "cone", new[] { "cono", "cone" } },
            { "sphere", new[] { "sfera", "sphere" } }, { "torus", new[] { "toro", "torus" } },
            { "rounded_box", new[] { "scatola arrotondata", "rounded box" } }, { "rounded_cube", new[] { "cubo arrotondato", "rounded cube" } },
            { "linear_extrude", new[] { "estrusione", "extrusion" } }, { "extrude", new[] { "estrusione", "extrusion" } }, { "prism", new[] { "prisma", "prism" } },
            { "rotate_extrude", new[] { "rivoluzione", "revolution" } }, { "revolve", new[] { "rivoluzione", "revolution" } },
            { "union", new[] { "unione", "union" } }, { "group", new[] { "gruppo", "group" } },
            { "difference", new[] { "differenza", "difference" } }, { "intersection", new[] { "intersezione", "intersection" } },
            { "linear_array", new[] { "serie lineare", "linear array" } }, { "polar_array", new[] { "serie circolare", "polar array" } },
            { "hull", new[] { "inviluppo", "hull" } }, { "text", new[] { "testo", "text" } },
            { "translate", new[] { "sposta", "translate" } }, { "rotate", new[] { "ruota", "rotate" } },
            { "scale", new[] { "scala", "scale" } }, { "mirror", new[] { "specchia", "mirror" } },
        };

        public static string TypeLabel(string type)
        {
            string[] n;
            if (TypeNames.TryGetValue(type, out n)) return L.T(n[0], n[1]);
            return type.Length > 0 ? type : "?";
        }

        // Etichetta per l'elenco dei pezzi: nome (se c'è), tipo e misure principali
        public static string Label(object node)
        {
            var d = node as IDictionary<string, object>;
            if (d == null) return "?";
            string type = ModelBuilder.TypeName(node);
            string name = Str(d, "name");
            string extra = "";
            switch (type)
            {
                case "cube": case "box": case "rounded_box": case "rounded_cube": extra = Vec(d, "size"); break;
                case "cylinder": case "cone":
                    extra = Has(d, "d") ? "Ø" + Num(d, "d") : Has(d, "r1") || Has(d, "r2") ? "r " + Num(d, "r1") + "→" + Num(d, "r2") : Has(d, "r") ? "r " + Num(d, "r") : "";
                    if (Has(d, "h")) extra += (extra.Length > 0 ? " × " : "") + "h " + Num(d, "h");
                    break;
                case "sphere": extra = Has(d, "d") ? "Ø" + Num(d, "d") : Has(d, "r") ? "r " + Num(d, "r") : ""; break;
                case "torus": extra = (Has(d, "R") ? "R " + Num(d, "R") : "") + (Has(d, "r") ? " r " + Num(d, "r") : ""); break;
                case "text": extra = "\"" + Shorten(Str(d, "text") ?? "", 24) + "\""; break;
                case "linear_array": case "polar_array": extra = "× " + (Has(d, "count") ? Num(d, "count") : type == "linear_array" ? "2" : "6"); break;
                case "linear_extrude": case "extrude": case "prism": extra = Has(d, "height") ? "h " + Num(d, "height") : ""; break;
            }
            string t = TypeLabel(type) + (extra.Trim().Length > 0 ? " " + extra.Trim() : "");
            return name != null ? "\"" + Shorten(name, 40) + "\"  (" + t + ")" : t;
        }

        static string Shorten(string s, int n) { s = s.Replace("\n", " "); return s.Length > n ? s.Substring(0, n - 1) + "…" : s; }
        static bool Has(IDictionary<string, object> d, string k) { return d.ContainsKey(k) && d[k] != null; }
        static string Str(IDictionary<string, object> d, string k) { return Has(d, k) ? Convert.ToString(d[k], CultureInfo.InvariantCulture) : null; }

        static string Num(IDictionary<string, object> d, string k)
        {
            if (!Has(d, k)) return "0";
            try { return Convert.ToDouble(d[k], CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.CurrentCulture); }
            catch { return Convert.ToString(d[k], CultureInfo.InvariantCulture); }
        }

        static string Vec(IDictionary<string, object> d, string k)
        {
            var a = Has(d, k) ? d[k] as IList : null;
            if (a == null) return Has(d, k) ? Num(d, k) : "";
            var parts = new List<string>();
            foreach (var v in a)
            {
                try { parts.Add(Convert.ToDouble(v, CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.CurrentCulture)); }
                catch { parts.Add("?"); }
            }
            return string.Join(" × ", parts);
        }

        // Copia profonda di un albero JSON (dizionari e liste nuovi, i valori semplici restano)
        public static object Clone(object o)
        {
            var d = o as IDictionary<string, object>;
            if (d != null)
            {
                var r = new Dictionary<string, object>();
                foreach (var kv in d) r[kv.Key] = Clone(kv.Value);
                return r;
            }
            var a = o as IList;
            if (a != null && !(o is string))
            {
                var r = new List<object>();
                foreach (var v in a) r.Add(Clone(v));
                return r;
            }
            return o;
        }

        // Un modello nuovo senza i pezzi indicati (pezzi nascosti nella vista). Si tolgono dal fondo, così gli indici
        // degli altri non cambiano: [0,2] prima di [0], [3] prima di [1].
        public static object WithoutAll(object root, IEnumerable<int[]> paths)
        {
            var copy = Clone(root);
            var list = paths.Where(p => p != null && p.Length > 0).ToList();
            list.Sort((a, b) =>
            {
                for (int i = 0; i < Math.Min(a.Length, b.Length); i++) if (a[i] != b[i]) return b[i].CompareTo(a[i]);
                return b.Length.CompareTo(a.Length);
            });
            foreach (var path in list)
            {
                var parent = ModelBuilder.NodeAt(copy, path.Take(path.Length - 1).ToArray()) as IDictionary<string, object>;
                if (parent == null) continue;
                var kids = ModelBuilder.ChildrenOf(parent);
                int i = path[path.Length - 1];
                if (i < 0 || i >= kids.Count) continue;
                kids.RemoveAt(i);
                parent["children"] = kids;
            }
            return copy;
        }

        // Il pezzo da nascondere: il primo pezzo di una differenza è la differenza intera
        // (nascondere solo lui lascerebbe in vista i fori come pezzi pieni)
        public static int[] HideTarget(object root, int[] path)
        {
            while (path != null && path.Length > 0 && path[path.Length - 1] == 0)
            {
                var parentPath = path.Take(path.Length - 1).ToArray();
                if (ModelBuilder.TypeName(ModelBuilder.NodeAt(root, parentPath)) != "difference" || parentPath.Length == 0) break;
                path = parentPath;
            }
            return path;
        }

        // "model.children[1].children[0]" → [1, 0] (null se non si capisce)
        public static int[] ParsePath(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.Trim();
            if (!s.StartsWith("model")) return null;
            var m = System.Text.RegularExpressions.Regex.Matches(s, @"children\[(\d+)\]");
            var res = new List<int>();
            foreach (System.Text.RegularExpressions.Match x in m) res.Add(int.Parse(x.Groups[1].Value, CultureInfo.InvariantCulture));
            return res.ToArray();
        }

        // Pezzi il cui nome contiene la parola cercata (senza badare a maiuscole); i figli di un pezzo trovato non contano
        public static List<int[]> FindByName(object root, string words)
        {
            var res = new List<int[]>();
            string w = Norm(words);
            if (w.Length < 2) return res;
            Find(root, new int[0], w, res);
            return res;
        }

        static void Find(object node, int[] path, string w, List<int[]> res)
        {
            var d = node as IDictionary<string, object>;
            if (d == null) return;
            string name = Str(d, "name");
            if (path.Length > 0 && name != null)
            {
                string n = Norm(name);
                if (n == w || n.Contains(w) || w.Contains(n) && n.Length >= 3) { res.Add(path); return; }
            }
            var kids = ModelBuilder.ChildrenOf(node);
            for (int i = 0; i < kids.Count; i++) Find(kids[i], path.Concat(new[] { i }).ToArray(), w, res);
        }

        static string Norm(string s) { return System.Text.RegularExpressions.Regex.Replace((s ?? "").ToLowerInvariant().Replace('_', ' ').Replace('-', ' '), @"\s+", " ").Trim(); }

        // Un modello nuovo senza il pezzo indicato (null se il percorso è vuoto o non esiste)
        public static object Without(object root, int[] path)
        {
            if (path == null || path.Length == 0 || ModelBuilder.NodeAt(root, path) == null) return null;
            var copy = Clone(root);
            var parent = ModelBuilder.NodeAt(copy, path.Take(path.Length - 1).ToArray()) as IDictionary<string, object>;
            if (parent == null) return null;
            var kids = ModelBuilder.ChildrenOf(parent);
            kids.RemoveAt(path[path.Length - 1]);
            parent["children"] = kids;
            return copy;
        }
    }
}
