// Il modello di Corbol3D: un albero JSON di solidi (stesso stile di OpenSCAD) che diventa un Solid.
//
//   { "type": "difference", "children": [
//       { "type": "cylinder", "h": 40, "r": 20 },
//       { "type": "cylinder", "h": 40, "r": 18, "translate": [0, 0, 2] } ] }
//
// Unità: millimetri. Z verso l'alto, il piano di stampa è z = 0 ed è centrato sull'origine.
// Primitive: cube, cylinder (anche cono e prisma con fn), sphere, torus, rounded_box, rounded_cube,
// linear_extrude (poligono 2D), rotate_extrude (profilo r,z), text (font di Windows).
// Gruppi: union (o group), difference, intersection, linear_array, polar_array, hull,
// translate / rotate / scale / mirror (stile OpenSCAD, con "v" e "children").
// Ogni nodo accetta anche "translate", "rotate" (gradi, X poi Y poi Z), "scale", "mirror" e "fn" (lati dei cerchi).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using SD = System.Drawing;
using SD2D = System.Drawing.Drawing2D;

namespace Corbol3D
{
    class ModelException : Exception
    {
        public ModelException(string msg) : base(msg) { }
    }

    static partial class ModelBuilder
    {
        public const int MaxPolygons = 400000;

        class Ctx
        {
            public int Fn;          // 0 = automatico secondo il raggio
            public string Path;
            public CancellationToken Cancel;
        }

        // Costruisce in un thread con uno stack grande (le operazioni BSP sono ricorsive). Bloccante.
        public static Solid Build(object root, CancellationToken cancel)
        {
            return OnBigStack(() => Node(root, new Ctx { Fn = 0, Path = "model", Cancel = cancel }));
        }

        static T OnBigStack<T>(Func<T> work)
        {
            T result = default(T);
            Exception error = null;
            var t = new Thread(() =>
            {
                try { result = work(); }
                catch (Exception ex) { error = ex; }
            }, 512 * 1024 * 1024);
            t.IsBackground = true;
            t.Start();
            t.Join();
            if (error is ModelException || error is OperationCanceledException) throw error;
            if (error is InsufficientExecutionStackException || error is OutOfMemoryException)
                throw new ModelException(L.T("Il modello è troppo complesso da costruire.", "The model is too complex to build."));
            if (error != null) throw new ModelException(error.Message);
            return result;
        }

        static ModelException Err(Ctx c, string it, string en, params object[] args)
        {
            return new ModelException(c.Path + ": " + L.F(it, en, args));
        }

        // --- lettura dei valori JSON ---

        static IDictionary<string, object> Dict(object o) { return o as IDictionary<string, object>; }

        static bool Has(IDictionary<string, object> d, string k) { return d.ContainsKey(k) && d[k] != null; }

        static double ToNum(object v, Ctx c, string key)
        {
            if (v is int) return (int)v;
            if (v is long) return (long)v;
            if (v is decimal) return (double)(decimal)v;
            if (v is double) return (double)v;
            double r;
            if (v is string && double.TryParse((string)v, NumberStyles.Float, CultureInfo.InvariantCulture, out r)) return r;
            throw Err(c, "\"{0}\" deve essere un numero", "\"{0}\" must be a number", key);
        }

        static double Num(IDictionary<string, object> d, string key, double def, Ctx c)
        {
            if (!Has(d, key)) return def;
            double v = ToNum(d[key], c, key);
            if (double.IsNaN(v) || double.IsInfinity(v)) throw Err(c, "\"{0}\" non è un numero valido", "\"{0}\" is not a valid number", key);
            return v;
        }

        static double Pos(IDictionary<string, object> d, string key, double def, Ctx c)
        {
            double v = Num(d, key, def, c);
            if (!(v > 0)) throw Err(c, "\"{0}\" deve essere maggiore di zero", "\"{0}\" must be greater than zero", key);
            return v;
        }

        static bool Bool(IDictionary<string, object> d, string key, bool def)
        {
            if (!Has(d, key)) return def;
            var v = d[key];
            if (v is bool) return (bool)v;
            return Convert.ToString(v, CultureInfo.InvariantCulture).ToLowerInvariant() == "true";
        }

        // Vettore [x,y,z] (o un numero = uguale per tutti)
        static Vec3 V3(object v, Ctx c, string key, bool numberAll)
        {
            var a = v as IList;
            if (a == null)
            {
                if (numberAll) { double n = ToNum(v, c, key); return new Vec3(n, n, n); }
                throw Err(c, "\"{0}\" deve essere [x, y, z]", "\"{0}\" must be [x, y, z]", key);
            }
            if (a.Count < 2 || a.Count > 3) throw Err(c, "\"{0}\" deve essere [x, y, z]", "\"{0}\" must be [x, y, z]", key);
            return new Vec3(ToNum(a[0], c, key), ToNum(a[1], c, key), a.Count > 2 ? ToNum(a[2], c, key) : 0);
        }

        static List<double[]> Points2(IDictionary<string, object> d, string key, Ctx c)
        {
            var a = Has(d, key) ? d[key] as IList : null;
            if (a == null) throw Err(c, "manca \"{0}\" (lista di punti [x, y])", "\"{0}\" is missing (list of [x, y] points)", key);
            var res = new List<double[]>();
            foreach (var p in a)
            {
                var q = p as IList;
                if (q == null || q.Count < 2) throw Err(c, "ogni punto di \"{0}\" deve essere [x, y]", "every point in \"{0}\" must be [x, y]", key);
                res.Add(new[] { ToNum(q[0], c, key), ToNum(q[1], c, key) });
            }
            if (res.Count < 3) throw Err(c, "\"{0}\" deve avere almeno 3 punti", "\"{0}\" needs at least 3 points", key);
            return res;
        }

        static List<object> Children(IDictionary<string, object> d, Ctx c)
        {
            if (!Has(d, "children")) return new List<object>();
            var a = d["children"] as IList;
            if (a == null) return new List<object> { d["children"] };
            return a.Cast<object>().ToList();
        }

        // --- nodi ---

        static Solid Node(object o, Ctx parent)
        {
            parent.Cancel.ThrowIfCancellationRequested();
            var d = Dict(o);
            if (d == null) throw Err(parent, "ogni elemento deve essere un oggetto JSON con \"type\"", "every element must be a JSON object with \"type\"");
            string type;
            var c = Enter(d, parent, out type);

            Solid s;
            switch (type)
            {
                case "cube": case "box": s = Cube(d, c); break;
                case "cylinder": case "cone": s = Cylinder(d, c); break;
                case "sphere": s = Sphere(d, c); break;
                case "torus": s = Torus(d, c); break;
                case "rounded_box": s = RoundedBox(d, c); break;
                case "linear_extrude": case "extrude": case "prism": s = LinearExtrude(d, c); break;
                case "rotate_extrude": case "revolve": s = RotateExtrude(d, c); break;
                case "union": case "group": s = Union(d, c); break;
                case "difference": s = Difference(d, c); break;
                case "intersection": s = Intersection(d, c); break;
                case "linear_array": s = LinearArray(d, c); break;
                case "polar_array": s = PolarArray(d, c); break;
                case "hull": s = HullNode(d, c); break;
                case "rounded_cube": s = RoundedCube(d, c); break;
                case "text": s = Text(d, c); break;
                case "translate": case "rotate": case "scale": case "mirror": s = OpenScadTransform(type, d, c); break;
                case "": throw Err(c, "manca \"type\"", "\"type\" is missing");
                default: throw Err(c, "tipo \"{0}\" sconosciuto", "unknown type \"{0}\"", type);
            }
            s = s.Transform(TransformOf(d, c));
            if (s.Polygons.Count > MaxPolygons)
                throw Err(c, "troppi poligoni ({0}): riduci \"fn\" o il numero di elementi", "too many polygons ({0}): lower \"fn\" or the number of elements", s.Polygons.Count);
            return s;
        }

        // Contesto di un nodo: eredita "fn" dal genitore e allunga il percorso per i messaggi d'errore
        static Ctx Enter(IDictionary<string, object> d, Ctx parent, out string type)
        {
            type = TypeOf(d);
            var c = new Ctx { Fn = parent.Fn, Path = parent.Path, Cancel = parent.Cancel };
            string name = Has(d, "name") ? Convert.ToString(d["name"], CultureInfo.InvariantCulture) : null;
            c.Path = parent.Path + " > " + (type.Length > 0 ? type : "?") + (name != null ? " \"" + name + "\"" : "");
            if (Has(d, "fn")) c.Fn = Math.Max(3, Math.Min(256, (int)Math.Round(Num(d, "fn", 0, c))));
            return c;
        }

        static string TypeOf(IDictionary<string, object> d)
        {
            return (Has(d, "type") ? Convert.ToString(d["type"], CultureInfo.InvariantCulture) : "").Trim().ToLowerInvariant();
        }

        // mirror, scale, rotate (X, Y, Z), translate: in quest'ordine
        static Mat4 TransformOf(IDictionary<string, object> d, Ctx c)
        {
            var m = Mat4.Identity;
            if (Has(d, "mirror"))
            {
                var n = V3(d["mirror"], c, "mirror", false);
                if (n.Length > 0) m = Mat4.Mirror(n) * m;
            }
            if (Has(d, "scale"))
            {
                var s = V3(d["scale"], c, "scale", true);
                if (s.X == 0 || s.Y == 0 || s.Z == 0) throw Err(c, "\"scale\" non può essere zero", "\"scale\" cannot be zero");
                m = Mat4.Scale(s.X, s.Y, s.Z) * m;
            }
            if (Has(d, "rotate"))
            {
                var r = V3(d["rotate"], c, "rotate", false);
                m = Mat4.RotZ(r.Z) * Mat4.RotY(r.Y) * Mat4.RotX(r.X) * m;
            }
            if (Has(d, "translate"))
            {
                var t = V3(d["translate"], c, "translate", false);
                m = Mat4.Translate(t.X, t.Y, t.Z) * m;
            }
            return m;
        }

        // { "type": "translate", "v": [..], "children": [..] } come in OpenSCAD
        static Solid OpenScadTransform(string type, IDictionary<string, object> d, Ctx c)
        {
            var u = Union(d, c);
            object v = Has(d, "v") ? d["v"] : Has(d, "a") ? d["a"] : null;
            if (v == null) return u;
            return u.Transform(OpenScadMatrix(type, d, c));
        }

        static Mat4 OpenScadMatrix(string type, IDictionary<string, object> d, Ctx c)
        {
            object v = Has(d, "v") ? d["v"] : Has(d, "a") ? d["a"] : null;
            if (v == null) return Mat4.Identity;
            if (type == "translate") { var t = V3(v, c, "v", false); return Mat4.Translate(t.X, t.Y, t.Z); }
            if (type == "rotate") { var r = V3(v, c, "v", false); return Mat4.RotZ(r.Z) * Mat4.RotY(r.Y) * Mat4.RotX(r.X); }
            if (type == "scale") { var s = V3(v, c, "v", true); return Mat4.Scale(s.X, s.Y, s.Z); }
            return Mat4.Mirror(V3(v, c, "v", false));
        }

        static List<Solid> Kids(IDictionary<string, object> d, Ctx c)
        {
            var kids = Children(d, c);
            var res = new List<Solid>();
            for (int i = 0; i < kids.Count; i++)
            {
                var kc = new Ctx { Fn = c.Fn, Path = c.Path + "[" + i + "]", Cancel = c.Cancel };
                res.Add(Node(kids[i], kc));
            }
            return res;
        }

        static Solid UnionAll(List<Solid> list, CancellationToken cancel)
        {
            // a coppie, così i pezzi restano piccoli il più a lungo possibile
            while (list.Count > 1)
            {
                cancel.ThrowIfCancellationRequested();
                var next = new List<Solid>();
                for (int i = 0; i < list.Count; i += 2)
                    next.Add(i + 1 < list.Count ? list[i].Union(list[i + 1]) : list[i]);
                list = next;
            }
            return list.Count == 1 ? list[0] : new Solid();
        }

        static Solid Union(IDictionary<string, object> d, Ctx c) { return UnionAll(Kids(d, c), c.Cancel); }

        static Solid Difference(IDictionary<string, object> d, Ctx c)
        {
            var k = Kids(d, c);
            if (k.Count == 0) return new Solid();
            var cut = UnionAll(k.Skip(1).ToList(), c.Cancel);
            return k[0].Subtract(cut);
        }

        static Solid Intersection(IDictionary<string, object> d, Ctx c)
        {
            var k = Kids(d, c);
            if (k.Count == 0) return new Solid();
            var s = k[0];
            for (int i = 1; i < k.Count; i++) { c.Cancel.ThrowIfCancellationRequested(); s = s.Intersect(k[i]); }
            return s;
        }

        static Solid LinearArray(IDictionary<string, object> d, Ctx c)
        {
            var copies = LinearCopies(d, c);
            var one = Union(d, c);
            return UnionAll(copies.Select(m => one.Transform(m)).ToList(), c.Cancel);
        }

        static Solid PolarArray(IDictionary<string, object> d, Ctx c)
        {
            var copies = PolarCopies(d, c);
            var one = Union(d, c);
            return UnionAll(copies.Select(m => one.Transform(m)).ToList(), c.Cancel);
        }

        // Dove vanno le copie di una serie
        static List<Mat4> LinearCopies(IDictionary<string, object> d, Ctx c)
        {
            int n = (int)Math.Round(Num(d, "count", 2, c));
            if (n < 1 || n > 500) throw Err(c, "\"count\" deve essere tra 1 e 500", "\"count\" must be between 1 and 500");
            if (!Has(d, "step")) throw Err(c, "manca \"step\" [dx, dy, dz]", "\"step\" [dx, dy, dz] is missing");
            var step = V3(d["step"], c, "step", false);
            var list = new List<Mat4>();
            for (int i = 0; i < n; i++) list.Add(Mat4.Translate(step.X * i, step.Y * i, step.Z * i));
            return list;
        }

        static List<Mat4> PolarCopies(IDictionary<string, object> d, Ctx c)
        {
            int n = (int)Math.Round(Num(d, "count", 6, c));
            if (n < 1 || n > 500) throw Err(c, "\"count\" deve essere tra 1 e 500", "\"count\" must be between 1 and 500");
            double angle = Num(d, "angle", 360, c);
            double step = Math.Abs(Math.Abs(angle) - 360) < 1e-9 ? angle / n : (n > 1 ? angle / (n - 1) : 0);
            var list = new List<Mat4>();
            for (int i = 0; i < n; i++) list.Add(Mat4.RotZ(step * i));
            return list;
        }

        // Inviluppo convesso di tutti i figli (come una pellicola tesa attorno ai pezzi)
        static Solid HullNode(IDictionary<string, object> d, Ctx c)
        {
            var kids = Kids(d, c);
            var s = Hull.Of(kids.SelectMany(k => k.Polygons).SelectMany(p => p.V), c.Cancel);
            if (s == null) throw Err(c, "i figli di \"hull\" devono racchiudere un volume (non tutti piatti sullo stesso piano)", "the children of \"hull\" must enclose a volume (not all flat on one plane)");
            return s;
        }

        // Testo con un font installato in Windows: lettere nel piano XY, estruse verso l'alto da z = 0.
        // "size" = altezza delle maiuscole in mm. I contorni vengono da GDI+ (GraphicsPath.AddString);
        // quelli contenuti in un numero dispari di altri sono buchi (l'interno di A, O, B...) e si sottraggono.
        static Solid Text(IDictionary<string, object> d, Ctx c)
        {
            string text = Has(d, "text") ? Convert.ToString(d["text"], CultureInfo.InvariantCulture) : "";
            if (text.Trim().Length == 0) throw Err(c, "manca \"text\" (il testo da scrivere)", "\"text\" (the text to write) is missing");
            if (text.Length > 500) throw Err(c, "testo troppo lungo (massimo 500 caratteri)", "text too long (500 characters at most)");
            double size = Pos(d, "size", 10, c);
            double h = Pos(d, "height", Has(d, "h") ? Num(d, "h", 2, c) : 2, c);
            string fontName = Has(d, "font") ? Convert.ToString(d["font"], CultureInfo.InvariantCulture) : "Arial";
            var style = SD.FontStyle.Regular;
            if (Bool(d, "bold", false)) style |= SD.FontStyle.Bold;
            if (Bool(d, "italic", false)) style |= SD.FontStyle.Italic;
            string halign = Has(d, "halign") ? Convert.ToString(d["halign"], CultureInfo.InvariantCulture).ToLowerInvariant() : "left";
            string valign = Has(d, "valign") ? Convert.ToString(d["valign"], CultureInfo.InvariantCulture).ToLowerInvariant() : "baseline";

            SD.FontFamily family;
            try { family = new SD.FontFamily(fontName); }
            catch { family = new SD.FontFamily("Arial"); }   // font non installato: si usa Arial
            using (family)
            {
                if (!family.IsStyleAvailable(style)) style = SD.FontStyle.Regular;
                // scala: con emSize 100 si misura l'altezza della H, poi si rifà il testo in millimetri
                double capH;
                using (var probe = new SD2D.GraphicsPath())
                {
                    probe.AddString("H", family, (int)style, 100f, new SD.PointF(0, 0), SD.StringFormat.GenericTypographic);
                    capH = probe.GetBounds().Height;
                }
                if (!(capH > 0)) throw Err(c, "il font \"{0}\" non ha contorni utilizzabili", "the font \"{0}\" has no usable outlines", fontName);
                float em = (float)(100 * size / capH);
                double baseline = em * family.GetCellAscent(style) / (double)family.GetEmHeight(style);

                var contours = new List<List<double[]>>();
                using (var path = new SD2D.GraphicsPath())
                {
                    using (var fmt = (SD.StringFormat)SD.StringFormat.GenericTypographic.Clone())
                    {
                        fmt.FormatFlags |= SD.StringFormatFlags.MeasureTrailingSpaces;
                        fmt.Alignment = halign == "center" ? SD.StringAlignment.Center : halign == "right" ? SD.StringAlignment.Far : SD.StringAlignment.Near;
                        path.AddString(text.Replace("\r\n", "\n"), family, (int)style, em, new SD.PointF(0, 0), fmt);
                    }
                    if (path.PointCount == 0) throw Err(c, "il testo non ha caratteri visibili", "the text has no visible characters");
                    path.Flatten(null, (float)Math.Max(0.01, size / 200));   // curve in segmenti di circa size/200 mm
                    var pts = path.PathPoints;
                    var types = path.PathTypes;
                    List<double[]> cur = null;
                    for (int i = 0; i < pts.Length; i++)
                    {
                        if ((types[i] & 0x07) == 0) { cur = new List<double[]>(); contours.Add(cur); }
                        if (cur != null) cur.Add(new[] { (double)pts[i].X, baseline - pts[i].Y });   // Y verso l'alto, baseline a y = 0
                    }
                }
                contours = contours.Select(Clean2).Where(k => k.Count >= 3 && Math.Abs(Area2(k)) > 1e-6).ToList();
                if (contours.Count == 0) throw Err(c, "il testo non ha caratteri visibili", "the text has no visible characters");

                // allineamento
                double x0 = contours.Min(k => k.Min(p => p[0])), x1 = contours.Max(k => k.Max(p => p[0]));
                double y0 = contours.Min(k => k.Min(p => p[1])), y1 = contours.Max(k => k.Max(p => p[1]));
                double dx = halign == "center" ? -(x0 + x1) / 2 : halign == "right" ? -x1 : -x0;
                double dy = valign == "top" ? -y1 : valign == "center" ? -(y0 + y1) / 2 : valign == "bottom" ? -y0 : 0;
                foreach (var k in contours) foreach (var p in k) { p[0] += dx; p[1] += dy; }

                // profondità di ogni contorno: in quanti altri sta dentro
                int n = contours.Count;
                var depth = new int[n];
                var parent = new int[n];
                for (int i = 0; i < n; i++)
                {
                    parent[i] = -1;
                    double best = double.MaxValue;
                    for (int j = 0; j < n; j++)
                    {
                        if (i == j || !Inside(contours[i][0], contours[j])) continue;
                        depth[i]++;
                        double a = Math.Abs(Area2(contours[j]));
                        if (a < best) { best = a; parent[i] = j; }   // il contenitore più piccolo è quello diretto
                    }
                }
                var letters = new List<Solid>();
                for (int i = 0; i < n; i++)
                {
                    if (depth[i] % 2 == 1) continue;   // è un buco
                    c.Cancel.ThrowIfCancellationRequested();
                    var s = Extrude(contours[i], h, 1, c);
                    var holes = new List<Solid>();
                    for (int j = 0; j < n; j++)
                        if (parent[j] == i && depth[j] % 2 == 1)
                            holes.Add(Extrude(contours[j], h + 0.2, 1, c).Transform(Mat4.Translate(0, 0, -0.1)));
                    if (holes.Count > 0) s = s.Subtract(UnionAll(holes, c.Cancel));
                    letters.Add(s);
                }
                return UnionAll(letters, c.Cancel);
            }
        }

        // Punto dentro un poligono (regola pari/dispari)
        static bool Inside(double[] p, List<double[]> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                double[] a = poly[i], b = poly[j];
                if ((a[1] > p[1]) != (b[1] > p[1]) && p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]) inside = !inside;
            }
            return inside;
        }

        // Cubo con tutti gli spigoli e gli angoli arrotondati: inviluppo di 8 sfere
        static Solid RoundedCube(IDictionary<string, object> d, Ctx c)
        {
            if (!Has(d, "size")) throw Err(c, "manca \"size\" [x, y, z]", "\"size\" [x, y, z] is missing");
            var s = V3(d["size"], c, "size", true);
            if (!(s.X > 0 && s.Y > 0 && s.Z > 0)) throw Err(c, "\"size\" deve essere positivo", "\"size\" must be positive");
            double r = Math.Max(0, Math.Min(Num(d, "r", 2, c), Math.Min(s.X, Math.Min(s.Y, s.Z)) / 2 - 1e-6));
            var o = Bool(d, "center", false) ? s * -0.5 : new Vec3(0, 0, 0);
            if (r <= 0) return Box(o, o + s);
            int n = Math.Max(8, Segments(c, r) / 4 * 4);   // multiplo di 4: le sfere hanno punti proprio sulle facce
            int rings = n / 2;
            var pts = new List<Vec3>();
            foreach (double cx in new[] { o.X + r, o.X + s.X - r })
                foreach (double cy in new[] { o.Y + r, o.Y + s.Y - r })
                    foreach (double cz in new[] { o.Z + r, o.Z + s.Z - r })
                        for (int i = 0; i <= rings; i++)
                            for (int j = 0; j < n; j++)
                            {
                                double phi = Math.PI * i / rings, th = 2 * Math.PI * j / n;
                                pts.Add(new Vec3(cx + r * Math.Sin(phi) * Math.Cos(th), cy + r * Math.Sin(phi) * Math.Sin(th), cz + r * Math.Cos(phi)));
                            }
            return Hull.Of(pts, c.Cancel);
        }

        // --- primitive ---

        static int Segments(Ctx c, double r)
        {
            if (c.Fn > 0) return c.Fn;
            // come $fs/$fa di OpenSCAD: lati di circa 0,8 mm, tra 16 e 96
            return Math.Max(16, Math.Min(96, (int)Math.Ceiling(2 * Math.PI * r / 0.8)));
        }

        static Solid Cube(IDictionary<string, object> d, Ctx c)
        {
            if (!Has(d, "size")) throw Err(c, "manca \"size\" [x, y, z]", "\"size\" [x, y, z] is missing");
            var s = V3(d["size"], c, "size", true);
            if (!(s.X > 0 && s.Y > 0 && s.Z > 0)) throw Err(c, "\"size\" deve essere positivo", "\"size\" must be positive");
            var o = Bool(d, "center", false) ? s * -0.5 : new Vec3(0, 0, 0);
            return Box(o, o + s);
        }

        static Solid Box(Vec3 a, Vec3 b)
        {
            var s = new Solid();
            Vec3 p000 = a, p100 = new Vec3(b.X, a.Y, a.Z), p010 = new Vec3(a.X, b.Y, a.Z), p110 = new Vec3(b.X, b.Y, a.Z);
            Vec3 p001 = new Vec3(a.X, a.Y, b.Z), p101 = new Vec3(b.X, a.Y, b.Z), p011 = new Vec3(a.X, b.Y, b.Z), p111 = b;
            s.Add(p000, p010, p110, p100); // sotto
            s.Add(p001, p101, p111, p011); // sopra
            s.Add(p000, p100, p101, p001); // davanti (y min)
            s.Add(p010, p011, p111, p110); // dietro
            s.Add(p000, p001, p011, p010); // sinistra
            s.Add(p100, p110, p111, p101); // destra
            return s;
        }

        static double Radius(IDictionary<string, object> d, Ctx c, string r, string dia, double def)
        {
            if (Has(d, r)) return Num(d, r, def, c);
            if (Has(d, dia)) return Num(d, dia, def * 2, c) / 2;
            return def;
        }

        static Solid Cylinder(IDictionary<string, object> d, Ctx c)
        {
            double h = Pos(d, "h", Has(d, "height") ? Num(d, "height", 0, c) : 0, c);
            double r = Radius(d, c, "r", "d", 1);
            double r1 = Radius(d, c, "r1", "d1", r), r2 = Radius(d, c, "r2", "d2", r);
            if (r1 < 0 || r2 < 0 || (r1 == 0 && r2 == 0)) throw Err(c, "il raggio deve essere positivo", "the radius must be positive");
            int n = Segments(c, Math.Max(r1, r2));
            double z0 = Bool(d, "center", false) ? -h / 2 : 0, z1 = z0 + h;
            var s = new Solid();
            var bottom = new Vec3[n];
            var top = new Vec3[n];
            for (int i = 0; i < n; i++)
            {
                double a = 2 * Math.PI * i / n;
                bottom[i] = new Vec3(r1 * Math.Cos(a), r1 * Math.Sin(a), z0);
                top[i] = new Vec3(r2 * Math.Cos(a), r2 * Math.Sin(a), z1);
            }
            if (r1 > 0) s.Add(bottom.Reverse().ToArray());
            if (r2 > 0) s.Add(top);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                s.Add(bottom[i], bottom[j], top[j], top[i]);
            }
            return s;
        }

        static Solid Sphere(IDictionary<string, object> d, Ctx c)
        {
            double r = Radius(d, c, "r", "d", 0);
            if (!(r > 0)) throw Err(c, "manca il raggio \"r\" (o il diametro \"d\")", "the radius \"r\" (or diameter \"d\") is missing");
            int n = Segments(c, r);
            int rings = Math.Max(3, n / 2);
            var s = new Solid();
            Func<int, int, Vec3> P = (i, j) =>
            {
                double phi = Math.PI * i / rings;         // 0 = polo nord
                double th = 2 * Math.PI * j / n;
                return new Vec3(r * Math.Sin(phi) * Math.Cos(th), r * Math.Sin(phi) * Math.Sin(th), r * Math.Cos(phi));
            };
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < n; j++)
                    s.Add(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
            return s;
        }

        static Solid Torus(IDictionary<string, object> d, Ctx c)
        {
            double R = Pos(d, "R", 0, c);
            double r = Pos(d, "r", 0, c);
            if (r >= R) throw Err(c, "\"r\" (tubo) deve essere minore di \"R\" (anello)", "\"r\" (tube) must be smaller than \"R\" (ring)");
            int n = Segments(c, R + r), m = Math.Max(12, Segments(new Ctx { Fn = 0 }, r));
            if (c.Fn > 0) m = Math.Max(8, c.Fn / 2);
            var s = new Solid();
            Func<int, int, Vec3> P = (i, j) =>
            {
                double u = 2 * Math.PI * i / n, v = 2 * Math.PI * j / m;
                double rr = R + r * Math.Cos(v);
                return new Vec3(rr * Math.Cos(u), rr * Math.Sin(u), r * Math.Sin(v));
            };
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    s.Add(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
            return Orient(s);
        }

        static Solid RoundedBox(IDictionary<string, object> d, Ctx c)
        {
            if (!Has(d, "size")) throw Err(c, "manca \"size\" [x, y, z]", "\"size\" [x, y, z] is missing");
            var s = V3(d["size"], c, "size", true);
            if (!(s.X > 0 && s.Y > 0 && s.Z > 0)) throw Err(c, "\"size\" deve essere positivo", "\"size\" must be positive");
            double r = Num(d, "r", 2, c);
            r = Math.Max(0, Math.Min(r, Math.Min(s.X, s.Y) / 2 - 1e-6));
            var pts = new List<double[]>();
            int q = Math.Max(2, Segments(c, r) / 4);
            double[][] corners = { new[] { s.X - r, s.Y - r, 0.0 }, new[] { r, s.Y - r, 90.0 }, new[] { r, r, 180.0 }, new[] { s.X - r, r, 270.0 } };
            foreach (var k in corners)
            {
                if (r <= 0) { pts.Add(new[] { k[0], k[1] }); continue; }
                for (int i = 0; i <= q; i++)
                {
                    double a = (k[2] + 90.0 * i / q) * Math.PI / 180;
                    pts.Add(new[] { k[0] + r * Math.Cos(a), k[1] + r * Math.Sin(a) });
                }
            }
            var solid = Extrude(pts, s.Z, 1, c);
            if (Bool(d, "center", false)) solid = solid.Transform(Mat4.Translate(-s.X / 2, -s.Y / 2, -s.Z / 2));
            return solid;
        }

        static Solid LinearExtrude(IDictionary<string, object> d, Ctx c)
        {
            double h = Pos(d, "height", Has(d, "h") ? Num(d, "h", 0, c) : 0, c);
            var pts = Points2(d, "points", c);
            double sc = Num(d, "top_scale", 1, c);   // faccia superiore più piccola (0 = piramide)
            if (sc < 0) throw Err(c, "\"top_scale\" non può essere negativo", "\"top_scale\" cannot be negative");
            var s = Extrude(pts, h, sc, c);
            if (Bool(d, "center", false)) s = s.Transform(Mat4.Translate(0, 0, -h / 2));
            return s;
        }

        static Solid Extrude(List<double[]> pts, double h, double topScale, Ctx c)
        {
            pts = Clean2(pts);
            if (pts.Count < 3) throw Err(c, "il poligono non ha area", "the polygon has no area");
            if (Area2(pts) < 0) pts.Reverse();
            var tris = Triangulate(pts);
            int n = pts.Count;
            var bot = pts.Select(p => new Vec3(p[0], p[1], 0)).ToArray();
            var top = pts.Select(p => new Vec3(p[0] * topScale, p[1] * topScale, h)).ToArray();
            var s = new Solid();
            foreach (var t in tris)
            {
                s.Add(bot[t[0]], bot[t[2]], bot[t[1]]);
                if (topScale > 0) s.Add(top[t[0]], top[t[1]], top[t[2]]);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (topScale > 0) s.Add(bot[i], bot[j], top[j], top[i]);
                else s.Add(bot[i], bot[j], top[0]);
            }
            return s;
        }

        static Solid RotateExtrude(IDictionary<string, object> d, Ctx c)
        {
            var pts = Clean2(Points2(d, "points", c));
            if (pts.Count < 3) throw Err(c, "il profilo non ha area", "the profile has no area");
            if (pts.Any(p => p[0] < -1e-9)) throw Err(c, "nel profilo [r, z] il raggio r non può essere negativo", "in the [r, z] profile the radius r cannot be negative");
            if (Area2(pts) < 0) pts.Reverse();
            double angle = Num(d, "angle", 360, c);
            if (angle == 0 || Math.Abs(angle) > 360) throw Err(c, "\"angle\" deve essere tra -360 e 360", "\"angle\" must be between -360 and 360");
            bool full = Math.Abs(Math.Abs(angle) - 360) < 1e-9;
            double maxR = pts.Max(p => p[0]);
            int n = Math.Max(3, (int)Math.Ceiling(Segments(c, maxR) * Math.Abs(angle) / 360));
            Func<double[], int, Vec3> P = (p, k) =>
            {
                double a = angle * Math.PI / 180 * k / n;
                return new Vec3(p[0] * Math.Cos(a), p[0] * Math.Sin(a), p[1]);
            };
            var s = new Solid();
            int m = pts.Count;
            for (int k = 0; k < n; k++)
                for (int i = 0; i < m; i++)
                {
                    var a = pts[i];
                    var b = pts[(i + 1) % m];
                    s.Add(P(a, k), P(a, k + 1), P(b, k + 1), P(b, k));
                }
            if (!full)
            {
                foreach (var t in Triangulate(pts))
                {
                    s.Add(P(pts[t[0]], 0), P(pts[t[1]], 0), P(pts[t[2]], 0));
                    s.Add(P(pts[t[0]], n), P(pts[t[2]], n), P(pts[t[1]], n));
                }
            }
            return Orient(s);
        }

        // Se le facce guardano verso l'interno (volume con segno negativo) le gira tutte
        static Solid Orient(Solid s)
        {
            double v = 0;
            foreach (var t in s.Triangles()) v += t[0].Dot(t[1].Cross(t[2]));
            if (v < 0) foreach (var p in s.Polygons) p.Flip();
            return s;
        }

        // --- 2D ---

        static double Area2(List<double[]> p)
        {
            double a = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var q = p[i]; var r = p[(i + 1) % p.Count];
                a += q[0] * r[1] - r[0] * q[1];
            }
            return a / 2;
        }

        // Toglie punti doppi e allineati
        static List<double[]> Clean2(List<double[]> pts)
        {
            var res = new List<double[]>();
            foreach (var p in pts)
                if (res.Count == 0 || Math.Abs(res[res.Count - 1][0] - p[0]) + Math.Abs(res[res.Count - 1][1] - p[1]) > 1e-9) res.Add(p);
            while (res.Count > 1 && Math.Abs(res[0][0] - res[res.Count - 1][0]) + Math.Abs(res[0][1] - res[res.Count - 1][1]) <= 1e-9) res.RemoveAt(res.Count - 1);
            bool changed = true;
            while (changed && res.Count >= 3)
            {
                changed = false;
                for (int i = 0; i < res.Count; i++)
                {
                    var a = res[(i + res.Count - 1) % res.Count]; var b = res[i]; var cc = res[(i + 1) % res.Count];
                    double cross = (b[0] - a[0]) * (cc[1] - a[1]) - (b[1] - a[1]) * (cc[0] - a[0]);
                    if (Math.Abs(cross) < 1e-12) { res.RemoveAt(i); changed = true; break; }
                }
            }
            return res;
        }

        // Ear clipping: triangoli (indici) di un poligono semplice in senso antiorario
        static List<int[]> Triangulate(List<double[]> p)
        {
            var idx = Enumerable.Range(0, p.Count).ToList();
            var res = new List<int[]>();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 100000)
            {
                bool cut = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    double[] a = p[ia], b = p[ib], c = p[ic];
                    double cross = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
                    if (cross <= 1e-12) continue; // angolo concavo
                    bool inside = false;
                    foreach (int k in idx)
                    {
                        if (k == ia || k == ib || k == ic) continue;
                        if (InTri(p[k], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    res.Add(new[] { ia, ib, ic });
                    idx.RemoveAt(i);
                    cut = true;
                    break;
                }
                if (!cut) break; // poligono che si interseca: si chiude a ventaglio
            }
            for (int i = 1; i + 1 < idx.Count; i++) res.Add(new[] { idx[0], idx[i], idx[i + 1] });
            return res;
        }

        static bool InTri(double[] p, double[] a, double[] b, double[] c)
        {
            double d1 = (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]);
            double d2 = (c[0] - b[0]) * (p[1] - b[1]) - (c[1] - b[1]) * (p[0] - b[0]);
            double d3 = (a[0] - c[0]) * (p[1] - c[1]) - (a[1] - c[1]) * (p[0] - c[0]);
            return d1 >= -1e-12 && d2 >= -1e-12 && d3 >= -1e-12;
        }
    }
}
