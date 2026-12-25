// Oberfläche des NGPC-Patchers: dunkel, eine Spalte, selbst gezeichnete Bedienelemente mit Tastatursteuerung.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NgpcPatcher
{
    static class Stil
    {
        public static readonly Color Grund = Color.FromArgb(21, 23, 30);
        public static readonly Color Karte = Color.FromArgb(31, 34, 44);
        public static readonly Color KarteHell = Color.FromArgb(41, 45, 58);
        public static readonly Color Linie = Color.FromArgb(62, 67, 83);
        public static readonly Color Hell = Color.FromArgb(241, 242, 246);
        public static readonly Color Leise = Color.FromArgb(164, 171, 188);
        public static readonly Color Aus = Color.FromArgb(122, 128, 145);
        public static readonly Color Akzent = Color.FromArgb(255, 112, 74);
        public static readonly Color AkzentHover = Color.FromArgb(255, 136, 102);
        public static readonly Color AkzentDruck = Color.FromArgb(232, 88, 54);
        public static readonly Color AkzentText = Color.FromArgb(30, 18, 14);
        public static readonly Color Gut = Color.FromArgb(88, 214, 141);
        public static readonly Color Schlecht = Color.FromArgb(255, 112, 112);

        public static float Skala = 1f;
        static readonly Dictionary<string, Font> Schriften = new Dictionary<string, Font>();

        public static int P(float x) { return (int)Math.Round(x * Skala); }

        public static Font Schrift(float px, bool fett)
        {
            string k = (px * Skala).ToString("F2") + (fett ? "f" : "n");
            Font f;
            if (!Schriften.TryGetValue(k, out f))
            {
                f = new Font(fett ? "Segoe UI Semibold" : "Segoe UI", px * Skala, FontStyle.Regular, GraphicsUnit.Pixel);
                Schriften[k] = f;
            }
            return f;
        }

        public static GraphicsPath Rund(RectangleF r, float radius)
        {
            float d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fuellen(Graphics g, RectangleF r, float radius, Color c)
        {
            using (GraphicsPath p = Rund(r, radius))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public const TextFormatFlags Mitte = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        public const TextFormatFlags Umbruch = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
    }

    abstract class Flaeche : Control
    {
        protected bool Hover, Gedrueckt;

        protected Flaeche()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            BackColor = Stil.Grund;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        protected virtual float Radius { get { return 10; } }
        protected abstract void Malen(Graphics g);

        protected override bool IsInputKey(Keys k)
        {
            Keys c = k & Keys.KeyCode;
            return c == Keys.Return || c == Keys.Space || c == Keys.Left || c == Keys.Right || base.IsInputKey(k);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Return || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Hover = false; Gedrueckt = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Gedrueckt = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); Gedrueckt = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnChangeUICues(UICuesEventArgs e) { base.OnChangeUICues(e); Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Malen(g);
            if (Focused && ShowFocusCues)
                using (GraphicsPath p = Stil.Rund(new RectangleF(1, 1, Width - 3, Height - 3), Stil.P(Radius)))
                using (Pen s = new Pen(Stil.Hell, 2 * Stil.Skala)) g.DrawPath(s, p);
        }
    }

    enum AblageArt { Leer, Treffer, Fehler }

    class Ablage : Flaeche
    {
        AblageArt art = AblageArt.Leer;
        string titel = "", zeile = "";
        bool ziehen;

        protected override float Radius { get { return 14; } }

        public void Setzen(AblageArt a, string t, string z)
        {
            art = a; titel = t; zeile = z;
            AccessibleName = t + ". " + z;
            Invalidate();
        }

        public bool Ziehen { set { ziehen = value; Invalidate(); } }

        protected override void Malen(Graphics g)
        {
            RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
            Color rand = ziehen ? Stil.Akzent : art == AblageArt.Treffer ? Stil.Gut : art == AblageArt.Fehler ? Stil.Schlecht : Hover ? Stil.Leise : Stil.Linie;
            Stil.Fuellen(g, r, Stil.P(14), ziehen || Hover ? Stil.KarteHell : Stil.Karte);
            using (GraphicsPath p = Stil.Rund(r, Stil.P(14)))
            using (Pen s = new Pen(rand, 1.5f * Stil.Skala))
            {
                if (art == AblageArt.Leer && !ziehen) s.DashPattern = new float[] { 5, 4 };
                g.DrawPath(s, p);
            }

            int breite = Width - Stil.P(32), symbol = Stil.P(34), luecke = Stil.P(9);
            Font ft = Stil.Schrift(17, true), fz = Stil.Schrift(13, false);
            int ht = TextRenderer.MeasureText(g, titel, ft, new Size(breite, 0), Stil.Umbruch | TextFormatFlags.HorizontalCenter).Height;
            int hz = Stil.P(20);
            int y = (Height - symbol - luecke - ht - hz) / 2;
            Symbol(g, Width / 2f, y + symbol / 2f, symbol / 2f);
            y += symbol + luecke;
            TextRenderer.DrawText(g, titel, ft, new Rectangle(Stil.P(16), y, breite, ht), Stil.Hell, Stil.Umbruch | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, zeile, fz, new Rectangle(Stil.P(16), y + ht, breite, hz), Stil.Leise, Stil.Mitte);
        }

        void Symbol(Graphics g, float x, float y, float r)
        {
            if (art == AblageArt.Leer)
            {
                using (Pen p = new Pen(ziehen || Hover ? Stil.AkzentHover : Stil.Akzent, 2.4f * Stil.Skala))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    g.DrawLine(p, x, y - r * .82f, x, y + r * .28f);
                    g.DrawLines(p, new[] { new PointF(x - r * .42f, y - r * .14f), new PointF(x, y + r * .30f), new PointF(x + r * .42f, y - r * .14f) });
                    g.DrawLines(p, new[] { new PointF(x - r * .82f, y + r * .30f), new PointF(x - r * .82f, y + r * .80f), new PointF(x + r * .82f, y + r * .80f), new PointF(x + r * .82f, y + r * .30f) });
                }
                return;
            }
            using (SolidBrush b = new SolidBrush(art == AblageArt.Treffer ? Stil.Gut : Stil.Schlecht))
                g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
            using (Pen p = new Pen(Stil.Grund, 2.8f * Stil.Skala))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                if (art == AblageArt.Treffer)
                    g.DrawLines(p, new[] { new PointF(x - r * .44f, y + r * .03f), new PointF(x - r * .10f, y + r * .37f), new PointF(x + r * .47f, y - r * .34f) });
                else
                {
                    g.DrawLine(p, x, y - r * .50f, x, y + r * .10f);
                    g.DrawLine(p, x, y + r * .48f, x, y + r * .49f);
                }
            }
        }
    }

    class Segmente : Flaeche
    {
        readonly string[] namen;
        int index, ueber = -1;

        public Segmente(string[] n) { namen = n; Benennen(); }

        void Benennen() { AccessibleName = "Language: " + namen[index]; }

        public int Index
        {
            get { return index; }
            set { index = Math.Max(0, Math.Min(namen.Length - 1, value)); Benennen(); Invalidate(); }
        }

        Rectangle Feld(int i)
        {
            int rand = Stil.P(4), b = (Width - 2 * rand) / namen.Length;
            return new Rectangle(rand + i * b, rand, i == namen.Length - 1 ? Width - 2 * rand - i * b : b, Height - 2 * rand);
        }

        int Treffer(Point p)
        {
            for (int i = 0; i < namen.Length; i++) if (Feld(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int t = Treffer(e.Location);
            if (t != ueber) { ueber = t; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { ueber = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int t = Treffer(e.Location);
            if (t >= 0) Index = t;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { Index = index - 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Right) { Index = index + 1; e.Handled = true; }
            else base.OnKeyDown(e);
        }

        protected override void Malen(Graphics g)
        {
            Stil.Fuellen(g, new RectangleF(0, 0, Width - 1, Height - 1), Stil.P(10), Stil.Karte);
            for (int i = 0; i < namen.Length; i++)
            {
                Rectangle f = Feld(i);
                if (i == index) Stil.Fuellen(g, f, Stil.P(7), Stil.Akzent);
                else if (i == ueber) Stil.Fuellen(g, f, Stil.P(7), Stil.KarteHell);
                TextRenderer.DrawText(g, namen[i], Stil.Schrift(14, true), f, i == index ? Stil.AkzentText : Stil.Hell, Stil.Mitte);
            }
        }
    }

    class SchalterZeile : Flaeche
    {
        bool an;
        string hinweis = "";

        public bool An { get { return an; } set { an = value; Status(); Invalidate(); } }
        public string Hinweis { set { hinweis = value; Status(); Invalidate(); } }

        void Status() { AccessibleName = "Keep save data: " + (an ? "on" : "off") + ". " + hinweis; }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) An = !an;
            base.OnClick(e);
        }

        protected override void Malen(Graphics g)
        {
            Stil.Fuellen(g, new RectangleF(0, 0, Width - 1, Height - 1), Stil.P(10), Hover && Enabled ? Stil.KarteHell : Stil.Karte);
            int rand = Stil.P(14), bw = Stil.P(42), bh = Stil.P(24);
            int textB = Width - 3 * rand - bw;
            TextRenderer.DrawText(g, "Keep save data", Stil.Schrift(14, true), new Rectangle(rand, Stil.P(12), textB, Stil.P(21)), Enabled ? Stil.Hell : Stil.Leise,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, hinweis, Stil.Schrift(12.5f, false), new Rectangle(rand, Stil.P(34), textB, Stil.P(22)), Stil.Leise, Stil.Umbruch | TextFormatFlags.NoPadding);

            RectangleF pille = new RectangleF(Width - rand - bw, (Height - bh) / 2f, bw, bh);
            Stil.Fuellen(g, pille, bh / 2f, !Enabled ? Stil.KarteHell : an ? Stil.Akzent : Stil.Linie);
            float k = bh - Stil.P(6);
            float kx = an ? pille.Right - k - Stil.P(3) : pille.X + Stil.P(3);
            using (SolidBrush b = new SolidBrush(!Enabled ? Stil.Aus : an ? Stil.AkzentText : Stil.Hell))
                g.FillEllipse(b, kx, pille.Y + Stil.P(3), k, k);
        }
    }

    class Hauptknopf : Flaeche
    {
        protected override void Malen(Graphics g)
        {
            Color c = !Enabled ? Stil.Karte : Gedrueckt ? Stil.AkzentDruck : Hover ? Stil.AkzentHover : Stil.Akzent;
            Stil.Fuellen(g, new RectangleF(0, 0, Width - 1, Height - 1), Stil.P(10), c);
            TextRenderer.DrawText(g, Text, Stil.Schrift(15.5f, true), ClientRectangle, Enabled ? Stil.AkzentText : Stil.Aus, Stil.Mitte);
        }
    }

    class Kopf : Control
    {
        readonly Image logo;
        readonly string unterzeile;

        public Kopf(Image bild, string zeile)
        {
            logo = bild; unterzeile = zeile;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Stil.Grund;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int n = Height;
            if (logo != null) g.DrawImage(logo, 0, 0, n, n);
            int x = n + Stil.P(13);
            TextRenderer.DrawText(g, "NGPC Translation Patcher", Stil.Schrift(20, true), new Rectangle(x, 0, Width - x, Stil.P(29)), Stil.Hell,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, unterzeile, Stil.Schrift(13, false), new Rectangle(x, Stil.P(28), Width - x, Stil.P(20)), Stil.Leise,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    class Fenster : Form
    {
        static readonly string[] Codes = { "EN", "DE", "FR", "ES" };
        const string HinweisLeer = "Available when the ROM contains save data.";

        readonly Ablage feld = new Ablage();
        readonly Segmente sprache = new Segmente(new[] { "English", "Deutsch", "Français", "Español" });
        readonly SchalterZeile spielstand = new SchalterZeile();
        readonly Hauptknopf los = new Hauptknopf();
        readonly Label status = new Label();
        readonly LinkLabel ordner = new LinkLabel();
        Befund aktuell;
        string gespeichert;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int attribut, ref int wert, int groesse);

        public Fenster()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            Text = "NGPC Translation Patcher";
            BackColor = Stil.Grund;
            ForeColor = Stil.Hell;
            Font = Stil.Schrift(13, false);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Stil.P(460), Stil.P(526));
            AllowDrop = true;

            Assembly a = Assembly.GetExecutingAssembly();
            using (Stream s = a.GetManifestResourceStream("icon.ico")) if (s != null) Icon = new Icon(s);
            Image logo = null;
            using (Stream s = a.GetManifestResourceStream("logo.png")) if (s != null) logo = new Bitmap(s);

            int x = Stil.P(24), w = Stil.P(412);
            Kopf kopf = new Kopf(logo, Katalog.Spiele.Count + " Japanese games in English, German, French and Spanish");
            kopf.SetBounds(x, Stil.P(20), w, Stil.P(48));
            Controls.Add(kopf);

            feld.SetBounds(x, Stil.P(84), w, Stil.P(136));
            feld.Setzen(AblageArt.Leer, "Drop your ROM here", "or click to browse (.ngc, .ngp, .npc, .zip)");
            feld.Click += delegate { Waehlen(); };
            Controls.Add(feld);

            Label sl = new Label();
            sl.Text = "Language";
            sl.Font = Stil.Schrift(13, true);
            sl.ForeColor = Stil.Leise;
            sl.SetBounds(x, Stil.P(232), w, Stil.P(21));
            Controls.Add(sl);

            sprache.SetBounds(x, Stil.P(255), w, Stil.P(44));
            string k = Programm.SystemSprache;
            sprache.Index = k == "de" ? 1 : k == "fr" ? 2 : k == "es" ? 3 : 0;
            Controls.Add(sprache);

            spielstand.SetBounds(x, Stil.P(311), w, Stil.P(66));
            spielstand.Hinweis = HinweisLeer;
            spielstand.Enabled = false;
            Controls.Add(spielstand);

            los.Text = "Create translated ROM";
            los.AccessibleName = los.Text;
            los.SetBounds(x, Stil.P(389), w, Stil.P(48));
            los.Enabled = false;
            los.Click += delegate { Speichern(); };
            Controls.Add(los);

            status.SetBounds(x, Stil.P(444), w, Stil.P(42));
            status.AutoEllipsis = true;
            status.UseMnemonic = false;   // sonst verschwindet & aus Dateinamen
            status.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(status);

            ordner.Text = "Show in folder";
            ordner.TextAlign = ContentAlignment.MiddleRight;
            ordner.LinkColor = ordner.VisitedLinkColor = Stil.Akzent;
            ordner.ActiveLinkColor = Stil.AkzentHover;
            ordner.LinkBehavior = LinkBehavior.HoverUnderline;
            ordner.SetBounds(x + w - Stil.P(112), Stil.P(444), Stil.P(112), Stil.P(42));
            ordner.Visible = false;
            ordner.LinkClicked += delegate { Zeigen(); };
            Controls.Add(ordner);
            ordner.BringToFront();

            Label fuss = new Label();
            fuss.Text = "Contains no ROMs. Fan translation by Napomex and Claude. 160x152.com";
            fuss.Font = Stil.Schrift(11.5f, false);
            fuss.ForeColor = Stil.Aus;
            fuss.TextAlign = ContentAlignment.MiddleCenter;
            fuss.SetBounds(x, Stil.P(494), w, Stil.P(20));
            Controls.Add(fuss);

            DragEventHandler rein = delegate (object s, DragEventArgs e)
            {
                bool datei = e.Data.GetDataPresent(DataFormats.FileDrop);
                e.Effect = datei ? DragDropEffects.Copy : DragDropEffects.None;
                feld.Ziehen = datei;
            };
            EventHandler raus = delegate { feld.Ziehen = false; };
            DragEventHandler ab = delegate (object s, DragEventArgs e)
            {
                feld.Ziehen = false;
                string[] f = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (f != null && f.Length > 0) Laden(f[0]);
            };
            DragEnter += rein; DragLeave += raus; DragDrop += ab;
            foreach (Control c in Controls)
            {
                c.AllowDrop = true;
                c.DragEnter += rein; c.DragLeave += raus; c.DragDrop += ab;
            }
            ActiveControl = feld;
            ResumeLayout(false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dunkel = 1, farbe = Stil.Grund.R | Stil.Grund.G << 8 | Stil.Grund.B << 16;
                DwmSetWindowAttribute(Handle, 20, ref dunkel, 4);   // dunkle Titelleiste
                DwmSetWindowAttribute(Handle, 35, ref farbe, 4);    // Windows 11: gleiche Farbe wie das Fenster
            }
            catch (Exception) { }
        }

        void Waehlen()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Choose a ROM";
                d.Filter = "NGPC ROMs (*.ngc;*.ngp;*.npc;*.zip)|*.ngc;*.ngp;*.npc;*.zip|All files (*.*)|*.*";
                if (d.ShowDialog(this) == DialogResult.OK) Laden(d.FileName);
            }
        }

        void Melden(string text, Color farbe, bool mitOrdner)
        {
            status.ForeColor = farbe;
            status.Text = text;
            status.Width = mitOrdner ? Stil.P(296) : Stil.P(412);
            ordner.Visible = mitOrdner;
        }

        void Laden(string pfad)
        {
            aktuell = null;
            gespeichert = null;
            los.Enabled = false;
            spielstand.An = false;
            spielstand.Enabled = false;
            spielstand.Hinweis = HinweisLeer;
            Melden("", Stil.Leise, false);
            try
            {
                Cursor = Cursors.WaitCursor;
                Befund b = Werk.Erkennen(pfad);
                if (b.Spiel == null)
                {
                    feld.Setzen(AblageArt.Fehler, Path.GetFileName(pfad), "Click to choose another ROM");
                    Melden(b.Meldung, Stil.Schlecht, false);
                    return;
                }
                aktuell = b;
                Sprache l = b.Spiel.Sprachen[0];
                feld.Setzen(AblageArt.Treffer, b.Spiel.Name, Werk.Groesse(b.Roh.Length) + " original, " + Werk.Groesse(l.ZielGroesse) + " translated");
                if (b.HatSpielstand)
                {
                    spielstand.Enabled = true;
                    spielstand.An = true;
                    spielstand.Hinweis = "Save data found. Stored names may look wrong.";
                }
                else spielstand.Hinweis = "This ROM contains no save data.";
                los.Enabled = true;
            }
            catch (Exception ex)
            {
                feld.Setzen(AblageArt.Fehler, Path.GetFileName(pfad), "Click to choose another ROM");
                Melden("Could not read this file: " + ex.Message, Stil.Schlecht, false);
            }
            finally { Cursor = Cursors.Default; }
        }

        Sprache Gewaehlt()
        {
            string code = Codes[sprache.Index];
            return aktuell.Spiel.Sprachen.Find(delegate (Sprache x) { return x.Code == code; });
        }

        void Speichern()
        {
            if (aktuell == null) return;
            Sprache l = Gewaehlt();
            if (l == null)
            {
                bool englisch = Codes[sprache.Index] == "EN" && aktuell.Spiel.Sprachen.Find(delegate (Sprache x) { return x.Code == "EN"; }) == null;
                Melden(englisch ? "This game is already in English." : "This language is not available for this game.", Stil.Schlecht, false);
                return;
            }
            string endung = aktuell.Endung == ".zip" ? ".ngc" : aktuell.Endung;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = "Save translated ROM";
                d.InitialDirectory = Path.GetDirectoryName(Path.GetFullPath(aktuell.Pfad));
                d.FileName = Path.GetFileNameWithoutExtension(aktuell.Pfad) + " [" + l.Code + "]" + endung;
                d.Filter = "NGPC ROM (*" + endung + ")|*" + endung;
                d.OverwritePrompt = true;
                if (d.ShowDialog(this) == DialogResult.OK) Ausfuehren(d.FileName);
            }
        }

        void Ausfuehren(string zielPfad)
        {
            Sprache l = Gewaehlt();
            string knopf = los.Text;
            try
            {
                Cursor = Cursors.WaitCursor;
                los.Text = "Patching...";
                los.Update();
                byte[] ziel = Werk.Bauen(aktuell, l, spielstand.Enabled && spielstand.An);
                Werk.Schreiben(ziel, zielPfad, aktuell.Pfad);
                gespeichert = zielPfad;
                string mit = spielstand.Enabled ? (spielstand.An ? ", with save data" : ", without save data") : "";
                Melden("Saved: " + Path.GetFileName(zielPfad) + "\r\n" + Werk.Groesse(ziel.Length) + mit, Stil.Gut, true);
            }
            catch (Exception ex) { Melden("Not saved: " + ex.Message, Stil.Schlecht, false); }
            finally { los.Text = knopf; Cursor = Cursors.Default; }
        }

        void Zeigen()
        {
            if (gespeichert == null) return;
            try { Process.Start("explorer.exe", "/select,\"" + gespeichert + "\""); }
            catch (Exception ex) { Melden("Could not open the folder: " + ex.Message, Stil.Schlecht, false); }
        }
    }
}
