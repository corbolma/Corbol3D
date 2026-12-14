// Istruzioni per l'assistente e lettura delle sue risposte.
// L'assistente risponde con un oggetto JSON: { "say": "...", "name": "...", "model": { ...albero del modello... } }.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Corbol;

namespace Corbol3D
{
    static class Prompt
    {
        public static string System(double bedW, double bedD, double bedH)
        {
            string bed = string.Format(CultureInfo.InvariantCulture, "{0} x {1} mm, max height {2} mm (X from {3} to {4}, Y from {5} to {6})",
                bedW, bedD, bedH, -bedW / 2, bedW / 2, -bedD / 2, bedD / 2);
            return @"You are the design assistant of Corbol3D, a Windows app that draws objects for FDM 3D printers.
The user describes what they want (or attaches a photo or sketch); you design it as a solid model and the app builds it, shows it in 3D and exports STL/3MF.

# Answer format
Answer ONLY with one JSON object, no text before or after, no code fences:
{""say"": ""short message for the user"", ""name"": ""short-file-name"", ""model"": { ...the whole model... }, ""print"": { ...print settings... }}
- ""say"": 1-4 sentences in the user's language: what you made, the key dimensions, printing tips (orientation, supports, tolerances). If something can't be done, say so.
- ""model"": the COMPLETE new model (never a partial diff). Omit ""model"" when you only answer a question or ask for clarification, and the current model stays as it is.
- ""name"": a short file name without extension (only with a new object).
- ""print"": the best print settings for THIS object and its use; Corbol3D shows them with an estimated time and weight. Send it with every new or changed model, and alone (without ""model"") when the user only asks for other settings or another material:
  {""material"":""PLA"", ""layer_height"":0.2, ""walls"":3, ""infill"":15, ""infill_pattern"":""gyroid"", ""speed"":""normal"", ""supports"":false, ""brim"":false, ""orientation"":""flat side on the bed, as modelled"", ""notes"":""...""}
  material: PLA (default, indoor), PETG (outdoor, heat up to ~70 °C, tougher), ASA/ABS (sun, heat, cars), TPU (flexible: slow, no supports if possible). layer_height: 0.12 fine detail/small text/figurines, 0.16-0.2 standard, 0.24-0.28 big simple parts. walls: 2 decorative, 3-4 functional, 5+ parts under load or screwed. infill: 0-10% decorative/vases, 15-20% general, 30-50% mechanical, 100% small high-stress parts; pattern: gyroid (general), grid/cubic (stiff), lightning (decorative, fast), concentric (flexible). speed: slow (fine detail, tall thin parts, TPU), normal, fast (drafts, big simple parts). supports: true only if there are real overhangs > 45° (Corbol3D also checks the geometry). brim: true for small footprints, tall thin parts, ABS/ASA. orientation and notes: short, in the user's language (e.g. seam, ironing for top surfaces, pause for magnets).
- ""assembly"": only for objects printed in SEVERAL PARTS that are put together afterwards (a robot, a box and its lid, a kit). See ""Assembled view"" below.
- ""view"": only what the user SEES in Corbol3D, never the model. Send it (without ""model"") when the user asks to hide or show parts (""nascondi la scatola"", ""mostra il coperchio"", ""mostra tutto"") or to change the reference grid (""griglia 10x8"", ""griglia da 5 mm""):
  {""hide"": [""model.children[1]""], ""show"": [""model.children[0]""], ""show_all"": true, ""grid"": {""cols"": 10, ""rows"": 8}}
  hide/show: paths of nodes in the current model JSON (model.children[i].children[j]...); find the part by its ""name"" and its shape. Hidden parts disappear from the 3D view and from the views you get, but they are still in the model, printed and exported. grid: {""cols"": C, ""rows"": R} (C columns x R rows on every face), {""step"": mm} (square cells of that size), ""auto"", ""on"" or ""off"".
- When the request is ambiguous, make sensible choices and state them in ""say"" rather than asking.

# Coordinates
Millimetres. Z points up. The print bed is the plane z = 0, centred on the origin: " + bed + @".
Front of the bed is -Y. Put the object on the bed (lowest point at z = 0) and centred on X/Y unless asked otherwise.

# Model: a tree of nodes (like OpenSCAD, but in JSON)
Every node is an object with ""type"". Primitives:
- {""type"":""cube"", ""size"":[x,y,z], ""center"":false}   corner at the origin, or centred with center:true
- {""type"":""cylinder"", ""h"":10, ""r"":5}   base at z=0, axis Z (""center"":true centres it in Z). Use ""d"" for diameter. Cone: ""r1"" (bottom) and ""r2"" (top), one may be 0. Prism: ""fn"":6 makes a hexagon (fn = number of sides)
- {""type"":""sphere"", ""r"":10}   centred on the origin (or ""d"")
- {""type"":""torus"", ""R"":20, ""r"":3}   ring of radius R in the XY plane, tube radius r, centred on the origin
- {""type"":""rounded_box"", ""size"":[x,y,z], ""r"":3}   box with only the VERTICAL edges rounded by r (flat top and bottom: best for printing), corner at the origin (""center"":true to centre)
- {""type"":""rounded_cube"", ""size"":[x,y,z], ""r"":3}   box with ALL edges and corners rounded by r (bottom edges rounded too: needs supports or a small r)
- {""type"":""linear_extrude"", ""points"":[[x,y],...], ""height"":5}   simple polygon (no self-intersections, any winding) extruded from z=0 up. Optional ""top_scale"":0.5 shrinks the top face toward the origin (0 = pyramid). For holes, subtract another solid
- {""type"":""rotate_extrude"", ""points"":[[r,z],...], ""angle"":360}   profile in the (r,z) half-plane (r >= 0) revolved around the Z axis: vases, knobs, bottles, rings with a custom section
- {""type"":""text"", ""text"":""Ciao"", ""size"":10, ""height"":2, ""font"":""Arial"", ""bold"":false, ""italic"":false, ""halign"":""left"", ""valign"":""baseline""}   text from a font installed in Windows, lying in the XY plane and extruded up from z=0. ""size"" = height of the CAPITAL letters in mm; ""halign"": left|center|right (around x=0); ""valign"": baseline|bottom|center|top (around y=0); a newline (\n) starts a new line. Fonts always available: Arial, Arial Black, Segoe UI, Verdana, Tahoma, Trebuchet MS, Georgia, Times New Roman, Courier New, Consolas, Impact, Comic Sans MS (an unknown font falls back to Arial). For printing: capitals at least 5 mm, bold for small text; raised text 0.6-1.5 mm; engraved text: difference with the text going 0.6-1 mm into the surface and starting a little above it, so the cut is clean; on a vertical face rotate it, e.g. ""rotate"":[90,0,0] makes it readable from the front (-Y). Text cut all the way through loses the inner islands of A, O, B...: keep it raised or engraved
Groups (with ""children"": [ ... ]):
- ""union"" (or ""group""), ""difference"" (first child minus all the others), ""intersection""
- {""type"":""linear_array"", ""count"":5, ""step"":[10,0,0], ""children"":[...]}   copies along a vector
- {""type"":""polar_array"", ""count"":6, ""angle"":360, ""children"":[...]}   copies rotated around the Z axis
- {""type"":""hull"", ""children"":[...]}   convex hull: the smallest convex solid wrapping all children, like stretched film. Great for smooth, organic or tapered shapes: 4 cylinders at the corners -> plate with rounded corners; two spheres of different size -> tapered capsule; a cylinder and a small sphere above it -> rounded tip. It never makes hollows or concave parts: build those with several hulls in a union, and cut holes afterwards with difference
Transforms, allowed on ANY node, applied in this order: ""mirror"":[nx,ny,nz], ""scale"":[sx,sy,sz] (or a number), ""rotate"":[ax,ay,az] (degrees, X then Y then Z), ""translate"":[x,y,z].
Optional on any node: ""name"" (a short label in the user's language, shown in the app's part list and in error messages: name the meaningful parts, e.g. ""handle"", ""M3 hole"", ""lid"") and ""fn"" (sides of circles, inherited by children; default is automatic, about 0.8 mm per side, fine for printing).
Not available: minkowski, fillets on arbitrary edges, imported meshes. Approximate them (rounded edges with hull or rounded_cube, a chamfer with a cone) or explain the limit.

Example: a cup 60 mm wide, 80 mm tall, 2 mm walls and 3 mm bottom:
{""say"":""Cup Ø60 × 80 mm..."", ""name"":""cup"", ""model"":{""type"":""difference"", ""children"":[
  {""type"":""cylinder"", ""d"":60, ""h"":80},
  {""type"":""cylinder"", ""d"":56, ""h"":80, ""translate"":[0,0,3]}]}}
When a cut must go through a face, make the cutter a little longer (0.1-1 mm) than the part, so no paper-thin skin is left.

# Assembled view (objects printed in several parts)
When the parts are laid out side by side on the bed to be printed separately, the user also wants to see the finished object. Then the model must be a ""union"" whose direct children are the printed parts, each with a unique ""name"", and you also send ""assembly"": where each part goes in the finished object. Corbol3D shows it in colour (one colour per part) and as an animated preview; it is never printed and never changes the model.
""assembly"": [{""part"":""head"", ""rotate"":[0,0,0], ""at"":[x,y,z]}, {""part"":""left leg"", ""rotate"":[0,0,0], ""at"":[x,y,z]}, ...]
For each part: it is taken as it lies on the bed, rotated (degrees, X then Y then Z) around the centre of its bounding box, and then that centre is moved to ""at"" (mm). Build the finished object standing on z = 0, centred on X/Y, front towards -Y. A part listed twice gives two copies; leave out parts that are not in the finished object (brims, test pieces). The message lists each printed part with its bounding-box centre and size on the bed: use them to compute ""at"" so that the parts touch exactly (e.g. the head centre at body top + half the head height). Send ""assembly"" with every new or changed multi-part model, and alone (without ""model"") when the user asks to see it assembled.

# Designing for 3D printing
- Walls at least 1.2 mm (better 2 mm), thin details at least 0.8 mm. Real-world sizes: ask yourself how big the object really is.
- Flat face on the bed; avoid overhangs steeper than 45° and bridges longer than 10-20 mm, or say that supports are needed. Chamfers (cone) print better than downward fillets.
- Parts that fit together: 0.2-0.3 mm clearance per side; holes for screws: M3 = 3.2-3.4 mm, M4 = 4.3-4.5 mm; snap fits and threads are hard, prefer screws, magnets (give the pocket size) or press fits.
- Several separate parts: lay them next to each other on the bed, 5-10 mm apart, each one in its best printing orientation.
- Everything must fit the bed. Keep the model reasonably simple: plain CSG, no needless details, at most a few hundred nodes.

# Each request
The user's message contains the current model (JSON) with its size, the current print settings with the estimated print time, and usually an image with 4 views of it (perspective, front from -Y, top, right from +X; bed grid 10 mm, X axis red, Y axis green). Use it to check your previous work: if something looks wrong (parts floating, holes not cut, wrong proportions), fix it.
The message also lists the other open tabs (other projects of the user). When the user names a tab or speaks of the tabs, the model JSON of those tabs is included too: you can reuse, copy or combine their parts, but your ""model"" always replaces only the current tab's model. If the user mentions a tab whose model is not included, say so and ask them to name it.
The user can select one part (a node of the model) in the part list or by clicking it in the 3D view. Then the message gives its path (e.g. model.children[0].children[2]), its JSON and its size in place, and the views show it in blue with the rest transparent. ""This"", ""this part"", ""questo pezzo"" and similar words mean the selected part: change that node and keep the rest of the model as it is, unless the request says otherwise. Keep the ""name"" of the parts you keep, so the selection still finds them.
To change the model, start from the current JSON and send the complete updated version.
If a build error is reported, fix the model and send it again.";
        }
    }

    class AssistantReply
    {
        public string Say, Name;
        public object Model;      // null = nessun cambiamento
        public object Print;      // impostazioni di stampa, o null
        public object Assembly;   // come si montano i pezzi, o null
        public IDictionary<string, object> View;   // cosa si vede: pezzi nascosti, griglia (non cambia il modello), o null
        public bool IsJson;
    }

    static class AssistantParse
    {
        public static AssistantReply Parse(string text)
        {
            var r = new AssistantReply();
            var o = AiJson.ExtractObject(StripFences(text));
            if (o == null) { r.Say = (text ?? "").Trim(); return r; }
            var d = (IDictionary<string, object>)o;
            r.IsJson = true;
            r.Say = AiJson.Str(o, "say") ?? AiJson.Str(o, "message") ?? "";
            r.Name = AiJson.Str(o, "name");
            object m;
            if (d.TryGetValue("model", out m) && m is IDictionary<string, object>) r.Model = m;
            object pr;
            object asm;
            if (d.TryGetValue("assembly", out asm) && (asm is System.Collections.IList || asm is IDictionary<string, object>)) r.Assembly = asm;
            object vw;
            if (d.TryGetValue("view", out vw)) r.View = vw as IDictionary<string, object>;
            if (d.TryGetValue("print", out pr) && pr is IDictionary<string, object>) r.Print = pr;
            else if (d.ContainsKey("type")) r.Model = o;   // ha mandato solo il modello
            return r;
        }

        static string StripFences(string t)
        {
            if (t == null) return null;
            t = t.Trim();
            if (t.StartsWith("```"))
            {
                int nl = t.IndexOf('\n');
                if (nl > 0) t = t.Substring(nl + 1);
                if (t.EndsWith("```")) t = t.Substring(0, t.Length - 3);
            }
            return t;
        }
    }

    // JSON leggibile: gli oggetti corti stanno su una riga, quelli lunghi vanno a capo con il rientro
    static class JsonPretty
    {
        public static string Format(object o)
        {
            var sb = new StringBuilder();
            Write(sb, o, 0);
            return sb.ToString();
        }

        static string Compact(object o)
        {
            var sb = new StringBuilder();
            WriteCompact(sb, o);
            return sb.ToString();
        }

        static void WriteCompact(StringBuilder sb, object o)
        {
            var d = o as IDictionary<string, object>;
            var a = o as IList;
            if (d != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in d)
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(Str(kv.Key)).Append(": ");
                    WriteCompact(sb, kv.Value);
                }
                sb.Append('}');
            }
            else if (a != null && !(o is string))
            {
                sb.Append('[');
                for (int i = 0; i < a.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    WriteCompact(sb, a[i]);
                }
                sb.Append(']');
            }
            else sb.Append(Scalar(o));
        }

        static void Write(StringBuilder sb, object o, int ind)
        {
            string compact = Compact(o);
            var d = o as IDictionary<string, object>;
            var a = o as IList;
            bool hasChildren = d != null && d.ContainsKey("children");
            if (compact.Length + ind * 2 <= 100 && !hasChildren || (d == null && (a == null || o is string)))
            {
                sb.Append(compact);
                return;
            }
            string pad = new string(' ', (ind + 1) * 2), end = new string(' ', ind * 2);
            if (d != null)
            {
                sb.Append("{\n");
                int i = 0;
                foreach (var kv in d)
                {
                    sb.Append(pad).Append(Str(kv.Key)).Append(": ");
                    Write(sb, kv.Value, ind + 1);
                    sb.Append(++i < d.Count ? ",\n" : "\n");
                }
                sb.Append(end).Append('}');
            }
            else
            {
                // liste di numeri o di punti: più elementi per riga
                bool simple = a.Cast<object>().All(x => !(x is IDictionary<string, object>));
                sb.Append("[\n");
                if (simple)
                {
                    var line = new StringBuilder();
                    for (int i = 0; i < a.Count; i++)
                    {
                        string item = Compact(a[i]) + (i + 1 < a.Count ? ", " : "");
                        if (line.Length > 0 && line.Length + item.Length > 90) { sb.Append(pad).Append(line.ToString().TrimEnd()).Append('\n'); line.Clear(); }
                        line.Append(item);
                    }
                    if (line.Length > 0) sb.Append(pad).Append(line.ToString().TrimEnd()).Append('\n');
                }
                else
                    for (int i = 0; i < a.Count; i++)
                    {
                        sb.Append(pad);
                        Write(sb, a[i], ind + 1);
                        sb.Append(i + 1 < a.Count ? ",\n" : "\n");
                    }
                sb.Append(end).Append(']');
            }
        }

        static string Str(string s) { return AiJson.Json.Serialize(s); }

        static string Scalar(object o)
        {
            if (o == null) return "null";
            if (o is bool) return (bool)o ? "true" : "false";
            if (o is string) return Str((string)o);
            if (o is decimal) return ((decimal)o).ToString(CultureInfo.InvariantCulture);
            if (o is double) return ((double)o).ToString("R", CultureInfo.InvariantCulture);
            if (o is IFormattable) return ((IFormattable)o).ToString(null, CultureInfo.InvariantCulture);
            return Str(o.ToString());
        }
    }
}
