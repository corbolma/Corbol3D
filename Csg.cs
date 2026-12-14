// Motore geometrico di Corbol3D: solidi fatti di poligoni convessi e operazioni booleane
// (unione, differenza, intersezione) con alberi BSP, come csg.js di Evan Wallace (licenza MIT).
// Le operazioni ricorsive vanno eseguite in un thread con uno stack grande (vedi Builder.BuildAsync).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Corbol3D
{
    struct Vec3
    {
        public readonly double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }
        public static Vec3 operator *(Vec3 a, double k) { return new Vec3(a.X * k, a.Y * k, a.Z * k); }
        public double Dot(Vec3 b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public Vec3 Cross(Vec3 b) { return new Vec3(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
        public double Length { get { return Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public Vec3 Unit { get { double l = Length; return l > 0 ? this * (1 / l) : this; } }
        public Vec3 Lerp(Vec3 b, double t) { return this + (b - this) * t; }
        public override string ToString() { return X + "," + Y + "," + Z; }
    }

    class Plane
    {
        public const double Eps = 1e-5;
        public Vec3 Normal;
        public double W;
        public Plane(Vec3 n, double w) { Normal = n; W = w; }

        // null se i punti sono allineati (poligono degenere)
        public static Plane FromPoints(Vec3 a, Vec3 b, Vec3 c)
        {
            var n = (b - a).Cross(c - a);
            double l = n.Length;
            if (l < 1e-12) return null;
            n = n * (1 / l);
            return new Plane(n, n.Dot(a));
        }

        public Plane Clone() { return new Plane(Normal, W); }
        public void Flip() { Normal = -Normal; W = -W; }

        const int Coplanar = 0, Front = 1, Back = 2, Spanning = 3;

        // Divide il poligono secondo questo piano e lo mette nella lista giusta
        public void Split(Polygon p, List<Polygon> coFront, List<Polygon> coBack, List<Polygon> front, List<Polygon> back)
        {
            int n = p.V.Length, type = 0;
            var types = new int[n];
            for (int i = 0; i < n; i++)
            {
                double t = Normal.Dot(p.V[i]) - W;
                int ty = t < -Eps ? Back : t > Eps ? Front : Coplanar;
                type |= ty;
                types[i] = ty;
            }
            switch (type)
            {
                case Coplanar: (Normal.Dot(p.Plane.Normal) > 0 ? coFront : coBack).Add(p); break;
                case Front: front.Add(p); break;
                case Back: back.Add(p); break;
                default:
                    var f = new List<Vec3>(n + 1);
                    var b = new List<Vec3>(n + 1);
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        int ti = types[i], tj = types[j];
                        Vec3 vi = p.V[i], vj = p.V[j];
                        if (ti != Back) f.Add(vi);
                        if (ti != Front) b.Add(vi);
                        if ((ti | tj) == Spanning)
                        {
                            double t = (W - Normal.Dot(vi)) / Normal.Dot(vj - vi);
                            var v = vi.Lerp(vj, t);
                            f.Add(v);
                            b.Add(v);
                        }
                    }
                    if (f.Count >= 3) front.Add(new Polygon(f.ToArray(), p.Plane));
                    if (b.Count >= 3) back.Add(new Polygon(b.ToArray(), p.Plane));
                    break;
            }
        }
    }

    // Poligono convesso, vertici in senso antiorario visto da fuori
    class Polygon
    {
        public Vec3[] V;
        public Plane Plane;
        public Polygon(Vec3[] v, Plane plane) { V = v; Plane = plane; }

        // null se degenere
        public static Polygon Make(params Vec3[] v)
        {
            var clean = new List<Vec3>(v.Length);
            foreach (var p in v)
                if (clean.Count == 0 || (clean[clean.Count - 1] - p).Length > 1e-9) clean.Add(p);
            while (clean.Count > 1 && (clean[0] - clean[clean.Count - 1]).Length <= 1e-9) clean.RemoveAt(clean.Count - 1);
            if (clean.Count < 3) return null;
            Plane pl = null;
            for (int i = 2; i < clean.Count && pl == null; i++) pl = Plane.FromPoints(clean[0], clean[1], clean[i]);
            if (pl == null) return null;
            return new Polygon(clean.ToArray(), pl);
        }

        public Polygon Clone() { return new Polygon((Vec3[])V.Clone(), Plane.Clone()); }

        public void Flip()
        {
            Array.Reverse(V);
            Plane = Plane.Clone();
            Plane.Flip();
        }
    }

    class BspNode
    {
        Plane plane;
        BspNode front, back;
        List<Polygon> polygons = new List<Polygon>();

        public BspNode() { }
        public BspNode(List<Polygon> list) { Build(list); }

        public void Invert()
        {
            var stack = new Stack<BspNode>();
            stack.Push(this);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                foreach (var p in n.polygons) p.Flip();
                if (n.plane != null) n.plane.Flip();
                var t = n.front; n.front = n.back; n.back = t;
                if (n.front != null) stack.Push(n.front);
                if (n.back != null) stack.Push(n.back);
            }
        }

        // Toglie dalla lista le parti dei poligoni che stanno dentro questo solido
        public List<Polygon> ClipPolygons(List<Polygon> list)
        {
            if (plane == null) return new List<Polygon>(list);
            var f = new List<Polygon>();
            var b = new List<Polygon>();
            foreach (var p in list) plane.Split(p, f, b, f, b);
            if (front != null) f = front.ClipPolygons(f);
            if (back != null) b = back.ClipPolygons(b);
            else b.Clear();
            f.AddRange(b);
            return f;
        }

        public void ClipTo(BspNode bsp)
        {
            var stack = new Stack<BspNode>();
            stack.Push(this);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                n.polygons = bsp.ClipPolygons(n.polygons);
                if (n.front != null) stack.Push(n.front);
                if (n.back != null) stack.Push(n.back);
            }
        }

        public List<Polygon> AllPolygons()
        {
            var res = new List<Polygon>();
            var stack = new Stack<BspNode>();
            stack.Push(this);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                res.AddRange(n.polygons);
                if (n.front != null) stack.Push(n.front);
                if (n.back != null) stack.Push(n.back);
            }
            return res;
        }

        public void Build(List<Polygon> list)
        {
            var work = new Stack<KeyValuePair<BspNode, List<Polygon>>>();
            work.Push(new KeyValuePair<BspNode, List<Polygon>>(this, list));
            while (work.Count > 0)
            {
                var item = work.Pop();
                var n = item.Key;
                var ps = item.Value;
                if (ps.Count == 0) continue;
                if (n.plane == null) n.plane = ps[0].Plane.Clone();
                var f = new List<Polygon>();
                var b = new List<Polygon>();
                foreach (var p in ps) n.plane.Split(p, n.polygons, n.polygons, f, b);
                if (f.Count > 0)
                {
                    if (n.front == null) n.front = new BspNode();
                    work.Push(new KeyValuePair<BspNode, List<Polygon>>(n.front, f));
                }
                if (b.Count > 0)
                {
                    if (n.back == null) n.back = new BspNode();
                    work.Push(new KeyValuePair<BspNode, List<Polygon>>(n.back, b));
                }
            }
        }
    }

    struct Box3
    {
        public Vec3 Min, Max;
        public bool Empty;
        public static Box3 Of(IEnumerable<Polygon> ps)
        {
            double x0 = double.MaxValue, y0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue, z1 = double.MinValue;
            bool any = false;
            foreach (var p in ps)
                foreach (var v in p.V)
                {
                    any = true;
                    if (v.X < x0) x0 = v.X; if (v.X > x1) x1 = v.X;
                    if (v.Y < y0) y0 = v.Y; if (v.Y > y1) y1 = v.Y;
                    if (v.Z < z0) z0 = v.Z; if (v.Z > z1) z1 = v.Z;
                }
            if (!any) return new Box3 { Empty = true };
            return new Box3 { Min = new Vec3(x0, y0, z0), Max = new Vec3(x1, y1, z1) };
        }
        public bool Overlaps(Box3 o)
        {
            if (Empty || o.Empty) return false;
            const double e = 1e-6;
            return Min.X <= o.Max.X + e && Max.X >= o.Min.X - e && Min.Y <= o.Max.Y + e && Max.Y >= o.Min.Y - e && Min.Z <= o.Max.Z + e && Max.Z >= o.Min.Z - e;
        }
        public Vec3 Size { get { return Empty ? new Vec3(0, 0, 0) : Max - Min; } }
    }

    // Un solido: un insieme di poligoni convessi che chiude un volume
    class Solid
    {
        public List<Polygon> Polygons;
        public Solid() { Polygons = new List<Polygon>(); }
        public Solid(List<Polygon> ps) { Polygons = ps; }

        public Solid Clone() { return new Solid(Polygons.Select(p => p.Clone()).ToList()); }
        public Box3 Bounds { get { return Box3.Of(Polygons); } }

        public void Add(params Vec3[] v)
        {
            var p = Polygon.Make(v);
            if (p != null) Polygons.Add(p);
        }

        public Solid Union(Solid o)
        {
            if (o.Polygons.Count == 0) return Clone();
            if (Polygons.Count == 0) return o.Clone();
            if (!Bounds.Overlaps(o.Bounds))
            {
                var all = Clone();
                all.Polygons.AddRange(o.Clone().Polygons);
                return all;
            }
            // Stessi passi di csg.js, ma sulle liste di poligoni: l'albero BSP di ciascun solido serve solo a
            // classificare i poligoni dell'altro, e si tagliano solo quelli nella zona in cui i due solidi si
            // sovrappongono. Così i poligoni non vengono spezzettati senza motivo.
            Box3 ba = Bounds, bb = o.Bounds;
            var ta = new BspNode(Clone().Polygons);
            var tb = new BspNode(o.Clone().Polygons);
            List<Polygon> aIn, aOut, bIn, bOut;
            SplitByBox(Polygons, bb, out aIn, out aOut);
            SplitByBox(o.Polygons, ba, out bIn, out bOut);
            var res = new List<Polygon>(aOut);
            res.AddRange(tb.ClipPolygons(aIn));
            res.AddRange(bOut);
            res.AddRange(Flipped(ta.ClipPolygons(Flipped(ta.ClipPolygons(bIn)))));
            return new Solid(res);
        }

        public Solid Subtract(Solid o)
        {
            if (Polygons.Count == 0 || o.Polygons.Count == 0 || !Bounds.Overlaps(o.Bounds)) return Clone();
            Box3 ba = Bounds, bb = o.Bounds;
            var taInv = new BspNode(Clone().Polygons);
            taInv.Invert();
            var tb = new BspNode(o.Clone().Polygons);
            List<Polygon> aIn, aOut, bIn, bOut;
            SplitByBox(Polygons, bb, out aIn, out aOut);
            SplitByBox(o.Polygons, ba, out bIn, out bOut);
            var res = new List<Polygon>(aOut);
            res.AddRange(Flipped(tb.ClipPolygons(Flipped(aIn))));
            res.AddRange(taInv.ClipPolygons(Flipped(taInv.ClipPolygons(bIn))));
            return new Solid(res);
        }

        public Solid Intersect(Solid o)
        {
            if (Polygons.Count == 0 || o.Polygons.Count == 0 || !Bounds.Overlaps(o.Bounds)) return new Solid();
            Box3 ba = Bounds, bb = o.Bounds;
            var taInv = new BspNode(Clone().Polygons);
            taInv.Invert();
            var tbInv = new BspNode(o.Clone().Polygons);
            tbInv.Invert();
            List<Polygon> aIn, aOut, bIn, bOut;
            SplitByBox(Polygons, bb, out aIn, out aOut);
            SplitByBox(o.Polygons, ba, out bIn, out bOut);
            var res = Flipped(tbInv.ClipPolygons(Flipped(aIn)));
            res.AddRange(Flipped(taInv.ClipPolygons(Flipped(taInv.ClipPolygons(bIn)))));
            return new Solid(res);
        }

        static List<Polygon> Flipped(IEnumerable<Polygon> ps)
        {
            var r = ps.Select(p => p.Clone()).ToList();
            foreach (var p in r) p.Flip();
            return r;
        }

        // Poligoni che toccano il riquadro (vanno confrontati con l'altro solido) e quelli che ne sono fuori
        static void SplitByBox(List<Polygon> ps, Box3 box, out List<Polygon> inside, out List<Polygon> outside)
        {
            inside = new List<Polygon>();
            outside = new List<Polygon>();
            foreach (var p in ps)
                (box.Overlaps(Box3.Of(new[] { p })) ? inside : outside).Add(p);
        }

        public Solid Transform(Mat4 m)
        {
            bool flip = m.Determinant < 0;
            var res = new Solid();
            foreach (var p in Polygons)
            {
                var v = p.V.Select(m.Apply).ToArray();
                if (flip) Array.Reverse(v);
                var q = Polygon.Make(v);
                if (q != null) res.Polygons.Add(q);
            }
            return res;
        }

        // Triangoli (a ventaglio: i poligoni sono convessi)
        public List<Vec3[]> Triangles()
        {
            var res = new List<Vec3[]>();
            foreach (var p in Polygons)
                for (int i = 2; i < p.V.Length; i++)
                    res.Add(new[] { p.V[0], p.V[i - 1], p.V[i] });
            return res;
        }

        // Triangoli per la stampa (STL, 3MF, G-code). Il CSG con BSP lascia delle «giunzioni a T»: quando divide una
        // faccia, i vertici nuovi cadono a metà del lato del poligono accanto, che però non li ha. A vederla la mesh
        // è chiusa, per lo slicer invece ha delle fessure e può perdere interi strati (PrusaSlicer: «There is an object
        // with no extrusions in the first layer» su un cubo con una lettera incisa sul fianco).
        // Qui ogni vertice che sta su un lato viene inserito anche in quel lato; i poligoni toccati si dividono
        // a ventaglio dal baricentro (sono convessi), così nessun triangolo viene degenere.
        public List<Vec3[]> ClosedTriangles()
        {
            const double Tol = 1e-4;   // mm: molto sotto la risoluzione di stampa, molto sopra l'errore numerico
            if (Polygons.Count == 0) return new List<Vec3[]>();
            var b = Bounds;
            double h = Math.Max(Math.Max(b.Max.X - b.Min.X, b.Max.Y - b.Min.Y), b.Max.Z - b.Min.Z) / 64;
            if (h < 0.05) h = 0.05;

            // vertici distinti in una griglia, per trovare in fretta quelli vicini a un lato
            var seen = new HashSet<VKey>();
            var grid = new Dictionary<VKey, List<Vec3>>();
            Func<double, double, long> cell = (v, o) => (long)Math.Floor((v - o) / h);
            foreach (var p in Polygons)
                foreach (var v in p.V)
                {
                    if (!seen.Add(VKey.Of(v, Tol))) continue;
                    var c = new VKey(cell(v.X, b.Min.X), cell(v.Y, b.Min.Y), cell(v.Z, b.Min.Z));
                    List<Vec3> l;
                    if (!grid.TryGetValue(c, out l)) grid[c] = l = new List<Vec3>();
                    l.Add(v);
                }

            var res = new List<Vec3[]>();
            var ring = new List<Vec3>();
            var on = new List<KeyValuePair<double, Vec3>>();
            foreach (var p in Polygons)
            {
                ring.Clear();
                int n = p.V.Length;
                for (int i = 0; i < n; i++)
                {
                    Vec3 a = p.V[i], e = p.V[(i + 1) % n], d = e - a;
                    ring.Add(a);
                    double len2 = d.Dot(d);
                    if (len2 < Tol * Tol) continue;
                    double len = Math.Sqrt(len2);
                    on.Clear();
                    long x0 = cell(Math.Min(a.X, e.X) - Tol, b.Min.X), x1 = cell(Math.Max(a.X, e.X) + Tol, b.Min.X);
                    long y0 = cell(Math.Min(a.Y, e.Y) - Tol, b.Min.Y), y1 = cell(Math.Max(a.Y, e.Y) + Tol, b.Min.Y);
                    long z0 = cell(Math.Min(a.Z, e.Z) - Tol, b.Min.Z), z1 = cell(Math.Max(a.Z, e.Z) + Tol, b.Min.Z);
                    for (long x = x0; x <= x1; x++)
                        for (long y = y0; y <= y1; y++)
                            for (long z = z0; z <= z1; z++)
                            {
                                List<Vec3> l;
                                if (!grid.TryGetValue(new VKey(x, y, z), out l)) continue;
                                foreach (var q in l)
                                {
                                    double t = (q - a).Dot(d) / len2;
                                    // strettamente dentro il lato, non sugli estremi, e sulla retta
                                    if (t * len <= Tol || (1 - t) * len <= Tol) continue;
                                    if ((a + d * t - q).Length > Tol) continue;
                                    on.Add(new KeyValuePair<double, Vec3>(t, q));
                                }
                            }
                    if (on.Count > 1) on.Sort((u, w) => u.Key.CompareTo(w.Key));
                    foreach (var kv in on) ring.Add(kv.Value);
                }

                if (ring.Count == n)
                {
                    for (int i = 2; i < n; i++) res.Add(new[] { p.V[0], p.V[i - 1], p.V[i] });
                    continue;
                }
                var cen = new Vec3(0, 0, 0);
                foreach (var v in ring) cen = cen + v;
                cen = cen * (1.0 / ring.Count);
                for (int i = 0; i < ring.Count; i++) res.Add(new[] { cen, ring[i], ring[(i + 1) % ring.Count] });
            }
            return res;
        }

        // Chiave intera di un punto (o di una cella della griglia)
        struct VKey : IEquatable<VKey>
        {
            readonly long x, y, z;
            public VKey(long x, long y, long z) { this.x = x; this.y = y; this.z = z; }
            public static VKey Of(Vec3 v, double step) { return new VKey((long)Math.Round(v.X / step), (long)Math.Round(v.Y / step), (long)Math.Round(v.Z / step)); }
            public bool Equals(VKey o) { return x == o.x && y == o.y && z == o.z; }
            public override bool Equals(object o) { return o is VKey && Equals((VKey)o); }
            public override int GetHashCode() { unchecked { return (int)(x * 73856093 ^ y * 19349663 ^ z * 83492791); } }
        }

        // Volume in mm³ (teorema della divergenza)
        public double Volume()
        {
            double v = 0;
            foreach (var t in Triangles()) v += t[0].Dot(t[1].Cross(t[2]));
            return Math.Abs(v) / 6;
        }
    }

    // Trasformazione affine (righe 0..2 di una matrice 4x4)
    struct Mat4
    {
        public double M00, M01, M02, M03, M10, M11, M12, M13, M20, M21, M22, M23;

        public static readonly Mat4 Identity = new Mat4 { M00 = 1, M11 = 1, M22 = 1 };

        public Vec3 Apply(Vec3 v)
        {
            return new Vec3(M00 * v.X + M01 * v.Y + M02 * v.Z + M03,
                            M10 * v.X + M11 * v.Y + M12 * v.Z + M13,
                            M20 * v.X + M21 * v.Y + M22 * v.Z + M23);
        }

        public double Determinant
        {
            get { return M00 * (M11 * M22 - M12 * M21) - M01 * (M10 * M22 - M12 * M20) + M02 * (M10 * M21 - M11 * M20); }
        }

        // a * b: prima b, poi a
        public static Mat4 operator *(Mat4 a, Mat4 b)
        {
            return new Mat4
            {
                M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20,
                M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21,
                M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22,
                M03 = a.M00 * b.M03 + a.M01 * b.M13 + a.M02 * b.M23 + a.M03,
                M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20,
                M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21,
                M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22,
                M13 = a.M10 * b.M03 + a.M11 * b.M13 + a.M12 * b.M23 + a.M13,
                M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20,
                M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21,
                M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22,
                M23 = a.M20 * b.M03 + a.M21 * b.M13 + a.M22 * b.M23 + a.M23,
            };
        }

        public static Mat4 Translate(double x, double y, double z) { var m = Identity; m.M03 = x; m.M13 = y; m.M23 = z; return m; }
        public static Mat4 Scale(double x, double y, double z) { return new Mat4 { M00 = x, M11 = y, M22 = z }; }

        public static Mat4 RotX(double deg)
        {
            double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return new Mat4 { M00 = 1, M11 = c, M12 = -s, M21 = s, M22 = c };
        }
        public static Mat4 RotY(double deg)
        {
            double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return new Mat4 { M00 = c, M02 = s, M11 = 1, M20 = -s, M22 = c };
        }
        public static Mat4 RotZ(double deg)
        {
            double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return new Mat4 { M00 = c, M01 = -s, M10 = s, M11 = c, M22 = 1 };
        }

        // Specchio rispetto al piano passante per l'origine con normale n
        public static Mat4 Mirror(Vec3 n)
        {
            n = n.Unit;
            return new Mat4
            {
                M00 = 1 - 2 * n.X * n.X, M01 = -2 * n.X * n.Y, M02 = -2 * n.X * n.Z,
                M10 = -2 * n.Y * n.X, M11 = 1 - 2 * n.Y * n.Y, M12 = -2 * n.Y * n.Z,
                M20 = -2 * n.Z * n.X, M21 = -2 * n.Z * n.Y, M22 = 1 - 2 * n.Z * n.Z
            };
        }
    }
}
