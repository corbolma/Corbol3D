// Finestra «Stampanti» (⋯ → Stampante → Configura le stampanti…): elenco delle stampanti salvate e,
// per quella scelta, modello, piano, velocità, profilo PrusaSlicer e invio via Wi-Fi.
// Il layout è fatto con pannelli che si adattano al testo (nessuna posizione fissa): niente testi tagliati
// o sovrapposti con altre lingue, caratteri o scale dello schermo.
// Si modifica una copia dell'elenco: la salva chi apre la finestra, solo se si preme OK.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Corbol3D
{
    class PrinterForm : Form
    {
        public readonly List<Dictionary<string, string>> List;
        public int Current { get { return curIdx; } }

        int W;   // larghezza dei campi a tutta riga (cresce con il carattere)

        // px pensati per Segoe UI 9 (15 px di altezza): crescono con caratteri più grandi
        int S(int px) { return (int)Math.Round(px * Math.Max(1.0, Font.Height / 15.0)); }
        int curIdx;
        bool loading = true;

        readonly ComboBox saved, model, speed, netKind;
        readonly Button bNew, bRename, bDelete, browse, clear, test;
        readonly NumericUpDown[] nums = new NumericUpDown[3];
        readonly TextBox ini, host, key;
        readonly Label netHint;
        readonly Control[] netControls;

        public PrinterForm(Font font)
        {
            List = SavedPrinters.Load();
            if (List.Count == 0) List.Add(SavedPrinters.FromCurrent());
            curIdx = Math.Max(0, Math.Min(SavedPrinters.Active, List.Count - 1));

            Text = L.T("Stampanti", "Printers");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            if (font != null) Font = font;
            AutoScaleMode = AutoScaleMode.Dpi;
            W = S(470);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill };
            Controls.Add(root);
            Action<Control, int> add = (c, gap) => { c.Margin = new Padding(3, gap, 3, 3); root.Controls.Add(c); };

            // elenco delle stampanti salvate
            var top = Row();
            top.Controls.Add(Caption(L.T("Stampante:", "Printer:")));
            saved = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = S(200), DropDownWidth = S(340) };
            bNew = Btn(L.T("Nuova", "New"));
            bRename = Btn(L.T("Rinomina…", "Rename…"));
            bDelete = Btn(L.T("Elimina", "Delete"));
            top.Controls.AddRange(new Control[] { saved, bNew, bRename, bDelete });
            add(top, 3);
            add(new Label { BorderStyle = BorderStyle.Fixed3D, Height = 2, Width = W, AutoSize = false }, 6);

            // modello
            add(new Label { Text = L.T("Modello della stampante (per il G-code):", "Printer model (for the G-code):"), AutoSize = true }, 8);
            model = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = W };
            model.Items.Add(L.T("(non scelto: solo stima, niente G-code)", "(not chosen: estimate only, no G-code)"));
            foreach (var p in PrinterPreset.All) model.Items.Add(p.DisplayName);
            add(model, 0);

            // piano
            var bed = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            string[] labels = { L.T("Larghezza X (mm):", "Width X (mm):"), L.T("Profondità Y (mm):", "Depth Y (mm):"), L.T("Altezza Z (mm):", "Height Z (mm):") };
            for (int i = 0; i < 3; i++)
            {
                bed.Controls.Add(Caption(labels[i]), 0, i);
                nums[i] = new NumericUpDown { Minimum = 20, Maximum = 2000, Value = 220, Width = S(100) };
                bed.Controls.Add(nums[i], 1, i);
            }
            add(bed, 6);

            // velocità
            add(new Label { Text = L.T("Velocità della stampante (per la stima del tempo):", "Printer speed (for the time estimate):"), AutoSize = true }, 8);
            speed = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = W };
            foreach (var pc in PrinterClass.All) speed.Items.Add(pc.Label);
            add(speed, 0);

            // profilo PrusaSlicer dell'utente (facoltativo)
            add(new Label
            {
                AutoSize = true, MaximumSize = new Size(W, 0), ForeColor = Color.DimGray,
                Text = L.T("Profilo PrusaSlicer personalizzato (facoltativo): un file .ini esportato da PrusaSlicer (File → Esporta → Esporta configurazione). Se c'è, il G-code usa la tua stampante così come l'hai configurata.",
                           "Custom PrusaSlicer profile (optional): an .ini file exported from PrusaSlicer (File → Export → Export Config). If set, the G-code uses your printer exactly as you configured it.")
            }, 12);
            var iniRow = Row();
            ini = new TextBox { ReadOnly = true, Width = S(250) };
            browse = Btn(L.T("Sfoglia…", "Browse…"));
            clear = Btn(L.T("Togli", "Remove"));
            iniRow.Controls.AddRange(new Control[] { ini, browse, clear });
            add(iniRow, 0);

            // invio via Wi-Fi
            add(new Label { Text = L.T("Invio via Wi-Fi (facoltativo):", "Send over Wi-Fi (optional):"), AutoSize = true }, 12);
            netKind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = W };
            foreach (var k in NetPrint.Kinds) netKind.Items.Add(NetPrint.KindLabel(k));
            add(netKind, 0);
            var net = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            var hostLbl = Caption(L.T("Indirizzo IP:", "IP address:"));
            var keyLbl = Caption(L.T("Chiave API:", "API key:"));
            host = new TextBox { Width = S(220) };
            key = new TextBox { Width = S(220), UseSystemPasswordChar = true };
            test = Btn(L.T("Prova", "Test"));
            net.Controls.Add(hostLbl, 0, 0); net.Controls.Add(host, 1, 0); net.Controls.Add(test, 2, 0);
            net.Controls.Add(keyLbl, 0, 1); net.Controls.Add(key, 1, 1);
            add(net, 3);
            // il testo d'aiuto cambia col tipo: spazio fisso per 3 righe, così la finestra non salta
            netHint = new Label { AutoSize = true, MaximumSize = new Size(W, 0), MinimumSize = new Size(W, Font.Height * 3 + 4), ForeColor = Color.DimGray };
            add(netHint, 3);
            netControls = new Control[] { hostLbl, host, keyLbl, key, test };

            // OK / Annulla
            add(new Label { BorderStyle = BorderStyle.Fixed3D, Height = 2, Width = W, AutoSize = false }, 8);
            var bottom = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = W };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var ok = Btn("OK"); ok.DialogResult = DialogResult.OK;
            var cancel = Btn(L.T("Annulla", "Cancel")); cancel.DialogResult = DialogResult.Cancel;
            var okHint = new Label { Text = L.T("OK salva l'elenco e usa la stampante mostrata.", "OK saves the list and uses the printer shown."), AutoSize = true, MaximumSize = new Size(W - S(200), 0), ForeColor = Color.DimGray, Anchor = AnchorStyles.Left };
            bottom.Controls.Add(okHint, 0, 0); bottom.Controls.Add(ok, 1, 0); bottom.Controls.Add(cancel, 2, 0);
            add(bottom, 3);
            AcceptButton = ok; CancelButton = cancel;

            Wire();
            LoadInto(List[curIdx]);
            RefreshNames();
        }

        static FlowLayoutPanel Row()
        {
            return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = Padding.Empty };
        }

        // etichetta allineata al centro della riga
        static Label Caption(string text) { return new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 6, 3) }; }

        // pulsante largo quanto il suo testo (almeno 80 px)
        static Button Btn(string text)
        {
            return new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowOnly, MinimumSize = new Size(80, 28), Padding = new Padding(6, 0, 6, 0) };
        }

        string Kind { get { return NetPrint.Kinds[Math.Max(0, netKind.SelectedIndex)]; } }

        void NetUi()
        {
            string k = Kind;
            foreach (var c in netControls) c.Enabled = k != NetPrint.None;
            if (k == NetPrint.Creality) key.Enabled = netControls[2].Enabled = false;   // Creality non usa la chiave API (netControls[2] = la sua etichetta)
            netHint.Text = k == NetPrint.Creality
                ? L.T("L'IP è sullo schermo della stampante (Impostazioni → Rete). Funziona come Creality Print, senza root né chiave API.",
                      "The IP is on the printer's screen (Settings → Network). It works like Creality Print, with no root and no API key.")
                : k == NetPrint.Moonraker
                ? L.T("L'IP è sullo schermo della stampante (Impostazioni → Rete). La porta 7125 si aggiunge da sola. Chiave API solo se l'hai attivata in Moonraker.",
                      "The IP is on the printer's screen (Settings → Network). Port 7125 is added automatically. API key only if you enabled it in Moonraker.")
                : k == NetPrint.OctoPrint
                ? L.T("Indirizzo di OctoPrint (es. 192.168.1.20 o octopi.local) e la chiave API da OctoPrint → Impostazioni → API.",
                      "OctoPrint address (e.g. 192.168.1.20 or octopi.local) and the API key from OctoPrint → Settings → API.")
                : L.T("Le stampanti Marlin senza Wi-Fi (Ender-3, CR-10) si possono mandare in rete con OctoPrint su un Raspberry Pi. Le Bambu Lab mandano la stampa da Bambu Studio.",
                      "Marlin printers without Wi-Fi (Ender-3, CR-10) can go on the network with OctoPrint on a Raspberry Pi. Bambu Lab printers send the print from Bambu Studio.");
        }

        static string Val(Dictionary<string, string> d, string k) { string v; return d.TryGetValue(k, out v) ? v : ""; }

        static decimal Num(string s, decimal def)
        {
            decimal v;
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v) ? Math.Max(20, Math.Min(2000, v)) : def;
        }

        PrinterPreset SelectedPreset { get { return model.SelectedIndex > 0 ? PrinterPreset.All[model.SelectedIndex - 1] : null; } }

        void SetBed(PrinterPreset p, Dictionary<string, string> d)
        {
            bool fixedBed = p != null && !p.Generic;
            if (fixedBed) { nums[0].Value = (decimal)p.W; nums[1].Value = (decimal)p.D; nums[2].Value = (decimal)p.H; }
            else if (d != null) { nums[0].Value = Num(Val(d, "bed.w"), 220); nums[1].Value = Num(Val(d, "bed.d"), 220); nums[2].Value = Num(Val(d, "bed.h"), 250); }
            foreach (var n in nums) n.Enabled = !fixedBed;
        }

        // dai controlli alla stampante dell'elenco
        public void StoreCurrent()
        {
            var d = List[curIdx];
            var p = SelectedPreset;
            d["printer.model"] = p != null ? p.Id : "";
            d["bed.w"] = ((int)nums[0].Value).ToString(CultureInfo.InvariantCulture);
            d["bed.d"] = ((int)nums[1].Value).ToString(CultureInfo.InvariantCulture);
            d["bed.h"] = ((int)nums[2].Value).ToString(CultureInfo.InvariantCulture);
            d["printer.speed"] = PrinterClass.All[Math.Max(0, speed.SelectedIndex)].Id;
            d["printer.ini"] = ini.Text;
            d["printer.net.kind"] = Kind;
            d["printer.net.host"] = host.Text.Trim();
            d["printer.net.key"] = Secret.Protect(key.Text.Trim());
        }

        // dalla stampante dell'elenco ai controlli
        void LoadInto(Dictionary<string, string> d)
        {
            loading = true;
            var p = PrinterPreset.All.FirstOrDefault(x => x.Id == Val(d, "printer.model"));
            model.SelectedIndex = p != null ? Array.IndexOf(PrinterPreset.All, p) + 1 : 0;
            SetBed(p, d);
            string sp = Val(d, "printer.speed");
            speed.SelectedIndex = Array.IndexOf(PrinterClass.All, PrinterClass.Find(sp.Length > 0 ? sp : p != null ? p.SpeedClass : "normal"));
            ini.Text = Val(d, "printer.ini");
            netKind.SelectedIndex = Math.Max(0, Array.IndexOf(NetPrint.Kinds, Val(d, "printer.net.kind")));
            host.Text = Val(d, "printer.net.host");
            key.Text = Secret.Unprotect(Val(d, "printer.net.key"));
            NetUi();
            loading = false;
        }

        void RefreshNames()
        {
            loading = true;
            saved.BeginUpdate();
            saved.Items.Clear();
            for (int i = 0; i < List.Count; i++) saved.Items.Add(SavedPrinters.Name(List[i], i));
            saved.SelectedIndex = curIdx;
            saved.EndUpdate();
            bDelete.Enabled = List.Count > 1 || Val(List[0], "printer.model").Length > 0 || Val(List[0], "name").Length > 0;
            loading = false;
        }

        void Wire()
        {
            browse.Click += delegate
            {
                using (var dlg = new OpenFileDialog { Filter = L.T("Configurazione PrusaSlicer", "PrusaSlicer config") + " (*.ini)|*.ini" })
                    if (dlg.ShowDialog(this) == DialogResult.OK) ini.Text = dlg.FileName;
            };
            clear.Click += delegate { ini.Text = ""; };
            netKind.SelectedIndexChanged += delegate { NetUi(); };

            test.Click += delegate
            {
                string k = Kind, h = host.Text, kk = key.Text;
                UseWaitCursor = true; test.Enabled = false;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string info;
                    string err = NetPrint.Test(k, h, kk, out info);
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            UseWaitCursor = false; test.Enabled = true;
                            if (err == null) MessageBox.Show(this, L.T("Collegamento riuscito: ", "Connection OK: ") + info + "\n" + NetPrint.BaseUrl(k, h), "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            else MessageBox.Show(this, L.T("Collegamento non riuscito: ", "Connection failed: ") + err, "Corbol3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }));
                    }
                    catch { }
                });
            };

            model.SelectedIndexChanged += delegate
            {
                if (loading) return;
                var p = SelectedPreset;
                SetBed(p, null);
                if (p != null) speed.SelectedIndex = Array.IndexOf(PrinterClass.All, PrinterClass.Find(p.SpeedClass));
                // le Creality Klipper (K1, V3 KE) col firmware originale parlano il protocollo Creality, le altre Klipper Moonraker:
                // proponilo se l'invio in rete non è ancora scelto
                if (p != null && p.Flavor == "klipper" && netKind.SelectedIndex == 0 && host.Text.Length == 0)
                    netKind.SelectedIndex = Array.IndexOf(NetPrint.Kinds, p.Generic ? NetPrint.Moonraker : NetPrint.Creality);
                // una stampante senza nome prende quello del modello
                StoreCurrent();
                RefreshNames();
            };

            saved.SelectedIndexChanged += delegate
            {
                if (loading || saved.SelectedIndex < 0 || saved.SelectedIndex == curIdx) return;
                StoreCurrent();
                curIdx = saved.SelectedIndex;
                LoadInto(List[curIdx]);
                RefreshNames();
            };

            bNew.Click += delegate
            {
                StoreCurrent();
                var d = new Dictionary<string, string> { { "name", "" } };
                foreach (var k in SavedPrinters.Keys) d[k] = "";
                List.Add(d);
                curIdx = List.Count - 1;
                LoadInto(d);
                RefreshNames();
                model.Focus();
            };

            bRename.Click += delegate
            {
                string name = AskText(this, L.T("Rinomina la stampante", "Rename the printer"),
                                      L.T("Nome (es. «K1 in garage», «Ender di Luca»):", "Name (e.g. \"K1 in the garage\", \"Luca's Ender\"):"),
                                      SavedPrinters.Name(List[curIdx], curIdx));
                if (name == null) return;
                List[curIdx]["name"] = name.Trim();
                RefreshNames();
            };

            bDelete.Click += delegate
            {
                if (MessageBox.Show(this, L.F("Eliminare «{0}» dall'elenco?", "Delete \"{0}\" from the list?", SavedPrinters.Name(List[curIdx], curIdx)), "Corbol3D",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                if (List.Count == 1)
                {
                    foreach (var k in SavedPrinters.Keys) List[0][k] = "";
                    List[0]["name"] = "";
                }
                else
                {
                    List.RemoveAt(curIdx);
                    curIdx = Math.Min(curIdx, List.Count - 1);
                }
                LoadInto(List[curIdx]);
                RefreshNames();
            };
        }

        // Finestrella con una riga di testo; null se annullata
        public static string AskText(IWin32Window owner, string title, string prompt, string value)
        {
            using (var f = new Form
            {
                Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.Dpi, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10)
            })
            {
                var ownerForm = owner as Form;
                if (ownerForm != null) f.Font = ownerForm.Font;
                var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill };
                root.Controls.Add(new Label { Text = prompt, AutoSize = true, MaximumSize = new Size(360, 0) });
                var box = new TextBox { Text = value ?? "", Width = 360 };
                root.Controls.Add(box);
                var row = Row();
                row.Anchor = AnchorStyles.Right;
                row.Margin = new Padding(0, 8, 0, 0);
                var ok = Btn("OK"); ok.DialogResult = DialogResult.OK;
                var cancel = Btn(L.T("Annulla", "Cancel")); cancel.DialogResult = DialogResult.Cancel;
                row.Controls.AddRange(new Control[] { ok, cancel });
                root.Controls.Add(row);
                f.Controls.Add(root);
                f.AcceptButton = ok; f.CancelButton = cancel;
                return f.ShowDialog(owner) == DialogResult.OK ? box.Text : null;
            }
        }
    }
}
