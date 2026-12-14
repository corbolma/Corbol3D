// Inviluppo convesso 3D (hull): il solido convesso più piccolo che contiene tutti i punti,
// come una pellicola tesa attorno ai pezzi. Algoritmo incrementale: si parte da un tetraedro e si
// aggiunge un punto alla volta, sostituendo le facce che il punto "vede" con un cono di facce nuove.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Corbol3D
{
    static class Hull
    {
        class Face
        {
            public int A, B, C;
            public Vec3 N;
            public double W;
            public bool Dead;
        }

        // null se i punti non racchiudono un volume (tutti sullo stesso piano o sulla stessa retta)
        public static Solid Of(IEnumerable<Vec3> input, CancellationToken cancel)
        {
            // punti senza doppioni
            var seen = new HashSet<Tuple<long, long, long>>();
            var p = new List<Vec3>();
            foreach (var v in input)
                if (seen.Add(Tuple.Create((long)Math.Round(v.X * 1e6), (long)Math.Round(v.Y * 1e6), (long)Math.Round(v.Z * 1e6)))) p.Add(v);
            if (p.Count < 4) return null;

            var box = new Box3 { Min = new Vec3(p.Min(v => v.X), p.Min(v => v.Y), p.Min(v => v.Z)), Max = new Vec3(p.Max(v => v.X), p.Max(v => v.Y), p.Max(v => v.Z)) };
            double ext = Math.Max(box.Size.X, Math.Max(box.Size.Y, box.Size.Z));
            if (ext <= 0) return null;
            double eps = ext * 1e-9 + 1e-12;

            // tetraedro iniziale con punti il più possibile lontani tra loro
            int i0 = 0;
            for (int i = 1; i < p.Count; i++) if (p[i].X < p[i0].X) i0 = i;
            int i1 = ArgMax(p, v => (v - p[i0]).Length);
            var dir = (p[i1] - p[i0]).Unit;
            int i2 = ArgMax(p, v => { var d = v - p[i0]; return (d - dir * d.Dot(dir)).Length; });
            var n0 = (p[i1] - p[i0]).Cross(p[i2] - p[i0]);
            if (n0.Length < eps * ext) return null;
            n0 = n0.Unit;
            int i3 = ArgMax(p, v => Math.Abs((v - p[i0]).Dot(n0)));
            if (Math.Abs((p[i3] - p[i0]).Dot(n0)) < eps * 10) return null;

            var centroid = (p[i0] + p[i1] + p[i2] + p[i3]) * 0.25;
            var faces = new List<Face>();
            foreach (var t in new[] { new[] { i0, i1, i2 }, new[] { i0, i1, i3 }, new[] { i0, i2, i3 }, new[] { i1, i2, i3 } })
            {
                var f = Make(p, t[0], t[1], t[2]);
                if (f.N.Dot(centroid) - f.W > 0) f = Make(p, t[0], t[2], t[1]);   // la normale deve guardare fuori
                faces.Add(f);
            }

            // gli altri punti, prima i più lontani dal centro (così quelli interni si scartano subito)
            var order = Enumerable.Range(0, p.Count).Where(i => i != i0 && i != i1 && i != i2 && i != i3)
                                  .OrderByDescending(i => (p[i] - centroid).Length).ToList();
            long n = p.Count;
            int alive = faces.Count;
            foreach (int idx in order)
            {
                cancel.ThrowIfCancellationRequested();
                var pt = p[idx];
                var visible = new List<Face>();
                foreach (var f in faces)
                    if (!f.Dead && f.N.Dot(pt) - f.W > eps) visible.Add(f);
                if (visible.Count == 0) continue;   // punto interno

                var edges = new HashSet<long>();
                foreach (var f in visible) { edges.Add(f.A * n + f.B); edges.Add(f.B * n + f.C); edges.Add(f.C * n + f.A); }
                var added = new List<Face>();
                foreach (var f in visible)
                {
                    f.Dead = true;
                    alive--;
                    // spigoli dell'orizzonte: quelli che separano una faccia visibile da una non visibile
                    if (!edges.Contains(f.B * n + f.A)) added.Add(Make(p, f.A, f.B, idx));
                    if (!edges.Contains(f.C * n + f.B)) added.Add(Make(p, f.B, f.C, idx));
                    if (!edges.Contains(f.A * n + f.C)) added.Add(Make(p, f.C, f.A, idx));
                }
                faces.AddRange(added);
                alive += added.Count;
                if (faces.Count > 2 * alive + 64) faces = faces.Where(f => !f.Dead).ToList();
            }

            var s = new Solid();
            foreach (var f in faces)
                if (!f.Dead) s.Add(p[f.A], p[f.B], p[f.C]);
            return s;
        }

        static Face Make(List<Vec3> p, int a, int b, int c)
        {
            var nn = (p[b] - p[a]).Cross(p[c] - p[a]).Unit;
            return new Face { A = a, B = b, C = c, N = nn, W = nn.Dot(p[a]) };
        }

        static int ArgMax(List<Vec3> p, Func<Vec3, double> f)
        {
            int best = 0;
            double bv = double.MinValue;
            for (int i = 0; i < p.Count; i++)
            {
                double v = f(p[i]);
                if (v > bv) { bv = v; best = i; }
            }
            return best;
        }
    }
}
