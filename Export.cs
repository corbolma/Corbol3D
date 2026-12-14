// Esportazione per la stampa: STL binario e 3MF (millimetri).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Corbol3D
{
    static class Export
    {
        public static void Stl(Solid s, string path, string name)
        {
            var tris = s.ClosedTriangles();   // senza giunzioni a T: lo slicer vede una mesh chiusa
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                var header = new byte[80];
                var hb = Encoding.ASCII.GetBytes(("Corbol3D " + (name ?? "")).Substring(0, Math.Min(79, ("Corbol3D " + (name ?? "")).Length)));
                Array.Copy(hb, header, hb.Length);
                w.Write(header);
                w.Write((uint)tris.Count);
                foreach (var t in tris)
                {
                    var n = (t[1] - t[0]).Cross(t[2] - t[0]).Unit;
                    w.Write((float)n.X); w.Write((float)n.Y); w.Write((float)n.Z);
                    foreach (var v in t) { w.Write((float)v.X); w.Write((float)v.Y); w.Write((float)v.Z); }
                    w.Write((ushort)0);
                }
            }
        }

        public static void ThreeMf(Solid s, string path, string name) { ThreeMf(s, path, name, new Vec3(0, 0, 0)); }

        // offset: spostamento di tutti i vertici (es. per mettere il pezzo al centro del piatto, appoggiato)
        public static void ThreeMf(Solid s, string path, string name, Vec3 offset)
        {
            // vertici condivisi (il 3MF li vuole indicizzati)
            var index = new Dictionary<string, int>();
            var verts = new List<Vec3>();
            var faces = new List<int[]>();
            foreach (var t in s.ClosedTriangles())
            {
                var f = new int[3];
                for (int i = 0; i < 3; i++)
                {
                    var v = t[i] + offset;
                    string key = Math.Round(v.X, 5).ToString("R", CultureInfo.InvariantCulture) + "|" + Math.Round(v.Y, 5).ToString("R", CultureInfo.InvariantCulture) + "|" + Math.Round(v.Z, 5).ToString("R", CultureInfo.InvariantCulture);
                    int k;
                    if (!index.TryGetValue(key, out k)) { k = verts.Count; verts.Add(v); index[key] = k; }
                    f[i] = k;
                }
                if (f[0] != f[1] && f[1] != f[2] && f[0] != f[2]) faces.Add(f);
            }

            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
            sb.Append("<model unit=\"millimeter\" xml:lang=\"en-US\" xmlns=\"http://schemas.microsoft.com/3dmanufacturing/core/2015/02\">\n");
            sb.Append(" <metadata name=\"Application\">Corbol3D ").Append(AppVersion.Text).Append("</metadata>\n");
            sb.Append(" <metadata name=\"Title\">").Append(System.Security.SecurityElement.Escape(name ?? "")).Append("</metadata>\n");
            sb.Append(" <resources>\n  <object id=\"1\" type=\"model\" name=\"").Append(System.Security.SecurityElement.Escape(name ?? "model")).Append("\">\n   <mesh>\n    <vertices>\n");
            foreach (var v in verts)
                sb.Append("     <vertex x=\"").Append(F(v.X)).Append("\" y=\"").Append(F(v.Y)).Append("\" z=\"").Append(F(v.Z)).Append("\"/>\n");
            sb.Append("    </vertices>\n    <triangles>\n");
            foreach (var f in faces)
                sb.Append("     <triangle v1=\"").Append(f[0]).Append("\" v2=\"").Append(f[1]).Append("\" v3=\"").Append(f[2]).Append("\"/>\n");
            sb.Append("    </triangles>\n   </mesh>\n  </object>\n </resources>\n <build>\n  <item objectid=\"1\"/>\n </build>\n</model>\n");

            if (File.Exists(path)) File.Delete(path);
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                Entry(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">\n" +
                    " <Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>\n" +
                    " <Default Extension=\"model\" ContentType=\"application/vnd.ms-package.3dmanufacturing-3dmodel+xml\"/>\n</Types>\n");
                Entry(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">\n" +
                    " <Relationship Target=\"/3D/3dmodel.model\" Id=\"rel0\" Type=\"http://schemas.microsoft.com/3dmanufacturing/2013/01/3dmodel\"/>\n</Relationships>\n");
                Entry(zip, "3D/3dmodel.model", sb.ToString());
            }
        }

        static string F(double d) { return d.ToString("0.#####", CultureInfo.InvariantCulture); }

        static void Entry(ZipArchive zip, string name, string text)
        {
            var e = zip.CreateEntry(name, CompressionLevel.Optimal);
            using (var st = e.Open())
            {
                var b = new UTF8Encoding(false).GetBytes(text);
                st.Write(b, 0, b.Length);
            }
        }
    }
}
