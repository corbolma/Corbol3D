// GIF animata: fotogrammi WPF -> un file GIF89a che si ripete all'infinito.
// Il GifBitmapEncoder di WPF non scrive né la durata dei fotogrammi né la ripetizione, quindi il file si scrive
// qui: una tavolozza di 256 colori comune a tutti i fotogrammi (niente sfarfallio), compressione LZW.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Corbol3D
{
    static class Gif
    {
        // delay in centesimi di secondo per fotogramma. Tutti i fotogrammi devono avere la stessa misura.
        public static void Save(string path, IList<BitmapSource> frames, int delay)
        {
            if (frames.Count == 0) throw new ArgumentException("no frames");
            int w = frames[0].PixelWidth, h = frames[0].PixelHeight;
            var bgr = frames.Select(f => new FormatConvertedBitmap(f, PixelFormats.Bgr32, null, 0)).ToList();

            // tavolozza calcolata su alcuni fotogrammi messi uno sotto l'altro
            int step = Math.Max(1, frames.Count / 6);
            var sample = new List<byte[]>();
            for (int i = 0; i < frames.Count; i += step) sample.Add(Pixels(bgr[i], w, h));
            var strip = BitmapSource.Create(w, h * sample.Count, 96, 96, PixelFormats.Bgr32, null, sample.SelectMany(x => x).ToArray(), w * 4);
            var palette = new BitmapPalette(strip, 256);
            var colors = new List<Color>(palette.Colors);
            while (colors.Count < 256) colors.Add(Colors.Black);
            palette = new BitmapPalette(colors);

            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(Encoding.ASCII.GetBytes("GIF89a"));
                bw.Write((ushort)w); bw.Write((ushort)h);
                bw.Write((byte)0xF7);   // tavolozza globale, 8 bit per colore, 256 voci
                bw.Write((byte)0); bw.Write((byte)0);
                foreach (var c in colors) { bw.Write(c.R); bw.Write(c.G); bw.Write(c.B); }
                // NETSCAPE2.0: ripeti all'infinito
                bw.Write(new byte[] { 0x21, 0xFF, 0x0B });
                bw.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                bw.Write(new byte[] { 0x03, 0x01, 0x00, 0x00, 0x00 });

                int stride = (w + 3) & ~3;
                var idx = new byte[stride * h];
                var pixels = new byte[w * h];
                foreach (var f in bgr)
                {
                    var ind = new FormatConvertedBitmap(f, PixelFormats.Indexed8, palette, 0);
                    ind.CopyPixels(idx, stride, 0);
                    for (int y = 0; y < h; y++) Buffer.BlockCopy(idx, y * stride, pixels, y * w, w);
                    // controllo grafico: durata, il fotogramma resta sotto il successivo
                    bw.Write(new byte[] { 0x21, 0xF9, 0x04, 0x04 });
                    bw.Write((ushort)delay);
                    bw.Write(new byte[] { 0x00, 0x00 });
                    // descrittore dell'immagine: tutta la tela, tavolozza globale
                    bw.Write((byte)0x2C);
                    bw.Write((ushort)0); bw.Write((ushort)0);
                    bw.Write((ushort)w); bw.Write((ushort)h);
                    bw.Write((byte)0);
                    Lzw(bw, pixels);
                }
                bw.Write((byte)0x3B);
            }
        }

        static byte[] Pixels(BitmapSource s, int w, int h)
        {
            var b = new byte[w * h * 4];
            s.CopyPixels(b, w * 4, 0);
            return b;
        }

        // Compressione LZW della GIF (codici da 9 a 12 bit, tabella piena -> codice di azzeramento)
        static void Lzw(BinaryWriter bw, byte[] data)
        {
            const int Clear = 256, End = 257;
            bw.Write((byte)8);   // bit per pixel
            var output = new SubBlocks(bw);
            var table = new Dictionary<int, int>();
            int next = 258, size = 9;
            int acc = 0, nbits = 0;
            Action<int> emit = code =>
            {
                acc |= code << nbits;
                nbits += size;
                while (nbits >= 8) { output.Add((byte)(acc & 0xFF)); acc >>= 8; nbits -= 8; }
            };
            emit(Clear);
            if (data.Length == 0) { emit(End); }
            else
            {
                int prefix = data[0];
                for (int i = 1; i < data.Length; i++)
                {
                    int k = data[i];
                    int key = (prefix << 8) | k;
                    int code;
                    if (table.TryGetValue(key, out code)) { prefix = code; continue; }
                    emit(prefix);
                    if (next < 4096)
                    {
                        // il decodificatore allarga i codici quando la sua tabella arriva a 2^size
                        if (next == (1 << size) && size < 12) size++;
                        table[key] = next++;
                    }
                    else
                    {
                        emit(Clear);
                        table.Clear();
                        next = 258; size = 9;
                    }
                    prefix = k;
                }
                emit(prefix);
                if (next == (1 << size) && size < 12) size++;   // anche l'ultimo codice aggiunge una voce al decodificatore
                emit(End);
            }
            if (nbits > 0) output.Add((byte)(acc & 0xFF));
            output.Finish();
        }

        // I dati compressi vanno in blocchi di al massimo 255 byte, ciascuno preceduto dalla sua lunghezza
        class SubBlocks
        {
            readonly BinaryWriter bw;
            readonly byte[] buf = new byte[255];
            int n;
            public SubBlocks(BinaryWriter bw) { this.bw = bw; }
            public void Add(byte b)
            {
                buf[n++] = b;
                if (n == 255) Flush();
            }
            void Flush()
            {
                if (n == 0) return;
                bw.Write((byte)n);
                bw.Write(buf, 0, n);
                n = 0;
            }
            public void Finish() { Flush(); bw.Write((byte)0); }
        }
    }
}
