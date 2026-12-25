// NGPC Übersetzungs-Patcher: ROM rein, Sprache wählen, Spielstand behalten oder nicht, übersetzte ROM raus.
// Enthält nur Patches, nie ROMs. Gebaut von bauen.py mit dem csc.exe aus .NET Framework 4 (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("NGPC Translation Patcher")]
[assembly: AssemblyProduct("NGPC Translation Patcher")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

namespace NgpcPatcher
{
    static class Crc
    {
        static readonly uint[] T = Tabelle();

        static uint[] Tabelle()
        {
            uint[] t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                t[i] = c;
            }
            return t;
        }

        public static uint Von(byte[] d, int laenge)
        {
            uint c = 0xFFFFFFFF;
            for (int i = 0; i < laenge; i++) c = T[(c ^ d[i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFF;
        }

        public static uint Von(byte[] d) { return Von(d, d.Length); }
    }

    static class Bps
    {
        static long Lies(byte[] p, ref int pos)
        {
            long wert = 0, schub = 1;
            while (true)
            {
                byte x = p[pos++];
                wert += (x & 0x7F) * schub;
                if ((x & 0x80) != 0) return wert;
                schub <<= 7;
                wert += schub;
            }
        }

        public static byte[] Anwenden(byte[] quelle, byte[] p)
        {
            if (p.Length < 19 || p[0] != 'B' || p[1] != 'P' || p[2] != 'S' || p[3] != '1') throw new InvalidDataException("Not a BPS patch.");
            if (Crc.Von(p, p.Length - 4) != BitConverter.ToUInt32(p, p.Length - 4)) throw new InvalidDataException("The patch is damaged.");
            if (Crc.Von(quelle) != BitConverter.ToUInt32(p, p.Length - 12)) throw new InvalidDataException("The patch does not fit this ROM.");
            int pos = 4;
            Lies(p, ref pos);
            int zielGroesse = (int)Lies(p, ref pos);
            int meta = (int)Lies(p, ref pos);
            pos += meta;
            byte[] ziel = new byte[zielGroesse];
            int o = 0, qz = 0, zz = 0, ende = p.Length - 12;
            while (pos < ende)
            {
                long d = Lies(p, ref pos);
                int art = (int)(d & 3), n = (int)(d >> 2) + 1;
                if (art == 0) Buffer.BlockCopy(quelle, o, ziel, o, n);
                else if (art == 1) { Buffer.BlockCopy(p, pos, ziel, o, n); pos += n; }
                else
                {
                    long z = Lies(p, ref pos);
                    int v = (int)(z >> 1);
                    if ((z & 1) != 0) v = -v;
                    if (art == 2) { qz += v; Buffer.BlockCopy(quelle, qz, ziel, o, n); qz += n; }
                    else { zz += v; for (int k = 0; k < n; k++) ziel[o + k] = ziel[zz++]; }
                }
                o += n;
            }
            if (Crc.Von(ziel) != BitConverter.ToUInt32(p, p.Length - 8)) throw new InvalidDataException("The patched ROM failed its checksum.");
            return ziel;
        }
    }

    class Bereich { public int Quelle, Ziel, Laenge; public byte[] Vorgabe = new byte[0]; }

    class Sprache
    {
        public string Code;
        public uint ZielCrc;
        public int ZielGroesse, Versatz, Laenge;
    }

    class Spiel
    {
        public string Name;
        public uint QuellCrc;
        public int QuellGroesse;
        public List<Bereich> Speicher = new List<Bereich>();
        public List<Sprache> Sprachen = new List<Sprache>();
    }

    class Befund
    {
        public Spiel Spiel;
        public byte[] Roh, Sauber;
        public bool HatSpielstand;
        public string Pfad, Endung, Meldung;
    }

    static class Katalog
    {
        public static readonly List<Spiel> Spiele = new List<Spiel>();
        static long datenAb;

        static Stream Oeffnen() { return Assembly.GetExecutingAssembly().GetManifestResourceStream("patches.bin"); }

        static string Text(BinaryReader r)
        {
            int n = r.ReadUInt16();
            return Encoding.UTF8.GetString(r.ReadBytes(n));
        }

        public static void Laden()
        {
            using (Stream s = Oeffnen())
            using (BinaryReader r = new BinaryReader(s))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "NGPT") throw new InvalidDataException("Patch data is missing.");
                int anzahl = r.ReadInt32();
                for (int i = 0; i < anzahl; i++)
                {
                    Spiel g = new Spiel();
                    g.Name = Text(r);
                    g.QuellCrc = r.ReadUInt32();
                    g.QuellGroesse = r.ReadInt32();
                    int nb = r.ReadByte();
                    for (int k = 0; k < nb; k++)
                    {
                        Bereich b = new Bereich();
                        b.Quelle = r.ReadInt32(); b.Ziel = r.ReadInt32(); b.Laenge = r.ReadInt32(); b.Vorgabe = r.ReadBytes(r.ReadInt32());
                        g.Speicher.Add(b);
                    }
                    int ns = r.ReadByte();
                    for (int k = 0; k < ns; k++)
                    {
                        Sprache l = new Sprache();
                        l.Code = Encoding.ASCII.GetString(r.ReadBytes(2));
                        l.ZielCrc = r.ReadUInt32(); l.ZielGroesse = r.ReadInt32();
                        l.Versatz = r.ReadInt32(); l.Laenge = r.ReadInt32();
                        g.Sprachen.Add(l);
                    }
                    Spiele.Add(g);
                }
                datenAb = s.Position;
            }
        }

        public static byte[] Patch(Sprache l)
        {
            using (Stream s = Oeffnen())
            {
                s.Seek(datenAb + l.Versatz, SeekOrigin.Begin);
                byte[] gepackt = new byte[l.Laenge];
                int n = 0;
                while (n < gepackt.Length) { int m = s.Read(gepackt, n, gepackt.Length - n); if (m <= 0) throw new EndOfStreamException(); n += m; }
                using (GZipStream gz = new GZipStream(new MemoryStream(gepackt), CompressionMode.Decompress))
                using (MemoryStream aus = new MemoryStream())
                {
                    gz.CopyTo(aus);
                    return aus.ToArray();
                }
            }
        }
    }

    static class Werk
    {
        const int MaxRom = 8 * 1024 * 1024;

        static byte[] LiesRom(string pfad, out string endung)
        {
            endung = Path.GetExtension(pfad).ToLowerInvariant();
            if (endung != ".zip")
            {
                if (new FileInfo(pfad).Length > MaxRom) throw new InvalidDataException("This file is too large to be an NGPC ROM.");
                return File.ReadAllBytes(pfad);
            }
            using (ZipArchive zip = ZipFile.OpenRead(pfad))
            {
                ZipArchiveEntry treffer = null;
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string x = Path.GetExtension(e.Name).ToLowerInvariant();
                    if (x != ".ngc" && x != ".ngp" && x != ".npc") continue;
                    if (treffer != null) throw new InvalidDataException("This ZIP contains several ROMs. Please extract one.");
                    treffer = e;
                }
                if (treffer == null) throw new InvalidDataException("This ZIP contains no NGPC ROM.");
                if (treffer.Length > MaxRom) throw new InvalidDataException("The file in this ZIP is too large to be an NGPC ROM.");
                endung = Path.GetExtension(treffer.Name).ToLowerInvariant();
                using (Stream s = treffer.Open())
                using (MemoryStream m = new MemoryStream())
                {
                    s.CopyTo(m);
                    return m.ToArray();
                }
            }
        }

        public static Befund Erkennen(string pfad)
        {
            Befund b = new Befund();
            b.Pfad = pfad;
            b.Roh = LiesRom(pfad, out b.Endung);
            uint crc = Crc.Von(b.Roh);
            foreach (Spiel g in Katalog.Spiele)
                if (g.QuellCrc == crc) { b.Spiel = g; b.Sauber = b.Roh; return b; }
            foreach (Spiel g in Katalog.Spiele)
            {
                byte[] basis = b.Roh;
                if (g.QuellGroesse > b.Roh.Length)
                {
                    // gekürzte Dumps (z. B. 512 KB statt 1 MB): mit 0xFF auf die No-Intro-Größe auffüllen
                    basis = new byte[g.QuellGroesse];
                    for (int i = b.Roh.Length; i < basis.Length; i++) basis[i] = 0xFF;
                    Array.Copy(b.Roh, basis, b.Roh.Length);
                    if (Crc.Von(basis) == g.QuellCrc) { b.Spiel = g; b.Sauber = basis; return b; }
                }
                else if (g.QuellGroesse != b.Roh.Length) continue;
                byte[] leer = (byte[])basis.Clone();
                foreach (Bereich r in g.Speicher)
                    for (int i = 0; i < r.Laenge; i++) leer[r.Quelle + i] = i < r.Vorgabe.Length ? r.Vorgabe[i] : (byte)0xFF;
                if (Crc.Von(leer) == g.QuellCrc)
                {
                    b.Spiel = g; b.Roh = basis; b.Sauber = leer; b.HatSpielstand = true;
                    return b;
                }
            }
            foreach (Spiel g in Katalog.Spiele)
                foreach (Sprache l in g.Sprachen)
                    if (l.ZielCrc == crc)
                    {
                        b.Meldung = "This file is already the " + l.Code + " translation of " + g.Name + ". Please use the Japanese original.";
                        return b;
                    }
            b.Meldung = "This ROM is not supported. Use the Japanese No-Intro version of a translated game. ROMs with save data work too.";
            return b;
        }

        public static byte[] Bauen(Befund b, Sprache l, bool behalten)
        {
            byte[] ziel = Bps.Anwenden(b.Sauber, Katalog.Patch(l));
            if (Crc.Von(ziel) != l.ZielCrc) throw new InvalidDataException("The patched ROM failed its checksum.");
            if (behalten && b.HatSpielstand)
                foreach (Bereich r in b.Spiel.Speicher) Buffer.BlockCopy(b.Roh, r.Quelle, ziel, r.Ziel, r.Laenge);
            return ziel;
        }

        public static void Schreiben(byte[] daten, string ziel, string quelle)
        {
            if (string.Equals(Path.GetFullPath(ziel), Path.GetFullPath(quelle), StringComparison.OrdinalIgnoreCase))
                throw new IOException("The original ROM will not be overwritten. Please choose another name.");
            string tmp = ziel + ".tmp";
            File.WriteAllBytes(tmp, daten);
            if (File.Exists(ziel)) File.Delete(ziel);
            File.Move(tmp, ziel);
        }

        public static string Groesse(int n)
        {
            return n >= 1048576 ? (n / 1048576) + " MB" : (n / 1024) + " KB";
        }
    }

    static class Programm
    {
        public static string SystemSprache = "en";

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        // Kommandozeile für die automatische Prüfung: --cli ROM EN|DE|FR|ES behalten|leeren ZIEL
        static int Kommandozeile(string[] a)
        {
            try
            {
                Befund b = Werk.Erkennen(a[1]);
                if (b.Spiel == null) { Console.WriteLine("UNBEKANNT " + b.Meldung); return 2; }
                Sprache l = b.Spiel.Sprachen.Find(delegate (Sprache x) { return x.Code == a[2]; });
                if (l == null) { Console.WriteLine("SPRACHE FEHLT"); return 3; }
                byte[] ziel = Werk.Bauen(b, l, a[3] == "behalten");
                Werk.Schreiben(ziel, a[4], a[1]);
                Console.WriteLine("OK " + b.Spiel.Name + " spielstand=" + b.HatSpielstand + " crc=" + Crc.Von(ziel).ToString("X8"));
                return 0;
            }
            catch (Exception ex) { Console.WriteLine("FEHLER " + ex.Message); return 1; }
        }

        [STAThread]
        static int Main(string[] a)
        {
            SystemSprache = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;   // auch Systemfehler auf Englisch
            Katalog.Laden();
            if (a.Length == 5 && a[0] == "--cli") return Kommandozeile(a);
            if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware();
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Stil.Skala = g.DpiX / 96f;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Fenster());
            return 0;
        }
    }
}
