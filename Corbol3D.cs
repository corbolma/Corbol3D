// Corbol3D - disegno 3D per stampanti con un assistente IA.
// Scrivi cosa vuoi ("un portapenne esagonale alto 10 cm con il fondo spesso 3 mm"), l'assistente descrive
// il solido in JSON, Corbol3D lo costruisce (CSG), lo mostra in 3D ed esporta STL o 3MF per lo slicer.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace Corbol3D
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);

        // Deve coincidere con quello scritto dall'installer nei collegamenti (icona fissata alla barra = finestra aperta)
        public const string AppUserModelId = "Corbol3D.App";

        static ApplicationContext context;

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
                MessageBox.Show(L.T("Si è verificato un errore:", "An error occurred:") + "\n" + e.Exception.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Settings.Load();
            L.Set(Settings.Get("lang", "auto"));
            StartLink();
            context = new ApplicationContext(new MainForm(args.FirstOrDefault(a => !a.StartsWith("/")), null));
            Application.Run(context);
        }

        // Cambio di lingua: la finestra nuova prende il posto di quella vecchia senza chiudere l'app
        public static void SetMainForm(Form f) { context.MainForm = f; }

        // Comandi dalle altre app Corbol (CorbolLink.cs)
        static void StartLink()
        {
            Corbol.Link.Start("Corbol3D", L.T);
            Corbol.Link.Handle("open", delegate (List<string> a) { var f = Front(); foreach (var p in a) f.OpenFile(p); return "ok"; });
            Corbol.Link.Handle("ask", delegate (List<string> a)
            {
                if (a.Count == 0) throw new Exception("ask: missing request");
                return Front().AskFromLink(string.Join("\n", a)) ? "ok" : "busy: the assistant is still working on the current tab";
            });
            // bom: la distinta del modello della scheda attiva come CSV (si calcola fuori dal thread dell'interfaccia)
            Corbol.Link.Handle("bom", false, delegate (List<string> a)
            {
                var f = context.MainForm as MainForm;
                if (f == null) throw new Exception("Corbol3D: no window");
                Func<string> job = null;
                Exception err = null;
                f.Invoke((Action)delegate { try { string t; job = f.BomJob(out t); } catch (Exception ex) { err = ex; } });
                if (err != null) throw err;
                return job();
            });
            Corbol.Link.Ready();
        }

        static MainForm Front()
        {
            var f = context.MainForm as MainForm;
            if (f == null) throw new Exception("Corbol3D: no window");
            if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
            f.Activate();
            return f;
        }
    }

    // Impostazioni in %APPDATA%\Corbol3D\settings.txt, righe "chiave=valore"
    // Pulsanti sulla riga delle schede: stesso sfondo della barra, senza bordo, grigio al passaggio del mouse
    class TabRowRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown) { base.OnRenderToolStripBackground(e); return; }
            using (var b = new SolidBrush(TabStrip.TabBar)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown) base.OnRenderToolStripBorder(e);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown) { base.OnRenderButtonBackground(e); return; }
            if (!e.Item.Selected && !e.Item.Pressed) return;
            using (var b = new SolidBrush(TabStrip.Hover)) e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size));
        }
    }

    // Richieste fatte all'assistente, comuni a tutte le schede e ricordate tra un avvio e l'altro (come in CorbolPrompt):
    // requests.txt nella cartella delle impostazioni, una per riga (a capo scritto \n, barra rovesciata \\)
    static class RequestHistory
    {
        const int Max = 200;
        static string Path_ { get { return Path.Combine(Settings.Dir, "requests.txt"); } }
        static List<string> items;

        public static List<string> Items
        {
            get
            {
                if (items != null) return items;
                items = new List<string>();
                try
                {
                    if (File.Exists(Path_))
                        foreach (var ln in File.ReadAllLines(Path_, Encoding.UTF8))
                            if (ln.Length > 0) items.Add(Unescape(ln));
                }
                catch { }
                return items;
            }
        }

        public static void Add(string q)
        {
            var l = Items;
            l.Remove(q);   // la stessa richiesta rifatta torna in fondo, senza doppioni
            l.Add(q);
            if (l.Count > Max) l.RemoveRange(0, l.Count - Max);
            Save();
        }

        public static void Clear() { Items.Clear(); Save(); }

        static void Save()
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                File.WriteAllLines(Path_, Items.Select(Escape), new UTF8Encoding(false));
            }
            catch { }
        }

        static string Escape(string s) { return s.Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n"); }

        static string Unescape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) { i++; sb.Append(s[i] == 'n' ? "\r\n" : s[i].ToString()); }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }

    static class Settings
    {
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Corbol3D");
        static readonly string Path_ = Path.Combine(Dir, "settings.txt");
        static readonly Dictionary<string, string> values = new Dictionary<string, string>();

        public static void Load()
        {
            try
            {
                if (!File.Exists(Path_)) return;
                foreach (var ln in File.ReadAllLines(Path_, Encoding.UTF8))
                {
                    int i = ln.IndexOf('=');
                    if (i > 0) values[ln.Substring(0, i).Trim()] = ln.Substring(i + 1).Trim();
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(Path_, values.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value), new UTF8Encoding(false));
            }
            catch { }
        }

        public static string Get(string key, string def) { string v; return values.TryGetValue(key, out v) ? v : def; }
        public static int Get(string key, int def) { int v; return int.TryParse(Get(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def; }
        public static bool Get(string key, bool def) { string v = Get(key, ""); return v == "1" ? true : v == "0" ? false : def; }
        public static void Set(string key, string v) { values[key] = v ?? ""; }
        public static void Set(string key, int v) { values[key] = v.ToString(CultureInfo.InvariantCulture); }
        public static void Set(string key, bool v) { values[key] = v ? "1" : "0"; }
        public static void Remove(string key) { values.Remove(key); }
        public static void RemovePrefix(string prefix) { foreach (var k in values.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList()) values.Remove(k); }
    }

    class MainForm : Form
    {
        // --- interfaccia ---
        readonly Viewer3D viewer = new Viewer3D { Dock = DockStyle.Fill };
        readonly SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2 };
        readonly ToolStrip tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 2, 6, 2), RenderMode = ToolStripRenderMode.System };
        readonly StatusStrip status = new StatusStrip { SizingGrip = true };
        readonly ToolStripStatusLabel stSize = new ToolStripStatusLabel(), stInfo = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray }, stWarn = new ToolStripStatusLabel { ForeColor = Color.Firebrick };
        readonly ToolStripStatusLabel stPrint = new ToolStripStatusLabel { IsLink = true, LinkBehavior = LinkBehavior.HoverUnderline, ActiveLinkColor = Color.DarkOrange, LinkColor = Color.FromArgb(30, 30, 30) };
        readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        readonly TabStrip docTabs = new TabStrip { Dock = DockStyle.Top };
        // pulsanti sulla riga delle schede, a destra (Allega)
        readonly ToolStrip tabTools = new ToolStrip { Dock = DockStyle.None, GripStyle = ToolStripGripStyle.Hidden, AutoSize = true, Padding = new Padding(0, 0, 4, 0), CanOverflow = false, BackColor = TabStrip.TabBar, Renderer = new TabRowRenderer() };
        readonly ContextMenuStrip tabMenu = new ContextMenuStrip(), listMenu = new ContextMenuStrip();
        readonly Panel chatBox = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(6), BackColor = Color.White };
        readonly TextBox input = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = false };
        readonly Button btSend = new Button(), btStop = new Button(), btMic = new Button(), btHistory = new Button(), btNewChat = new Button();
        ToolStripButton tbAttach;
        int histPos = -1;        // richiesta della cronologia mostrata con ↑/↓ (-1 = nessuna: si sta scrivendo)
        string histDraft = "";   // quello che si stava scrivendo prima di sfogliare la cronologia
        bool browsing;           // il testo lo sta cambiando la cronologia, non l'utente
        readonly Label lbAttach = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 0, ForeColor = Color.SteelBlue, Cursor = Cursors.Hand };
        readonly Label lbBusy = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 0, ForeColor = Color.DimGray };
        // servizio e account in uso, sempre visibile in cima alla scheda Assistente
        readonly Label lbService = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 24, AutoEllipsis = true, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };
        readonly TextBox code = new TextBox { Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Font = new Font("Consolas", 9.5f), AcceptsTab = true, AcceptsReturn = true, MaxLength = 0 };
        readonly ToolStripButton tbUndo = new ToolStripButton(), tbRedo = new ToolStripButton();
        // pezzi del modello: elenco ad albero, pezzo selezionato, pulsanti
        readonly TreeView partTree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, FullRowSelect = true, ShowNodeToolTips = true, Font = new Font("Segoe UI", 10f) };
        readonly Label lbPart = new Label { Dock = DockStyle.Bottom, Height = 46, AutoEllipsis = true, ForeColor = Color.FromArgb(40, 90, 190), Padding = new Padding(0, 6, 0, 0) };
        readonly Label lbSel = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 0, AutoEllipsis = true, ForeColor = Color.FromArgb(40, 90, 190), Cursor = Cursors.Hand };
        readonly Button btPartAsk = new Button(), btPartUp = new Button(), btPartStl = new Button(), btPartDel = new Button(), btPartClear = new Button(),
                        btPartHide = new Button(), btPartShowAll = new Button();
        readonly CheckBox cbPartOnly = new CheckBox { Appearance = Appearance.Button, TextAlign = ContentAlignment.MiddleCenter };
        TabPage pageChat;
        bool fillingParts;
        ToolStripButton tbAssembled;
        ToolStripMenuItem mAsmView;
        ToolStripButton tbSlice, tbDims, tbGrid;
        CancellationTokenSource sliceCancel;
        ToolStripDropDownButton moreButton;
        readonly ToolStripMenuItem mUpdAvail = new ToolStripMenuItem { Visible = false };
        readonly MainForm previous;   // finestra che questa sostituisce (cambio di lingua), o null
        readonly ToolTip tips = new ToolTip();
        readonly System.Windows.Forms.Timer busyTimer = new System.Windows.Forms.Timer { Interval = 1000 };

        // --- stato ---
        // Ogni scheda è un Project; cur è quella attiva. Le proprietà qui sotto sono quelle della scheda attiva:
        // il lavoro che finisce dopo (assistente, costruzione, slice) usa invece il Project da cui è partito.
        List<Project> Projects { get { return docTabs.Docs; } }
        Project cur;
        object model { get { return cur.Model; } set { cur.Model = value; } }
        string modelName { get { return cur.Name; } set { cur.Name = value; } }
        string filePath { get { return cur.FilePath; } set { cur.FilePath = value; } }
        bool dirty { get { return cur.Dirty; } set { cur.Dirty = value; } }
        Solid solid { get { return cur.Solid; } }
        object print { get { return cur.Print; } set { cur.Print = value; } }
        List<AiMessage> history { get { return cur.History; } }
        PrintEstimate estimate;       // stima della scheda attiva (si ricalcola in ShowStats)

        readonly List<byte[]> attachments = new List<byte[]>();
        readonly List<string> attachmentNames = new List<string>();
        string localStatus;           // ultimo avviso dell'assistente locale, o null

        double BedW { get { return Settings.Get("bed.w", 220); } }
        double BedD { get { return Settings.Get("bed.d", 220); } }
        double BedH { get { return Settings.Get("bed.h", 250); } }

        static string AutosavePath { get { return Path.Combine(Settings.Dir, "autosave.c3d"); } }

        public MainForm(string open, MainForm previous)
        {
            this.previous = previous;
            Text = "Corbol3D";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;
            Size = new Size(Math.Max(900, Settings.Get("win.w", 1280)), Math.Max(600, Settings.Get("win.h", 800)));
            StartPosition = FormStartPosition.CenterScreen;
            if (Settings.Get("win.max", false)) WindowState = FormWindowState.Maximized;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildToolbar();
            BuildChatPanel();

            status.Items.AddRange(new ToolStripItem[] { stSize, stPrint, stInfo, stWarn });
            stPrint.Click += delegate { ShowPrintDetails(); };
            split.Panel1.Controls.Add(viewer);
            split.Panel2.Controls.Add(tabs);
            Controls.Add(split);
            // riga delle schede: le schede occupano tutto tranne i pulsanti a destra (come in CorbolPrompt)
            var tabRow = new Panel { Dock = DockStyle.Top, Height = docTabs.Height, BackColor = TabStrip.TabBar };
            docTabs.Dock = DockStyle.Fill;
            tabRow.Controls.Add(docTabs);
            tabRow.Controls.Add(tabTools);
            tabTools.BringToFront();
            EventHandler place = delegate
            {
                tabTools.Location = new Point(tabRow.ClientSize.Width - tabTools.Width, Math.Max(0, (tabRow.ClientSize.Height - tabTools.Height) / 2));
                tabRow.Padding = new Padding(0, 0, tabTools.Width + 4, 0);
            };
            tabRow.Resize += place;
            tabTools.SizeChanged += place;
            Controls.Add(tabRow);
            Controls.Add(tools);
            Controls.Add(status);

            docTabs.TabSelected += Activate;
            docTabs.TabCloseRequested += p => CloseTab(p);
            docTabs.NewRequested += NewProject;
            docTabs.Reordered += delegate { Autosave(); };
            docTabs.TabContextMenu += ShowTabMenu;
            docTabs.ListRequested += ShowTabList;

            // c'è sempre almeno una scheda; all'avvio quelle della volta scorsa la sostituiscono
            cur = NewTabProject();
            Projects.Add(cur);
            docTabs.Active = cur;
            chatBox.Controls.Add(cur.Chat);

            viewer.SetBed(BedW, BedD);
            viewer.Picked += OnPicked;
            Load += delegate
            {
                split.SplitterDistance = Math.Max(300, split.Width - Math.Max(320, Settings.Get("win.panel", 420)));   // la chat mai più stretta di 320 px
                if (previous != null) TakeOver(previous);
                else
                {
                    RestoreAutosave();
                    if (open != null) OpenFile(open);
                    if (model == null && history.Count == 0) { viewer.SetView(Viewer3D.View.Iso); Welcome(cur); }
                }
                input.Focus();
                input.SelectionStart = input.TextLength;
                Updater.Available += OnUpdateAvailable;
                if (Updater.Version != null) OnUpdateAvailable();
                else if (previous == null) Updater.CheckIfDue(this);
            };
            FormClosed += delegate { Updater.Available -= OnUpdateAvailable; };
            FormClosing += OnClosing;
            KeyDown += OnKeyDown;
            busyTimer.Tick += delegate { UpdateBusy(); };
            // l'assistente locale dice cosa sta facendo (avvio del modello, scrittura)
            Action<string> onLocal = st => { try { BeginInvoke((Action)(() => { localStatus = st; UpdateBusy(); })); } catch { } };
            LocalAi.Instance.StatusChanged += onLocal;
            FormClosed += delegate { LocalAi.Instance.StatusChanged -= onLocal; };
            UpdateTitle();
            UpdateUndo();
            ShowStats();
        }

        // --- costruzione dell'interfaccia ---

        ToolStripButton Tool(string text, string tip, EventHandler click)
        {
            var b = new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text, ToolTipText = tip };
            b.Click += click;
            tools.Items.Add(b);
            return b;
        }

        void BuildToolbar()
        {
            Tool(L.T("Nuovo", "New"), L.T("Nuovo progetto in una scheda nuova (Ctrl+N)", "New project in a new tab (Ctrl+N)"), delegate { NewProject(); });
            Tool(L.T("Apri…", "Open…"), L.T("Apri un progetto Corbol3D o un modello JSON (Ctrl+O)", "Open a Corbol3D project or a JSON model (Ctrl+O)"), delegate { OpenDialog(); });
            Tool(L.T("Salva", "Save"), L.T("Salva il progetto (Ctrl+S)", "Save the project (Ctrl+S)"), delegate { Save(false); });
            Tool(L.T("Salva con nome…", "Save as…"), L.T("Salva il progetto con un altro nome o in un'altra cartella (Ctrl+Maiusc+S)", "Save the project under another name or in another folder (Ctrl+Shift+S)"), delegate { Save(true); });
            tools.Items.Add(new ToolStripSeparator());
            Tool(L.T("Esporta STL", "Export STL"), L.T("Salva per lo slicer in formato STL (Ctrl+E)", "Save for the slicer as STL (Ctrl+E)"), delegate { ExportDialog("stl"); });
            Tool(L.T("Esporta 3MF", "Export 3MF"), L.T("Salva per lo slicer in formato 3MF", "Save for the slicer as 3MF"), delegate { ExportDialog("3mf"); });
            tbSlice = Tool(L.T("Stampa", "Print"), L.T("Crea il G-code per la tua stampante con PrusaSlicer, con le impostazioni consigliate, e lo manda alla stampante via Wi-Fi o lo salva per la scheda SD (Ctrl+G)", "Create the G-code for your printer with PrusaSlicer, with the recommended settings, and send it to the printer over Wi-Fi or save it for the SD card (Ctrl+G)"), delegate { SliceClick(); });
            tbSlice.Font = new Font(tbSlice.Font, FontStyle.Bold);
            tools.Items.Add(new ToolStripSeparator());
            tbUndo.Text = L.T("Annulla", "Undo"); tbUndo.ToolTipText = L.T("Torna al modello precedente (Ctrl+Z)", "Back to the previous model (Ctrl+Z)");
            tbRedo.Text = L.T("Ripeti", "Redo"); tbRedo.ToolTipText = L.T("Ctrl+Y", "Ctrl+Y");
            tbUndo.Click += delegate { Undo(); };
            tbRedo.Click += delegate { Redo(); };
            tools.Items.Add(tbUndo);
            tools.Items.Add(tbRedo);
            tools.Items.Add(new ToolStripSeparator());
            Tool(L.T("Prospettiva", "Perspective"), "1", delegate { viewer.SetView(Viewer3D.View.Iso); });
            Tool(L.T("Fronte", "Front"), "2", delegate { viewer.SetView(Viewer3D.View.Front); });
            Tool(L.T("Alto", "Top"), "3", delegate { viewer.SetView(Viewer3D.View.Top); });
            Tool(L.T("Destra", "Right"), "4", delegate { viewer.SetView(Viewer3D.View.Right); });
            Tool(L.T("Inquadra", "Fit"), L.T("Inquadra il modello (doppio clic sulla vista)", "Fit the model (double-click the view)"), delegate { viewer.ZoomToFit(); });
            tbDims = Tool(L.T("Misure", "Dimensions"), L.T("Mostra o nasconde le quote: larghezza, profondità e altezza in mm (M)", "Show or hide the dimensions: width, depth and height in mm (M)"), delegate { ToggleDims(); });
            tbDims.Checked = viewer.ShowDims = Settings.Get("view.dims", true);
            tbGrid = Tool(L.T("Griglia", "Grid"), L.T("Griglia sulle facce del pezzo, come in CorbolImg: di' all'assistente il punto preciso, es. «un foro da 5 mm in Fronte B3» (G)", "Grid on the faces of the part, like in CorbolImg: tell the assistant the exact spot, e.g. \"a 5 mm hole in Front B3\" (G)"), delegate { ToggleGrid(); });
            double gstep;
            double.TryParse(Settings.Get("view.gridStep", "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out gstep);
            viewer.SetGrid(Settings.Get("view.gridCols", 0), Settings.Get("view.gridRows", 0), gstep);
            tbGrid.Checked = viewer.ShowGrid = Settings.Get("view.grid", false);
            tools.Items.Add(new ToolStripSeparator());
            tbAssembled = Tool(L.T("Montato", "Assembled"), L.T("Mostra l'oggetto finito, con i pezzi montati come dice l'assistente (A)", "Show the finished object, with the parts assembled as the assistant says (A)"), delegate { ToggleAssembled(); });
            var gif = new ToolStripSplitButton("GIF")
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = L.T("Anteprima animata: una GIF del modello che gira su se stesso, aperta in CorbolImg", "Animated preview: a GIF of the model turning around, opened in CorbolImg")
            };
            gif.ButtonClick += delegate { MakeGif(false, 0); };
            gif.DropDownItems.Add(L.T("Anteprima dell'oggetto montato", "Preview of the assembled object"), null, delegate { MakeGif(false, 1); });
            gif.DropDownItems.Add(L.T("Anteprima dei pezzi come si stampano", "Preview of the parts as printed"), null, delegate { MakeGif(false, 2); });
            gif.DropDownItems.Add(L.T("Salva la GIF animata…", "Save the animated GIF…"), null, delegate { MakeGif(true, 0); });
            gif.DropDownItems.Add(new ToolStripSeparator());
            mAsmView = new ToolStripMenuItem(L.T("Mostra montato nella vista (A)", "Show assembled in the view (A)"), null, delegate { ToggleAssembled(); });
            gif.DropDownItems.Add(mAsmView);
            tools.Items.Add(gif);
            Tool(L.T("Copia immagine", "Copy image"), L.T("Copia la vista negli appunti", "Copy the view to the clipboard"), delegate
            {
                using (var b = viewer.CurrentImage()) Clipboard.SetImage(b);
            });

            var more = moreButton = new ToolStripDropDownButton("⋯") { Alignment = ToolStripItemAlignment.Right, ShowDropDownArrow = false, ToolTipText = L.T("Altro", "More") };
            more.DropDownItems.Add(L.T("Assistente IA…", "AI assistant…"), null, delegate { using (var f = new AiSettingsForm()) f.ShowDialog(this); UpdateService(); });
            more.DropDownItems.Add(L.T("Distinta in CorbolCalc (misure, peso, costo)", "Bill of materials in CorbolCalc (sizes, weight, cost)"), null, delegate { SendBom(); });
            more.DropDownItems.Add(Corbol.Link.OpenInMenu(L.T("App Corbol", "Corbol apps"), null));
            var printers = new ToolStripMenuItem(L.T("Stampante", "Printer"));
            printers.DropDownItems.Add("…");   // riempito all'apertura con le stampanti salvate
            printers.DropDownOpening += delegate { FillPrinterMenu(printers); };
            more.DropDownItems.Add(printers);
            var lang = new ToolStripMenuItem("Lingua / Language");
            var auto = new ToolStripMenuItem(L.T("Automatica (lingua di Windows)", "Automatic (Windows language)")) { Checked = L.Setting == "auto" };
            auto.Click += delegate { SetLanguage("auto"); };
            lang.DropDownItems.Add(auto);
            foreach (var l in L.All())
            {
                var code = l.Code;
                var it = new ToolStripMenuItem(l.Name) { Checked = L.Setting == code };
                it.Click += delegate { SetLanguage(code); };
                lang.DropDownItems.Add(it);
            }
            more.DropDownItems.Add(lang);
            more.DropDownItems.Add(new ToolStripSeparator());
            mUpdAvail.Font = new Font(mUpdAvail.Font, FontStyle.Bold);
            mUpdAvail.Click += delegate { Updater.Offer(this); };
            more.DropDownItems.Add(mUpdAvail);
            more.DropDownItems.Add(L.T("Controlla aggiornamenti", "Check for updates"), null, delegate { Updater.Check(this, true); });
            var autoUpd = new ToolStripMenuItem(L.T("Controlla automaticamente (una volta al giorno)", "Check automatically (once a day)")) { Checked = Updater.Auto, CheckOnClick = true };
            autoUpd.CheckedChanged += delegate
            {
                Updater.Auto = autoUpd.Checked;
                if (autoUpd.Checked) Updater.Check(this, false);
            };
            more.DropDownItems.Add(autoUpd);
            more.DropDownItems.Add(L.T("Pagina del progetto (GitHub)", "Project page (GitHub)"), null, delegate { Updater.OpenUrl(AppVersion.RepoUrl); });
            more.DropDownItems.Add(L.T("Informazioni su Corbol3D", "About Corbol3D"), null, delegate
            {
                MessageBox.Show(this, "Corbol3D " + AppVersion.Text + "\n" + AppVersion.Copyright + "\n\n" +
                    L.T("Disegno 3D per stampanti con un assistente IA.\nVista: trascina per ruotare, tasto destro per spostare, rotellina per lo zoom.",
                        "3D design for printers with an AI assistant.\nView: drag to rotate, right button to pan, wheel to zoom."),
                    "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            tools.Items.Add(more);
            // Allega sulla riga delle schede, a destra (come Preferiti in CorbolPrompt): vedi tabTools
            tbAttach = new ToolStripButton("📎 " + L.T("Allega", "Attach"))
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = L.T("Allega all'assistente una foto o uno schizzo dell'oggetto da disegnare (anche Ctrl+V nella richiesta)", "Attach a photo or a sketch of the object to draw for the assistant (or Ctrl+V in the request)")
            };
            tbAttach.Click += delegate { Attach(); };
            tabTools.Items.Add(tbAttach);
        }

        void BuildChatPanel()
        {
            pageChat = new TabPage(L.T("Assistente", "Assistant")) { Padding = new Padding(6) };
            var pageCode = new TabPage(L.T("Modello (JSON)", "Model (JSON)")) { Padding = new Padding(6) };

            btSend.Text = L.T("Chiedi", "Ask");
            btStop.Text = L.T("Ferma", "Stop");
            btMic.Text = "🎤 " + L.T("Detta", "Dictate");
            btHistory.Text = "🕘 " + L.T("Recenti", "Recent");
            btNewChat.Text = L.T("Nuova chat", "New chat");
            tips.SetToolTip(btSend, L.T("Chiedi all'assistente (Invio; Maiusc+Invio per andare a capo)", "Ask the assistant (Enter; Shift+Enter for a new line)"));
            tips.SetToolTip(btMic, L.T("Detta la richiesta (dettatura vocale di Windows, Win+H)", "Dictate the request (Windows voice typing, Win+H)"));
            tips.SetToolTip(btHistory, L.T("Richieste di questo disegno e richieste recenti (↑/↓ nella casella)", "Requests of this design and recent requests (↑/↓ in the box)"));
            tips.SetToolTip(btNewChat, L.T("Dimentica la conversazione (il modello resta)", "Forget the conversation (the model stays)"));
            btStop.Visible = false;
            btSend.Click += delegate { Send(); };
            btStop.Click += delegate { if (cur.AiCancel != null) cur.AiCancel.Cancel(); };
            btMic.Click += delegate { Dictate(); };
            btHistory.Click += delegate { ShowRequestMenu(); };
            btNewChat.Click += delegate { history.Clear(); cur.Chat.Clear(); Welcome(cur); };
            lbAttach.Click += delegate { attachments.Clear(); attachmentNames.Clear(); UpdateAttach(); };
            input.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; Send(); }
                // ↑ sulla prima riga / ↓ sull'ultima: sfoglia le richieste già fatte, come in CorbolPrompt
                else if (e.KeyCode == Keys.Up && e.Modifiers == Keys.None && input.GetLineFromCharIndex(input.SelectionStart) == 0)
                { if (BrowseRequests(-1)) e.Handled = e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down && e.Modifiers == Keys.None && input.GetLineFromCharIndex(input.SelectionStart) == input.GetLineFromCharIndex(input.TextLength))
                { if (BrowseRequests(1)) e.Handled = e.SuppressKeyPress = true; }
            };
            input.TextChanged += delegate { if (histPos >= 0 && !browsing) histPos = -1; };

            // Pulsanti sotto la richiesta, grandi e con il testo scritto, in 4 colonne uguali che seguono la larghezza
            // del pannello: detta, richieste recenti, nuova chat, Chiedi (o Ferma, nello stesso posto, mentre l'assistente lavora)
            var bottomBar = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 48, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 6, 0, 0) };
            for (int i = 0; i < 4; i++) bottomBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            bottomBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            foreach (var b in new[] { btMic, btHistory, btNewChat, btSend, btStop })
            {
                b.Dock = DockStyle.Fill;
                b.Margin = new Padding(0, 0, 6, 0);
            }
            btSend.Margin = btStop.Margin = new Padding(0);
            btSend.Font = btStop.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            var sendBox = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            sendBox.Controls.Add(btSend);
            sendBox.Controls.Add(btStop);
            bottomBar.Controls.Add(btMic, 0, 0);
            bottomBar.Controls.Add(btHistory, 1, 0);
            bottomBar.Controls.Add(btNewChat, 2, 0);
            bottomBar.Controls.Add(sendBox, 3, 0);

            var inputPanel = new Panel { Dock = DockStyle.Bottom, Height = 100, Padding = new Padding(0, 6, 0, 0) };
            inputPanel.Controls.Add(input);
            input.Font = new Font("Segoe UI", 10f);
            pageChat.Controls.Add(chatBox);
            pageChat.Controls.Add(lbBusy);
            pageChat.Controls.Add(inputPanel);
            pageChat.Controls.Add(lbAttach);
            pageChat.Controls.Add(lbSel);
            pageChat.Controls.Add(bottomBar);
            pageChat.Controls.Add(lbService);
            lbService.SendToBack();   // il primo a prendere posto in alto
            lbBusy.BringToFront(); chatBox.BringToFront();
            UpdateService();
            Activated += delegate { UpdateService(); };

            var apply = new Button { Text = L.T("Applica", "Apply"), AutoSize = true, MinimumSize = new Size(90, 28) };
            var copy = new Button { Text = L.T("Copia", "Copy"), AutoSize = true, MinimumSize = new Size(90, 28) };
            apply.Click += delegate { ApplyCode(); };
            copy.Click += delegate { if (code.Text.Length > 0) Clipboard.SetText(code.Text); };
            var codeBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 4, 0, 0) };
            codeBar.Controls.AddRange(new Control[] { apply, copy });
            var codeHelp = new Label
            {
                Dock = DockStyle.Top, Height = 34, ForeColor = Color.DimGray,
                Text = L.T("Il modello descritto dall'assistente. Puoi modificarlo a mano e premere Applica (Ctrl+Invio).", "The model as described by the assistant. You can edit it by hand and press Apply (Ctrl+Enter).")
            };
            code.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && e.Control) { e.SuppressKeyPress = true; ApplyCode(); } };
            pageCode.Controls.Add(code);
            pageCode.Controls.Add(codeHelp);
            pageCode.Controls.Add(codeBar);

            tabs.TabPages.Add(pageChat);
            tabs.TabPages.Add(BuildPartsPage());
            tabs.TabPages.Add(pageCode);
        }

        TabPage BuildPartsPage()
        {
            var page = new TabPage(L.T("Pezzi", "Parts")) { Padding = new Padding(6) };
            var help = new Label
            {
                Dock = DockStyle.Top, Height = 40, ForeColor = Color.DimGray,
                Text = L.T("Clicca un pezzo nella vista 3D o nell'elenco: diventa blu e il resto trasparente. Esc per deselezionare.",
                           "Click a part in the 3D view or in the list: it turns blue and the rest transparent. Esc to deselect.")
            };
            btPartAsk.Text = L.T("Chiedi all'assistente", "Ask the assistant");
            cbPartOnly.Text = L.T("Solo questo pezzo", "This part only");
            btPartUp.Text = L.T("Gruppo superiore", "Parent group");
            btPartStl.Text = L.T("Esporta STL…", "Export STL…");
            btPartDel.Text = L.T("Elimina", "Delete");
            btPartClear.Text = L.T("Deseleziona", "Deselect");
            tips.SetToolTip(btPartAsk, L.T("Scrivi all'assistente cosa cambiare in questo pezzo", "Tell the assistant what to change in this part"));
            tips.SetToolTip(cbPartOnly, L.T("Nasconde il resto del modello", "Hide the rest of the model"));
            tips.SetToolTip(btPartUp, L.T("Seleziona il gruppo che contiene questo pezzo", "Select the group that contains this part"));
            tips.SetToolTip(btPartStl, L.T("Salva solo questo pezzo in STL", "Save only this part as STL"));
            tips.SetToolTip(btPartDel, L.T("Toglie il pezzo dal modello (Annulla lo rimette)", "Remove the part from the model (Undo brings it back)"));
            btPartAsk.Click += delegate { tabs.SelectedTab = pageChat; input.Focus(); input.SelectionStart = input.TextLength; };
            cbPartOnly.CheckedChanged += delegate { viewer.PartOnly = cbPartOnly.Checked; };
            btPartUp.Click += delegate { if (cur.SelPath != null && cur.SelPath.Length > 1) SelectPart(cur.SelPath.Take(cur.SelPath.Length - 1).ToArray()); };
            btPartStl.Click += delegate { ExportPart(); };
            btPartDel.Click += delegate { DeletePart(); };
            btPartClear.Click += delegate { SelectPart(null); };
            btPartShowAll.Text = L.T("Mostra tutti", "Show all");
            tips.SetToolTip(btPartHide, L.T("Nasconde il pezzo nella vista (resta nel modello, nello STL e nella stampa). Puoi anche scrivere «nascondi la scatola»", "Hide the part in the view (it stays in the model, the STL and the print). You can also write \"hide the box\""));
            tips.SetToolTip(btPartShowAll, L.T("Rimette in vista i pezzi nascosti", "Bring the hidden parts back into view"));
            btPartHide.Click += delegate
            {
                var p = cur;
                if (p.SelPath == null) return;
                bool hidden = IsHidden(p, p.SelPath);
                var path = p.SelPath;
                HideParts(p, new[] { path }, !hidden);
            };
            btPartShowAll.Click += delegate { ShowAllParts(cur); };
            lbSel.Click += delegate { SelectPart(null); };
            partTree.AfterSelect += (s, e) => { if (!fillingParts && e.Node != null) SelectPart(e.Node.Tag as int[]); };

            // 2 colonne x 4 righe: i testi ci stanno interi anche con il pannello stretto
            var bar = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 152, ColumnCount = 2, RowCount = 4, Padding = new Padding(0, 4, 0, 0) };
            for (int i = 0; i < 2; i++) bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int i = 0; i < 4; i++) bar.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            var all = new Control[] { btPartAsk, cbPartOnly, btPartUp, btPartStl, btPartHide, btPartShowAll, btPartDel, btPartClear };
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Dock = DockStyle.Fill;
                all[i].Margin = new Padding(0, 0, i % 2 == 0 ? 6 : 0, 4);
                bar.Controls.Add(all[i], i % 2, i / 2);
            }
            btPartAsk.Font = new Font(btPartAsk.Font, FontStyle.Bold);
            page.Controls.Add(partTree);
            page.Controls.Add(help);
            page.Controls.Add(lbPart);
            page.Controls.Add(bar);
            partTree.BringToFront();
            UpdatePartUi(null);
            return page;
        }

        // --- pezzi: elenco, selezione, evidenziazione ---

        static bool SamePath(int[] a, int[] b)
        {
            if (a == null || b == null) return a == b;
            return a.SequenceEqual(b);
        }

        void FillParts()
        {
            fillingParts = true;
            partTree.BeginUpdate();
            partTree.Nodes.Clear();
            if (model != null)
            {
                int budget = 3000;
                var root = PartNode(model, new int[0], null, 0, ref budget);
                root.Text = L.T("Modello", "Model") + ": " + root.Text;
                partTree.Nodes.Add(root);
                if (budget > 2900) root.ExpandAll();
                else { root.Expand(); foreach (TreeNode n in root.Nodes) n.Expand(); }
            }
            partTree.EndUpdate();
            SyncPartTree();
            fillingParts = false;
        }

        TreeNode PartNode(object node, int[] path, string parentType, int index, ref int budget)
        {
            budget--;
            bool cut = parentType == "difference" && index >= 1;
            bool hidden = cur != null && IsHidden(cur, path);
            var tn = new TreeNode((hidden ? L.T("(nascosto) ", "(hidden) ") : "") + (cut ? "− " : "") + Parts.Label(node)) { Tag = path };
            if (cut)
            {
                tn.ForeColor = Color.Firebrick;
                tn.ToolTipText = L.T("Si toglie dal primo pezzo della differenza (foro, scasso, incisione)", "Cut away from the first part of the difference (hole, pocket, engraving)");
            }
            if (hidden) tn.ForeColor = Color.Gray;
            string type = ModelBuilder.TypeName(node);
            var kids = ModelBuilder.ChildrenOf(node);
            for (int i = 0; i < kids.Count && budget > 0; i++)
                tn.Nodes.Add(PartNode(kids[i], path.Concat(new[] { i }).ToArray(), type, i, ref budget));
            return tn;
        }

        void SyncPartTree()
        {
            if (cur == null) return;
            bool was = fillingParts;
            fillingParts = true;
            TreeNode found = null;
            if (cur.SelPath != null && partTree.Nodes.Count > 0)
            {
                found = partTree.Nodes[0];
                foreach (int i in cur.SelPath)
                {
                    if (found == null || i >= found.Nodes.Count) { found = null; break; }
                    found = found.Nodes[i];
                }
            }
            partTree.SelectedNode = found;
            if (found != null) found.EnsureVisible();
            fillingParts = was;
        }

        string PartTitle(Project p)
        {
            var node = ModelBuilder.NodeAt(p.Model, p.SelPath);
            return node != null ? Parts.Label(node) : "";
        }

        void UpdatePartUi(string error)
        {
            var p = cur;
            bool sel = p != null && p.SelPath != null;
            string title = sel ? PartTitle(p) : "";
            if (!sel) lbPart.Text = L.T("Nessun pezzo selezionato.", "No part selected.");
            else if (error != null) lbPart.Text = title + "\n" + error;
            else if (p.SelGeo == null) lbPart.Text = title + "\n…";
            else
            {
                var b = p.SelBounds;
                lbPart.Text = title + "\n" + (b.IsEmpty ? "" : string.Format(CultureInfo.CurrentCulture, "{0:0.##} × {1:0.##} × {2:0.##} mm", b.SizeX, b.SizeY, b.SizeZ));
            }
            lbPart.ForeColor = sel ? Color.FromArgb(40, 90, 190) : Color.DimGray;
            foreach (var c in new Control[] { btPartAsk, cbPartOnly, btPartDel, btPartClear }) c.Enabled = sel;
            btPartUp.Enabled = sel && p.SelPath.Length > 1;
            btPartStl.Enabled = sel && p.SelSolid != null && p.SelSolid.Polygons.Count > 0;
            btPartHide.Enabled = sel && p.SelPath.Length > 0;
            btPartHide.Text = sel && IsHidden(p, p.SelPath) ? L.T("Mostra", "Show") : L.T("Nascondi", "Hide");
            btPartShowAll.Enabled = p != null && p.Hidden.Count > 0;
            if (!sel && cbPartOnly.Checked) cbPartOnly.Checked = false;
            lbSel.Height = sel ? 24 : 0;
            lbSel.Text = sel ? L.T("Pezzo selezionato: ", "Selected part: ") + title + L.T("   (clic per deselezionare)", "   (click to deselect)") : "";
            SyncPartTree();
        }

        // Seleziona un pezzo della scheda attiva (null = nessuno; il modello intero vale come nessuno)
        void SelectPart(int[] path)
        {
            var p = cur;
            if (path != null && (path.Length == 0 || ModelBuilder.NodeAt(p.Model, path) == null)) path = null;
            if (SamePath(path, p.SelPath) && (path == null || p.SelGeo != null)) { UpdatePartUi(null); return; }
            if (path != null && p.ShowAssembled) { p.ShowAssembled = false; ShowSolid(false); UpdateAsmUi(); }   // si seleziona sui pezzi da stampare
            p.SelPath = path;
            RefreshPart(p);
        }

        // Ricostruisce in background il pezzo selezionato di p e lo evidenzia (se p è la scheda attiva)
        void RefreshPart(Project p)
        {
            int gen = ++p.SelGen;
            p.SelSolid = null; p.SelGeo = null; p.SelBounds = System.Windows.Media.Media3D.Rect3D.Empty;
            if (p == cur)
            {
                viewer.SetPart(null, p.SelBounds);
                UpdatePartUi(null);
            }
            var path = p.SelPath;
            var tree = p.Model;
            if (path == null || tree == null) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Solid s = null;
                System.Windows.Media.Media3D.Model3D geo = null;
                var b = System.Windows.Media.Media3D.Rect3D.Empty;
                string err = null;
                try { s = ModelBuilder.BuildPart(tree, path, CancellationToken.None); geo = Viewer3D.MakePart(s, out b); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (gen != p.SelGen) return;
                        p.SelSolid = s; p.SelGeo = geo; p.SelBounds = b;
                        if (p == cur) { viewer.SetPart(geo, b); UpdatePartUi(err); }
                    }));
                }
                catch { }
            });
        }

        // Clic sulla vista 3D: si seleziona la primitiva su cui sta il punto cliccato; clic fuori dal modello = deseleziona
        void OnPicked(System.Windows.Media.Media3D.Point3D? pt)
        {
            var p = cur;
            if (p.ShowAssembled) return;   // nel montato i pezzi non sono al loro posto di stampa
            if (pt == null) { if (p.SelPath != null) SelectPart(null); return; }
            if (p.Model == null) return;
            var at = new Vec3(pt.Value.X, pt.Value.Y, pt.Value.Z);
            if (p.Leaves != null && p.LeavesOf == p.Model) { SelectPart(Parts.Nearest(p.Leaves, at)); return; }
            var tree = p.Model;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<PartLeaf> leaves;
                try { leaves = ModelBuilder.BuildLeaves(tree, CancellationToken.None); }
                catch { return; }
                var path = Parts.Nearest(leaves, at);
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (p.Model != tree) return;
                        p.Leaves = leaves; p.LeavesOf = tree;
                        if (p == cur) SelectPart(path);
                    }));
                }
                catch { }
            });
        }

        // Il modello di p è cambiato: l'elenco si rifà; la selezione resta se il pezzo c'è ancora (stesso tipo e nome)
        void PartsModelChanged(Project p, object oldModel)
        {
            p.Leaves = null; p.LeavesOf = null;
            RefreshAssembly(p);
            if (p.SelPath != null)
            {
                var before = ModelBuilder.NodeAt(oldModel, p.SelPath) as IDictionary<string, object>;
                var now = ModelBuilder.NodeAt(p.Model, p.SelPath) as IDictionary<string, object>;
                bool same = before != null && now != null && ModelBuilder.TypeName(before) == ModelBuilder.TypeName(now) &&
                            AiJson.Str(before, "name") == AiJson.Str(now, "name");
                if (!same || now == null) p.SelPath = null;
                RefreshPart(p);
            }
            ResolveHidden(p);
            if (p == cur) { FillParts(); UpdatePartUi(null); }
        }

        // ---------- pezzi nascosti (solo nella vista) ----------

        static bool IsPrefix(int[] pre, int[] path) { return pre.Length <= path.Length && pre.SequenceEqual(path.Take(pre.Length)); }

        // nascosto lui o un pezzo che lo contiene
        static bool IsHidden(Project p, int[] path) { return path != null && p.Hidden.Any(h => IsPrefix(h.Path, path)); }

        static int[] FindNode(object node, int[] path, string type, string name)
        {
            var d = node as IDictionary<string, object>;
            if (d == null) return null;
            if (path.Length > 0 && AiJson.Str(d, "name") == name && ModelBuilder.TypeName(d) == type) return path;
            var kids = ModelBuilder.ChildrenOf(node);
            for (int i = 0; i < kids.Count; i++)
            {
                var r = FindNode(kids[i], path.Concat(new[] { i }).ToArray(), type, name);
                if (r != null) return r;
            }
            return null;
        }

        // Il modello è cambiato: ogni pezzo nascosto si cerca al suo posto (stesso tipo e nome), poi per nome altrove
        void ResolveHidden(Project p)
        {
            if (p.Hidden.Count == 0) return;
            var keep = new List<HiddenPart>();
            foreach (var h in p.Hidden)
            {
                var now = ModelBuilder.NodeAt(p.Model, h.Path) as IDictionary<string, object>;
                if (now != null && ModelBuilder.TypeName(now) == h.Type && AiJson.Str(now, "name") == h.Name) { keep.Add(h); continue; }
                if (h.Name == null || p.Model == null) continue;
                var found = FindNode(p.Model, new int[0], h.Type, h.Name);
                if (found != null) { h.Path = found; keep.Add(h); }
            }
            p.Hidden.Clear();
            p.Hidden.AddRange(keep);
            RefreshHidden(p);
        }

        // Nasconde (hide) o rimette in vista i pezzi indicati; il primo pezzo di una differenza vale per la differenza
        List<string> HideParts(Project p, IEnumerable<int[]> paths, bool hide)
        {
            var names = new List<string>();
            if (p.Model == null) return names;
            foreach (var raw in paths)
            {
                var path = hide ? Parts.HideTarget(p.Model, raw) : raw;
                if (path == null || path.Length == 0) continue;
                var node = ModelBuilder.NodeAt(p.Model, path);
                if (node == null) continue;
                if (hide)
                {
                    if (IsHidden(p, path)) continue;
                    p.Hidden.RemoveAll(h => IsPrefix(path, h.Path));   // i pezzi dentro non servono più a parte
                    p.Hidden.Add(new HiddenPart { Path = path, Type = ModelBuilder.TypeName(node), Name = AiJson.Str(node, "name") });
                }
                else
                {
                    // si rimette in vista lui, i pezzi nascosti che contiene e quello nascosto che lo contiene
                    if (p.Hidden.RemoveAll(h => IsPrefix(path, h.Path) || IsPrefix(h.Path, path)) == 0) continue;
                }
                names.Add(Parts.Label(node));
            }
            if (names.Count == 0) return names;
            if (hide && p.SelPath != null && IsHidden(p, p.SelPath)) { if (p == cur) SelectPart(null); else p.SelPath = null; }
            RefreshHidden(p);
            if (p == cur) { FillParts(); UpdatePartUi(null); }
            return names;
        }

        void ShowAllParts(Project p)
        {
            if (p.Hidden.Count == 0) return;
            p.Hidden.Clear();
            RefreshHidden(p);
            if (p == cur) { FillParts(); UpdatePartUi(null); }
        }

        // La vista senza i pezzi nascosti: il modello senza di loro, costruito in background
        void RefreshHidden(Project p)
        {
            int gen = ++p.ViewGen;
            p.ViewGeo = null; p.ViewReady = false; p.ViewBounds = System.Windows.Media.Media3D.Rect3D.Empty;
            if (p.Hidden.Count == 0 || p.Model == null) { if (p == cur) ShowSolid(false); return; }
            var tree = Parts.WithoutAll(p.Model, p.Hidden.Select(h => h.Path));
            ThreadPool.QueueUserWorkItem(delegate
            {
                System.Windows.Media.Media3D.Model3D geo = null;
                var b = System.Windows.Media.Media3D.Rect3D.Empty;
                try
                {
                    var s = ModelBuilder.Build(tree, CancellationToken.None);
                    int tris;
                    if (s != null && s.Polygons.Count > 0) geo = Viewer3D.MakeModel(s, out b, out tris);
                }
                catch { }   // non resta niente (es. tutti i pezzi nascosti): vista vuota
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (gen != p.ViewGen) return;
                        p.ViewGeo = geo; p.ViewBounds = b; p.ViewReady = true;
                        if (p == cur) ShowSolid(false);
                    }));
                }
                catch { }
            });
        }

        // Per l'assistente: quali pezzi l'utente ha nascosto
        void AppendHidden(StringBuilder sb, Project p)
        {
            if (p.Hidden.Count == 0) return;
            sb.Append("Parts hidden in the view by the user (still in the model, printed and exported; not visible in the views you get): ")
              .Append(string.Join(", ", p.Hidden.Select(h => Parts.PathText(h.Path) + " (" + Parts.Label(ModelBuilder.NodeAt(p.Model, h.Path)) + ")")))
              .Append(".\n");
        }

        // Cosa chiede l'assistente di cambiare nella vista: pezzi nascosti e griglia
        void ApplyView(Project p, IDictionary<string, object> v)
        {
            if (v == null) return;
            object o;
            if (v.TryGetValue("show_all", out o) && o is bool && (bool)o) ShowAllParts(p);
            if (v.TryGetValue("show", out o)) HideParts(p, PathList(o), false);
            if (v.TryGetValue("hide", out o)) HideParts(p, PathList(o), true);
            if (v.TryGetValue("grid", out o) && p == cur)
            {
                var g = o as IDictionary<string, object>;
                string s = o as string;
                if (g != null)
                {
                    int cols = (int)Num(g, "cols"), rows = (int)Num(g, "rows");
                    double step = Num(g, "step");
                    if (cols > 0 && rows > 0) SetGridMode(cols, rows, 0);
                    else if (step > 0) SetGridMode(0, 0, step);
                    else if (g.ContainsKey("on")) { if ((g["on"] as bool?) != viewer.ShowGrid) ToggleGrid(); }
                }
                else if (s == "auto") SetGridMode(0, 0, 0);
                else if (s == "on" && !viewer.ShowGrid) ToggleGrid();
                else if (s == "off" && viewer.ShowGrid) ToggleGrid();
            }
        }

        static double Num(IDictionary<string, object> d, string k)
        {
            object o;
            if (!d.TryGetValue(k, out o) || o == null) return 0;
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        static List<int[]> PathList(object o)
        {
            var res = new List<int[]>();
            var l = o as System.Collections.IEnumerable;
            if (o is string) l = new[] { o };
            if (l == null) return res;
            foreach (var x in l) { var p = Parts.ParsePath(x as string); if (p != null) res.Add(p); }
            return res;
        }

        // Griglia: colonne × righe, oppure caselle di step mm, oppure (tutto 0) automatica; la accende se è spenta
        void SetGridMode(int cols, int rows, double step)
        {
            viewer.SetGrid(cols, rows, step);
            Settings.Set("view.gridCols", viewer.GridCols);
            Settings.Set("view.gridRows", viewer.GridRows);
            Settings.Set("view.gridStep", viewer.GridStepMm.ToString(CultureInfo.InvariantCulture));
            if (!viewer.ShowGrid) ToggleGrid(); else Settings.Save();
        }

        // ---------- comandi che Corbol3D capisce da solo, senza l'assistente (subito) ----------

        static readonly System.Text.RegularExpressions.RegexOptions RxOpt = System.Text.RegularExpressions.RegexOptions.IgnoreCase;
        const string RxVerb = @"^(?:(?:fai|metti|imposta|usa|crea|cambia|make|set|use|change)\s+)?(?:la\s+|una\s+|the\s+|a\s+)?(?:griglia|grid)\s+";
        static readonly System.Text.RegularExpressions.Regex RxGridNxM = new System.Text.RegularExpressions.Regex(RxVerb + @"(?:di\s+|da\s+|a\s+|in\s+|of\s+|to\s+)?(\d{1,2})\s*(?:x|×|\*|per|by)\s*(\d{1,2})$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxGridMm = new System.Text.RegularExpressions.Regex(RxVerb + @"(?:di\s+|da\s+|a\s+|of\s+)?(\d+(?:[.,]\d+)?)\s*mm$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxGridAuto = new System.Text.RegularExpressions.Regex(RxVerb + @"(?:automatica|auto|normale|automatic)$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxGridOn = new System.Text.RegularExpressions.Regex(@"^(?:accendi|mostra|attiva|show|turn on)\s+(?:la\s+|the\s+)?(?:griglia|grid)$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxGridOff = new System.Text.RegularExpressions.Regex(@"^(?:spegni|nascondi|togli|disattiva|hide|turn off)\s+(?:la\s+|the\s+)?(?:griglia|grid)$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxShowAll = new System.Text.RegularExpressions.Regex(@"^(?:mostra|fai vedere|rimetti|show)\s+(?:tutto|tutti(?:\s+i\s+pezzi)?|all(?:\s+parts)?|everything)$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxHide = new System.Text.RegularExpressions.Regex(@"^(?:nascondi|hide)\s+(?:il\s+|lo\s+|la\s+|i\s+|gli\s+|le\s+|l'\s*|the\s+)?(.+)$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxShow = new System.Text.RegularExpressions.Regex(@"^(?:mostra|fai vedere|rimetti|show)\s+(?:il\s+|lo\s+|la\s+|i\s+|gli\s+|le\s+|l'\s*|the\s+)?(.+)$", RxOpt);
        static readonly System.Text.RegularExpressions.Regex RxThis = new System.Text.RegularExpressions.Regex(@"^(?:questo|questa|questo pezzo|pezzo selezionato|this|this part|selected part)$", RxOpt);

        // true = fatto (reply = cosa dire); false = la richiesta va all'assistente
        bool LocalCommand(Project p, string text, out string reply)
        {
            reply = null;
            string t = text.Trim().TrimEnd('.', '!', ' ');
            System.Text.RegularExpressions.Match m;
            if ((m = RxGridNxM.Match(t)).Success)
            {
                SetGridMode(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), 0);
                reply = L.F("Griglia di {0} colonne × {1} righe su ogni faccia.", "Grid of {0} columns × {1} rows on every face.", viewer.GridCols, viewer.GridRows);
                return true;
            }
            if ((m = RxGridMm.Match(t)).Success)
            {
                double mm;
                if (!double.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out mm) || mm <= 0) return false;
                SetGridMode(0, 0, mm);
                reply = L.F("Griglia a caselle di {0} mm.", "Grid with {0} mm cells.", mm);
                return true;
            }
            if (RxGridAuto.IsMatch(t)) { SetGridMode(0, 0, 0); reply = L.T("Griglia automatica.", "Automatic grid."); return true; }
            if (RxGridOn.IsMatch(t)) { if (!viewer.ShowGrid) ToggleGrid(); reply = L.T("Griglia accesa.", "Grid on."); return true; }
            if (RxGridOff.IsMatch(t)) { if (viewer.ShowGrid) ToggleGrid(); reply = L.T("Griglia spenta.", "Grid off."); return true; }
            if (p.Model == null) return false;
            if (RxShowAll.IsMatch(t))
            {
                if (p.Hidden.Count == 0) { reply = L.T("Non c'è nessun pezzo nascosto.", "No part is hidden."); return true; }
                ShowAllParts(p);
                reply = L.T("Tutti i pezzi sono di nuovo in vista.", "All parts are visible again.");
                return true;
            }
            if ((m = RxHide.Match(t)).Success)
            {
                string what = m.Groups[1].Value.Trim();
                List<int[]> found = RxThis.IsMatch(what) ? (p.SelPath != null ? new List<int[]> { p.SelPath } : new List<int[]>()) : Parts.FindByName(p.Model, what);
                if (found.Count != 1) return false;   // nessuno o più di uno: decide l'assistente
                var names = HideParts(p, found, true);
                reply = names.Count > 0 ? L.T("Nascosto: ", "Hidden: ") + string.Join(", ", names) + L.T(". Resta nel modello e nello STL; «mostra tutto» lo rimette in vista.", ". It stays in the model and the STL; \"show all\" brings it back.")
                                        : L.T("È già nascosto.", "It is already hidden.");
                return true;
            }
            if ((m = RxShow.Match(t)).Success && p.Hidden.Count > 0)
            {
                string what = m.Groups[1].Value.Trim();
                var found = Parts.FindByName(p.Model, what).Where(x => IsHidden(p, x)).ToList();
                if (found.Count != 1) return false;
                var names = HideParts(p, found, false);
                if (names.Count == 0) return false;
                reply = L.T("Di nuovo in vista: ", "Visible again: ") + string.Join(", ", names) + ".";
                return true;
            }
            return false;
        }

        void ExportPart()
        {
            var p = cur;
            if (p.SelSolid == null || p.SelSolid.Polygons.Count == 0) return;
            var node = ModelBuilder.NodeAt(p.Model, p.SelPath) as IDictionary<string, object>;
            string part = node != null ? (AiJson.Str(node, "name") ?? Parts.TypeLabel(ModelBuilder.TypeName(node))) : "pezzo";
            string baseName = filePath != null ? Path.GetFileNameWithoutExtension(filePath) : modelName.Length > 0 ? modelName : "modello";
            using (var dlg = new SaveFileDialog { Filter = "STL (*.stl)|*.stl", FileName = SafeName(baseName + " - " + part) + ".stl", InitialDirectory = LastDir() })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Export.Stl(p.SelSolid, dlg.FileName, part);
                    Settings.Set("lastDir", Path.GetDirectoryName(dlg.FileName));
                    Settings.Save();
                    stInfo.Text = L.F("Esportato {0}", "Exported {0}", Path.GetFileName(dlg.FileName));
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void DeletePart()
        {
            var p = cur;
            if (p.SelPath == null || p.AiCancel != null) return;
            string title = PartTitle(p);
            string where = Parts.PathText(p.SelPath);
            var tree = Parts.Without(p.Model, p.SelPath);
            if (tree == null) return;
            BuildModel(p, tree, err =>
            {
                if (err != null)
                {
                    if (p == cur) MessageBox.Show(this, L.T("Senza questo pezzo il modello non si costruisce:", "Without this part the model does not build:") + "\n" + err, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                PushUndo(p);
                var old = p.Model;
                p.Model = tree;
                p.Dirty = true;
                p.SelPath = null;
                RefreshPart(p);   // toglie anche l'evidenziazione dalla vista
                UpdateCode(p, old);
                UpdateTitle();
                Autosave();
                Say(p, "Corbol3D", L.T("Pezzo eliminato: ", "Part deleted: ") + title, Color.Gray);
                p.History.Add(new AiMessage("user", "(I deleted the part " + where + " (" + title + ") by hand; the current model below is without it.)"));
                p.History.Add(new AiMessage("assistant", "OK."));
            });
        }

        // --- anteprima animata ---

        // mode: 0 = montato se l'oggetto è fatto di più pezzi, 1 = montato, 2 = i pezzi come si stampano
        void MakeGif(bool saveAs, int mode)
        {
            var p = cur;
            if (solid == null || solid.Polygons.Count == 0)
            {
                MessageBox.Show(this, L.T("Non c'è ancora nessun modello da mostrare.", "There is no model to show yet."), "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool assembled = mode == 1 || (mode == 0 && ModelBuilder.IsMultiPart(p.Model));
            if (assembled && !ModelBuilder.IsMultiPart(p.Model)) assembled = false;   // un pezzo solo: è già «montato»
            if (assembled && p.AsmGeo == null)
            {
                if (p.Assembly != null && !p.AsmDone) { p.AsmGifPending = true; stInfo.Text = L.T("Preparo l'oggetto montato…", "Preparing the assembled object…"); return; }
                AskAssembly(p, true);
                return;
            }
            string baseName = SafeName(filePath != null ? Path.GetFileNameWithoutExtension(filePath) : modelName.Length > 0 ? modelName : cur.Title);
            if (baseName.Length == 0) baseName = "modello";
            if (assembled) baseName += L.T(" - montato", " - assembled");
            string path;
            if (saveAs)
            {
                using (var dlg = new SaveFileDialog { Filter = L.T("GIF animata", "Animated GIF") + " (*.gif)|*.gif", FileName = baseName + ".gif", InitialDirectory = LastDir() })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    path = dlg.FileName;
                    Settings.Set("lastDir", Path.GetDirectoryName(path));
                    Settings.Save();
                }
            }
            else
            {
                string dir = Path.Combine(Path.GetTempPath(), "Corbol3D");
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, baseName + ".gif");
            }
            stInfo.Text = L.T("Creo la GIF animata…", "Making the animated GIF…");
            status.Refresh();
            Cursor.Current = Cursors.WaitCursor;
            List<System.Windows.Media.Imaging.BitmapSource> frames;
            try { frames = assembled ? viewer.Turntable(480, 360, 48, p.AsmGeo, p.AsmBounds) : viewer.Turntable(480, 360, 48, p.ShowAssembled ? cur.Geo : null, cur.GeoBounds); }
            catch (Exception ex)
            {
                ShowStats();
                MessageBox.Show(this, ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            UseWaitCursor = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err = null;
                try { Gif.Save(path, frames, 6); }   // 48 fotogrammi da 0,06 s: un giro in meno di 3 secondi
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        UseWaitCursor = cur.Building;
                        ShowStats();
                        if (err != null) { MessageBox.Show(this, err, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                        stInfo.Text = L.F("GIF animata: {0}", "Animated GIF: {0}", path);
                        if (!saveAs) OpenImage(path);
                    }));
                }
                catch { }
            });
        }

        // --- oggetto montato ---

        // Ricalcola i pezzi stampati e, se c'è il montaggio, l'oggetto montato di p (in background)
        void RefreshAssembly(Project p)
        {
            int gen = ++p.AsmGen;
            bool announce = p.AsmAnnounce;
            p.AsmAnnounce = false;
            p.AsmGeo = null; p.AsmBounds = System.Windows.Media.Media3D.Rect3D.Empty; p.AsmMissing = null; p.AsmDone = false;
            var tree = p.Model;
            var asm = p.Assembly;
            var parts = p.TopPartsOf == tree ? p.TopParts : null;
            if (tree == null || asm == null || !ModelBuilder.IsMultiPart(tree)) { p.AsmDone = true; AssemblyReady(p); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<TopPart> tp = parts;
                System.Windows.Media.Media3D.Model3D geo = null;
                var b = System.Windows.Media.Media3D.Rect3D.Empty;
                List<string> missing = null;
                try
                {
                    if (tp == null) tp = ModelBuilder.BuildTopParts(tree, CancellationToken.None);
                    var solids = Parts.Assemble(tp, asm, out missing);
                    if (solids.Count > 0) geo = Viewer3D.MakeAssembly(solids, out b);
                }
                catch { }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (gen != p.AsmGen) return;
                        if (p.Model == tree && tp != null) { p.TopParts = tp; p.TopPartsOf = tree; }
                        p.AsmGeo = geo; p.AsmBounds = b; p.AsmMissing = missing; p.AsmDone = true;
                        if (announce && missing != null && missing.Count > 0)
                            Say(p, "Corbol3D", L.T("Montaggio: non trovo i pezzi ", "Assembly: parts not found: ") + string.Join(", ", missing), Color.DarkOrange);
                        AssemblyReady(p);
                    }));
                }
                catch { }
            });
        }

        void AssemblyReady(Project p)
        {
            bool zoom = false;
            if (p.AsmGeo == null)
            {
                p.ShowAssembled = p.AsmShowPending = p.AsmGifPending = false;
            }
            else if (p.AsmShowPending)
            {
                p.AsmShowPending = false;
                p.ShowAssembled = zoom = true;
                if (p == cur) SelectPart(null);
            }
            if (p == cur)
            {
                ShowSolid(false);
                if (zoom) viewer.ZoomToFit();
                UpdateAsmUi();
                if (p.AsmGifPending) { p.AsmGifPending = false; MakeGif(false, 1); }
            }
        }

        void UpdateAsmUi()
        {
            if (tbAssembled == null) return;
            tbAssembled.Checked = mAsmView.Checked = cur.ShowAssembled && cur.AsmGeo != null;
            ShowStats();
        }

        // Tasto A / pulsante Montato: oggetto finito <-> pezzi da stampare
        void ToggleAssembled()
        {
            var p = cur;
            if (p.ShowAssembled)
            {
                p.ShowAssembled = false;
                ShowSolid(false);
                viewer.ZoomToFit();
                UpdateAsmUi();
                return;
            }
            if (p.Model == null) return;
            if (!ModelBuilder.IsMultiPart(p.Model))
            {
                stInfo.Text = L.T("Il modello è un pezzo unico: è già come viene finito.", "The model is a single part: it already looks finished.");
                return;
            }
            if (p.AsmGeo != null) { SelectPart(null); p.ShowAssembled = true; ShowSolid(false); viewer.ZoomToFit(); UpdateAsmUi(); return; }
            if (p.Assembly != null && !p.AsmDone) { p.AsmShowPending = true; return; }
            AskAssembly(p, false);
        }

        // L'assistente non ha ancora detto come si montano i pezzi (o il montaggio non va): glielo si chiede
        void AskAssembly(Project p, bool thenGif)
        {
            if (p.AiCancel != null)
            {
                Say(p, "Corbol3D", L.T("Aspetta che l'assistente finisca, poi riprova.", "Wait for the assistant to finish, then try again."), Color.Gray);
                return;
            }
            p.AsmGifPending = thenGif;
            p.AsmShowPending = !thenGif;
            Say(p, "Corbol3D", L.T("Chiedo all'assistente come si montano i pezzi…", "Asking the assistant how the parts go together…"), Color.Gray);
            Ask(p, "Send only the \"assembly\" of the current model: how the printed parts are put together in the finished object (see \"Assembled view\"). Do not change the model." +
                (p.AsmMissing != null && p.AsmMissing.Count > 0 ? " Your previous assembly named parts that do not exist: " + string.Join(", ", p.AsmMissing) + "." : ""),
                new List<byte[]>(), null);
        }

        // I pezzi stampati, per l'assistente: nome, centro e misure sul piano (servono a calcolare il montaggio)
        void AppendPrintedParts(StringBuilder sb, Project p)
        {
            if (!ModelBuilder.IsMultiPart(p.Model)) return;
            if (p.TopPartsOf == p.Model && p.TopParts != null && p.TopParts.Count > 0)
            {
                sb.Append("Printed parts (direct children of the model: bounding-box centre and size as they lie on the bed):\n");
                foreach (var t in p.TopParts)
                {
                    var c = (t.Box.Min + t.Box.Max) * 0.5; var z = t.Box.Size;
                    sb.AppendFormat(CultureInfo.InvariantCulture, "- \"{0}\": centre [{1:0.##}, {2:0.##}, {3:0.##}], size {4:0.##} x {5:0.##} x {6:0.##} mm\n", t.Name, c.X, c.Y, c.Z, z.X, z.Y, z.Z);
                }
            }
            if (p.Assembly != null) sb.Append("Current assembly: ").Append(AiJson.Json.Serialize(p.Assembly)).Append('\n');
            if (p == cur && p.ShowAssembled && p.AsmGeo != null) sb.Append("The 4 views show the ASSEMBLED object (one colour per part), not the print layout.\n");
        }

        // Apre l'immagine in CorbolImg se è installato, se no con il programma predefinito di Windows
        void OpenImage(string path)
        {
            try
            {
                if (Corbol.Link.FindExe("CorbolImg") != null) Corbol.Link.Open("CorbolImg", new[] { path });
                else Process.Start(path);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        void UpdateService()
        {
            lbService.Text = L.F("Servizio: {0}", "Service: {0}", AiSettings.Describe());
        }

        void Welcome(Project p)
        {
            Say(p, L.T("Assistente", "Assistant"), L.T(
                "Ciao! Descrivi l'oggetto da stampare, con le misure se le conosci. Per esempio:\n" +
                "• «un portapenne esagonale alto 10 cm, pareti 2 mm»\n" +
                "• «una staffa a L 40×40 mm, spessa 4, con due fori per viti M4»\n" +
                "• «una scatola 80×60×30 con coperchio a incastro»\n" +
                "Puoi anche allegare una foto o uno schizzo (pulsante con la graffetta, oppure Ctrl+V). Poi chiedi le modifiche: «più alto», «arrotonda gli angoli»…\n" +
                "Servizio: " + AiSettings.Describe() + " (si cambia dal menu in alto a destra → Assistente IA).",
                "Hi! Describe the object to print, with sizes if you know them. For example:\n" +
                "• \"a hexagonal pen holder 10 cm tall, 2 mm walls\"\n" +
                "• \"an L bracket 40×40 mm, 4 mm thick, with two holes for M4 screws\"\n" +
                "• \"an 80×60×30 box with a snap-on lid\"\n" +
                "You can also attach a photo or a sketch (paper-clip button, or Ctrl+V). Then ask for changes: \"taller\", \"round the corners\"…\n" +
                "Service: " + AiSettings.Describe() + " (change it from the menu at the top right → AI assistant)."), Color.SeaGreen);
        }

        // --- chat ---

        void Say(string who, string text, Color color) { Say(cur, who, text, color); }

        void Say(Project p, string who, string text, Color color)
        {
            var chat = p.Chat;
            chat.SelectionStart = chat.TextLength;
            chat.SelectionLength = 0;
            if (chat.TextLength > 0) chat.AppendText("\n");
            chat.SelectionFont = new Font(Font, FontStyle.Bold);
            chat.SelectionColor = color;
            chat.AppendText(who + "\n");
            chat.SelectionFont = Font;
            chat.SelectionColor = Color.Black;
            chat.AppendText(text.Trim() + "\n");
            chat.SelectionStart = chat.TextLength;
            chat.ScrollToCaret();
        }

        // Richiesta arrivata da un'altra app Corbol: come se l'utente l'avesse scritta
        // --- distinta per CorbolCalc (Bom.cs) ---

        // Prende nel thread dell'interfaccia quello che serve; il lavoro pesante (pezzi e stime) lo fa la funzione restituita
        public Func<string> BomJob(out string title)
        {
            var p = cur;
            if (p == null || p.Solid == null || p.Solid.Polygons.Count == 0)
                throw new Exception(L.T("Non c'è un modello: prima disegna qualcosa.", "There is no model: draw something first."));
            var model = p.Model;
            var whole = p.Solid;
            var cached = p.TopPartsOf == model ? p.TopParts : null;
            var prof = PrintProfile.From(p.Print);
            var printer = PrinterClass.Find(Settings.Get("printer.speed", "normal"));
            string t = title = p.Title;
            return () =>
            {
                var parts = cached ?? (ModelBuilder.IsMultiPart(model) ? ModelBuilder.BuildTopParts(model, CancellationToken.None) : null);
                return Bom.Csv(t, whole, parts, prof, printer);
            };
        }

        void SendBom()
        {
            Func<string> job;
            string title;
            try { job = BomJob(out title); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            stInfo.Text = L.T("Preparo la distinta…", "Preparing the bill of materials…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Exception err = null;
                try { Corbol.Link.Call("CorbolCalc", "text", new[] { L.T("Distinta ", "BOM ") + title, job() }, 60000); }
                catch (Exception ex) { err = ex; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        stInfo.Text = err == null ? L.T("Distinta aperta in CorbolCalc", "Bill of materials opened in CorbolCalc") : "";
                        if (err != null) MessageBox.Show(this, err.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
                }
                catch { }
            });
        }

        public bool AskFromLink(string text)
        {
            if (cur.AiCancel != null) return false;
            input.Text = text;
            attachments.Clear(); attachmentNames.Clear(); UpdateAttach();
            Send();
            return true;
        }

        void Send()
        {
            if (cur.AiCancel != null) return;
            string text = input.Text.Trim();
            if (text.Length == 0 && attachments.Count == 0) return;
            string local;
            if (attachments.Count == 0 && text.Length > 0 && LocalCommand(cur, text, out local))
            {
                Say(L.T("Tu", "You"), text, Color.SteelBlue);
                Say(cur, "Corbol3D", local, Color.Gray);
                RequestHistory.Add(text);
                histPos = -1; histDraft = "";
                input.Clear();
                return;
            }
            if (text.Length == 0) text = L.T("Disegna l'oggetto dell'immagine.", "Draw the object in the image.");
            Say(L.T("Tu", "You") + (attachmentNames.Count > 0 ? "  + " + string.Join(", ", attachmentNames) : ""), text, Color.SteelBlue);
            if (input.Text.Trim().Length > 0)
            {
                RequestHistory.Add(text);
                cur.Prompts.Add(text);   // resta nel progetto: si salva nel .c3d
            }
            histPos = -1; histDraft = "";
            input.Clear();
            cur.AutoFixes = 0;
            cur.AiSeconds = 0;
            var imgs = new List<byte[]>(attachments);
            attachments.Clear(); attachmentNames.Clear(); UpdateAttach();
            Ask(cur, text, imgs, null);
        }

        // Le altre schede aperte: sempre i nomi; il modello di quelle nominate nella richiesta (o di tutte se si parla
        // delle "schede" in generale), finché ci sta. Così l'assistente può riprendere o combinare pezzi di altri progetti.
        void AppendOtherTabs(StringBuilder sb, Project p, string request)
        {
            var others = Projects.Where(o => o != p).ToList();
            if (others.Count == 0) return;
            sb.Append("Other open tabs: ").Append(string.Join(", ", others.Select(o => "\"" + o.Title + "\"" + (o.Model == null ? " (empty)" : "")))).Append(".\n");
            bool all = TabWords.IsMatch(request);
            int room = 60000;
            foreach (var o in others)
            {
                if (o.Model == null || !(all || Mentions(request, o.Title))) continue;
                string json = AiJson.Json.Serialize(o.Model);
                if (json.Length > room) { sb.Append("(Model of tab \"").Append(o.Title).Append("\" not included: too long.)\n"); continue; }
                sb.Append("Model of tab \"").Append(o.Title).Append("\" (JSON, read only):\n").Append(json).Append('\n');
                room -= json.Length;
            }
        }

        // Il pezzo selezionato dall'utente: «questo», «questo pezzo» si riferiscono a lui
        void AppendSelectedPart(StringBuilder sb, Project p)
        {
            var node = ModelBuilder.NodeAt(p.Model, p.SelPath);
            if (node == null) return;
            string json = AiJson.Json.Serialize(node);
            if (json.Length > 20000) json = json.Substring(0, 20000) + " ...(cut)";
            sb.Append("Selected part (chosen by the user in the part list or by clicking the 3D view; in the views it is blue and the rest of the model is transparent): ")
              .Append(Parts.PathText(p.SelPath)).Append(" = ").Append(json).Append('\n');
            if (p.SelGeo != null && !p.SelBounds.IsEmpty)
            {
                var b = p.SelBounds;
                sb.AppendFormat(CultureInfo.InvariantCulture, "Selected part in place: {0:0.##} x {1:0.##} x {2:0.##} mm, X {3:0.##}..{4:0.##}, Y {5:0.##}..{6:0.##}, Z {7:0.##}..{8:0.##}.\n",
                    b.SizeX, b.SizeY, b.SizeZ, b.X, b.X + b.SizeX, b.Y, b.Y + b.SizeY, b.Z, b.Z + b.SizeZ);
            }
            sb.Append("Words like \"this\", \"this part\", \"questo\", \"questo pezzo\", \"qui\" in the request refer to the selected part.\n");
        }

        static readonly System.Text.RegularExpressions.Regex TabWords = new System.Text.RegularExpressions.Regex(
            @"\b(schede|tabs|altra scheda|other tab)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // La richiesta nomina la scheda? (parola intera, senza badare a maiuscole)
        static bool Mentions(string text, string title)
        {
            if (string.IsNullOrEmpty(title) || title.Length < 2) return false;
            int i = text.IndexOf(title, StringComparison.OrdinalIgnoreCase);
            while (i >= 0)
            {
                bool before = i == 0 || !char.IsLetterOrDigit(text[i - 1]);
                int e = i + title.Length;
                bool after = e >= text.Length || !char.IsLetterOrDigit(text[e]);
                if (before && after) return true;
                i = text.IndexOf(title, i + 1, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        // Manda la richiesta all'assistente per la scheda p. fixFor = JSON che non si è costruito (correzione automatica)
        void Ask(Project p, string userText, List<byte[]> images, string fixFor)
        {
            string missing;
            var provider = AiSettings.Create(out missing);
            if (provider == null)
            {
                Say(p, L.T("Assistente", "Assistant"), missing + " " + L.T("Configuralo dal menu in alto a destra → Assistente IA.", "Set it up from the menu at the top right → AI assistant."), Color.Firebrick);
                return;
            }

            // L'ultimo messaggio contiene il modello attuale e le viste; quelli vecchi solo il testo
            var sb = new StringBuilder();
            var sol = p.Solid;
            if (p.Model != null)
            {
                sb.Append("Current model (JSON):\n").Append(AiJson.Json.Serialize(p.Model)).Append('\n');
                if (sol != null)
                {
                    var b = sol.Bounds;
                    sb.AppendFormat(CultureInfo.InvariantCulture, "Current size: {0:0.##} x {1:0.##} x {2:0.##} mm, X {3:0.##}..{4:0.##}, Y {5:0.##}..{6:0.##}, Z {7:0.##}..{8:0.##}.\n",
                        b.Size.X, b.Size.Y, b.Size.Z, b.Min.X, b.Max.X, b.Min.Y, b.Max.Y, b.Min.Z, b.Max.Z);
                }
            }
            else sb.Append("Current model: none (empty bed).\n");
            if (p.Print != null) sb.Append("Current print settings: ").Append(AiJson.Json.Serialize(p.Print)).Append('\n');
            var est = p == cur ? estimate : null;
            if (est != null && sol != null)
                sb.AppendFormat(CultureInfo.InvariantCulture, "Estimated print: {0}, {1:0} g, supports {2} (overhangs beyond 45 deg: {3:0} mm2), printer class: {4}.\n",
                    PrintEstimate.Duration(est.Seconds), est.Grams, est.UseSupports ? "yes" : "no", est.OverhangArea, est.Printer.Id);
            if (fixFor == null) AppendOtherTabs(sb, p, userText);
            if (fixFor == null) AppendSelectedPart(sb, p);
            AppendHidden(sb, p);
            AppendPrintedParts(sb, p);
            // griglia accesa: le misure di colonne e righe, così «Fronte B3» diventa un punto preciso
            if (p == cur && viewer.ShowGrid && p.Model != null)
            {
                string grid = viewer.GridDescription();
                if (grid != null) sb.Append(grid);
            }
            if (fixFor != null) sb.Append("\n").Append(userText);
            else sb.Append("\nUser request:\n").Append(userText);

            var msg = new AiMessage("user", sb.ToString());
            // le viste si fotografano dalla vista 3D: solo se mostra proprio questa scheda
            if (p == cur && p.Model != null && sol != null && AiSettings.SendImage)
            {
                // all'assistente locale un'immagine più piccola: meno token da leggere, risposta più rapida
                bool local = provider is LocalAi;
                try { msg.Jpegs.Add(viewer.Snapshot(local ? 320 : 480, local ? 240 : 360, SizeText())); } catch { }
            }
            msg.Jpegs.AddRange(images);

            var req = new AiRequest { System = Prompt.System(BedW, BedD, BedH) + Corbol.Link.AiPrompt() +
                "In Corbol3D the reply is JSON: put any <corbol> tag inside the \"say\" text (with its quotes escaped as JSON requires)." };
            // al massimo gli ultimi 20 messaggi di testo
            req.Messages.AddRange(p.History.Skip(Math.Max(0, p.History.Count - 20)));
            if (req.Messages.Count > 0 && req.Messages[0].Role != "user") req.Messages.RemoveAt(0);
            req.Messages.Add(msg);

            p.History.Add(new AiMessage("user", fixFor != null ? userText : userText + (images.Count > 0 ? " [" + images.Count + " image(s) attached]" : "")));

            p.AiCancel = new CancellationTokenSource();
            var token = p.AiCancel.Token;
            p.AiStart = DateTime.Now;
            RefreshBusy();
            ThreadPool.QueueUserWorkItem(delegate
            {
                AiResult res;
                try { res = provider.Run(req, null, token); }
                catch (Exception ex) { res = new AiResult { Error = ex.Message }; }
                try { BeginInvoke((Action)(() => OnAnswer(p, res))); } catch { }
            });
        }

        void OnAnswer(Project p, AiResult res)
        {
            p.AiCancel = null;
            // montato o GIF in attesa del montaggio: valgono solo se questa risposta lo porta
            bool wantGif = p.AsmGifPending, wantShow = p.AsmShowPending;
            p.AsmGifPending = p.AsmShowPending = false;
            RefreshBusy();
            if (!Projects.Contains(p)) return;   // scheda chiusa nel frattempo
            if (res.Cancelled)
            {
                Say(p, L.T("Assistente", "Assistant"), L.T("(fermato)", "(stopped)"), Color.Gray);
                p.History.Add(new AiMessage("assistant", "(stopped by the user)"));
                return;
            }
            if (!res.Ok)
            {
                Say(p, L.T("Assistente", "Assistant"), res.Error, Color.Firebrick);
                p.History.Add(new AiMessage("assistant", "(error: " + res.Error + ")"));
                return;
            }
            if (p.AiSeconds >= 0) p.AiSeconds += (DateTime.Now - p.AiStart).TotalSeconds;
            var r = AssistantParse.Parse(res.Text);
            string cleanSay;
            var acts = Corbol.Link.TakeActions(r.Say, out cleanSay);
            r.Say = cleanSay;
            string say = string.IsNullOrEmpty(r.Say) ? (r.Model != null ? L.T("Ecco il modello.", "Here is the model.") : "…") : r.Say;
            Say(p, L.T("Assistente", "Assistant"), say, Color.SeaGreen);
            var answer = new AiMessage("assistant", (say + (r.Model != null ? "\n[model updated]" : r.Print != null ? "\n[print settings updated]" : "") + (r.View != null ? "\n[view changed]" : "")).Trim());
            p.History.Add(answer);
            Corbol.Link.RunActions(this, acts,
                (a, txt, ok) => { if (Projects.Contains(p)) Say(p, "Corbol3D", Corbol.Link.Note(a, txt, ok), ok ? Color.Gray : Color.DarkOrange); },
                sum => { answer.Text += sum == null ? "\n[the user did not allow the commands for the other apps]" : "\n[results of the commands for the other apps]\n" + sum; });
            if (r.Assembly != null) { p.AsmGifPending = wantGif; p.AsmShowPending = wantShow; }
            else if (wantGif || wantShow) Say(p, "Corbol3D", L.T("L'assistente non ha mandato il montaggio dei pezzi.", "The assistant did not send the assembly of the parts."), Color.DarkOrange);
            if (r.Model == null)
            {
                // solo la vista (pezzi nascosti, griglia), nuove impostazioni di stampa (es. «stampalo in PETG») e/o il montaggio
                if (r.View != null) ApplyView(p, r.View);
                if (r.Print != null || r.Assembly != null)
                {
                    PushUndo(p);
                    if (r.Print != null) p.Print = r.Print;
                    p.Dirty = true;
                    UpdateTitle();
                    if (p == cur) ShowStats();
                    if (r.Assembly != null) { p.Assembly = r.Assembly; p.AsmAnnounce = true; RefreshAssembly(p); }
                    Autosave();
                }
                return;
            }

            string json = AiJson.Json.Serialize(r.Model);
            BuildModel(p, r.Model, err =>
            {
                if (!Projects.Contains(p)) return;
                if (err == null)
                {
                    PushUndo(p);
                    p.Model = r.Model;
                    if (r.Print != null) p.Print = r.Print;
                    if (r.Assembly != null) { p.Assembly = r.Assembly; p.AsmAnnounce = true; }
                    if (!string.IsNullOrEmpty(r.Name)) p.Name = SafeName(r.Name);
                    p.Dirty = true;
                    if (p == cur) ShowStats();
                    UpdateCode(p);
                    if (r.View != null) ApplyView(p, r.View);
                    UpdateTitle();
                    Autosave();
                    return;
                }
                if (p.AutoFixes < 2)
                {
                    p.AutoFixes++;
                    Say(p, "Corbol3D", L.T("Il modello non si costruisce: ", "The model does not build: ") + err + "\n" + L.T("Chiedo all'assistente di correggerlo…", "Asking the assistant to fix it…"), Color.DarkOrange);
                    Ask(p, "The model you sent fails to build: " + err + "\nThe failing model was:\n" + json + "\nFix it and send the complete corrected model.", new List<byte[]>(), json);
                }
                else Say(p, "Corbol3D", L.T("Il modello non si costruisce: ", "The model does not build: ") + err, Color.Firebrick);
            });
        }

        // Pulsanti Chiedi/Ferma e riga «sta disegnando» seguono la scheda attiva; la barra delle schede segna quelle al lavoro
        void RefreshBusy()
        {
            bool busy = cur.AiCancel != null;
            btSend.Visible = !busy;
            btStop.Visible = busy;
            lbBusy.Height = busy ? 22 : 0;
            if (Projects.Any(x => x.AiCancel != null)) busyTimer.Start(); else busyTimer.Stop();
            UpdateBusy();
            docTabs.Invalidate();
        }

        void UpdateBusy()
        {
            int s = (int)(DateTime.Now - cur.AiStart).TotalSeconds;
            string what = localStatus ?? L.T("L'assistente sta disegnando…", "The assistant is drawing…");
            lbBusy.Text = what + " " + (s >= 60 ? (s / 60) + " min " + (s % 60).ToString("00") + " s" : s + " s");
        }

        static void LoadPrompts(Project p, object list)
        {
            p.Prompts.Clear();
            var l = list as System.Collections.IEnumerable;
            if (l == null || list is string) return;
            foreach (var x in l) { var s = x as string; if (!string.IsNullOrEmpty(s)) p.Prompts.Add(s); }
        }

        // ---------- cronologia delle richieste (come in CorbolPrompt) ----------

        void PutRequest(string q)
        {
            browsing = true; input.Text = q; browsing = false;
            histPos = -1;
            tabs.SelectedTab = pageChat;
            input.Focus();
            input.SelectionStart = input.TextLength;
        }

        // dir -1 = richiesta precedente, +1 = successiva; false se non c'è niente da sfogliare (la freccia muove il cursore)
        bool BrowseRequests(int dir)
        {
            var items = RequestHistory.Items;
            if (items.Count == 0) return false;
            int pos;
            if (histPos < 0)
            {
                if (dir > 0) return false;
                histDraft = input.Text;
                pos = items.Count - 1;
            }
            else
            {
                pos = histPos + dir;
                if (pos < 0) return true;   // già alla più vecchia
            }
            browsing = true;
            if (pos >= items.Count) { histPos = -1; input.Text = histDraft; }
            else { histPos = pos; input.Text = items[pos]; }
            browsing = false;
            input.SelectionStart = input.TextLength;
            return true;
        }

        static ToolStripMenuItem RequestItem(string q, Action click)
        {
            string label = q.Replace("\r", "").Replace("\n", " ⏎ ");
            if (label.Length > 80) label = label.Substring(0, 79) + "…";
            var mi = new ToolStripMenuItem(label.Replace("&", "&&"));
            if (q.Length > 80 || q.Contains("\n")) mi.ToolTipText = q.Length > 600 ? q.Substring(0, 600) + "…" : q;
            mi.Click += delegate { click(); };
            return mi;
        }

        static ToolStripMenuItem MenuTitle(string text)
        {
            var t = new ToolStripMenuItem(text) { Enabled = false };
            t.Font = new Font(t.Font, FontStyle.Bold);
            return t;
        }

        void ShowRequestMenu()
        {
            var menu = new ContextMenuStrip();
            var p = cur;
            // le richieste che hanno fatto questo disegno (salvate nel progetto), dalla prima all'ultima
            if (p.Prompts.Count > 0)
            {
                menu.Items.Add(MenuTitle(L.T("Richieste di questo disegno", "Requests of this design")));
                foreach (var q in p.Prompts.Skip(Math.Max(0, p.Prompts.Count - 25)))
                {
                    string qq = q;
                    menu.Items.Add(RequestItem(q, delegate { PutRequest(qq); }));
                }
                menu.Items.Add(L.T("Copia tutte le richieste di questo disegno", "Copy all the requests of this design"), null, delegate
                {
                    Clipboard.SetText(string.Join("\r\n\r\n", p.Prompts.Select((q, i) => (i + 1) + ". " + q)));
                    stInfo.Text = L.T("Richieste copiate negli appunti", "Requests copied to the clipboard");
                });
                menu.Items.Add(new ToolStripSeparator());
            }
            var items = RequestHistory.Items;
            menu.Items.Add(MenuTitle(L.T("Richieste recenti", "Recent requests")));
            if (items.Count == 0) menu.Items.Add(new ToolStripMenuItem(L.T("Nessuna richiesta fatta finora", "No requests made yet")) { Enabled = false });
            for (int i = items.Count - 1; i >= Math.Max(0, items.Count - 25); i--)
            {
                string q = items[i];
                menu.Items.Add(RequestItem(q, delegate { PutRequest(q); }));
            }
            if (items.Count > 0)
            {
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(L.T("Cancella le richieste recenti", "Clear the recent requests"), null, delegate { RequestHistory.Clear(); histPos = -1; });
            }
            menu.Closed += delegate { BeginInvoke((Action)menu.Dispose); };
            menu.Show(btHistory, Point.Empty, ToolStripDropDownDirection.AboveRight);
        }

        void Attach()
        {
            using (var dlg = new OpenFileDialog { Filter = L.T("Immagini", "Images") + "|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp;*.heic;*.tif;*.tiff", Multiselect = true })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                foreach (var f in dlg.FileNames)
                {
                    try
                    {
                        attachments.Add(ToJpeg(f, 1280));
                        attachmentNames.Add(Path.GetFileName(f));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, Path.GetFileName(f) + ": " + ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                UpdateAttach();
            }
        }

        // Immagini incollate con Ctrl+V nella richiesta
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // schede: prima del TabControl della chat, che userebbe Ctrl+Tab per sé
            if (keyData == (Keys.Control | Keys.Tab) || keyData == (Keys.Control | Keys.PageDown)) { NextTab(1); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab) || keyData == (Keys.Control | Keys.PageUp)) { NextTab(-1); return true; }
            if (keyData == (Keys.Control | Keys.W) || keyData == (Keys.Control | Keys.F4)) { CloseTab(cur); return true; }
            if (keyData == (Keys.Control | Keys.V) && input.Focused && Clipboard.ContainsImage())
            {
                using (var img = Clipboard.GetImage())
                {
                    attachments.Add(ToJpeg(img, 1280));
                    attachmentNames.Add(L.T("immagine incollata", "pasted image"));
                }
                UpdateAttach();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void UpdateAttach()
        {
            lbAttach.Height = attachments.Count > 0 ? 22 : 0;
            lbAttach.Text = L.T("Allegati: ", "Attached: ") + string.Join(", ", attachmentNames) + "   " + L.T("(clic per togliere)", "(click to remove)");
        }

        static byte[] ToJpeg(string file, int max)
        {
            using (var img = Image.FromFile(file)) return ToJpeg(img, max);
        }

        static byte[] ToJpeg(Image img, int max)
        {
            double k = Math.Min(1.0, (double)max / Math.Max(img.Width, img.Height));
            int w = Math.Max(1, (int)(img.Width * k)), h = Math.Max(1, (int)(img.Height * k));
            using (var bmp = new Bitmap(w, h))
            using (var g = Graphics.FromImage(bmp))
            using (var ms = new MemoryStream())
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(img, 0, 0, w, h);
                var enc = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                var ps = new EncoderParameters(1);
                ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                bmp.Save(ms, enc, ps);
                return ms.ToArray();
            }
        }

        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);

        // Dettatura: cursore in fondo alla richiesta e dettatura vocale di Windows (Win+H)
        void Dictate()
        {
            input.Focus();
            input.SelectionStart = input.TextLength;
            const byte LWin = 0x5B, H = 0x48;
            const int KeyUp = 2;
            keybd_event(LWin, 0, 0, IntPtr.Zero);
            keybd_event(H, 0, 0, IntPtr.Zero);
            keybd_event(H, 0, KeyUp, IntPtr.Zero);
            keybd_event(LWin, 0, KeyUp, IntPtr.Zero);
        }

        // --- modello ---

        // Costruisce in background e, se riesce, lo mostra. done(null) = riuscito, done(errore) = no (la vista non cambia)
        void BuildModel(Project p, object tree, Action<string> done)
        {
            int gen = ++p.BuildGen;
            if (p.BuildCancel != null) p.BuildCancel.Cancel();
            var cts = p.BuildCancel = new CancellationTokenSource();
            p.Building = true;
            if (p == cur)
            {
                stInfo.Text = L.T("Costruzione del modello…", "Building the model…");
                UseWaitCursor = true;
            }
            docTabs.Invalidate();
            var sw = Stopwatch.StartNew();
            double ai = p.AiSeconds;
            p.AiSeconds = -1;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Solid s = null;
                string err = null;
                try { s = tree == null ? new Solid() : ModelBuilder.Build(tree, cts.Token); }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { err = ex.Message; }
                if (err == null && s.Polygons.Count == 0 && tree != null) err = L.T("il modello è vuoto (le differenze o le intersezioni hanno tolto tutto?)", "the model is empty (did differences or intersections remove everything?)");
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (gen != p.BuildGen) return;
                        p.Building = false;
                        if (p == cur) UseWaitCursor = false;
                        docTabs.Invalidate();
                        if (err == null)
                        {
                            SetSolid(p, s);
                            double build = sw.Elapsed.TotalSeconds;   // calcolo + vista 3D + stima di stampa
                            p.Timing = ai >= 0
                                ? L.F("assistente {0:0} s + costruzione {1:0.0} s", "assistant {0:0} s + building {1:0.0} s", ai, build)
                                : L.F("costruito in {0:0.0} s", "built in {0:0.0} s", build);
                        }
                        else if (ai >= 0) p.AiSeconds = ai;   // se si chiede una correzione, il tempo si somma
                        if (p == cur) ShowStats();
                        done(err);
                    }));
                }
                catch { }
            });
        }

        // Il solido costruito va nella sua scheda; la vista 3D cambia solo se è quella attiva
        void SetSolid(Project p, Solid s)
        {
            p.Solid = s;
            p.Geo = null;
            p.GeoBounds = System.Windows.Media.Media3D.Rect3D.Empty;
            if (p == cur) ShowSolid(true);
            else p.Camera = null;   // alla prossima apertura si inquadra il modello nuovo
        }

        // Mostra nella vista 3D il solido della scheda attiva (la geometria si prepara la prima volta e si tiene)
        void ShowSolid(bool fitIfNew)
        {
            var s = cur.Solid;
            bool wasEmpty = viewerEmpty;
            if (cur.Geo == null && s != null && s.Polygons.Count > 0)
            {
                int tris;
                System.Windows.Media.Media3D.Rect3D bounds;
                cur.Geo = Viewer3D.MakeModel(s, out bounds, out tris);
                cur.GeoBounds = bounds;
            }
            var geo = s != null && s.Polygons.Count > 0 ? cur.Geo : null;
            if (cur.ShowAssembled && cur.AsmGeo != null && geo != null) viewer.SetModel(cur.AsmGeo, cur.AsmBounds);
            else if (geo != null && cur.Hidden.Count > 0 && cur.ViewReady)   // senza i pezzi nascosti
                viewer.SetModel(cur.ViewGeo, cur.ViewGeo != null ? cur.ViewBounds : System.Windows.Media.Media3D.Rect3D.Empty);
            else viewer.SetModel(geo, geo != null ? cur.GeoBounds : System.Windows.Media.Media3D.Rect3D.Empty);
            viewerEmpty = geo == null;
            if (fitIfNew && wasEmpty) viewer.SetView(Viewer3D.View.Iso);
            ShowStats();
        }

        bool viewerEmpty = true;

        string SizeText()
        {
            if (solid == null || solid.Polygons.Count == 0) return "";
            var z = solid.Bounds.Size;
            return string.Format(CultureInfo.CurrentCulture, "{0:0.#} × {1:0.#} × {2:0.#} mm", z.X, z.Y, z.Z);
        }

        void ShowStats()
        {
            if (solid == null || solid.Polygons.Count == 0)
            {
                stSize.Text = L.T("Nessun modello", "No model");
                stInfo.Text = L.F("Piano {0} × {1} mm", "Bed {0} × {1} mm", BedW, BedD);
                stWarn.Text = "";
                stPrint.Text = "";
                stPrint.Visible = false;
                estimate = null;
                return;
            }
            var b = solid.Bounds;
            estimate = PrintEstimate.Compute(solid, PrintProfile.From(print), PrinterClass.Find(Settings.Get("printer.speed", "normal")));
            if (cur.LastSlice != null && cur.LastSliceKey == SliceKey()) estimate.Exact = cur.LastSlice;   // dopo lo slice: tempo e grammi di PrusaSlicer
            stSize.Text = SizeText();
            stPrint.Visible = true;
            stPrint.Text = estimate.Short();
            stPrint.ToolTipText = estimate.Details() + "\n\n" + L.T("Clic per copiare o leggere tutto.", "Click to copy or read it all.");
            stInfo.Text = cur.Building ? L.T("Costruzione del modello…", "Building the model…")
                : L.F("volume {0:0.#} cm³ · {1} triangoli", "volume {0:0.#} cm³ · {1} triangles", estimate.Volume / 1000, estimate.Triangles)
                  + (cur.Timing.Length > 0 ? " · " + cur.Timing : "")
                  + (cur.Hidden.Count > 0 ? " · " + L.F("{0} pezzi nascosti (Pezzi → Mostra tutti)", "{0} hidden parts (Parts → Show all)", cur.Hidden.Count) : "");
            if (cur.ShowAssembled && cur.AsmGeo != null)
            {
                var ab = cur.AsmBounds;
                stInfo.Text = L.F("Vista: oggetto montato {0:0.#} × {1:0.#} × {2:0.#} mm (A per i pezzi da stampare)", "View: assembled object {0:0.#} × {1:0.#} × {2:0.#} mm (A for the print layout)", ab.SizeX, ab.SizeY, ab.SizeZ);
            }
            var warn = new List<string>();
            if (b.Min.X < -BedW / 2 - 0.01 || b.Max.X > BedW / 2 + 0.01 || b.Min.Y < -BedD / 2 - 0.01 || b.Max.Y > BedD / 2 + 0.01 || b.Max.Z > BedH + 0.01)
                warn.Add(L.T("esce dal piano di stampa", "outside the build volume"));
            if (b.Min.Z < -0.01) warn.Add(L.T("sotto il piano", "below the bed"));
            else if (b.Min.Z > 0.01) warn.Add(L.T("sollevato dal piano", "floating above the bed"));
            stWarn.Text = warn.Count > 0 ? "⚠ " + string.Join(", ", warn) : "";
        }

        void ShowPrintDetails()
        {
            if (estimate == null) return;
            string text = estimate.Details();
            var r = MessageBox.Show(this, text + "\n\n" + L.T("Copiare negli appunti?", "Copy to the clipboard?"), L.T("Stampa", "Printing"), MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (r == DialogResult.Yes) Clipboard.SetText(text);
        }

        void UpdateCode() { UpdateCode(cur); }

        void UpdateCode(Project p) { UpdateCode(p, null); }

        // Il modello di p è cambiato (oldModel = quello di prima, se si sa): testo JSON ed elenco dei pezzi
        void UpdateCode(Project p, object oldModel)
        {
            PartsModelChanged(p, oldModel);
            string t = p.Model == null ? "" : JsonPretty.Format(p.Model).Replace("\n", "\r\n");
            if (p == cur) code.Text = t;
            else { p.CodeText = t; p.CodeModified = false; }
        }

        void ApplyCode()
        {
            string txt = code.Text.Trim();
            object tree = null;
            if (txt.Length > 0)
            {
                try { tree = AiJson.Json.DeserializeObject(txt); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, L.T("JSON non valido:", "Invalid JSON:") + "\n" + ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!(tree is IDictionary<string, object>))
                {
                    MessageBox.Show(this, L.T("Il modello deve essere un oggetto JSON con \"type\".", "The model must be a JSON object with \"type\"."), "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            var p = cur;
            BuildModel(p, tree, err =>
            {
                if (err != null)
                {
                    if (p == cur) MessageBox.Show(this, err, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    else Say(p, "Corbol3D", L.T("Il modello non si costruisce: ", "The model does not build: ") + err, Color.Firebrick);
                    return;
                }
                PushUndo(p);
                p.Model = tree;
                p.Dirty = true;
                UpdateCode(p);
                UpdateTitle();
                Autosave();
                Say(p, "Corbol3D", L.T("Modello modificato a mano.", "Model edited by hand."), Color.Gray);
                p.History.Add(new AiMessage("user", "(I edited the model JSON by hand; the current model below includes my changes.)"));
                p.History.Add(new AiMessage("assistant", "OK."));
            });
        }

        // --- annulla / ripeti (ogni scheda ha i suoi) ---

        static string Snapshot(Project p) { return AiJson.Json.Serialize(new Dictionary<string, object> { { "name", p.Name }, { "model", p.Model }, { "print", p.Print }, { "assembly", p.Assembly } }); }

        void Restore(string snap)
        {
            var o = AiJson.Parse(snap) as IDictionary<string, object>;
            if (o == null) return;
            object m; o.TryGetValue("model", out m);
            object pr; o.TryGetValue("print", out pr);
            var p = cur;
            p.Name = AiJson.Str(o, "name") ?? "";
            p.Model = m;
            p.Print = pr;
            object asm; o.TryGetValue("assembly", out asm);
            p.Assembly = asm;
            p.Timing = "";
            UpdateCode();
            UpdateTitle();
            BuildModel(p, m, err => { if (err != null && p == cur) stWarn.Text = err; });
            UpdateUndo();
        }

        void PushUndo(Project p)
        {
            p.Undo.Add(Snapshot(p));
            if (p.Undo.Count > 100) p.Undo.RemoveAt(0);
            p.Redo.Clear();
            UpdateUndo();
        }

        void Undo()
        {
            var p = cur;
            if (p.Undo.Count == 0) return;
            p.Redo.Add(Snapshot(p));
            var s = p.Undo[p.Undo.Count - 1];
            p.Undo.RemoveAt(p.Undo.Count - 1);
            p.Dirty = true;
            Restore(s);
            p.History.Add(new AiMessage("user", "(I pressed Undo: the model went back to the previous version.)"));
            p.History.Add(new AiMessage("assistant", "OK."));
        }

        void Redo()
        {
            var p = cur;
            if (p.Redo.Count == 0) return;
            p.Undo.Add(Snapshot(p));
            var s = p.Redo[p.Redo.Count - 1];
            p.Redo.RemoveAt(p.Redo.Count - 1);
            p.Dirty = true;
            Restore(s);
        }

        void UpdateUndo()
        {
            tbUndo.Enabled = cur.Undo.Count > 0;
            tbRedo.Enabled = cur.Redo.Count > 0;
        }

        // --- file ---

        void UpdateTitle()
        {
            Text = (dirty && model != null ? "● " : "") + cur.Title + " - Corbol3D";
            docTabs.Invalidate();
        }

        static string SafeName(string s)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '-');
            s = s.Trim().Trim('.');
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }

        // --- schede ---

        RichTextBox NewChat()
        {
            return new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, DetectUrls = false, Font = Font };
        }

        Project NewTabProject()
        {
            int n = 1;
            while (Projects.Any(x => x.FilePath == null && x.Name.Length == 0 && x.UntitledNo == n)) n++;
            return new Project { Chat = NewChat(), UntitledNo = n };
        }

        // Passa alla scheda p: si mette da parte ciò che è sullo schermo (JSON in modifica, richiesta, inquadratura) e si mostra p
        void Activate(Project p)
        {
            if (p == cur || !Projects.Contains(p)) return;
            if (cur != null && Projects.Contains(cur))
            {
                cur.CodeText = code.Text; cur.CodeModified = code.Modified;
                cur.InputText = input.Text;
                cur.Camera = viewer.Camera;
            }
            Show(p);
        }

        // Mette sullo schermo la scheda p (senza salvare quella di prima)
        void Show(Project p)
        {
            cur = p;
            docTabs.Active = p;
            docTabs.EnsureVisible(p);
            chatBox.Controls.Clear();
            chatBox.Controls.Add(p.Chat);
            p.Chat.SelectionStart = p.Chat.TextLength;
            p.Chat.ScrollToCaret();
            code.Text = p.CodeText;
            code.Modified = p.CodeModified;
            input.Text = p.InputText;
            input.SelectionStart = input.TextLength;
            UseWaitCursor = p.Building;
            ShowSolid(false);
            cbPartOnly.Checked = false;
            viewer.SetPart(p.SelGeo, p.SelBounds);
            if (p.SelPath != null && p.SelGeo == null) RefreshPart(p);
            FillParts();
            UpdatePartUi(null);
            UpdateAsmUi();
            if (p.Camera != null) viewer.Camera = p.Camera;
            else viewer.SetView(Viewer3D.View.Iso);
            UpdateTitle();
            UpdateUndo();
            RefreshBusy();
        }

        // Nuova scheda vuota (Ctrl+N, il «+» o il doppio clic sulla barra)
        void NewProject()
        {
            var p = NewTabProject();
            Projects.Insert(Projects.IndexOf(cur) + 1, p);
            Welcome(p);
            Activate(p);
            input.Focus();
            Autosave();
        }

        // Chiude la scheda chiedendo di salvare se serve. false = l'utente ha annullato
        bool CloseTab(Project p)
        {
            if (!Projects.Contains(p)) return true;
            if (p.AiCancel != null)
            {
                Activate(p);
                if (MessageBox.Show(this, L.T("L'assistente sta ancora lavorando su questa scheda. Fermarlo e chiuderla?", "The assistant is still working on this tab. Stop it and close the tab?"),
                                    "Corbol3D", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            }
            if (p.Dirty && p.Model != null)
            {
                Activate(p);
                var r = MessageBox.Show(this, L.F("Salvare «{0}» prima di chiuderlo?", "Save “{0}” before closing it?", p.Title), "Corbol3D", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return false;
                if (r == DialogResult.Yes && !Save(false)) return false;
            }
            if (p.AiCancel != null) p.AiCancel.Cancel();
            if (p.BuildCancel != null) p.BuildCancel.Cancel();
            p.Building = false;
            int i = Projects.IndexOf(p);
            if (Projects.Count == 1)
            {
                // l'ultima scheda non sparisce: ne resta una vuota
                var n = NewTabProject();
                Projects.Add(n);
                Welcome(n);
            }
            if (p == cur) Activate(Projects[i + 1 < Projects.Count ? i + 1 : i - 1]);
            Projects.Remove(p);
            p.Chat.Dispose();
            RefreshBusy();
            Autosave();
            return true;
        }

        void CloseMany(List<Project> list)
        {
            foreach (var p in list) if (!CloseTab(p)) break;
        }

        void NextTab(int step)
        {
            if (Projects.Count < 2) return;
            int i = (Projects.IndexOf(cur) + step + Projects.Count) % Projects.Count;
            Activate(Projects[i]);
        }

        static ToolStripMenuItem Mi(string text, EventHandler click, string keys = null)
        {
            var mi = new ToolStripMenuItem(text, null, click);
            if (keys != null) mi.ShortcutKeyDisplayString = keys;
            return mi;
        }

        void ShowTabMenu(Project p, Point pt)
        {
            tabMenu.Items.Clear();
            int i = Projects.IndexOf(p);
            var closeRight = Mi(L.T("Chiudi le schede a destra", "Close tabs to the right"), delegate { CloseMany(Projects.Skip(Projects.IndexOf(p) + 1).ToList()); });
            closeRight.Enabled = i < Projects.Count - 1;
            var others = Mi(L.T("Chiudi le altre schede", "Close other tabs"), delegate { CloseMany(Projects.Where(x => x != p).ToList()); });
            others.Enabled = Projects.Count > 1;
            var copy = Mi(L.T("Copia percorso", "Copy path"), delegate { try { Clipboard.SetText(p.FilePath); } catch { } });
            var folder = Mi(L.T("Apri la cartella del file", "Open containing folder"), delegate { try { Process.Start("explorer.exe", "/select,\"" + p.FilePath + "\""); } catch { } });
            copy.Enabled = folder.Enabled = p.FilePath != null;
            tabMenu.Items.AddRange(new ToolStripItem[]
            {
                Mi(L.T("Chiudi", "Close"), delegate { CloseTab(p); }, "Ctrl+W"),
                others, closeRight, new ToolStripSeparator(),
                Mi(L.T("Nuova scheda", "New tab"), delegate { NewProject(); }, "Ctrl+N"),
                new ToolStripSeparator(), copy, folder
            });
            tabMenu.Show(docTabs, pt);
        }

        void ShowTabList()
        {
            listMenu.Items.Clear();
            foreach (var d in Projects)
            {
                var p = d;
                var mi = Mi((d.Dirty && d.Model != null ? "● " : "") + d.Title.Replace("&", "&&"), delegate { Activate(p); });
                mi.Checked = d == cur;
                listMenu.Items.Add(mi);
            }
            listMenu.Show(docTabs, docTabs.ListMenuLocation, ToolStripDropDownDirection.BelowLeft);
        }

        // --- file ---

        void OpenDialog()
        {
            using (var dlg = new OpenFileDialog { Filter = L.T("Progetti Corbol3D", "Corbol3D projects") + " (*.c3d;*.json)|*.c3d;*.json", Multiselect = true, InitialDirectory = LastDir() })
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    foreach (var f in dlg.FileNames) OpenFile(f);
        }

        // Apre il file in una scheda: quella dove è già aperto, quella attiva se è vuota, altrimenti una nuova
        public void OpenFile(string path)
        {
            try
            {
                string full = Path.GetFullPath(path);
                var already = Projects.FirstOrDefault(x => x.FilePath != null && string.Equals(x.FilePath, full, StringComparison.OrdinalIgnoreCase));
                if (already != null) { Activate(already); return; }

                var o = AiJson.Json.DeserializeObject(File.ReadAllText(full, Encoding.UTF8)) as IDictionary<string, object>;
                if (o == null) throw new Exception(L.T("il file non contiene un modello", "the file does not contain a model"));
                object m;
                if (!o.TryGetValue("model", out m)) m = o;   // un modello JSON "nudo"
                object pr;

                Project p = cur;
                if (!p.Empty)
                {
                    p = NewTabProject();
                    Projects.Insert(Projects.IndexOf(cur) + 1, p);
                }
                p.Model = m as IDictionary<string, object>;
                p.Print = o.TryGetValue("print", out pr) ? pr as IDictionary<string, object> : null;
                object asm;
                p.Assembly = o.TryGetValue("assembly", out asm) ? asm : null;
                p.ShowAssembled = false;
                p.Timing = "";
                p.Name = Path.GetFileNameWithoutExtension(full);
                p.FilePath = full.EndsWith(".c3d", StringComparison.OrdinalIgnoreCase) ? full : null;
                p.Dirty = false;
                p.Solid = null; p.Geo = null; p.Camera = null;
                p.History.Clear(); p.Chat.Clear();
                p.Hidden.Clear();
                object pl;
                LoadPrompts(p, o.TryGetValue("prompts", out pl) ? pl : null);
                Settings.Set("lastDir", Path.GetDirectoryName(full));
                Say(p, "Corbol3D", L.F("Aperto {0}.", "Opened {0}.", Path.GetFileName(full)), Color.Gray);
                UpdateCode(p);
                if (p == cur) { ShowSolid(false); viewer.SetView(Viewer3D.View.Iso); UpdateTitle(); UpdateUndo(); }
                else Activate(p);
                BuildModel(p, p.Model, err => { if (err != null) Say(p, "Corbol3D", L.T("Il modello non si costruisce: ", "The model does not build: ") + err, Color.Firebrick); });
                Autosave();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Path.GetFileName(path) + ":\n" + ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        string ProjectJson()
        {
            var o = new Dictionary<string, object> { { "app", "Corbol3D" }, { "version", 1 }, { "name", modelName }, { "model", model } };
            if (print != null) o["print"] = print;
            if (cur.Assembly != null) o["assembly"] = cur.Assembly;
            if (cur.Prompts.Count > 0) o["prompts"] = cur.Prompts.ToArray();   // le richieste scritte per fare il disegno
            return JsonPretty.Format(o);
        }

        bool Save(bool saveAs)
        {
            if (model == null) return true;
            string path = filePath;
            if (path == null || saveAs)
            {
                using (var dlg = new SaveFileDialog { Filter = L.T("Progetto Corbol3D", "Corbol3D project") + " (*.c3d)|*.c3d", FileName = (modelName.Length > 0 ? modelName : "modello") + ".c3d", InitialDirectory = LastDir() })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                    path = dlg.FileName;
                }
            }
            try
            {
                File.WriteAllText(path, ProjectJson(), new UTF8Encoding(false));
                filePath = path;
                Settings.Set("lastDir", Path.GetDirectoryName(path));
                dirty = false;
                UpdateTitle();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        static string LastDir()
        {
            string d = Settings.Get("lastDir", "");
            return d.Length > 0 && Directory.Exists(d) ? d : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        void ExportDialog(string fmt)
        {
            if (solid == null || solid.Polygons.Count == 0)
            {
                MessageBox.Show(this, L.T("Non c'è ancora nessun modello da esportare.", "There is no model to export yet."), "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string baseName = filePath != null ? Path.GetFileNameWithoutExtension(filePath) : modelName.Length > 0 ? modelName : "modello";
            using (var dlg = new SaveFileDialog { Filter = fmt == "stl" ? "STL (*.stl)|*.stl" : "3MF (*.3mf)|*.3mf", FileName = baseName + "." + fmt, InitialDirectory = LastDir() })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (fmt == "stl") Export.Stl(solid, dlg.FileName, baseName);
                    else Export.ThreeMf(solid, dlg.FileName, baseName);
                    Settings.Set("lastDir", Path.GetDirectoryName(dlg.FileName));
                    Settings.Save();
                    stInfo.Text = L.F("Esportato {0}", "Exported {0}", Path.GetFileName(dlg.FileName));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Il lavoro in corso si salva da solo, tutte le schede, e si ritrova alla prossima apertura
        void Autosave()
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                var saved = Projects.Where(p => p.Model != null || p.FilePath != null).ToList();   // le schede vuote non servono
                var list = saved.Select(p => (object)new Dictionary<string, object>
                {
                    { "name", p.Name }, { "model", p.Model }, { "print", p.Print }, { "assembly", p.Assembly }, { "file", p.FilePath ?? "" }, { "dirty", p.Dirty }, { "prompts", p.Prompts.ToArray() }
                }).ToList();
                var o = new Dictionary<string, object> { { "app", "Corbol3D" }, { "version", 2 }, { "tabs", list }, { "active", Math.Max(0, saved.IndexOf(cur)) } };
                File.WriteAllText(AutosavePath, AiJson.Json.Serialize(o), new UTF8Encoding(false));
            }
            catch { }
        }

        void RestoreAutosave()
        {
            try
            {
                if (!File.Exists(AutosavePath)) return;
                var o = AiJson.Parse(File.ReadAllText(AutosavePath, Encoding.UTF8)) as IDictionary<string, object>;
                if (o == null) return;
                // versione 1: un solo progetto, con i campi in cima
                var tabList = AiJson.Get(o, "tabs") as System.Collections.IEnumerable;
                var items = tabList != null ? tabList.OfType<IDictionary<string, object>>().ToList() : new List<IDictionary<string, object>> { o };
                var restored = new List<Project>();
                foreach (var t in items)
                {
                    var m = AiJson.Get(t, "model") as IDictionary<string, object>;
                    if (m == null) continue;
                    string f = AiJson.Str(t, "file") ?? "";
                    var p = restored.Count == 0 ? cur : NewTabProject();
                    if (p != cur) Projects.Add(p);
                    p.Model = m;
                    p.Print = AiJson.Get(t, "print") as IDictionary<string, object>;
                    p.Assembly = AiJson.Get(t, "assembly");
                    p.Name = AiJson.Str(t, "name") ?? "";
                    p.FilePath = f.Length > 0 && File.Exists(f) ? f : null;
                    p.Dirty = AiJson.Get(t, "dirty") is bool && (bool)AiJson.Get(t, "dirty");
                    LoadPrompts(p, AiJson.Get(t, "prompts"));
                    UpdateCode(p);
                    restored.Add(p);
                }
                if (restored.Count == 0) return;
                foreach (var p in restored)
                {
                    var pp = p;
                    Say(p, "Corbol3D", L.T("Ho riaperto il lavoro della volta scorsa. «Nuovo» apre una scheda vuota.", "Reopened your last work. \"New\" opens an empty tab."), Color.Gray);
                    BuildModel(p, p.Model, err => { if (err != null) Say(pp, "Corbol3D", err, Color.Firebrick); });
                }
                object a = AiJson.Get(o, "active");
                int ai = a is int ? (int)a : 0;
                if (ai > 0 && ai < restored.Count) Activate(restored[ai]);
                UpdateTitle();
            }
            catch { }
        }

        // --- impostazioni ---

        void BedDialog()
        {
            using (var f = new PrinterForm(Font))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                f.StoreCurrent();
                SavedPrinters.Store(f.List, f.Current);
                Settings.Save();
                PrinterChanged();
            }
        }

        // Dopo il cambio di stampante: piano nella vista e stima del tempo
        void PrinterChanged()
        {
            viewer.SetBed(BedW, BedD);
            ShowStats();
        }

        // Passa a un'altra stampante salvata (menu ⋯ → Stampante)
        void SwitchPrinter(int i)
        {
            var list = SavedPrinters.Load();
            if (i < 0 || i >= list.Count) return;
            SavedPrinters.Activate(list, i);
            Settings.Save();
            PrinterChanged();
        }

        // Riempie il sottomenu ⋯ → Stampante con l'elenco delle stampanti salvate
        void FillPrinterMenu(ToolStripMenuItem menu)
        {
            menu.DropDownItems.Clear();
            var list = SavedPrinters.Load();
            int active = SavedPrinters.Active;
            for (int i = 0; i < list.Count; i++)
            {
                int idx = i;
                menu.DropDownItems.Add(new ToolStripMenuItem(SavedPrinters.Name(list[i], i), null, delegate { SwitchPrinter(idx); }) { Checked = i == active });
            }
            if (list.Count > 0) menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(L.T("Configura le stampanti…", "Set up printers…"), null, delegate { BedDialog(); });
        }


        // --- slicing (G-code con PrusaSlicer) ---

        string SliceKey() { return Snapshot(cur) + "|" + Settings.Get("printer.model", "") + "|" + Settings.Get("printer.ini", "") + "|" + Settings.Get("bed.w", 220) + "x" + Settings.Get("bed.d", 220); }

        void SliceClick()
        {
            if (solid == null || solid.Polygons.Count == 0)
            {
                MessageBox.Show(this, L.T("Non c'è ancora nessun modello da preparare per la stampa.", "There is no model to prepare for printing yet."), "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (sliceCancel != null) return;
            if (PrinterPreset.Current == null)
            {
                MessageBox.Show(this, L.T("Per creare il G-code scegli prima il modello della tua stampante.", "To create the G-code, first choose your printer model."), "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                BedDialog();
                if (PrinterPreset.Current == null) return;
            }
            var pr = PrinterPreset.Current;
            if (estimate != null)
            {
                var b = solid.Bounds;
                if (b.Size.X > pr.W || b.Size.Y > pr.D || b.Size.Z > pr.H)
                {
                    MessageBox.Show(this, L.F("Il modello ({0}) non entra nel piano della stampante ({1} × {2} × {3} mm).", "The model ({0}) does not fit the printer ({1} × {2} × {3} mm).", SizeText(), pr.W, pr.D, pr.H),
                                    "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (pr.IsBambu) { OpenInBambuStudio(pr); return; }
            string exe = Slicer.FindExe();
            if (exe == null)
            {
                if (!DownloadSlicer()) return;
                exe = Slicer.FindExe();
                if (exe == null) return;
            }
            string baseName = filePath != null ? Path.GetFileNameWithoutExtension(filePath) : modelName.Length > 0 ? modelName : "modello";
            string output;
            using (var dlg = new SaveFileDialog { Filter = "G-code (*.gcode)|*.gcode", FileName = baseName + ".gcode", InitialDirectory = LastDir() })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                output = dlg.FileName;
            }
            Settings.Set("lastDir", Path.GetDirectoryName(output));
            Settings.Save();

            var s = solid;
            var profile = PrintProfile.From(print);
            var est = estimate;
            string userIni = Settings.Get("printer.ini", "");
            string key = SliceKey();
            var proj = cur;
            var cts = sliceCancel = new CancellationTokenSource();
            tbSlice.Enabled = false;
            stInfo.Text = L.F("Preparo il G-code con PrusaSlicer per {0}…", "Preparing the G-code with PrusaSlicer for {0}…", pr.DisplayName);
            UseWaitCursor = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var r = Slicer.Slice(exe, s, profile, est, pr, userIni, output, cts.Token);
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        sliceCancel = null;
                        tbSlice.Enabled = true;
                        UseWaitCursor = false;
                        if (!r.Ok)
                        {
                            ShowStats();
                            MessageBox.Show(this, r.Error, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        proj.LastSlice = r;
                        proj.LastSliceKey = key;
                        if (proj == cur) ShowStats();
                        string ready = L.F("G-code pronto: {0}\n\nStampante: {1}\nTempo calcolato da PrusaSlicer: {2} · {3:0} g · {4:0.0} m di filamento",
                                           "G-code ready: {0}\n\nPrinter: {1}\nTime computed by PrusaSlicer: {2} · {3:0} g · {4:0.0} m of filament",
                                           Path.GetFileName(r.Gcode), pr.DisplayName + (userIni.Length > 0 ? " (" + Path.GetFileName(userIni) + ")" : ""),
                                           r.Seconds >= 0 ? PrintEstimate.Duration(r.Seconds) : "?", r.Grams, r.Meters);
                        if (NetPrint.Configured)
                        {
                            int c = Choose(ready + "\n\n" + L.F("Mandarlo alla stampante via Wi-Fi ({0})? Prima di avviare la stampa controlla che il piano sia libero e pulito.",
                                                                "Send it to the printer over Wi-Fi ({0})? Before starting the print, make sure the bed is clear and clean.", NetPrint.Host),
                                           L.T("Invia e stampa", "Send and print"), L.T("Solo invia", "Send only"), L.T("Apri cartella", "Open folder"), L.T("Chiudi", "Close"));
                            if (c == 0 || c == 1) SendToPrinter(r.Gcode, c == 0);
                            else if (c == 2) try { Process.Start("explorer.exe", "/select,\"" + r.Gcode + "\""); } catch { }
                            return;
                        }
                        string msg = ready + "\n\n" + L.T("Copialo sulla scheda SD o sulla chiavetta della stampante (o configura l'invio via Wi-Fi in ⋯ → Stampante). Aprire la cartella?",
                                                          "Copy it to the printer's SD card or USB stick (or set up sending over Wi-Fi in ⋯ → Printer). Open the folder?");
                        if (MessageBox.Show(this, msg, "Corbol3D", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            try { Process.Start("explorer.exe", "/select,\"" + r.Gcode + "\""); } catch { }
                    }));
                }
                catch { }
            });
        }

        // Bambu Lab: salva il 3MF (pezzo al centro del piatto, appoggiato) e lo apre in Bambu Studio,
        // che fa lo slicing con i profili ufficiali e lo manda alla stampante
        void OpenInBambuStudio(PrinterPreset pr)
        {
            string exe = Bambu.FindExe();
            if (exe == null)
            {
                int c = Choose(L.T("Per le stampanti Bambu Lab Corbol3D prepara il modello e lo apre in Bambu Studio (gratuito, di Bambu Lab): lì fai lo slice con i profili ufficiali e lo mandi alla stampante, via cloud o in rete locale.\n\nBambu Studio non è stato trovato su questo PC.",
                                   "For Bambu Lab printers Corbol3D prepares the model and opens it in Bambu Studio (free, by Bambu Lab): there you slice it with the official profiles and send it to the printer, through the cloud or the local network.\n\nBambu Studio was not found on this PC."),
                               L.T("Scarica Bambu Studio", "Download Bambu Studio"), L.T("Indica dov'è…", "Locate it…"), L.T("Salva solo il 3MF", "Save the 3MF only"), L.T("Annulla", "Cancel"));
                if (c == 0) { try { Process.Start(Bambu.DownloadUrl); } catch { } return; }
                if (c == 1)
                {
                    using (var dlg = new OpenFileDialog { Filter = "Bambu Studio (bambu-studio.exe)|bambu-studio.exe|" + L.T("Programmi", "Programs") + " (*.exe)|*.exe" })
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        exe = dlg.FileName;
                        Settings.Set("bambu.exe", exe);
                        Settings.Save();
                    }
                }
                else if (c != 2) return;
            }

            string baseName = filePath != null ? Path.GetFileNameWithoutExtension(filePath) : modelName.Length > 0 ? modelName : "modello";
            string output;
            using (var dlg = new SaveFileDialog { Filter = "3MF (*.3mf)|*.3mf", FileName = baseName + ".3mf", InitialDirectory = LastDir() })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                output = dlg.FileName;
            }
            Settings.Set("lastDir", Path.GetDirectoryName(output));
            Settings.Save();
            try
            {
                var b = solid.Bounds;
                var offset = new Vec3(pr.W / 2 - (b.Min.X + b.Max.X) / 2, pr.D / 2 - (b.Min.Y + b.Max.Y) / 2, -b.Min.Z);
                Export.ThreeMf(solid, output, baseName, offset);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("Non riesco a salvare il 3MF: ", "Cannot save the 3MF: ") + ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string settings = Bambu.SettingsText(PrintProfile.From(print), estimate, pr);
            string intro;
            if (exe != null)
            {
                try { Process.Start(new ProcessStartInfo(exe, "\"" + output + "\"") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, L.T("Non riesco ad avviare Bambu Studio: ", "Cannot start Bambu Studio: ") + ex.Message, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    exe = null;
                }
            }
            if (exe != null)
                intro = L.T("Apro il modello in Bambu Studio (se avvisa che il file non viene da Bambu Lab, va bene: carica solo la geometria). Lì scegli la stampante e il piatto, imposta questi valori, fai lo slice e manda la stampa.",
                            "Opening the model in Bambu Studio (if it warns that the file is not from Bambu Lab, that's fine: it loads the geometry only). There pick the printer and plate, set these values, press \"Slice plate\" and then \"Print plate\".");
            else
                intro = L.F("3MF salvato: {0}\nAprilo in Bambu Studio (o in OrcaSlicer) e imposta questi valori:", "3MF saved: {0}\nOpen it in Bambu Studio (or OrcaSlicer) and set these values:", Path.GetFileName(output));
            if (Choose(intro + "\n\n" + settings, L.T("Copia impostazioni", "Copy settings"), L.T("Chiudi", "Close")) == 0)
                try { Clipboard.SetText(settings); } catch { }
        }

        // Finestrella con un testo e più pulsanti: restituisce l'indice del pulsante premuto (l'ultimo se si chiude)
        int Choose(string text, params string[] buttons)
        {
            using (var f = new Form
            {
                Text = "Corbol3D", FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, Font = Font, AutoScaleMode = AutoScaleMode.Dpi,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(16)
            })
            {
                var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
                table.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(460, 0), Margin = new Padding(0, 0, 0, 14) });
                var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Anchor = AnchorStyles.Right, WrapContents = false };
                int chosen = buttons.Length - 1;
                for (int i = 0; i < buttons.Length; i++)
                {
                    int idx = i;
                    var b = new Button { Text = buttons[i], AutoSize = true, MinimumSize = new Size(90, 30), Padding = new Padding(6, 0, 6, 0) };
                    b.Click += delegate { chosen = idx; f.Close(); };
                    row.Controls.Add(b);
                    if (i == 0) f.AcceptButton = b;
                    if (i == buttons.Length - 1) f.CancelButton = b;
                }
                table.Controls.Add(row);
                f.Controls.Add(table);
                f.ShowDialog(this);
                return chosen;
            }
        }

        // Manda il G-code alla stampante in rete (Creality / Moonraker / OctoPrint), con l'avanzamento nella barra in basso
        void SendToPrinter(string gcode, bool start)
        {
            if (sliceCancel != null) return;
            var cts = sliceCancel = new CancellationTokenSource();
            tbSlice.Enabled = false;
            string where = NetPrint.Host;
            stInfo.Text = L.F("Invio a {0}…", "Sending to {0}…", where);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err = NetPrint.Upload(gcode, start, pct =>
                {
                    try { BeginInvoke((Action)(() => { stInfo.Text = L.F("Invio a {0}… {1}%", "Sending to {0}… {1}%", where, pct); })); } catch { }
                }, cts.Token);
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        sliceCancel = null;
                        tbSlice.Enabled = true;
                        ShowStats();
                        if (err != null)
                            MessageBox.Show(this, L.T("Invio non riuscito: ", "Sending failed: ") + err + "\n\n" +
                                            L.T("Il G-code è comunque salvato sul PC: puoi copiarlo sulla scheda SD.", "The G-code is still saved on this PC: you can copy it to the SD card."),
                                            "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        else
                            MessageBox.Show(this, start ? L.T("Inviato: la stampa sta partendo. Resta vicino alla stampante per il primo strato.", "Sent: the print is starting. Stay near the printer for the first layer.")
                                                        : L.T("Inviato: il file è nell'elenco della stampante, avvialo da lì quando vuoi.", "Sent: the file is in the printer's file list, start it from there when you like."),
                                            "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch { }
            });
        }

        // Chiede il permesso e scarica PrusaSlicer, con una finestrella di avanzamento. true = installato
        bool DownloadSlicer()
        {
            var ask = MessageBox.Show(this, L.F("Per creare il G-code Corbol3D usa PrusaSlicer {0}: gratuito e open source (di Prusa Research), funziona con stampanti di tutte le marche.\n\n" +
                                                "Non è installato su questo PC. Scaricarlo ora dalla pagina ufficiale su GitHub? Sono circa {1} MB, una volta sola; occupa circa 250 MB in %LOCALAPPDATA%\\Corbol3D (la disinstallazione di Corbol3D lo toglie).",
                                                "To create the G-code Corbol3D uses PrusaSlicer {0}: free and open source (by Prusa Research), it works with printers of every brand.\n\n" +
                                                "It is not installed on this PC. Download it now from the official GitHub page? About {1} MB, once only; it takes about 250 MB in %LOCALAPPDATA%\\Corbol3D (uninstalling Corbol3D removes it).",
                                                Slicer.Version, Slicer.DownloadBytes / 1048576),
                                      "Corbol3D", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ask != DialogResult.Yes) return false;

            string err = null;
            using (var f = new Form
            {
                Text = L.T("Scarico PrusaSlicer", "Downloading PrusaSlicer"), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ControlBox = false,
                ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(420, 120), Font = Font, AutoScaleMode = AutoScaleMode.Dpi
            })
            {
                var lbl = new Label { Text = Slicer.Url.Substring(0, Slicer.Url.IndexOf("/releases")), AutoSize = true, Location = new Point(20, 16), ForeColor = Color.DimGray };
                var bar = new ProgressBar { Location = new Point(20, 42), Width = 380, Height = 20 };
                var cancel = new Button { Text = L.T("Annulla", "Cancel"), Location = new Point(310, 78), Size = new Size(90, 28) };
                var cts = new CancellationTokenSource();
                cancel.Click += delegate { cts.Cancel(); };
                f.Controls.AddRange(new Control[] { lbl, bar, cancel });
                f.Shown += delegate
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        string e = Slicer.Install(pct => { try { f.BeginInvoke((Action)(() => { bar.Value = pct; if (pct >= 100) lbl.Text = L.T("Verifico ed estraggo…", "Checking and extracting…"); })); } catch { } }, cts.Token);
                        try { f.BeginInvoke((Action)(() => { err = e; f.Close(); })); } catch { }
                    });
                };
                f.ShowDialog(this);
            }
            if (err != null)
            {
                MessageBox.Show(this, L.T("PrusaSlicer non è stato installato: ", "PrusaSlicer was not installed: ") + err, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        // La lingua cambia subito: si crea una finestra nuova nella nuova lingua, che riprende modello, chat,
        // annulla/ripeti e la richiesta in corso di scrittura, e prende il posto di questa.
        void SetLanguage(string code)
        {
            if (Projects.Any(x => x.AiCancel != null) || sliceCancel != null)
            {
                MessageBox.Show(this, L.T("Aspetta che l'assistente abbia finito (o premi Ferma), poi cambia la lingua.", "Wait until the assistant has finished (or press Stop), then change the language."),
                                "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            L.Set(code);
            Settings.Set("lang", L.Setting);
            SaveWindowSettings();
            // dimensioni, finestra massimizzata e larghezza della chat le legge dalle impostazioni appena salvate, come all'avvio
            var f = new MainForm(null, this);
            if (WindowState == FormWindowState.Normal)
            {
                f.StartPosition = FormStartPosition.Manual;
                f.Location = Location;
            }
            f.Show();
            Program.SetMainForm(f);
            Close();
        }

        // Prende tutte le schede della finestra vecchia: modelli, chat, annulla/ripeti, JSON in modifica e inquadrature
        void TakeOver(MainForm old)
        {
            var oc = old.cur;
            oc.CodeText = old.code.Text; oc.CodeModified = old.code.Modified;
            oc.InputText = old.input.Text;
            oc.Camera = old.viewer.Camera;

            var mine = cur;
            Projects.Clear();
            mine.Chat.Dispose();
            foreach (var p in old.Projects)
            {
                var c = NewChat();
                if (p.History.Count > 0)
                    c.Rtf = p.Chat.Rtf;
                p.Chat = c;
                if (p.History.Count == 0) { c.Clear(); Welcome(p); }   // il benvenuto nella lingua nuova
                p.Geo = null;   // la geometria 3D si rifà per la vista di questa finestra
                p.SelGeo = null; p.SelGen++;
                if (p.Assembly != null) RefreshAssembly(p);
                Projects.Add(p);
            }
            Show(Projects.Contains(oc) ? oc : Projects[0]);

            attachments.AddRange(old.attachments); attachmentNames.AddRange(old.attachmentNames);
            UpdateAttach();
            tabs.SelectedIndex = old.tabs.SelectedIndex;
            // le costruzioni rimaste a metà nella finestra vecchia ripartono qui
            foreach (var p in Projects)
                if (p.Model != null && (p.Building || p.Solid == null))
                {
                    var pp = p;
                    BuildModel(p, p.Model, err => { if (err != null) Say(pp, "Corbol3D", err, Color.Firebrick); });
                }
        }

        void OnUpdateAvailable()
        {
            if (Updater.Version == null) return;
            mUpdAvail.Text = L.F("Aggiorna a Corbol3D {0}…", "Update to Corbol3D {0}…", Updater.Version);
            mUpdAvail.Visible = true;
            if (moreButton != null)
            {
                moreButton.ForeColor = Color.DarkOrange;
                moreButton.ToolTipText = L.F("È disponibile Corbol3D {0}", "Corbol3D {0} is available", Updater.Version);
            }
            Say("Corbol3D", L.F("È disponibile Corbol3D {0}: menu in alto a destra → Aggiorna.", "Corbol3D {0} is available: menu at the top right → Update.", Updater.Version), Color.DarkOrange);
        }

        void OnKeyDown(object s, KeyEventArgs e)
        {
            if (e.Control && !e.Shift)
            {
                switch (e.KeyCode)
                {
                    case Keys.N: NewProject(); break;
                    case Keys.O: OpenDialog(); break;
                    case Keys.S: Save(false); break;
                    case Keys.E: ExportDialog("stl"); break;
                    case Keys.G: SliceClick(); break;
                    case Keys.Z: if (input.Focused || code.Focused) return; Undo(); break;
                    case Keys.Y: if (input.Focused || code.Focused) return; Redo(); break;
                    default: return;
                }
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.Control && e.Shift && e.KeyCode == Keys.S) { Save(true); e.Handled = e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape && cur.SelPath != null && !code.Focused) { SelectPart(null); e.Handled = e.SuppressKeyPress = true; }
            else if (!e.Control && !e.Alt && !input.Focused && !code.Focused)
            {
                Viewer3D.View? v = e.KeyCode == Keys.D1 ? Viewer3D.View.Iso : e.KeyCode == Keys.D2 ? Viewer3D.View.Front :
                                   e.KeyCode == Keys.D3 ? Viewer3D.View.Top : e.KeyCode == Keys.D4 ? Viewer3D.View.Right : (Viewer3D.View?)null;
                if (v != null) { viewer.SetView(v.Value); e.Handled = true; }
                else if (e.KeyCode == Keys.M) { ToggleDims(); e.Handled = true; }
                else if (e.KeyCode == Keys.G) { ToggleGrid(); e.Handled = true; }
                else if (e.KeyCode == Keys.A) { ToggleAssembled(); e.Handled = true; }
            }
        }

        void ToggleGrid()
        {
            viewer.ShowGrid = tbGrid.Checked = !viewer.ShowGrid;
            Settings.Set("view.grid", viewer.ShowGrid);
            Settings.Save();
        }

        void ToggleDims()
        {
            viewer.ShowDims = tbDims.Checked = !viewer.ShowDims;
            Settings.Set("view.dims", viewer.ShowDims);
            Settings.Save();
        }

        void OnClosing(object s, FormClosingEventArgs e)
        {
            foreach (var p in Projects) if (p.AiCancel != null) p.AiCancel.Cancel();
            if (sliceCancel != null) sliceCancel.Cancel();
            Autosave();
            SaveWindowSettings();
        }

        void SaveWindowSettings()
        {
            Settings.Set("win.max", WindowState == FormWindowState.Maximized);
            if (WindowState == FormWindowState.Normal) { Settings.Set("win.w", Width); Settings.Set("win.h", Height); }
            Settings.Set("win.panel", split.Width - split.SplitterDistance);
            Settings.Save();
        }
    }
}
