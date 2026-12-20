// Orakelkartoffel – stell eine Ja-Nein-Frage, die Kartoffel weiß die Antwort. Meistens.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Speech.Synthesis;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        UI.Init();
        string[] args = Environment.GetCommandLineArgs();
        int snap = Array.IndexOf(args, "--snapshot");
        if (snap > 0) { Oracle.Snapshot(args[snap + 1]); return; }
        Application.Run(new Oracle());
    }
}

class Oracle : Form
{
    static readonly string[] Answers =
    {
        "Ja.", "Nein.", "Auf keinen Fall.", "Absolut. Ohne Zweifel.", "Frag später nochmal, ich keime gerade.",
        "Die Sterne sagen ja. Die Kartoffel sagt vielleicht.", "Das willst du nicht wissen.", "Ich bin nur eine Kartoffel. Aber: ja.",
        "Nur wenn du vorher ein Glas Wasser trinkst.", "Hundertprozentig. Wahrscheinlich.", "Meine Quellen sagen nein.",
        "Frag lieber die Ente.", "Die Pommes in mir sagen ja.", "Heute nicht.", "Ja, aber erzähl's keinem.",
        "Das hängt davon ab, wie nett du fragst.", "Sieht gut aus. Sehr gut sogar.", "Ganz ehrlich? Nein.",
        "Ich hab nachgedacht, und die Antwort ist Kartoffelsalat.", "Darauf würde ich meine Schale verwetten: ja.",
        "Nein. Und frag nicht nochmal.", "Konzentrier dich und frag nochmal.", "Die Erde, in der ich lag, sagt ja.", "Eher nicht."
    };

    static readonly Random R = new Random();
    readonly TextBox input = new TextBox();
    readonly Btn ask = new Btn("Fragen"), sound = new Btn("Ton an");
    readonly Timer timer = new Timer { Interval = 16 };
    SpeechSynthesizer voice;
    string answer = "Stell mir eine Frage, die man mit Ja oder Nein beantworten kann.";
    int thinkTicks, talkTicks, blink;
    float t;
    bool soundOn = true;

    public Oracle()
    {
        Text = "Orakelkartoffel";
        Icon = UI.AppIcon();
        BackColor = UI.Bg;
        ClientSize = new Size(UI.P(560), UI.P(660));
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        KeyPreview = true;

        input.BorderStyle = BorderStyle.None;
        input.BackColor = UI.Card2;
        input.ForeColor = UI.Text;
        input.Font = UI.F(13, false);
        input.Location = new Point(UI.P(44), UI.P(552));
        input.Width = UI.P(330);
        input.MaxLength = 140;
        ask.Accent = Color.FromArgb(214, 150, 70);
        ask.Size = new Size(UI.P(140), UI.P(48));
        ask.Location = new Point(UI.P(396), UI.P(540));
        ask.Click += delegate { Ask(); };
        sound.Size = new Size(UI.P(90), UI.P(30));
        sound.Font = UI.F(9, true);
        sound.Location = new Point(UI.P(452), UI.P(14));
        sound.Click += delegate { soundOn = !soundOn; sound.Text = soundOn ? "Ton an" : "Ton aus"; if (!soundOn && voice != null) voice.SpeakAsyncCancelAll(); };
        Controls.AddRange(new Control[] { input, ask, sound });
        timer.Tick += delegate { Step(); };
        timer.Start();
        input.TextChanged += delegate { Invalidate(); };
        input.GotFocus += delegate { Invalidate(); };
        input.LostFocus += delegate { Invalidate(); };
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UI.Dark(this); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); input.Focus(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        if (e.KeyCode == Keys.Enter) { Ask(); e.SuppressKeyPress = true; }
        base.OnKeyDown(e);
    }

    void Ask()
    {
        if (thinkTicks > 0) return;
        string q = input.Text.Trim();
        string lower = q.ToLowerInvariant();
        if (q.Length == 0) { Reply("Du musst mir schon was fragen."); return; }
        if (!q.EndsWith("?")) { Reply("Das war keine Frage. Ich bin verwirrt. Mit Fragezeichen bitte."); return; }
        answer = null;
        thinkTicks = 100;
        string special = null;
        if (lower.Contains("schlafen") || lower.Contains("pennen") || lower.Contains("müde")) special = "Ja. Geh jetzt schlafen. Sofort.";
        else if (lower.Contains("pizza")) special = "Pizza ist immer die richtige Antwort.";
        else if (lower.Contains("kartoffel")) special = "Über Kartoffeln rede ich nicht. Berufsgeheimnis.";
        else if (lower.Contains("mag mich") || lower.Contains("liebt mich") || lower.Contains("crush")) special = "Wer dich nicht mag, hat keine Ahnung.";
        else if (lower.Contains("hausaufgaben") || lower.Contains("lernen")) special = "Ja. Leider ja. Tut mir leid.";
        Tag = special ?? Answers[R.Next(Answers.Length)];
        Invalidate();
    }

    void Reply(string s)
    {
        answer = s;
        talkTicks = 40 + s.Length * 4;
        Invalidate();
        if (!soundOn || UI.Test) return;
        try
        {
            if (voice == null)
            {
                voice = new SpeechSynthesizer();
                InstalledVoice de = voice.GetInstalledVoices().FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "de");
                if (de != null) voice.SelectVoice(de.VoiceInfo.Name);
                voice.Rate = -1;
            }
            voice.SpeakAsyncCancelAll();
            voice.SpeakAsync(s);
        }
        catch { }
    }

    void Step()
    {
        t += 0.016f;
        if (blink > 0) blink--; else if (R.Next(160) == 0) blink = 6;
        if (thinkTicks > 0 && --thinkTicks == 0) Reply((string)Tag);
        bool speaking = false;
        try { speaking = voice != null && voice.State == SynthesizerState.Speaking; } catch { }
        if (talkTicks > 0 && !speaking) talkTicks--;
        if (speaking && talkTicks < 2) talkTicks = 2;
        Invalidate(new Rectangle(0, UI.P(40), ClientSize.Width, UI.P(480)));
    }

    public static void Snapshot(string path)
    {
        int s = UI.P(360);
        using (Bitmap b = new Bitmap(s, s))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                UI.Hq(g);
                DrawPotato(g, new PointF(s / 2f, s / 2f + UI.P(10)), UI.P(150), 0, new PointF(0.3f, 0.4f), false, true, false);
            }
            b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    static void DrawPotato(Graphics g, PointF c, float rad, float wobble, PointF look, bool closed, bool smile, bool mouthOpen)
    {
        float u = rad / 150f;
        GraphicsState st = g.Save();
        g.TranslateTransform(c.X, c.Y);
        g.RotateTransform(wobble);

        using (SolidBrush shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            g.FillEllipse(shadow, -rad * 0.8f, rad * 0.78f, rad * 1.6f, rad * 0.22f);

        PointF[] pts = new PointF[36];
        for (int i = 0; i < pts.Length; i++)
        {
            double a = i * Math.PI * 2 / pts.Length;
            double r = rad * (1 + 0.05 * Math.Sin(3 * a + 1) + 0.04 * Math.Sin(5 * a + 2) + 0.03 * Math.Sin(2 * a));
            pts[i] = new PointF((float)(Math.Cos(a) * r * 1.02), (float)(Math.Sin(a) * r * 0.86));
        }
        using (GraphicsPath body = new GraphicsPath())
        {
            body.AddClosedCurve(pts, 0.5f);
            using (PathGradientBrush pg = new PathGradientBrush(body))
            {
                pg.CenterPoint = new PointF(-rad * 0.3f, -rad * 0.35f);
                pg.CenterColor = Color.FromArgb(236, 196, 128);
                pg.SurroundColors = new[] { Color.FromArgb(168, 112, 52) };
                g.FillPath(pg, body);
            }
            using (Pen edge = new Pen(Color.FromArgb(120, 80, 38), 2.5f * u)) g.DrawPath(edge, body);
        }
        // Augen der Kartoffel (die echten Keimstellen)
        using (SolidBrush spot = new SolidBrush(Color.FromArgb(140, 120, 74, 30)))
        {
            g.FillEllipse(spot, -rad * 0.75f, rad * 0.05f, 9 * u, 6 * u);
            g.FillEllipse(spot, rad * 0.62f, -rad * 0.28f, 8 * u, 6 * u);
            g.FillEllipse(spot, rad * 0.35f, rad * 0.5f, 10 * u, 7 * u);
            g.FillEllipse(spot, -rad * 0.4f, -rad * 0.6f, 7 * u, 5 * u);
            g.FillEllipse(spot, -rad * 0.1f, rad * 0.6f, 6 * u, 4 * u);
        }
        // Keim mit Blatt
        using (Pen stem = new Pen(Color.FromArgb(96, 150, 60), 5 * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawBezier(stem, 0, -rad * 0.84f, 2 * u, -rad * 0.98f, 10 * u, -rad * 1.05f, 18 * u, -rad * 1.1f);
        using (GraphicsPath leaf = new GraphicsPath())
        {
            leaf.AddBezier(18 * u, -rad * 1.1f, 30 * u, -rad * 1.28f, 58 * u, -rad * 1.2f, 62 * u, -rad * 1.12f);
            leaf.AddBezier(62 * u, -rad * 1.12f, 50 * u, -rad * 1.0f, 28 * u, -rad * 1.0f, 18 * u, -rad * 1.1f);
            using (SolidBrush lb = new SolidBrush(Color.FromArgb(120, 190, 80))) g.FillPath(lb, leaf);
        }
        // Kulleraugen
        for (int i = -1; i <= 1; i += 2)
        {
            float ex = i * 42 * u - 4 * u, ey = -32 * u, er = 30 * u;
            g.FillEllipse(Brushes.White, ex - er, ey - er, er * 2, er * 2);
            using (Pen ep = new Pen(Color.FromArgb(60, 40, 20), 2.5f * u)) g.DrawEllipse(ep, ex - er, ey - er, er * 2, er * 2);
            if (closed)
            {
                using (Pen lid = new Pen(Color.FromArgb(60, 40, 20), 4 * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(lid, ex - er * 0.7f, ey, ex + er * 0.7f, ey);
            }
            else
            {
                float pr = 13 * u, px = ex + look.X * (er - pr - 3 * u), py = ey + look.Y * (er - pr - 3 * u);
                g.FillEllipse(Brushes.Black, px - pr, py - pr, pr * 2, pr * 2);
                g.FillEllipse(Brushes.White, px - pr * 0.45f, py - pr * 0.6f, pr * 0.55f, pr * 0.55f);
            }
        }
        // Bäckchen
        using (SolidBrush cheek = new SolidBrush(Color.FromArgb(70, 255, 110, 110)))
        {
            g.FillEllipse(cheek, -92 * u, 8 * u, 26 * u, 15 * u);
            g.FillEllipse(cheek, 62 * u, 8 * u, 26 * u, 15 * u);
        }
        // Mund
        if (mouthOpen)
        {
            using (SolidBrush m = new SolidBrush(Color.FromArgb(90, 30, 20))) g.FillEllipse(m, -18 * u, 24 * u, 36 * u, 30 * u);
            using (SolidBrush tongue = new SolidBrush(Color.FromArgb(230, 100, 110))) g.FillEllipse(tongue, -11 * u, 40 * u, 22 * u, 12 * u);
        }
        else using (Pen m = new Pen(Color.FromArgb(90, 50, 25), 4.5f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            if (smile) g.DrawArc(m, -26 * u, 10 * u, 52 * u, 34 * u, 20, 140);
            else g.DrawLine(m, -14 * u, 36 * u, 14 * u, 32 * u);
        }
        g.Restore(st);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; UI.Hq(g);
        float u = UI.S;
        int w = ClientSize.Width;
        using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(46, 34, 22), UI.Bg, 90f)) g.FillRectangle(bg, ClientRectangle);
        // Lichtkegel
        using (GraphicsPath glow = new GraphicsPath())
        {
            glow.AddEllipse(w / 2f - 230 * u, 120 * u, 460 * u, 360 * u);
            using (PathGradientBrush pg = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(60, 255, 210, 130), SurroundColors = new[] { Color.FromArgb(0, 255, 210, 130) } })
                g.FillPath(pg, glow);
        }
        using (Font f = UI.F(18, true)) using (SolidBrush b = new SolidBrush(UI.Text)) g.DrawString("Orakelkartoffel", f, b, 20 * u, 16 * u);

        bool thinking = thinkTicks > 0;
        float wob = thinking ? (float)Math.Sin(t * 14) * 6 : (float)Math.Sin(t * 1.6) * 1.5f;
        Point mp = PointToClient(Cursor.Position);
        PointF center = new PointF(w / 2f, 345 * u);
        PointF look;
        if (thinking) look = new PointF((float)Math.Sin(t * 5) * 0.8f, -0.75f);
        else
        {
            float dx = mp.X - center.X, dy = mp.Y - (center.Y - 32 * u), len = (float)Math.Sqrt(dx * dx + dy * dy);
            float k = Math.Min(1f, len / (200 * u));
            look = len < 1 ? PointF.Empty : new PointF(dx / len * k, dy / len * k);
        }
        bool mouth = talkTicks > 0 && (int)(t * 9) % 2 == 0;
        DrawPotato(g, center, 150 * u, wob, look, blink > 0 && !thinking, answer != null, mouth);

        // Sprechblase
        string bubble = thinking ? "Hmm" + new string('.', 1 + (int)(t * 3) % 3) : answer;
        if (bubble != null)
        {
            using (Font f = UI.F(thinking ? 15 : 13, true))
            {
                SizeF sz = g.MeasureString(bubble, f, (int)(w - 120 * u));
                RectangleF r = new RectangleF(w / 2f - sz.Width / 2 - 18 * u, 64 * u, sz.Width + 36 * u, sz.Height + 22 * u);
                using (GraphicsPath p = UI.Round(r, 18 * u))
                {
                    p.AddPolygon(new[] { new PointF(w / 2f - 12 * u, r.Bottom - 1), new PointF(w / 2f + 12 * u, r.Bottom - 1), new PointF(w / 2f + 4 * u, r.Bottom + 16 * u) });
                    g.FillPath(Brushes.White, p);
                }
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(50, 34, 20)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(bubble, f, tb, new RectangleF(r.X + 18 * u, r.Y + 11 * u, sz.Width + 2, sz.Height + 2), sf);
            }
        }

        // Eingabefeld
        RectangleF box = new RectangleF(28 * u, 540 * u, 356 * u, 48 * u);
        using (GraphicsPath p = UI.Round(box, 14 * u)) using (SolidBrush b = new SolidBrush(UI.Card2)) g.FillPath(b, p);
        if (input.Text.Length == 0 && !input.Focused)
            using (Font f = UI.F(13, false)) using (SolidBrush b = new SolidBrush(UI.Dim)) g.DrawString("Deine Frage ...", f, b, 42 * u, 550 * u);
        using (Font f = UI.F(9, false))
            UI.Centered(g, "Enter zum Fragen.  Esc beendet.  Alle Antworten ohne Gewähr.", f, Color.FromArgb(120, 110, 100), new RectangleF(0, 610 * u, w, 30 * u));
    }
}
