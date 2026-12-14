// Invio del G-code alla stampante in rete (Wi-Fi o cavo), senza scheda SD:
//  - Creality: firmware originale Creality (K1 / K1C / K1 Max, Ender-3 V3 KE...), come Creality Print:
//    il file va con POST http://IP/upload/<nome> (porta 80), i comandi e lo stato passano dal websocket ws://IP:9999
//  - Moonraker: Klipper con Moonraker (Mainsail, Fluidd, K1 con il root), porta 7125
//  - OctoPrint: stampanti Marlin collegate a un Raspberry Pi con OctoPrint, chiave API dalle sue impostazioni
// La stampante si sceglie in ⋯ → Stampante; la chiave API è cifrata con DPAPI come quelle dell'assistente.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Corbol;

namespace Corbol3D
{
    static class NetPrint
    {
        public const string None = "", Creality = "creality", Moonraker = "moonraker", OctoPrint = "octoprint";
        public static readonly string[] Kinds = { None, Creality, Moonraker, OctoPrint };

        public static string Kind { get { return Settings.Get("printer.net.kind", None); } set { Settings.Set("printer.net.kind", value); } }
        public static string Host { get { return Settings.Get("printer.net.host", ""); } set { Settings.Set("printer.net.host", (value ?? "").Trim()); } }
        public static string Key { get { return Secret.Unprotect(Settings.Get("printer.net.key", "")); } set { Settings.Set("printer.net.key", Secret.Protect((value ?? "").Trim())); } }

        public static bool Configured { get { return Kind != None && Host.Length > 0; } }

        public static string KindLabel(string kind)
        {
            if (kind == Creality) return L.T("Creality, firmware originale (K1, K1C, K1 Max, Ender-3 V3 KE)", "Creality, stock firmware (K1, K1C, K1 Max, Ender-3 V3 KE)");
            if (kind == Moonraker) return L.T("Klipper / Moonraker (Mainsail, Fluidd, K1 con il root)", "Klipper / Moonraker (Mainsail, Fluidd, rooted K1)");
            if (kind == OctoPrint) return L.T("OctoPrint (stampanti Marlin con un Raspberry Pi)", "OctoPrint (Marlin printers with a Raspberry Pi)");
            return L.T("Nessuno: copio il G-code a mano (scheda SD, chiavetta)", "None: I copy the G-code by hand (SD card, USB stick)");
        }

        // "192.168.1.50" -> "http://192.168.1.50:7125" (Moonraker) o "http://192.168.1.50" (Creality, OctoPrint)
        public static string BaseUrl(string kind, string host)
        {
            host = (host ?? "").Trim().TrimEnd('/');
            if (host.Length == 0) return null;
            bool scheme = Regex.IsMatch(host, @"^https?://", RegexOptions.IgnoreCase);
            string rest = scheme ? host.Substring(host.IndexOf("://", StringComparison.Ordinal) + 3) : host;
            bool port = Regex.IsMatch(rest, @"^[^/]+:\d+");
            if (!scheme) host = "http://" + host;
            if (!port && kind == Moonraker && rest.IndexOf('/') < 0) host += ":7125";
            Uri u;
            return Uri.TryCreate(host, UriKind.Absolute, out u) ? host : null;
        }

        static HttpWebRequest Request(string url, string method, string key, int timeoutMs)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.UserAgent = "Corbol3D/" + AppVersion.Text;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.Proxy = null;   // la stampante è nella rete di casa: niente proxy di sistema
            // niente «Expect: 100-continue»: il server web delle Creality risponde 200 alle sole intestazioni e butta il file
            req.ServicePoint.Expect100Continue = false;
            if (!string.IsNullOrEmpty(key)) req.Headers["X-Api-Key"] = key;
            return req;
        }

        // Prova la connessione. Restituisce null se va, altrimenti il messaggio d'errore; info = cosa ha risposto la stampante.
        public static string Test(string kind, string host, string key, out string info)
        {
            info = null;
            string baseUrl = BaseUrl(kind, host);
            if (baseUrl == null) return L.T("indirizzo non valido.", "invalid address.");
            if (kind == Creality)
            {
                try
                {
                    using (var ws = CrealitySocket.Open(baseUrl, CancellationToken.None))
                    {
                        var st = ws.Status(8000);
                        string model = AiJson.Str(st, "model"), name = AiJson.Str(st, "hostname");
                        info = "Creality" + (string.IsNullOrEmpty(model) ? "" : " " + model) + (string.IsNullOrEmpty(name) ? "" : " · " + name) +
                               (st == null ? "" : " · " + (CrealitySocket.Busy(st) ? L.T("sta stampando", "printing") : L.T("pronta", "ready")));
                    }
                    return null;
                }
                catch (Exception ex) { return Explain(kind, ex); }
            }
            try
            {
                var req = Request(baseUrl + (kind == Moonraker ? "/server/info" : "/api/version"), "GET", key, 8000);
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string body = sr.ReadToEnd();
                    if (kind == Moonraker)
                    {
                        var m = Regex.Match(body, "\"klippy_state\"\\s*:\\s*\"(\\w+)\"");
                        info = "Moonraker" + (m.Success ? " · Klipper: " + m.Groups[1].Value : "");
                    }
                    else
                    {
                        var m = Regex.Match(body, "\"text\"\\s*:\\s*\"([^\"]+)\"");
                        info = m.Success ? m.Groups[1].Value : "OctoPrint";
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                string err = Explain(kind, ex);
                // una K1 col firmware originale non ha Moonraker sulla 7125, ma risponde come Creality Print
                if (kind == Moonraker && CrealitySocket.Answers(baseUrl))
                    err = L.T("a questo indirizzo c'è una stampante Creality con il firmware originale, senza Moonraker: come tipo scegli «Creality, firmware originale».",
                              "this address is a Creality printer with the stock firmware, without Moonraker: choose \"Creality, stock firmware\" as the type.");
                return err;
            }
        }

        // Carica il file (e, se start, avvia la stampa). Bloccante: da chiamare in background.
        // progress riceve 0..100. Restituisce null se va, altrimenti il messaggio d'errore.
        public static string Upload(string gcode, bool start, Action<int> progress, CancellationToken cancel)
        {
            string kind = Kind, key = Key, baseUrl = BaseUrl(kind, Host);
            if (kind == None || baseUrl == null) return L.T("stampante in rete non configurata (⋯ → Stampante).", "network printer not configured (⋯ → Printer).");
            HttpWebRequest req = null;
            string name = SafeName(Path.GetFileName(gcode));
            try
            {
                if (kind == Creality)
                {
                    // non si sovrascrive il file in stampa, e non si avvia una stampa sopra un'altra
                    using (var ws = CrealitySocket.Open(baseUrl, cancel))
                    {
                        var st = ws.Status(8000);
                        if (st != null && CrealitySocket.Busy(st))
                        {
                            string printing = AiJson.Str(st, "printFileName") ?? "";
                            if (start || string.Equals(Path.GetFileName(printing), name, StringComparison.OrdinalIgnoreCase))
                                return L.T("la stampante sta già stampando: aspetta che finisca, poi riprova.", "the printer is already printing: wait for it to finish, then try again.");
                        }
                    }
                }
                string url = baseUrl + (kind == Creality ? "/upload/" + Uri.EscapeDataString(name) : kind == Moonraker ? "/server/files/upload" : "/api/files/local");
                req = Request(url, "POST", key, 30000);
                req.ReadWriteTimeout = 300000;
                req.AllowWriteStreamBuffering = false;   // file grandi: niente copia in memoria
                req.SendChunked = false;
                string boundary = "----Corbol3D" + Guid.NewGuid().ToString("N");
                req.ContentType = "multipart/form-data; boundary=" + boundary;

                var head = new StringBuilder();
                Action<string, string> field = (n, v) =>
                    head.Append("--").Append(boundary).Append("\r\nContent-Disposition: form-data; name=\"").Append(n).Append("\"\r\n\r\n").Append(v).Append("\r\n");
                if (kind == Moonraker)
                {
                    field("root", "gcodes");
                    if (start) field("print", "true");
                }
                else if (kind == OctoPrint)
                {
                    field("select", start ? "true" : "false");
                    field("print", start ? "true" : "false");
                }
                head.Append("--").Append(boundary).Append("\r\nContent-Disposition: form-data; name=\"file\"; filename=\"")
                    .Append(name).Append("\"\r\nContent-Type: application/octet-stream\r\n\r\n");
                byte[] pre = Encoding.UTF8.GetBytes(head.ToString());
                byte[] post = Encoding.UTF8.GetBytes("\r\n--" + boundary + "--\r\n");

                using (cancel.Register(delegate { try { req.Abort(); } catch { } }))
                using (var fs = File.OpenRead(gcode))
                {
                    long total = fs.Length;
                    req.ContentLength = pre.Length + total + post.Length;
                    using (var rs = req.GetRequestStream())
                    {
                        rs.Write(pre, 0, pre.Length);
                        var buf = new byte[65536];
                        long done = 0;
                        int n, last = -1;
                        while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                        {
                            rs.Write(buf, 0, n);
                            done += n;
                            int pct = total > 0 ? (int)(done * 100 / total) : 100;
                            if (pct != last && progress != null) progress(last = pct);
                        }
                        rs.Write(post, 0, post.Length);
                    }
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string body = sr.ReadToEnd();
                        // Creality risponde sempre 200 HTTP: l'esito vero è nel campo "code" del JSON
                        if (kind == Creality)
                        {
                            string code = AiJson.Str(AiJson.Parse(body), "code");
                            if (code != "200")
                                return L.F("la stampante non ha accettato il file ({0}).", "the printer did not accept the file ({0}).", AiJson.Str(AiJson.Parse(body), "message") ?? body.Trim());
                        }
                    }
                }
                if (kind == Creality && start) return CrealityStart(baseUrl, name, cancel);
                return null;
            }
            catch (Exception ex)
            {
                if (cancel.IsCancellationRequested) return L.T("annullato.", "cancelled.");
                return Explain(kind, ex);
            }
        }

        // Creality: avvia il file appena caricato. Compare nell'elenco della stampante dopo qualche secondo:
        // da lì si prende la cartella (sulle K1 /usr/data/printer_data/gcodes), poi «printprt» e la conferma dallo stato.
        static string CrealityStart(string baseUrl, string name, CancellationToken cancel)
        {
            using (var ws = CrealitySocket.Open(baseUrl, cancel))
            {
                string folder = null;
                var sw = Stopwatch.StartNew();
                while (folder == null && sw.ElapsedMilliseconds < 30000)
                {
                    ws.Send("{\"method\":\"get\",\"params\":{\"reqGcodeFile\":1}}");
                    var list = ws.WaitFor(d => d.ContainsKey("retGcodeFileInfo"), 5000);
                    folder = CrealitySocket.FolderOf(AiJson.Str(list, "retGcodeFileInfo", "fileInfo"), name);
                    if (folder == null && cancel.WaitHandle.WaitOne(2000)) throw new OperationCanceledException();
                }
                if (folder == null)
                    return L.T("il file è sulla stampante, ma non compare ancora nel suo elenco: avvialo dallo schermo della stampante.",
                               "the file is on the printer, but it does not show in its list yet: start it from the printer's screen.");

                var cmd = new Dictionary<string, object> { { "method", "set" }, { "params", new Dictionary<string, object> { { "opGcodeFile", "printprt:" + folder + "/" + name } } } };
                ws.Send(AiJson.Json.Serialize(cmd));
                // conferma: lo stato passa a «in stampa» o il nome del file in stampa diventa il nostro
                var started = ws.WaitFor(d =>
                {
                    string f = AiJson.Str(d, "printFileName");
                    return (f != null && f.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase)) || AiJson.Str(d, "state") == "1";
                }, 20000);
                if (started == null)
                    return L.T("il file è sulla stampante e il comando di avvio è partito, ma la stampante non ha confermato: guarda il suo schermo.",
                               "the file is on the printer and the start command was sent, but the printer did not confirm: check its screen.");
                return null;
            }
        }

        // Klipper e OctoPrint non amano spazi e lettere accentate nei nomi dei file
        static string SafeName(string name)
        {
            string s = Regex.Replace((name ?? "model.gcode").Normalize(NormalizationForm.FormD), @"\p{Mn}", "");   // è -> e
            s = Regex.Replace(s, @"[^A-Za-z0-9._-]+", "_").Trim('_');
            if (s.Length == 0 || s.StartsWith(".")) s = "model" + s;
            if (!s.EndsWith(".gcode", StringComparison.OrdinalIgnoreCase)) s += ".gcode";
            return s;
        }

        static string Explain(string kind, Exception ex)
        {
            var agg = ex as AggregateException;
            if (agg != null && agg.Flatten().InnerException != null) ex = agg.Flatten().InnerException;
            if (ex is WebSocketException || ex is OperationCanceledException)
                return L.T("la stampante non risponde: è accesa e nella stessa rete Wi-Fi del PC? Controlla l'indirizzo IP sul suo schermo (Impostazioni → Rete).", "the printer does not answer: is it on and on the same Wi-Fi network as this PC? Check the IP address on its screen (Settings → Network).");
            var we = ex as WebException;
            if (we != null)
            {
                var resp = we.Response as HttpWebResponse;
                if (resp != null)
                {
                    int code = (int)resp.StatusCode;
                    string body = "";
                    try { using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd(); } catch { }
                    var m = Regex.Match(body, "\"message\"\\s*:\\s*\"([^\"]+)\"");
                    string detail = m.Success ? " (" + m.Groups[1].Value + ")" : "";
                    if (code == 401 || code == 403)
                        return (kind == OctoPrint
                            ? L.T("la chiave API non è valida: copiala da OctoPrint → Impostazioni → API (o crea una «Application key»).", "the API key is not valid: copy it from OctoPrint → Settings → API (or create an \"Application key\").")
                            : L.T("la stampante chiede una chiave API: copiala da Moonraker (Mainsail/Fluidd → Impostazioni).", "the printer asks for an API key: copy it from Moonraker (Mainsail/Fluidd → Settings).")) + detail;
                    if (code == 404)
                        return L.T("all'indirizzo risponde qualcosa, ma non è il servizio scelto: controlla il tipo e la porta (Moonraker di solito usa la 7125).", "something answers at that address, but not the chosen service: check the type and the port (Moonraker usually uses 7125).");
                    if (code == 409)
                        return L.T("la stampante è occupata (sta già stampando?): il file non è stato avviato.", "the printer is busy (already printing?): the file was not started.") + detail;
                    return L.F("la stampante ha risposto con l'errore {0}.", "the printer answered with error {0}.", code) + detail;
                }
                if (we.Status == WebExceptionStatus.Timeout || we.Status == WebExceptionStatus.ConnectFailure || we.Status == WebExceptionStatus.NameResolutionFailure)
                    return L.T("la stampante non risponde: è accesa e nella stessa rete Wi-Fi del PC? Controlla l'indirizzo IP sul suo schermo (Impostazioni → Rete).", "the printer does not answer: is it on and on the same Wi-Fi network as this PC? Check the IP address on its screen (Settings → Network).");
            }
            return ex.Message;
        }
    }

    // Una sessione breve sul websocket delle stampanti Creality (porta 9999, lo stesso di Creality Print e della loro pagina web).
    // Appena collegati la stampante manda lo stato completo (model, hostname, state, printFileName...), poi solo i valori che cambiano.
    sealed class CrealitySocket : IDisposable
    {
        readonly ClientWebSocket ws = new ClientWebSocket();
        readonly CancellationToken cancel;
        readonly byte[] buf = new byte[65536];
        readonly MemoryStream partial = new MemoryStream();
        Task<WebSocketReceiveResult> pending;   // una ricezione rimasta in sospeso dopo un'attesa scaduta

        public CrealitySocket(string baseUrl, CancellationToken cancel, int connectMs = 8000)
        {
            this.cancel = cancel;
            ws.Options.Proxy = null;   // la stampante è nella rete di casa
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel))
            {
                cts.CancelAfter(connectMs);
                ws.ConnectAsync(new Uri("ws://" + new Uri(baseUrl).Host + ":9999/"), cts.Token).Wait();
            }
        }

        // Collegamento con un secondo tentativo: col Wi-Fi la stampante a volte ha qualche secondo di ritardo
        public static CrealitySocket Open(string baseUrl, CancellationToken cancel)
        {
            for (int attempt = 0; ; attempt++)
            {
                try { return new CrealitySocket(baseUrl, cancel); }
                catch
                {
                    if (attempt >= 1 || cancel.IsCancellationRequested) throw;
                    if (cancel.WaitHandle.WaitOne(1500)) throw new OperationCanceledException();
                }
            }
        }

        public void Send(string json)
        {
            var b = Encoding.UTF8.GetBytes(json);
            ws.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, cancel).Wait();
        }

        // Il prossimo messaggio intero, o null se non arriva entro ms
        string Next(int ms)
        {
            var sw = Stopwatch.StartNew();
            while (true)
            {
                if (pending == null) pending = ws.ReceiveAsync(new ArraySegment<byte>(buf), cancel);
                int left = ms - (int)sw.ElapsedMilliseconds;
                if (left <= 0 || !pending.Wait(left)) return null;
                var r = pending.Result;
                pending = null;
                if (r.MessageType == WebSocketMessageType.Close) throw new WebSocketException(L.T("la stampante ha chiuso il collegamento.", "the printer closed the connection."));
                partial.Write(buf, 0, r.Count);
                if (r.EndOfMessage)
                {
                    string s = Encoding.UTF8.GetString(partial.ToArray());
                    partial.SetLength(0);
                    return s;
                }
            }
        }

        // Aspetta un messaggio JSON che soddisfa ok; null se non arriva entro ms
        public IDictionary<string, object> WaitFor(Func<IDictionary<string, object>, bool> ok, int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                string s = Next(ms - (int)sw.ElapsedMilliseconds);
                if (s == null) return null;
                var d = AiJson.Parse(s) as IDictionary<string, object>;
                if (d != null && ok(d)) return d;
            }
            return null;
        }

        // Lo stato completo che la stampante manda appena collegati
        public IDictionary<string, object> Status(int ms) { return WaitFor(d => d.ContainsKey("state") || d.ContainsKey("model"), ms); }

        // state: 1 = in stampa, 5 = in pausa
        public static bool Busy(IDictionary<string, object> st)
        {
            string s = AiJson.Str(st, "state");
            return s == "1" || s == "5";
        }

        // fileInfo = "cartella:nome:dimensione:...;cartella:nome:...;" -> la cartella del file nome, o null
        public static string FolderOf(string fileInfo, string name)
        {
            if (string.IsNullOrEmpty(fileInfo)) return null;
            foreach (var entry in fileInfo.Split(';'))
            {
                int a = entry.IndexOf(':');
                if (a <= 0) continue;
                int b = entry.IndexOf(':', a + 1);
                string n = b > a ? entry.Substring(a + 1, b - a - 1) : entry.Substring(a + 1);
                if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) return entry.Substring(0, a);
            }
            return null;
        }

        // C'è una stampante Creality col firmware originale a questo indirizzo?
        public static bool Answers(string baseUrl)
        {
            try { using (var s = new CrealitySocket(baseUrl, CancellationToken.None, 3000)) return s.Status(3000) != null; }
            catch { return false; }
        }

        public void Dispose()
        {
            try { ws.Abort(); } catch { }
            ws.Dispose();
        }
    }
}
