// Vista 3D di Corbol3D: un Viewport3D di WPF dentro la finestra WinForms (ElementHost).
// Trascina con il tasto sinistro per ruotare, con il destro o la rotellina premuta per spostare,
// rotellina per lo zoom, doppio clic per inquadrare il modello. Il piano di stampa ha una griglia di 10 mm.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using SD = System.Drawing;

namespace Corbol3D
{
    class Viewer3D : ElementHost
    {
        public enum View { Iso, Front, Top, Right, Back, Left }

        readonly Grid root = new Grid();
        readonly Viewport3D viewport = new Viewport3D();
        readonly PerspectiveCamera camera = new PerspectiveCamera { FieldOfView = 35, NearPlaneDistance = 0.5, FarPlaneDistance = 100000 };
        readonly DirectionalLight headLight = new DirectionalLight(Color.FromRgb(170, 170, 170), new Vector3D(0, 1, -1));
        readonly ModelVisual3D sceneVisual = new ModelVisual3D();
        readonly Canvas overlay = new Canvas { IsHitTestVisible = false, ClipToBounds = true };   // quote sopra il 3D

        Model3D modelGeometry, bedGeometry;
        Model3D partGeometry, ghostGeometry;   // pezzo selezionato (blu) e il resto del modello semitrasparente
        bool partOnly;
        bool showDims = true;
        Rect3D modelBounds = Rect3D.Empty, partBounds = Rect3D.Empty;
        double bedW = 220, bedD = 220;

        Point3D target = new Point3D(0, 0, 20);
        double distance = 400, yaw = -60, pitch = 28;

        public static readonly Color ModelColor = Color.FromRgb(255, 140, 40);

        public Viewer3D()
        {
            root.Background = new LinearGradientBrush(Color.FromRgb(236, 240, 245), Color.FromRgb(200, 208, 218), 90);
            root.Children.Add(viewport);
            root.Children.Add(overlay);
            root.SizeChanged += delegate { UpdateOverlay(); };
            viewport.Camera = camera;
            var lights = new Model3DGroup();
            lights.Children.Add(new AmbientLight(Color.FromRgb(80, 80, 80)));
            lights.Children.Add(new DirectionalLight(Color.FromRgb(110, 110, 110), new Vector3D(-0.3, 0.5, -1)));
            lights.Children.Add(headLight);
            viewport.Children.Add(new ModelVisual3D { Content = lights });
            viewport.Children.Add(sceneVisual);
            Child = root;

            root.MouseDown += OnMouseDown;
            root.MouseMove += OnMouseMove;
            root.MouseUp += OnMouseUp;
            root.MouseWheel += OnMouseWheel;
            SetBed(220, 220);
            UpdateCamera();
        }

        // --- scena ---

        public void SetBed(double w, double d)
        {
            bedW = w; bedD = d;
            bedGeometry = MakeBed(w, d);
            RefreshScene();
        }

        public void SetModel(Model3D geometry, Rect3D bounds)
        {
            modelGeometry = geometry;
            modelBounds = bounds;
            ghostGeometry = MakeGhost(geometry);
            RefreshScene();
            UpdateOverlay();
        }

        // Pezzo selezionato: si vede in blu, il resto del modello diventa trasparente (o sparisce con PartOnly).
        // Le quote misurano il pezzo. null = nessuna selezione.
        public void SetPart(Model3D geometry, Rect3D bounds)
        {
            partGeometry = geometry;
            partBounds = geometry != null ? bounds : Rect3D.Empty;
            RefreshScene();
            UpdateOverlay();
        }

        public bool PartOnly
        {
            get { return partOnly; }
            set { partOnly = value; RefreshScene(); }
        }

        public bool HasPart { get { return partGeometry != null; } }

        static Model3D MakeGhost(Model3D geometry)
        {
            var gm = geometry as GeometryModel3D;
            if (gm == null) return null;
            var mat = new DiffuseMaterial(new SolidColorBrush(Color.FromArgb(70, 255, 150, 60)));
            var g = new GeometryModel3D(gm.Geometry, mat);
            g.Freeze();
            return g;
        }

        // Clic (senza trascinare) su un punto del modello: il punto in mm, o null se si è cliccato fuori
        public event Action<Point3D?> Picked;

        // --- quote (misurino): larghezza X, profondità Y e altezza Z del pezzo, sugli spigoli verso chi guarda ---

        public bool ShowDims
        {
            get { return showDims; }
            set { showDims = value; UpdateOverlay(); }
        }

        public static readonly Color PartColor = Color.FromRgb(40, 110, 230);

        static readonly Color DimX = Color.FromRgb(200, 40, 40), DimY = Color.FromRgb(30, 140, 50), DimZ = Color.FromRgb(30, 90, 200);

        void UpdateOverlay()
        {
            overlay.Children.Clear();
            var b = partGeometry != null ? partBounds : modelBounds;
            if (b.IsEmpty || b.SizeX + b.SizeY + b.SizeZ <= 0 || root.ActualWidth < 10) return;
            if (!showDims && !showGrid) return;
            var tr = sceneVisual.TransformToAncestor(viewport);
            if (tr == null) return;
            if (showGrid) DrawGrid(overlay, tr, camera.Position, b);
            if (!showDims) return;

            double x0 = b.X, x1 = b.X + b.SizeX, y0 = b.Y, y1 = b.Y + b.SizeY, z0 = b.Z, z1 = b.Z + b.SizeZ;
            double off = Math.Max(3, 0.08 * Math.Max(b.SizeX, Math.Max(b.SizeY, b.SizeZ)));
            // lato del pezzo verso la telecamera: lì le quote non sono coperte
            var cam = camera.Position;
            bool right = cam.X >= (x0 + x1) / 2, front = cam.Y <= (y0 + y1) / 2;
            double xs = right ? x1 : x0, sx = right ? 1 : -1;      // spigolo e verso in X
            double ys = front ? y0 : y1, sy = front ? -1 : 1;      // spigolo e verso in Y

            // guardando dall'alto, larghezza e profondità vanno sulla faccia superiore (alla base finirebbero "dentro" il pezzo)
            double zd = pitch > 60 ? z1 : z0;
            // X: lungo lo spigolo davanti (o dietro), spostata verso chi guarda
            Dim(tr, new Point3D(x0, ys, zd), new Point3D(x1, ys, zd), new Vector3D(0, sy * off, 0), b.SizeX, DimX);
            // Y: lungo lo spigolo a destra (o a sinistra)
            Dim(tr, new Point3D(xs, y0, zd), new Point3D(xs, y1, zd), new Vector3D(sx * off, 0, 0), b.SizeY, DimY);
            // Z: sullo spigolo verticale verso chi guarda
            Dim(tr, new Point3D(xs, ys, z0), new Point3D(xs, ys, z1), new Vector3D(sx * off * 0.7, sy * off * 0.7, 0), b.SizeZ, DimZ);
        }

        // Una quota: linee di richiamo dagli spigoli, linea di misura con le frecce, misura in mm
        void Dim(GeneralTransform3DTo2D tr, Point3D a, Point3D b, Vector3D offset, double length, Color color)
        {
            Point pa, pb, qa, qb;
            if (!tr.TryTransform(a, out pa) || !tr.TryTransform(b, out pb) ||
                !tr.TryTransform(a + offset, out qa) || !tr.TryTransform(b + offset, out qb)) return;
            var d = qb - qa;
            if (d.Length < 18) return;   // vista di taglio (es. l'altezza vista dall'alto): niente quota
            // quota che punta quasi verso chi guarda (es. la profondità vista di fronte): si leggerebbe male
            var w = b - a; w.Normalize();
            var look = camera.LookDirection; look.Normalize();
            if (Math.Abs(Vector3D.DotProduct(w, look)) > 0.85) return;
            var brush = new SolidColorBrush(color);
            var faint = new SolidColorBrush(Color.FromArgb(150, color.R, color.G, color.B));
            // linee di richiamo, un po' oltre la linea di misura
            var ext = qa - pa;
            if (ext.Length > 0.5)
            {
                var e = ext; e.Normalize(); e *= 5;
                Line(pa, qa + e, faint, 1);
                Line(pb, qb + e, faint, 1);
            }
            Line(qa, qb, brush, 1.6);
            // frecce alle due estremità
            var u = d; u.Normalize();
            var n = new Vector(-u.Y, u.X);
            const double al = 9, aw = 3.5;
            Arrow(qa, u, n, al, aw, brush);
            Arrow(qb, -u, n, al, aw, brush);
            // misura al centro, su fondo chiaro
            var label = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(225, 255, 255, 255)),
                BorderBrush = brush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 0, 4, 1),
                Child = new TextBlock
                {
                    Text = length.ToString(length >= 100 ? "0.#" : "0.##", System.Globalization.CultureInfo.CurrentCulture) + " mm",
                    Foreground = brush, FontWeight = FontWeights.SemiBold, FontSize = 12
                }
            };
            label.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
            var mid = qa + d / 2;
            // la scritta va dal lato esterno della quota (lontano dal pezzo)
            var outward = ext.Length > 0.5 ? ext / ext.Length : new Vector(0, -1);
            var pos = mid + outward * (label.DesiredSize.Height * 0.5 + 6);
            Canvas.SetLeft(label, pos.X - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, pos.Y - label.DesiredSize.Height / 2);
            overlay.Children.Add(label);
        }

        // --- griglia sulle facce (come la Griglia IA di CorbolImg): colonne A, B, C... righe 1, 2, 3... ---
        // Sta sulle facce del riquadro che contiene il modello (o il pezzo selezionato), quelle rivolte verso chi guarda.
        // Ogni faccia si legge come la si vede da fuori: colonne da sinistra a destra, righe dall'alto in basso.
        // L'assistente riceve le misure di ogni colonna e riga (GridDescription): l'utente può dire «un foro in Fronte B3».

        bool showGrid;
        public bool ShowGrid
        {
            get { return showGrid; }
            set { showGrid = value; UpdateOverlay(); }
        }

        // Il riquadro su cui sta la griglia: il pezzo selezionato, altrimenti il modello
        public Rect3D GridBounds { get { return partGeometry != null ? partBounds : modelBounds; } }

        static readonly Color GridColor = Color.FromRgb(20, 70, 160);

        class GridFace
        {
            public string Id, It, En;      // nome per l'assistente, nome mostrato (italiano, inglese)
            public Vector3D Normal;        // verso fuori
            public Point3D Corner;         // angolo in alto a sinistra visto da fuori
            public Vector3D U, V;          // U = verso destra (colonne), V = verso il basso (righe), unitari
            public double LenU, LenV;
            public string AxisU, AxisV;    // asse lungo cui cambiano colonne e righe, con il verso (es. "+X", "-Z")
            public string Plane;           // es. "Y = -12.5"
        }

        static List<GridFace> Faces(Rect3D b)
        {
            double x0 = b.X, x1 = b.X + b.SizeX, y0 = b.Y, y1 = b.Y + b.SizeY, z0 = b.Z, z1 = b.Z + b.SizeZ;
            Func<double, string> f = v => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return new List<GridFace>
            {
                new GridFace { Id = "Front", It = "Fronte", En = "Front", Normal = new Vector3D(0, -1, 0), Corner = new Point3D(x0, y0, z1), U = new Vector3D(1, 0, 0), V = new Vector3D(0, 0, -1), LenU = b.SizeX, LenV = b.SizeZ, AxisU = "+X", AxisV = "-Z", Plane = "Y = " + f(y0) },
                new GridFace { Id = "Back", It = "Retro", En = "Back", Normal = new Vector3D(0, 1, 0), Corner = new Point3D(x1, y1, z1), U = new Vector3D(-1, 0, 0), V = new Vector3D(0, 0, -1), LenU = b.SizeX, LenV = b.SizeZ, AxisU = "-X", AxisV = "-Z", Plane = "Y = " + f(y1) },
                new GridFace { Id = "Right", It = "Destra", En = "Right", Normal = new Vector3D(1, 0, 0), Corner = new Point3D(x1, y0, z1), U = new Vector3D(0, 1, 0), V = new Vector3D(0, 0, -1), LenU = b.SizeY, LenV = b.SizeZ, AxisU = "+Y", AxisV = "-Z", Plane = "X = " + f(x1) },
                new GridFace { Id = "Left", It = "Sinistra", En = "Left", Normal = new Vector3D(-1, 0, 0), Corner = new Point3D(x0, y1, z1), U = new Vector3D(0, -1, 0), V = new Vector3D(0, 0, -1), LenU = b.SizeY, LenV = b.SizeZ, AxisU = "-Y", AxisV = "-Z", Plane = "X = " + f(x0) },
                new GridFace { Id = "Top", It = "Alto", En = "Top", Normal = new Vector3D(0, 0, 1), Corner = new Point3D(x0, y1, z1), U = new Vector3D(1, 0, 0), V = new Vector3D(0, -1, 0), LenU = b.SizeX, LenV = b.SizeY, AxisU = "+X", AxisV = "-Y", Plane = "Z = " + f(z1) },
            };
        }

        // Come si divide la griglia: colonne × righe fisse su ogni faccia (GridCols, GridRows > 0),
        // oppure caselle di GridStepMm mm, oppure (tutto a 0) un passo tondo scelto da solo
        public int GridCols { get; private set; }
        public int GridRows { get; private set; }
        public double GridStepMm { get; private set; }

        public void SetGrid(int cols, int rows, double stepMm)
        {
            GridCols = Math.Max(0, Math.Min(26, cols));
            GridRows = Math.Max(0, Math.Min(50, rows));
            GridStepMm = Math.Max(0, stepMm);
            UpdateOverlay();
        }

        // Passo della griglia in mm: un numero tondo, circa 10 caselle sul lato più lungo
        public static double GridStep(Rect3D b)
        {
            double m = Math.Max(b.SizeX, Math.Max(b.SizeY, b.SizeZ));
            foreach (var s in new[] { 1.0, 2, 5, 10, 20, 50, 100 }) if (m / s <= 12) return s;
            return 200;
        }

        // Bordi delle caselle lungo un lato lungo len (da 0 a len compresi)
        double[] Edges(double len, bool columns, Rect3D b)
        {
            int n = columns ? GridCols : GridRows;
            if (GridCols > 0 && GridRows > 0)
                return Enumerable.Range(0, n + 1).Select(i => len * i / n).ToArray();
            double step = GridStepMm > 0 ? GridStepMm : GridStep(b);
            int cells = Math.Max(1, Math.Min(columns ? 26 : 50, (int)Math.Ceiling(len / step - 1e-6)));
            return Enumerable.Range(0, cells + 1).Select(i => i == cells ? len : Math.Min(i * step, len)).ToArray();
        }

        public string GridModeText()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (GridCols > 0 && GridRows > 0) return string.Format(ci, "{0} columns x {1} rows on every face", GridCols, GridRows);
            var b = GridBounds;
            return (GridStepMm > 0 ? GridStepMm : b.IsEmpty ? 10 : GridStep(b)).ToString("0.##", ci) + " mm cells";
        }

        static string ColName(int c) { return ((char)('A' + c)).ToString(); }

        void DrawGrid(Canvas canvas, GeneralTransform3DTo2D tr, Point3D camPos, Rect3D b)
        {
            var line = new SolidColorBrush(Color.FromArgb(150, GridColor.R, GridColor.G, GridColor.B));
            var text = new SolidColorBrush(GridColor);
            // una faccia sola, quella più rivolta verso chi guarda: con tre facce insieme le lettere si confondono.
            // Girando il pezzo la griglia passa sulla faccia che si guarda.
            GridFace best = null;
            double bestDot = 0.2;   // sotto: faccia di taglio, niente griglia
            foreach (var f in Faces(b))
            {
                if (f.LenU < 0.5 || f.LenV < 0.5) continue;
                var mid = f.Corner + f.U * (f.LenU / 2) + f.V * (f.LenV / 2);
                var toCam = camPos - mid; toCam.Normalize();
                double d = Vector3D.DotProduct(toCam, f.Normal);
                if (d > bestDot) { bestDot = d; best = f; }
            }
            if (best == null) return;
            var fc = best;
            var eu = Edges(fc.LenU, true, b);
            var ev = Edges(fc.LenV, false, b);
            // linee: anche quelle sul bordo, così la faccia si vede incorniciata
            for (int i = 0; i < eu.Length; i++)
            {
                var a = fc.Corner + fc.U * eu[i];
                Seg(canvas, tr, a, a + fc.V * fc.LenV, line, i == 0 || i == eu.Length - 1 ? 1.4 : 0.8);
            }
            for (int j = 0; j < ev.Length; j++)
            {
                var a = fc.Corner + fc.V * ev[j];
                Seg(canvas, tr, a, a + fc.U * fc.LenU, line, j == 0 || j == ev.Length - 1 ? 1.4 : 0.8);
            }
            // nomi: lettere sopra il bordo alto, numeri a sinistra del bordo sinistro (fuori dalla faccia)
            double cell = Math.Min(eu.Length > 1 ? eu[1] : fc.LenU, ev.Length > 1 ? ev[1] : fc.LenV);
            double off = Math.Max(1.5, Math.Min(cell, Math.Max(fc.LenU, fc.LenV) / 8) * 0.45);
            for (int i = 0; i + 1 < eu.Length; i++)
                GridLabel(canvas, tr, fc.Corner + fc.U * ((eu[i] + eu[i + 1]) / 2) - fc.V * off, ColName(i), text, false);
            for (int j = 0; j + 1 < ev.Length; j++)
                GridLabel(canvas, tr, fc.Corner + fc.V * ((ev[j] + ev[j + 1]) / 2) - fc.U * off, (j + 1).ToString(), text, false);
            GridLabel(canvas, tr, fc.Corner - fc.U * off * 1.8 - fc.V * off * 1.8, L.T(fc.It, fc.En), text, true);
        }

        static void Seg(Canvas canvas, GeneralTransform3DTo2D tr, Point3D a, Point3D b, Brush brush, double width)
        {
            Point pa, pb;
            if (!tr.TryTransform(a, out pa) || !tr.TryTransform(b, out pb)) return;
            canvas.Children.Add(new System.Windows.Shapes.Line { X1 = pa.X, Y1 = pa.Y, X2 = pb.X, Y2 = pb.Y, Stroke = brush, StrokeThickness = width });
        }

        static void GridLabel(Canvas canvas, GeneralTransform3DTo2D tr, Point3D at, string s, Brush brush, bool boxed)
        {
            Point p;
            if (!tr.TryTransform(at, out p)) return;
            var tb = new TextBlock { Text = s, Foreground = brush, FontWeight = FontWeights.SemiBold, FontSize = boxed ? 12 : 11 };
            FrameworkElement el = tb;
            if (boxed)
                el = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(225, 255, 255, 255)), BorderBrush = brush, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3), Padding = new Thickness(4, 0, 4, 1), Child = tb
                };
            else tb.Background = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255));
            el.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(el, p.X - el.DesiredSize.Width / 2);
            Canvas.SetTop(el, p.Y - el.DesiredSize.Height / 2);
            canvas.Children.Add(el);
        }

        // Per l'assistente: dove sta ogni colonna e ogni riga di ogni faccia, in mm (null se non c'è niente)
        public string GridDescription()
        {
            var b = GridBounds;
            if (b.IsEmpty || b.SizeX + b.SizeY + b.SizeZ <= 0) return null;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Func<double, string> f = v => v.ToString("0.##", ci);
            var sb = new System.Text.StringBuilder();
            sb.AppendFormat(ci, "Reference grid shown on the {0} (bounding box X {1}..{2}, Y {3}..{4}, Z {5}..{6}), {7}. ",
                partGeometry != null ? "selected part" : "visible model", f(b.X), f(b.X + b.SizeX), f(b.Y), f(b.Y + b.SizeY), f(b.Z), f(b.Z + b.SizeZ), GridModeText());
            sb.Append("The user may name a face and a cell, like \"Fronte B3\" / \"Front B3\" (column letter + row number), or a line between cells. ");
            sb.Append("Each face is read as seen from outside: columns A, B, C... from left to right, rows 1, 2, 3... from top to bottom. ");
            sb.Append("A feature asked \"in\" a cell goes at the centre of that cell, on that face (a hole goes into the face, perpendicular to it), unless the user says otherwise.\n");
            foreach (var fc in Faces(b))
            {
                if (fc.LenU < 0.5 || fc.LenV < 0.5) continue;
                var eu = Edges(fc.LenU, true, b);
                var ev = Edges(fc.LenV, false, b);
                char au = fc.AxisU[1], av = fc.AxisV[1];
                double su = fc.AxisU[0] == '-' ? -1 : 1, sv = fc.AxisV[0] == '-' ? -1 : 1;
                double ou = Coord(fc.Corner, au), ov = Coord(fc.Corner, av);
                sb.AppendFormat(ci, "- {0} face (\"{1}\", {2}, seen from {3}): columns along {4}: ", fc.Id, fc.It, fc.Plane, Dir(fc.Normal), fc.AxisU);
                for (int i = 0; i + 1 < eu.Length; i++)
                    sb.AppendFormat(ci, "{0}{1} {2}..{3}", i > 0 ? ", " : "", ColName(i), f(ou + su * eu[i]), f(ou + su * eu[i + 1]));
                sb.AppendFormat(ci, " ({0}); rows along {1}: ", au, fc.AxisV);
                for (int j = 0; j + 1 < ev.Length; j++)
                    sb.AppendFormat(ci, "{0}{1} {2}..{3}", j > 0 ? ", " : "", j + 1, f(ov + sv * ev[j]), f(ov + sv * ev[j + 1]));
                sb.AppendFormat(ci, " ({0}).\n", av);
            }
            return sb.ToString();
        }

        static double Coord(Point3D p, char axis) { return axis == 'X' ? p.X : axis == 'Y' ? p.Y : p.Z; }

        static string Dir(Vector3D n) { return n.X > 0 ? "+X" : n.X < 0 ? "-X" : n.Y > 0 ? "+Y" : n.Y < 0 ? "-Y" : n.Z > 0 ? "+Z" : "-Z"; }

        void Line(Point a, Point b, Brush brush, double width)
        {
            overlay.Children.Add(new System.Windows.Shapes.Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = brush, StrokeThickness = width });
        }

        void Arrow(Point tip, Vector dir, Vector n, double len, double w, Brush brush)
        {
            var poly = new System.Windows.Shapes.Polygon { Fill = brush };
            poly.Points.Add(tip);
            poly.Points.Add(tip + dir * len + n * w);
            poly.Points.Add(tip + dir * len - n * w);
            overlay.Children.Add(poly);
        }

        void RefreshScene()
        {
            var g = new Model3DGroup();
            if (bedGeometry != null) g.Children.Add(bedGeometry);
            if (partGeometry != null)
            {
                // prima il pezzo (opaco), poi il resto trasparente sopra: così il pezzo si vede anche dentro
                g.Children.Add(partGeometry);
                if (!partOnly && ghostGeometry != null) g.Children.Add(ghostGeometry);
            }
            else if (modelGeometry != null) g.Children.Add(modelGeometry);
            g.Freeze();
            sceneVisual.Content = g;
        }

        // Il pezzo selezionato: blu, un po' luminoso, si vede bene anche attraverso il modello trasparente
        public static Model3D MakePart(Solid s, out Rect3D bounds)
        {
            var mesh = MakeMesh(s);
            bounds = mesh.Positions.Count > 0 ? mesh.Bounds : Rect3D.Empty;
            var mat = new MaterialGroup();
            mat.Children.Add(new DiffuseMaterial(new SolidColorBrush(PartColor)));
            mat.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(10, 40, 90))));
            mat.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 40));
            var gm = new GeometryModel3D(mesh, mat) { BackMaterial = mat };
            // appena più grande (~0,1 mm per lato): sulle facce in comune con il modello vince il blu, senza striature
            if (!bounds.IsEmpty)
            {
                double diag = Math.Sqrt(bounds.SizeX * bounds.SizeX + bounds.SizeY * bounds.SizeY + bounds.SizeZ * bounds.SizeZ);
                double k = 1 + 0.25 / Math.Max(1, diag);
                gm.Transform = new ScaleTransform3D(k, k, k, bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z + bounds.SizeZ / 2);
            }
            gm.Freeze();
            return gm;
        }

        // L'oggetto montato: ogni pezzo con un colore diverso, così si vede dove finisce
        static readonly Color[] AssemblyColors =
        {
            Color.FromRgb(255, 140, 40), Color.FromRgb(70, 150, 225), Color.FromRgb(110, 185, 80), Color.FromRgb(225, 80, 80),
            Color.FromRgb(170, 120, 215), Color.FromRgb(240, 195, 50), Color.FromRgb(60, 190, 180), Color.FromRgb(200, 145, 105)
        };

        public static Model3D MakeAssembly(List<Solid> parts, out Rect3D bounds)
        {
            var g = new Model3DGroup();
            bounds = Rect3D.Empty;
            for (int i = 0; i < parts.Count; i++)
            {
                var mesh = MakeMesh(parts[i]);
                if (mesh.Positions.Count == 0) continue;
                bounds.Union(mesh.Bounds);
                var mat = new MaterialGroup();
                mat.Children.Add(new DiffuseMaterial(new SolidColorBrush(AssemblyColors[i % AssemblyColors.Length])));
                mat.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 40));
                g.Children.Add(new GeometryModel3D(mesh, mat) { BackMaterial = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(200, 30, 30))) });
            }
            g.Freeze();
            return g;
        }

        static MeshGeometry3D MakeMesh(Solid s)
        {
            var tris = s.Triangles();
            var pos = new Point3DCollection(tris.Count * 3);
            var nor = new Vector3DCollection(tris.Count * 3);
            var idx = new Int32Collection(tris.Count * 3);
            int k = 0;
            foreach (var t in tris)
            {
                var n = (t[1] - t[0]).Cross(t[2] - t[0]).Unit;
                var nv = new Vector3D(n.X, n.Y, n.Z);
                foreach (var v in t) { pos.Add(new Point3D(v.X, v.Y, v.Z)); nor.Add(nv); idx.Add(k++); }
            }
            var mesh = new MeshGeometry3D { Positions = pos, Normals = nor, TriangleIndices = idx };
            mesh.Freeze();
            return mesh;
        }

        // Mesh WPF di un solido, con normali per faccia. Si può chiamare da un thread qualsiasi: il risultato è congelato.
        public static Model3D MakeModel(Solid s, out Rect3D bounds, out int triangles)
        {
            var tris = s.Triangles();
            triangles = tris.Count;
            var pos = new Point3DCollection(tris.Count * 3);
            var nor = new Vector3DCollection(tris.Count * 3);
            var idx = new Int32Collection(tris.Count * 3);
            var tex = new PointCollection(tris.Count * 3);
            // il colore sfuma con l'altezza: così si distinguono testi e incisioni anche guardando dall'alto
            double z0 = double.MaxValue, z1 = double.MinValue;
            foreach (var t in tris) foreach (var v in t) { if (v.Z < z0) z0 = v.Z; if (v.Z > z1) z1 = v.Z; }
            bool gradient = tris.Count > 0 && z1 - z0 > 1e-6;
            int k = 0;
            foreach (var t in tris)
            {
                var n = (t[1] - t[0]).Cross(t[2] - t[0]).Unit;
                var nv = new Vector3D(n.X, n.Y, n.Z);
                foreach (var v in t)
                {
                    pos.Add(new Point3D(v.X, v.Y, v.Z));
                    nor.Add(nv);
                    idx.Add(k++);
                    if (gradient) { double u = (v.Z - z0) / (z1 - z0); tex.Add(new Point(u, u)); }
                }
            }
            var mesh = new MeshGeometry3D { Positions = pos, Normals = nor, TriangleIndices = idx };
            if (gradient) mesh.TextureCoordinates = tex;
            mesh.Freeze();
            bounds = tris.Count > 0 ? mesh.Bounds : Rect3D.Empty;
            var mat = new MaterialGroup();
            Brush brush = new SolidColorBrush(ModelColor);
            if (gradient) brush = new LinearGradientBrush(Color.FromRgb(200, 88, 10), Color.FromRgb(255, 165, 70), new Point(0, 0), new Point(1, 1));
            mat.Children.Add(new DiffuseMaterial(brush));
            mat.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 40));
            var back = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(200, 30, 30)));   // facce rovesciate: rosse
            var gm = new GeometryModel3D(mesh, mat) { BackMaterial = back };
            gm.Freeze();
            return gm;
        }

        static Model3D MakeBed(double w, double d)
        {
            var g = new Model3DGroup();
            double x0 = -w / 2, y0 = -d / 2;
            var plate = new MeshGeometry3D();
            AddQuad(plate, new Point3D(x0, y0, -0.3), new Point3D(-x0, y0, -0.3), new Point3D(-x0, -y0, -0.3), new Point3D(x0, -y0, -0.3));
            var plateMat = new DiffuseMaterial(new SolidColorBrush(Color.FromArgb(210, 245, 247, 250)));
            g.Children.Add(new GeometryModel3D(plate, plateMat) { BackMaterial = plateMat });

            var lines = new MeshGeometry3D();
            var major = new MeshGeometry3D();
            const double z = -0.2;
            for (double x = 0; x <= w / 2 + 1e-6; x += 10)
                foreach (double xx in x == 0 ? new[] { 0.0 } : new[] { x, -x })
                    AddLine(Math.Abs(xx) % 50 < 1e-6 ? major : lines, new Point3D(xx, y0, z), new Point3D(xx, -y0, z), Math.Abs(xx) % 50 < 1e-6 ? 0.6 : 0.3);
            for (double y = 0; y <= d / 2 + 1e-6; y += 10)
                foreach (double yy in y == 0 ? new[] { 0.0 } : new[] { y, -y })
                    AddLine(Math.Abs(yy) % 50 < 1e-6 ? major : lines, new Point3D(x0, yy, z), new Point3D(-x0, yy, z), Math.Abs(yy) % 50 < 1e-6 ? 0.6 : 0.3);
            // bordo
            AddLine(major, new Point3D(x0, y0, z), new Point3D(-x0, y0, z), 1.2);
            AddLine(major, new Point3D(x0, -y0, z), new Point3D(-x0, -y0, z), 1.2);
            AddLine(major, new Point3D(x0, y0, z), new Point3D(x0, -y0, z), 1.2);
            AddLine(major, new Point3D(-x0, y0, z), new Point3D(-x0, -y0, z), 1.2);
            var lm = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(185, 192, 202)));
            var mm = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(140, 148, 160)));
            g.Children.Add(new GeometryModel3D(lines, lm) { BackMaterial = lm });
            g.Children.Add(new GeometryModel3D(major, mm) { BackMaterial = mm });

            // assi: X rosso, Y verde, davanti a sinistra
            var ax = new MeshGeometry3D();
            var ay = new MeshGeometry3D();
            AddLine(ax, new Point3D(x0, y0, -0.1), new Point3D(x0 + 25, y0, -0.1), 1.5);
            AddLine(ay, new Point3D(x0, y0, -0.1), new Point3D(x0, y0 + 25, -0.1), 1.5);
            var mx = new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(220, 40, 40)));
            var my = new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(40, 170, 40)));
            g.Children.Add(new GeometryModel3D(ax, mx) { BackMaterial = mx });
            g.Children.Add(new GeometryModel3D(ay, my) { BackMaterial = my });
            g.Freeze();
            return g;
        }

        static void AddQuad(MeshGeometry3D m, Point3D a, Point3D b, Point3D c, Point3D d)
        {
            int i = m.Positions.Count;
            m.Positions.Add(a); m.Positions.Add(b); m.Positions.Add(c); m.Positions.Add(d);
            m.TriangleIndices.Add(i); m.TriangleIndices.Add(i + 1); m.TriangleIndices.Add(i + 2);
            m.TriangleIndices.Add(i); m.TriangleIndices.Add(i + 2); m.TriangleIndices.Add(i + 3);
        }

        // Linea sul piano: un rettangolo sottile
        static void AddLine(MeshGeometry3D m, Point3D a, Point3D b, double width)
        {
            var dir = b - a;
            dir.Normalize();
            var side = Vector3D.CrossProduct(dir, new Vector3D(0, 0, 1)) * (width / 2);
            AddQuad(m, a - side, b - side, b + side, a + side);
        }

        // --- telecamera ---

        Point3D CameraPosition(Point3D t, double dist, double yw, double pt)
        {
            double y = yw * Math.PI / 180, p = pt * Math.PI / 180;
            return t + new Vector3D(Math.Cos(p) * Math.Cos(y), Math.Cos(p) * Math.Sin(y), Math.Sin(p)) * dist;
        }

        void UpdateCamera()
        {
            Place(camera, headLight, target, distance, yaw, pitch);
            UpdateOverlay();
        }

        void Place(PerspectiveCamera cam, DirectionalLight light, Point3D t, double dist, double yw, double pt)
        {
            var pos = CameraPosition(t, dist, yw, pt);
            cam.Position = pos;
            cam.LookDirection = t - pos;
            cam.UpDirection = Math.Abs(pt) > 89 ? new Vector3D(-Math.Cos(yw * Math.PI / 180), -Math.Sin(yw * Math.PI / 180), 0) : new Vector3D(0, 0, 1);
            cam.NearPlaneDistance = Math.Max(0.1, dist / 1000);
            cam.FarPlaneDistance = dist * 20 + 2000;
            var ld = t - pos;
            ld.Normalize();
            light.Direction = ld + new Vector3D(0.2, 0.2, -0.3);
        }

        static void ViewAngles(View v, out double yw, out double pt)
        {
            switch (v)
            {
                case View.Front: yw = -90; pt = 0; break;
                case View.Back: yw = 90; pt = 0; break;
                case View.Top: yw = -90; pt = 89.99; break;
                case View.Right: yw = 0; pt = 0; break;
                case View.Left: yw = 180; pt = 0; break;
                default: yw = -55; pt = 28; break;
            }
        }

        Rect3D FitBounds()
        {
            if (!modelBounds.IsEmpty && modelBounds.SizeX + modelBounds.SizeY + modelBounds.SizeZ > 0) return modelBounds;
            return new Rect3D(-bedW / 2, -bedD / 2, 0, bedW, bedD, 10);
        }

        void Fit(Rect3D b, double fov, double aspect, out Point3D t, out double dist)
        {
            t = new Point3D(b.X + b.SizeX / 2, b.Y + b.SizeY / 2, b.Z + b.SizeZ / 2);
            double r = Math.Sqrt(b.SizeX * b.SizeX + b.SizeY * b.SizeY + b.SizeZ * b.SizeZ) / 2;
            double half = fov / 2 * Math.PI / 180;
            if (aspect < 1) half = Math.Atan(Math.Tan(half) * aspect);
            dist = Math.Max(5, r / Math.Sin(half) * (showDims ? 1.45 : 1.08));   // con le quote serve margine intorno
        }

        static double FitDistance(Rect3D b, double fov, double aspect, double margin)
        {
            double r = Math.Sqrt(b.SizeX * b.SizeX + b.SizeY * b.SizeY + b.SizeZ * b.SizeZ) / 2;
            // in WPF il campo visivo è orizzontale: in un'immagine larga quello verticale è più stretto
            double half = fov / 2 * Math.PI / 180;
            half = Math.Min(half, Math.Atan(Math.Tan(half) / aspect));
            return Math.Max(5, r / Math.Sin(half) * margin);
        }

        // Inquadratura attuale (punto guardato, distanza, angoli): ogni scheda ritrova la sua
        public double[] Camera
        {
            get { return new[] { target.X, target.Y, target.Z, distance, yaw, pitch }; }
            set
            {
                if (value == null || value.Length < 6) return;
                target = new Point3D(value[0], value[1], value[2]);
                distance = value[3]; yaw = value[4]; pitch = value[5];
                UpdateCamera();
            }
        }

        public void SetView(View v)
        {
            ViewAngles(v, out yaw, out pitch);
            ZoomToFit();
        }

        public void ZoomToFit()
        {
            double aspect = Width > 0 && Height > 0 ? (double)Width / Height : 1.5;
            Fit(FitBounds(), camera.FieldOfView, aspect, out target, out distance);
            UpdateCamera();
        }

        // --- mouse ---

        Point last, downAt;
        MouseButton? dragging;
        double moved;
        System.Windows.Threading.DispatcherTimer clickTimer;
        Point clickAt;

        void OnMouseDown(object s, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
            {
                if (clickTimer != null) clickTimer.Stop();   // era un doppio clic: niente selezione
                ZoomToFit();
                return;
            }
            dragging = e.ChangedButton;
            last = downAt = e.GetPosition(root);
            moved = 0;
            root.CaptureMouse();
        }

        void OnMouseUp(object s, MouseButtonEventArgs e)
        {
            bool click = dragging == MouseButton.Left && e.ChangedButton == MouseButton.Left && moved < 4;
            dragging = null;
            root.ReleaseMouseCapture();
            if (!click || Picked == null) return;
            // si aspetta il tempo del doppio clic: se arriva il secondo clic è «inquadra», non una selezione
            clickAt = e.GetPosition(root);
            if (clickTimer == null)
            {
                clickTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(System.Windows.Forms.SystemInformation.DoubleClickTime) };
                clickTimer.Tick += delegate { clickTimer.Stop(); if (Picked != null) Picked(HitPoint(clickAt)); };
            }
            clickTimer.Stop();
            clickTimer.Start();
        }

        // Il punto del modello sotto il mouse (il primo colpito, non il piano)
        public Point3D? HitPoint(Point at)
        {
            Point3D? hit = null;
            var p = root.TranslatePoint(at, viewport);
            VisualTreeHelper.HitTest(viewport, null, r =>
            {
                var rr = r as RayMeshGeometry3DHitTestResult;
                if (rr == null) return HitTestResultBehavior.Continue;
                if (rr.ModelHit == modelGeometry || rr.ModelHit == ghostGeometry || rr.ModelHit == partGeometry)
                {
                    hit = rr.PointHit;
                    return HitTestResultBehavior.Stop;
                }
                return HitTestResultBehavior.Continue;
            }, new PointHitTestParameters(p));
            return hit;
        }

        void OnMouseMove(object s, System.Windows.Input.MouseEventArgs e)
        {
            if (dragging == null) return;
            var p = e.GetPosition(root);
            double dx = p.X - last.X, dy = p.Y - last.Y;
            last = p;
            moved = Math.Max(moved, (p - downAt).Length);
            if (dragging == MouseButton.Left && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Shift) == 0)
            {
                yaw -= dx * 0.4;
                pitch = Math.Max(-89.99, Math.Min(89.99, pitch + dy * 0.4));
            }
            else
            {
                var look = camera.LookDirection; look.Normalize();
                var right = Vector3D.CrossProduct(look, camera.UpDirection); right.Normalize();
                var up = Vector3D.CrossProduct(right, look);
                double k = 2 * distance * Math.Tan(camera.FieldOfView / 2 * Math.PI / 180) / Math.Max(1, root.ActualWidth);
                target = target - right * dx * k + up * dy * k;
            }
            UpdateCamera();
        }

        void OnMouseWheel(object s, MouseWheelEventArgs e)
        {
            distance = Math.Max(2, Math.Min(20000, distance * Math.Pow(0.88, e.Delta / 120.0)));
            UpdateCamera();
        }

        // --- immagini per l'assistente ---

        // 4 viste (prospettiva, fronte, alto, destra) affiancate in un JPEG, con le etichette
        public byte[] Snapshot(int cellW, int cellH, string caption)
        {
            var views = new[] { View.Iso, View.Front, View.Top, View.Right };
            var names = new[]
            {
                L.T("Prospettiva", "Perspective"), L.T("Fronte (da −Y)", "Front (from −Y)"),
                L.T("Alto (da +Z)", "Top (from +Z)"), L.T("Destra (da +X)", "Right (from +X)")
            };
            using (var bmp = new SD.Bitmap(cellW * 2, cellH * 2 + 24))
            using (var gr = SD.Graphics.FromImage(bmp))
            {
                gr.Clear(SD.Color.White);
                gr.TextRenderingHint = SD.Text.TextRenderingHint.ClearTypeGridFit;
                using (var font = new SD.Font("Segoe UI", 10f, SD.FontStyle.Bold))
                {
                    for (int i = 0; i < 4; i++)
                    {
                        using (var cell = RenderView(views[i], cellW, cellH))
                            gr.DrawImage(cell, (i % 2) * cellW, (i / 2) * cellH, cellW, cellH);
                        gr.DrawString(names[i], font, SD.Brushes.Black, (i % 2) * cellW + 6, (i / 2) * cellH + 4);
                    }
                    gr.DrawLine(SD.Pens.Gray, cellW, 0, cellW, cellH * 2);
                    gr.DrawLine(SD.Pens.Gray, 0, cellH, cellW * 2, cellH);
                    gr.DrawString(caption ?? "", font, SD.Brushes.DimGray, 6, cellH * 2 + 3);
                }
                using (var ms = new MemoryStream())
                {
                    var enc = SD.Imaging.ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == SD.Imaging.ImageFormat.Jpeg.Guid);
                    var ps = new SD.Imaging.EncoderParameters(1);
                    ps.Param[0] = new SD.Imaging.EncoderParameter(SD.Imaging.Encoder.Quality, 85L);
                    bmp.Save(ms, enc, ps);
                    return ms.ToArray();
                }
            }
        }

        // La vista attuale come immagine (per il pulsante "Copia immagine")
        public SD.Bitmap CurrentImage()
        {
            int w = Math.Max(1, (int)root.ActualWidth), h = Math.Max(1, (int)root.ActualHeight);
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(root);
            return ToGdi(rtb);
        }

        // Fotogrammi del modello che fa un giro completo su se stesso (per la GIF animata), visto dall'altezza
        // attuale della vista. Va chiamato dal thread dell'interfaccia.
        // content = cosa far girare (es. l'oggetto montato) con i suoi limiti; null = ciò che c'è nella vista
        public List<BitmapSource> Turntable(int w, int h, int frames, Model3D content, Rect3D contentBounds)
        {
            var list = new List<BitmapSource>();
            // l'oggetto com'è, senza l'evidenziazione; con «solo questo pezzo» solo il pezzo
            bool onlyPart = content == null && partGeometry != null && partOnly;
            var b = content != null ? contentBounds : onlyPart ? partBounds : FitBounds();
            var scene = new Model3DGroup();
            if (bedGeometry != null) scene.Children.Add(bedGeometry);
            if (content != null) scene.Children.Add(content);
            else if (onlyPart) scene.Children.Add(partGeometry);
            else if (modelGeometry != null) scene.Children.Add(modelGeometry);
            scene.Freeze();
            var t = new Point3D(b.X + b.SizeX / 2, b.Y + b.SizeY / 2, b.Z + b.SizeZ / 2);
            var cam = new PerspectiveCamera { FieldOfView = 30 };
            double dist = FitDistance(b, cam.FieldOfView, (double)w / h, 1.08);
            double pt = Math.Max(10, Math.Min(55, pitch));
            var light = new DirectionalLight(Color.FromRgb(170, 170, 170), new Vector3D(0, 1, -1));
            var vp = new Viewport3D { Camera = cam, Width = w, Height = h };
            var lights = new Model3DGroup();
            lights.Children.Add(new AmbientLight(Color.FromRgb(80, 80, 80)));
            lights.Children.Add(new DirectionalLight(Color.FromRgb(110, 110, 110), new Vector3D(-0.3, 0.5, -1)));
            lights.Children.Add(light);
            vp.Children.Add(new ModelVisual3D { Content = lights });
            vp.Children.Add(new ModelVisual3D { Content = scene });
            var border = new Border { Background = root.Background, Child = vp, Width = w, Height = h };
            for (int i = 0; i < frames; i++)
            {
                Place(cam, light, t, dist, yaw + 360.0 * i / frames, pt);
                border.Measure(new System.Windows.Size(w, h));
                border.Arrange(new System.Windows.Rect(0, 0, w, h));
                border.UpdateLayout();
                var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(border);
                rtb.Freeze();
                list.Add(rtb);
            }
            return list;
        }

        SD.Bitmap RenderView(View v, int w, int h)
        {
            var cam = new PerspectiveCamera { FieldOfView = 30 };
            var light = new DirectionalLight(Color.FromRgb(170, 170, 170), new Vector3D(0, 1, -1));
            double yw, pt;
            ViewAngles(v, out yw, out pt);
            Point3D t; double dist;
            var b = FitBounds();
            Fit(b, cam.FieldOfView, (double)w / h, out t, out dist);
            Place(cam, light, t, dist, yw, pt);

            var vp = new Viewport3D { Camera = cam, Width = w, Height = h };
            var lights = new Model3DGroup();
            lights.Children.Add(new AmbientLight(Color.FromRgb(80, 80, 80)));
            lights.Children.Add(new DirectionalLight(Color.FromRgb(110, 110, 110), new Vector3D(-0.3, 0.5, -1)));
            lights.Children.Add(light);
            vp.Children.Add(new ModelVisual3D { Content = lights });
            var content = new ModelVisual3D { Content = sceneVisual.Content };
            vp.Children.Add(content);
            // con la griglia accesa anche l'assistente la vede, con gli stessi nomi delle caselle
            var layers = new Grid { Width = w, Height = h };
            var gridLayer = new Canvas { Width = w, Height = h };
            layers.Children.Add(vp);
            layers.Children.Add(gridLayer);
            var border = new Border { Background = Brushes.White, Child = layers, Width = w, Height = h };
            border.Measure(new System.Windows.Size(w, h));
            border.Arrange(new System.Windows.Rect(0, 0, w, h));
            border.UpdateLayout();
            var gb = GridBounds;
            if (showGrid && !gb.IsEmpty)
            {
                var tr = content.TransformToAncestor(vp);
                if (tr != null)
                {
                    DrawGrid(gridLayer, tr, cam.Position, gb);
                    border.UpdateLayout();
                }
            }
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(border);
            return ToGdi(rtb);
        }

        static SD.Bitmap ToGdi(BitmapSource src)
        {
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(src));
            using (var ms = new MemoryStream())
            {
                enc.Save(ms);
                ms.Position = 0;
                using (var tmp = new SD.Bitmap(ms)) return new SD.Bitmap(tmp);
            }
        }
    }
}
