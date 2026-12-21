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
using System.Windows.Forms;
using Microsoft.Win32;

static class UI
{
    public static float S = 1f;
    public static int Px(int v) { return (int)Math.Round(v * S); }
}

static class Native
{
    [DllImport("kernel32.dll")]
    public static extern uint SetThreadExecutionState(uint flags);
    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
}

// ======================= THEMES =======================
class ThemeDef
{
    public string Name;
    public bool Dark;
    public Color Bg, Accent;
    public ThemeDef(string name, bool dark, int br, int bg, int bb, int ar, int ag, int ab)
    {
        Name = name; Dark = dark;
        Bg = Color.FromArgb(br, bg, bb);
        Accent = Color.FromArgb(ar, ag, ab);
    }
}

static class Theme
{
    public static ThemeDef[] All = new ThemeDef[] {
        new ThemeDef("Dark Teal",  true,   30, 30, 32,   23,150,143),
        new ThemeDef("Midnight",   true,   18, 22, 36,   70,130,255),
        new ThemeDef("Violet",     true,   28, 24, 40,  150,100,230),
        new ThemeDef("Forest",     true,   22, 30, 26,   60,170,100),
        new ThemeDef("Sunset",     true,   36, 26, 24,  240,130, 50),
        new ThemeDef("Rose",       true,   36, 24, 30,  230, 90,140),
        new ThemeDef("Nord",       true,   46, 52, 64,  136,192,208),
        new ThemeDef("Graphite",   true,   24, 24, 24,  205,205,210),
        new ThemeDef("Light Teal", false, 243,243,245,   15,135,138),
        new ThemeDef("Paper",      false, 250,246,238,  200,110, 40)
    };

    public static bool Dark = true;
    public static Color? Override = null;
    public static Color Bg, Text, Muted, Btn, BtnHover, BtnDown, Border, Accent, AccentHover, AccentText, Good, Track, Switch;

    public static Color Mix(Color a, Color b, double t)
    {
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    public static double Lum(Color c) { return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0; }

    public static Color InkOn(Color fill) { return Lum(fill) > 0.58 ? Color.FromArgb(24, 24, 26) : Color.White; }

    public static Color[] Capture()
    {
        return new Color[] { Bg, Text, Muted, Btn, BtnHover, BtnDown, Border, Accent, AccentHover, AccentText, Good, Track, Switch };
    }

    public static void Restore(Color[] c)
    {
        Bg = c[0]; Text = c[1]; Muted = c[2]; Btn = c[3]; BtnHover = c[4]; BtnDown = c[5]; Border = c[6];
        Accent = c[7]; AccentHover = c[8]; AccentText = c[9]; Good = c[10]; Track = c[11]; Switch = c[12];
    }

    public static Color[] Lerp(Color[] a, Color[] b, double t)
    {
        Color[] r = new Color[a.Length];
        for (int i = 0; i < a.Length; i++) r[i] = Mix(a[i], b[i], t);
        return r;
    }

    public static void Set(ThemeDef d, Color? accentOverride)
    {
        Override = accentOverride;
        Dark = d.Dark;
        Bg = d.Bg;
        Accent = accentOverride.HasValue ? accentOverride.Value : d.Accent;
        Color white = Color.White, black = Color.Black;
        if (Dark)
        {
            Text = Color.FromArgb(235, 235, 238);
            Btn = Mix(Bg, white, 0.07);
            BtnHover = Mix(Bg, white, 0.14);
            BtnDown = Mix(Bg, white, 0.22);
            Border = Mix(Bg, white, 0.20);
            Track = Mix(Bg, white, 0.10);
            Good = Color.FromArgb(76, 195, 138);
        }
        else
        {
            Text = Color.FromArgb(28, 28, 30);
            Btn = Mix(Bg, white, 0.70);
            BtnHover = Mix(Bg, black, 0.06);
            BtnDown = Mix(Bg, black, 0.12);
            Border = Mix(Bg, black, 0.14);
            Track = Mix(Bg, black, 0.08);
            Good = Color.FromArgb(16, 124, 16);
        }
        Muted = Mix(Text, Bg, 0.55);
        Switch = Mix(Btn, Text, 0.30);
        AccentHover = Mix(Accent, white, 0.18);
        AccentText = InkOn(Accent);
    }
}

static class Gfx
{
    public static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
        if (d <= 0.5f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void Begin(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Bg);
    }

    public static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

    public static bool TryHex(string s, out Color c)
    {
        c = Color.Empty;
        int v;
        if (s != null && s.Length == 6 && int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v))
        {
            c = Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255);
            return true;
        }
        return false;
    }
}

// ======================= ANIMATION ENGINE =======================
interface IAnimated { bool Step(float dt); }   // return true to keep running

static class Anim
{
    static Timer timer;
    static List<IAnimated> items = new List<IAnimated>();
    static Stopwatch sw = new Stopwatch();
    static double lastT;

    public static void Add(IAnimated a)
    {
        if (!items.Contains(a)) items.Add(a);
        if (timer == null)
        {
            timer = new Timer();
            timer.Interval = 15;
            timer.Tick += delegate { Tick(); };
        }
        if (!timer.Enabled) { sw.Reset(); sw.Start(); lastT = 0; timer.Start(); }
    }

    static void Tick()
    {
        double now = sw.Elapsed.TotalSeconds;
        float dt = (float)Math.Min(0.05, now - lastT);
        lastT = now;
        IAnimated[] arr = items.ToArray();
        for (int i = 0; i < arr.Length; i++)
            if (!arr[i].Step(dt)) items.Remove(arr[i]);
        if (items.Count == 0) timer.Stop();
    }

    public static float Ease(float x)   // ease-out cubic
    {
        x = Math.Max(0f, Math.Min(1f, x));
        float u = 1f - x;
        return 1f - u * u * u;
    }

    public static float Smooth(float x)  // smoothstep
    {
        x = Math.Max(0f, Math.Min(1f, x));
        return x * x * (3f - 2f * x);
    }

    // Move v toward target by step; returns true while still moving.
    public static bool Approach(ref float v, float target, float step)
    {
        if (v < target) v = Math.Min(target, v + step);
        else if (v > target) v = Math.Max(target, v - step);
        return v != target;
    }
}

class Tween : IAnimated
{
    float dur, t;
    Action<float> apply;
    Action done;
    public bool Cancelled;

    public Tween(float seconds, Action<float> apply, Action done)
    {
        dur = Math.Max(0.01f, seconds);
        this.apply = apply;
        this.done = done;
        Anim.Add(this);
    }

    public bool Step(float dt)
    {
        if (Cancelled) return false;
        t += dt / dur;
        if (t >= 1f)
        {
            apply(1f);
            if (done != null) done();
            return false;
        }
        apply(Anim.Ease(t));
        return true;
    }
}

class Ripple { public PointF C; public float T; }

// ======================= CUSTOM CONTROLS =======================
class RoundButton : Button, IAnimated
{
    public bool Accent;
    public Color? Tint;
    public bool LeftAlign;
    public int Radius = 9;
    bool hover, down;
    float hv, dn, en = 1f;
    List<Ripple> ripples = new List<Ripple>();

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
    }

    public bool Step(float dt)
    {
        if (IsDisposed || !IsHandleCreated) return false;
        bool run = false;
        run |= Anim.Approach(ref hv, hover ? 1f : 0f, dt / 0.12f);
        run |= Anim.Approach(ref dn, down ? 1f : 0f, dt / 0.08f);
        run |= Anim.Approach(ref en, Enabled ? 1f : 0f, dt / 0.2f);
        for (int i = ripples.Count - 1; i >= 0; i--)
        {
            ripples[i].T += dt / 0.55f;
            if (ripples[i].T >= 1f) ripples.RemoveAt(i);
        }
        Invalidate();
        return run || ripples.Count > 0;
    }

    protected override void OnHandleCreated(EventArgs e) { en = Enabled ? 1f : 0f; base.OnHandleCreated(e); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Anim.Add(this); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Anim.Add(this); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        down = true;
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Ripple r = new Ripple();
            r.C = new PointF(e.X, e.Y);
            ripples.Add(r);
        }
        Anim.Add(this);
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Anim.Add(this); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e)
    {
        if (IsHandleCreated) Anim.Add(this); else en = Enabled ? 1f : 0f;
        Invalidate();
        base.OnEnabledChanged(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Gfx.Begin(g);
        Color baseF, hoverF, downF, edge, ink;
        if (Tint.HasValue)
        {
            Color t = Tint.Value;
            baseF = t;
            hoverF = Theme.Mix(t, Color.White, 0.15);
            downF = Theme.Mix(t, Color.Black, 0.2);
            edge = Theme.Mix(t, Color.Black, 0.25);
            ink = Theme.InkOn(t);
        }
        else if (Accent)
        {
            baseF = Theme.Accent;
            hoverF = Theme.AccentHover;
            downF = Theme.Mix(Theme.Accent, Color.Black, 0.12);
            edge = Theme.Accent;
            ink = Theme.AccentText;
        }
        else
        {
            baseF = Theme.Btn;
            hoverF = Theme.BtnHover;
            downF = Theme.BtnDown;
            edge = Theme.Border;
            ink = Theme.Text;
        }
        float h = Anim.Smooth(hv), d = Anim.Smooth(dn), n = Anim.Smooth(en);
        Color fill = Theme.Mix(Theme.Mix(baseF, hoverF, h), downF, d);
        if (Accent && !Tint.HasValue) edge = fill;
        fill = Theme.Mix(Theme.Btn, fill, n);
        edge = Theme.Mix(Theme.Border, edge, n);
        ink = Theme.Mix(Theme.Muted, ink, n);
        if (Enabled && Focused && ShowFocusCues) edge = Theme.AccentHover;

        float rad = Radius * g.DpiX / 96f;
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (GraphicsPath p = Gfx.RoundRect(r, rad))
        {
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
            if (ripples.Count > 0)
            {
                GraphicsState gs = g.Save();
                g.SetClip(p, CombineMode.Replace);
                float maxR = (float)Math.Sqrt((double)Width * Width + (double)Height * Height);
                foreach (Ripple rp in ripples)
                {
                    float rr = maxR * Anim.Ease(rp.T);
                    int alpha = (int)(70 * (1f - rp.T));
                    using (SolidBrush rb = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), ink)))
                        g.FillEllipse(rb, rp.C.X - rr, rp.C.Y - rr, rr * 2f, rr * 2f);
                }
                g.Restore(gs);
            }
            using (Pen pen = new Pen(edge, 1f)) g.DrawPath(pen, p);
        }
        TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        f |= LeftAlign ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        Rectangle tr = new Rectangle(Padding.Left, 0, Math.Max(1, Width - Padding.Horizontal), Height);
        TextRenderer.DrawText(g, Text, Font, tr, ink, f);
    }
}

// A bar with text on the left and an animated on/off switch on the right.
class RoundToggle : CheckBox, IAnimated
{
    bool hover;
    float hv, pos;

    public RoundToggle()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
    }

    public bool Step(float dt)
    {
        if (IsDisposed || !IsHandleCreated) return false;
        bool run = false;
        run |= Anim.Approach(ref hv, hover ? 1f : 0f, dt / 0.12f);
        run |= Anim.Approach(ref pos, Checked ? 1f : 0f, dt / 0.22f);
        Invalidate();
        return run;
    }

    protected override void OnHandleCreated(EventArgs e) { pos = Checked ? 1f : 0f; base.OnHandleCreated(e); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Anim.Add(this); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Anim.Add(this); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e)
    {
        if (IsHandleCreated) Anim.Add(this); else pos = Checked ? 1f : 0f;
        Invalidate();
        base.OnCheckedChanged(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Gfx.Begin(g);
        float s = g.DpiX / 96f;
        float ps = Anim.Ease(pos);
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color edge = (Focused && ShowFocusCues) ? Theme.AccentHover : Theme.Border;
        using (GraphicsPath p = Gfx.RoundRect(r, 9 * s))
        using (SolidBrush b = new SolidBrush(Theme.Mix(Theme.Btn, Theme.BtnHover, Anim.Smooth(hv))))
        using (Pen pen = new Pen(edge, 1f))
        {
            g.FillPath(b, p);
            g.DrawPath(pen, p);
        }
        float sw = 44 * s, sh = 22 * s;
        RectangleF track = new RectangleF(Width - sw - 12 * s, (Height - sh) / 2f, sw, sh);
        using (GraphicsPath tp = Gfx.RoundRect(track, sh / 2f))
        using (SolidBrush tb = new SolidBrush(Theme.Mix(Theme.Switch, Theme.Accent, ps)))
            g.FillPath(tb, tp);
        float kd = sh - 6 * s;
        float x0 = track.X + 3 * s, x1 = track.Right - kd - 3 * s;
        float kx = x0 + (x1 - x0) * ps;
        using (SolidBrush kb = new SolidBrush(Theme.Mix(Color.White, Theme.AccentText, ps)))
            g.FillEllipse(kb, kx, track.Y + 3 * s, kd, kd);
        Rectangle tr = new Rectangle((int)(12 * s), 0, (int)(Width - sw - 30 * s), Height);
        TextRenderer.DrawText(g, Text, Font, tr, Theme.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

// Progress bar that fills in when a session starts and drains smoothly.
class BarControl : Control, IAnimated
{
    public Func<double> Live;      // when set, polled every frame while the window is visible
    double target = 1.0, shown = 0.0;

    public BarControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void Reset() { shown = 0.0; Wake(); }
    public void SetTarget(double t) { target = t; Wake(); }
    public void Wake() { Anim.Add(this); }

    public bool Step(float dt)
    {
        if (IsDisposed || !IsHandleCreated || !Visible) return false;
        if (Live != null) target = Live();
        shown += (target - shown) * (1.0 - Math.Exp(-dt * 9.0));
        if (Math.Abs(target - shown) < 0.0005) shown = target;
        Invalidate();
        return Live != null || shown != target;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Gfx.Begin(g);
        RectangleF full = new RectangleF(0, 0, Width, Height);
        using (GraphicsPath tp = Gfx.RoundRect(full, Height / 2f))
        using (SolidBrush tb = new SolidBrush(Theme.Track))
            g.FillPath(tb, tp);
        double ratio = Math.Max(0.0, Math.Min(1.0, shown));
        if (ratio > 0.002)
        {
            float w = Math.Max(Height, (float)(Width * ratio));
            using (GraphicsPath fp = Gfx.RoundRect(new RectangleF(0, 0, w, Height), Height / 2f))
            using (SolidBrush fb = new SolidBrush(Theme.Accent))
                g.FillPath(fb, fp);
        }
    }
}

class RoundPanel : Panel
{
    public RoundPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Gfx.Begin(g);
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (GraphicsPath p = Gfx.RoundRect(r, 9 * g.DpiX / 96f))
        using (SolidBrush b = new SolidBrush(Theme.Btn))
        using (Pen pen = new Pen(Theme.Border, 1f))
        {
            g.FillPath(b, p);
            g.DrawPath(pen, p);
        }
    }
}

class Swatch : Control, IAnimated
{
    public int Index;        // theme index, or -1 for "custom accent"
    bool selTarget;
    bool hover;
    float hv, sel;

    public bool Selected
    {
        get { return selTarget; }
        set
        {
            selTarget = value;
            if (IsHandleCreated) Anim.Add(this); else sel = value ? 1f : 0f;
            Invalidate();
        }
    }

    public Swatch(int index)
    {
        Index = index;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(UI.Px(32), UI.Px(32));
        Margin = new Padding(UI.Px(3));
    }

    public bool Step(float dt)
    {
        if (IsDisposed || !IsHandleCreated) return false;
        bool run = false;
        run |= Anim.Approach(ref hv, hover ? 1f : 0f, dt / 0.12f);
        run |= Anim.Approach(ref sel, selTarget ? 1f : 0f, dt / 0.22f);
        Invalidate();
        return run;
    }

    protected override void OnHandleCreated(EventArgs e) { sel = selTarget ? 1f : 0f; base.OnHandleCreated(e); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Anim.Add(this); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Anim.Add(this); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Gfx.Begin(g);
        float s = g.DpiX / 96f;
        float m = 3 * s;
        float grow = 2.0f * s * Anim.Smooth(hv);
        RectangleF o = new RectangleF(m - grow, m - grow, Width - 2 * m + 2 * grow, Height - 2 * m + 2 * grow);
        Color baseCol, dot;
        if (Index >= 0) { baseCol = Theme.All[Index].Bg; dot = Theme.All[Index].Accent; }
        else { baseCol = Theme.Btn; dot = Theme.Override.HasValue ? Theme.Override.Value : Theme.Border; }
        using (SolidBrush b = new SolidBrush(baseCol)) g.FillEllipse(b, o);
        using (Pen p = new Pen(Theme.Border, 1f)) g.DrawEllipse(p, o);
        float d = o.Width * 0.5f;
        RectangleF inner = new RectangleF(o.X + (o.Width - d) / 2f, o.Y + (o.Height - d) / 2f, d, d);
        using (SolidBrush b = new SolidBrush(dot)) g.FillEllipse(b, inner);
        if (Index < 0)
        {
            using (Pen pp = new Pen(Theme.InkOn(dot), 1.6f * s))
            {
                float cx = inner.X + inner.Width / 2f, cy = inner.Y + inner.Height / 2f, k = inner.Width * 0.28f;
                g.DrawLine(pp, cx - k, cy, cx + k, cy);
                g.DrawLine(pp, cx, cy - k, cx, cy + k);
            }
        }
        float se = Anim.Ease(sel);
        if (se > 0.01f)
        {
            RectangleF ring = new RectangleF(1 * s, 1 * s, Width - 2.5f * s, Height - 2.5f * s);
            float shrink = (1f - se) * 5f * s;
            ring.Inflate(-shrink, -shrink);
            using (Pen rp = new Pen(Color.FromArgb((int)(255 * se), Theme.Text), 2f * s)) g.DrawEllipse(rp, ring);
        }
    }
}

// Tab switcher with a sliding pill.
class TabBar : Control
{
    public event Action<int> TabChanged;
    public int Current;
    string[] names;
    float pos;

    public float Pos { get { return pos; } set { pos = value; Invalidate(); } }

    public TabBar(string[] names)
    {
        this.names = names;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = true;
    }

    void Fire(int i) { if (TabChanged != null) TabChanged(i); }

    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) Fire(Math.Max(0, Current - 1));
        else if (e.KeyCode == Keys.Right) Fire(Math.Min(names.Length - 1, Current + 1));
        base.OnKeyDown(e);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        int i = (int)(e.X * names.Length / (float)Math.Max(1, Width));
        Fire(Math.Max(0, Math.Min(names.Length - 1, i)));
        base.OnMouseDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Gfx.Begin(g);
        float s = g.DpiX / 96f;
        int n = names.Length;
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color edge = (Focused && ShowFocusCues) ? Theme.AccentHover : Theme.Border;
        using (GraphicsPath p = Gfx.RoundRect(r, 12 * s))
        using (SolidBrush b = new SolidBrush(Theme.Btn))
        using (Pen pen = new Pen(edge, 1f))
        {
            g.FillPath(b, p);
            g.DrawPath(pen, p);
        }
        float pad = 4 * s;
        float segW = (Width - 2 * pad) / n;
        RectangleF pill = new RectangleF(pad + pos * segW, pad, segW, Height - 2 * pad);
        using (GraphicsPath pp = Gfx.RoundRect(pill, 9 * s))
        using (SolidBrush pb = new SolidBrush(Theme.Accent))
            g.FillPath(pb, pp);
        using (Font bf = new Font(Font, FontStyle.Bold))
        {
            Color idle = Theme.Mix(Theme.Muted, Theme.Text, 0.6);
            for (int i = 0; i < n; i++)
            {
                RectangleF seg = new RectangleF(pad + i * segW, pad, segW, Height - 2 * pad);
                float t = 1f - Math.Min(1f, Math.Abs(pos - i));
                Color c = Theme.Mix(idle, Theme.AccentText, Anim.Smooth(t));
                TextRenderer.DrawText(g, names[i], bf, Rectangle.Round(seg), c,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }
}

class Pages : Panel
{
    public Pages() { DoubleBuffered = true; }
}

// Number box with - and + buttons.
class Stepper : FlowLayoutPanel
{
    public RoundButton Minus, Plus;
    public TextBox Box;
    RoundPanel host;
    int min, max, val, step;
    bool pad2;

    public int Value
    {
        get { return val; }
        set { val = Math.Max(min, Math.Min(max, value)); Box.Text = val.ToString(pad2 ? "00" : "0"); }
    }

    void CenterBox()
    {
        if (Box == null || host == null) return;
        Box.Width = Math.Max(10, host.Width - UI.Px(14));
        Box.Left = UI.Px(7);
        Box.Top = Math.Max(0, (host.Height - Box.Height) / 2);
    }

    public Stepper(int min, int max, int value) : this(min, max, value, false, 1) { }

    public Stepper(int min, int max, int value, bool pad2, int step)
    {
        this.min = min; this.max = max; this.pad2 = pad2; this.step = Math.Max(1, step);
        AutoSize = true;
        WrapContents = false;
        Margin = new Padding(UI.Px(0));

        Minus = new RoundButton(); Minus.Text = "-";
        Plus = new RoundButton(); Plus.Text = "+";
        host = new RoundPanel();
        host.Size = new Size(UI.Px(58), UI.Px(38));
        host.Margin = new Padding(UI.Px(3), UI.Px(3), UI.Px(3), UI.Px(3));
        Box = new TextBox();
        Box.BorderStyle = BorderStyle.None;
        Box.TextAlign = HorizontalAlignment.Center;
        Box.MaxLength = 2;
        host.Controls.Add(Box);
        host.Resize += delegate { CenterBox(); };
        Box.SizeChanged += delegate { CenterBox(); };

        Minus.Click += delegate { Value = val - this.step; };
        Plus.Click += delegate { Value = val + this.step; };
        Box.TextChanged += delegate
        {
            int v;
            if (int.TryParse(Box.Text, out v)) val = Math.Max(min, Math.Min(max, v));
        };
        Box.Leave += delegate { Value = val; };
        Box.KeyDown += delegate (object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up) { Value = val + this.step; e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { Value = val - this.step; e.Handled = true; }
        };

        Controls.Add(Minus);
        Controls.Add(host);
        Controls.Add(Plus);
        Value = value;
        CenterBox();
    }
}

class ThemeColors : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground { get { return Theme.Bg; } }
    public override Color MenuBorder { get { return Theme.Border; } }
    public override Color MenuItemBorder { get { return Theme.Border; } }
    public override Color MenuItemSelected { get { return Theme.BtnHover; } }
    public override Color MenuItemSelectedGradientBegin { get { return Theme.BtnHover; } }
    public override Color MenuItemSelectedGradientEnd { get { return Theme.BtnHover; } }
    public override Color MenuItemPressedGradientBegin { get { return Theme.BtnDown; } }
    public override Color MenuItemPressedGradientEnd { get { return Theme.BtnDown; } }
    public override Color ImageMarginGradientBegin { get { return Theme.Bg; } }
    public override Color ImageMarginGradientMiddle { get { return Theme.Bg; } }
    public override Color ImageMarginGradientEnd { get { return Theme.Bg; } }
    public override Color SeparatorDark { get { return Theme.Border; } }
    public override Color SeparatorLight { get { return Theme.Border; } }
}

class Preset
{
    public int Minutes;
    public Color? Tint;
    public Preset(int m, Color? t) { Minutes = m; Tint = t; }
}

class Rule
{
    public bool On = true;
    public int Days;       // bit i = DayOfWeek i (Sunday = 0)
    public int StartMin;   // minutes after midnight
    public int Dur;        // minutes
    public string Fired;   // key of the window occurrence already handled (not saved)
}

// ======================= MAIN WINDOW =======================
class MainForm : Form
{
    const uint ES_CONTINUOUS = 0x80000000;
    const uint ES_SYSTEM_REQUIRED = 0x00000001;
    const uint ES_DISPLAY_REQUIRED = 0x00000002;
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static int CW { get { return UI.Px(440); } }
    const int WM_HOTKEY = 0x0312;
    const int HOTKEY_ID = 1;

    bool active = false;
    DateTime? endTime = null;
    DateTime startTime = DateTime.Now;
    int? lastMinutes = null;
    bool reallyExit = false;
    bool startHidden = false;

    // settings
    static List<Preset> DefaultPresets()
    {
        return new List<Preset> { new Preset(30, null), new Preset(60, null), new Preset(120, null), new Preset(240, null), new Preset(480, null) };
    }
    List<Preset> presets = DefaultPresets();
    List<Rule> rules = new List<Rule>();
    const string AppVersion = "1.0";
    int themeIndex = 0;
    Color? accentOverride = null;
    float fontSize = 11.5F;
    bool screenOffSetting = false;
    uint hkMods = 3, hkVk = 0x4B;   // Ctrl+Alt+K
    bool hkCapturing = false, hkOk = true;

    // animation state
    float statusT = 0f, statusTarget = 0f;
    Tween statusTween, themeTween, tabTween;
    int tabIndex = 0;
    float slide = 0f;

    Label status, countdown;
    BarControl bar;
    FlowLayoutPanel presetPanel, swatchRow, pageTimer, pageSchedule, pageSettings, pageAbout, rulesPanel;
    List<FlowLayoutPanel> pageList = new List<FlowLayoutPanel>();
    Label lblNext, lblAboutHotkey;
    RoundButton[] chips;
    int[] chipBits = new int[] { 1, 2, 3, 4, 5, 6, 0 };
    Stepper stStartH, stStartM, stLenH, stLenM;
    Timer schedTimer;
    Pages pages;
    TabBar tabBar;
    Stepper stepH, stepM;
    RoundToggle chkScreen, chkStartup;
    RoundButton btnStop, btnExtend, btnHotkey;
    List<Swatch> swatches = new List<Swatch>();
    NotifyIcon ni;
    ContextMenuStrip menu;
    Timer timer;
    ToolTip tip = new ToolTip();
    Icon iconOn, iconOff;
    string settingsPath;

    public MainForm(string[] args)
    {
        settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KeepAwake", "settings.txt");

        Text = "Keep Awake";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        Icon appIcon = null;
        try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        if (appIcon == null) appIcon = SystemIcons.Application;
        Icon = appIcon;
        iconOn = appIcon;
        iconOff = MakeGray(appIcon);

        LoadSettings();
        Theme.Set(Theme.All[themeIndex], accentOverride);
        Font = new Font("Segoe UI", fontSize);

        FlowLayoutPanel root = new FlowLayoutPanel();
        root.FlowDirection = FlowDirection.TopDown;
        root.WrapContents = false;
        root.AutoSize = true;
        root.Padding = new Padding(UI.Px(16));
        Controls.Add(root);

        status = new Label();
        status.AutoSize = true;
        status.Font = new Font("Segoe UI", fontSize + 3F, FontStyle.Bold);
        root.Controls.Add(status);

        countdown = new Label();
        countdown.AutoSize = true;
        countdown.Font = new Font("Segoe UI", fontSize + 14F, FontStyle.Regular);
        root.Controls.Add(countdown);

        bar = new BarControl();
        bar.Size = new Size(CW, UI.Px(8));
        bar.Margin = new Padding(UI.Px(3), UI.Px(0), UI.Px(3), UI.Px(8));
        root.Controls.Add(bar);

        tabBar = new TabBar(new string[] { "Timer", "Schedule", "Settings", "About" });
        tabBar.Size = new Size(CW, UI.Px(44));
        tabBar.Margin = new Padding(UI.Px(3), UI.Px(2), UI.Px(3), UI.Px(6));
        tabBar.TabChanged += delegate (int i) { SwitchTab(i); };
        root.Controls.Add(tabBar);

        pages = new Pages();
        pages.Margin = new Padding(UI.Px(0));
        root.Controls.Add(pages);

        pageTimer = NewPage();
        pageSchedule = NewPage();
        pageSettings = NewPage();
        pageAbout = NewPage();
        pageList.AddRange(new FlowLayoutPanel[] { pageTimer, pageSchedule, pageSettings, pageAbout });
        foreach (FlowLayoutPanel pg in pageList) pages.Controls.Add(pg);

        Label lblPresets = new Label();
        lblPresets.AutoSize = true;
        lblPresets.Text = "Presets (right-click one for color / remove):";
        lblPresets.Margin = new Padding(UI.Px(3), UI.Px(12), UI.Px(3), UI.Px(4));
        pageTimer.Controls.Add(lblPresets);

        presetPanel = new FlowLayoutPanel();
        presetPanel.AutoSize = true;
        presetPanel.WrapContents = true;
        presetPanel.Width = CW;
        presetPanel.MaximumSize = new Size(CW, UI.Px(0));
        pageTimer.Controls.Add(presetPanel);

        Label lblCustom = new Label();
        lblCustom.AutoSize = true;
        lblCustom.Text = "Custom time:";
        lblCustom.Margin = new Padding(UI.Px(3), UI.Px(12), UI.Px(3), UI.Px(4));
        pageTimer.Controls.Add(lblCustom);

        FlowLayoutPanel customRow = new FlowLayoutPanel();
        customRow.AutoSize = true;
        customRow.WrapContents = false;

        stepH = new Stepper(0, 99, 1);
        stepM = new Stepper(0, 59, 0);
        Big(stepH.Minus, UI.Px(38), UI.Px(38)); Big(stepH.Plus, UI.Px(38), UI.Px(38));
        Big(stepM.Minus, UI.Px(38), UI.Px(38)); Big(stepM.Plus, UI.Px(38), UI.Px(38));
        Label lh = new Label(); lh.Text = "hr"; lh.AutoSize = true; lh.Margin = new Padding(UI.Px(0), UI.Px(11), UI.Px(10), UI.Px(0));
        Label lm = new Label(); lm.Text = "min"; lm.AutoSize = true; lm.Margin = new Padding(UI.Px(0), UI.Px(11), UI.Px(10), UI.Px(0));
        RoundButton btnStart = new RoundButton(); btnStart.Text = "Start"; btnStart.Accent = true; Big(btnStart, UI.Px(80), UI.Px(38));
        RoundButton btnSave = new RoundButton(); btnSave.Text = "Save preset"; Big(btnSave, UI.Px(120), UI.Px(38));
        btnStart.Click += delegate { StartCustom(); };
        btnSave.Click += delegate { SaveCustomAsPreset(); };
        customRow.Controls.AddRange(new Control[] { stepH, lh, stepM, lm });
        pageTimer.Controls.Add(customRow);

        FlowLayoutPanel customBtns = new FlowLayoutPanel();
        customBtns.AutoSize = true;
        customBtns.WrapContents = false;
        customBtns.Margin = new Padding(UI.Px(3), UI.Px(4), UI.Px(0), UI.Px(0));
        btnStart.Margin = new Padding(UI.Px(3), UI.Px(3), UI.Px(6), UI.Px(3));
        btnSave.Margin = new Padding(UI.Px(3), UI.Px(3), UI.Px(3), UI.Px(3));
        customBtns.Controls.Add(btnStart);
        customBtns.Controls.Add(btnSave);
        pageTimer.Controls.Add(customBtns);

        FlowLayoutPanel actionRow = new FlowLayoutPanel();
        actionRow.AutoSize = true;
        actionRow.WrapContents = false;
        actionRow.Margin = new Padding(UI.Px(3), UI.Px(14), UI.Px(3), UI.Px(0));
        RoundButton btnInf = new RoundButton();
        btnInf.Text = "Stay awake until I stop";
        btnInf.Accent = true;
        Big(btnInf, UI.Px(230), UI.Px(44));
        btnInf.Click += delegate { StartSession(null); };
        btnExtend = new RoundButton();
        btnExtend.Text = "+15 min";
        Big(btnExtend, UI.Px(100), UI.Px(44));
        btnExtend.Click += delegate { ExtendSession(15); };
        btnStop = new RoundButton();
        btnStop.Text = "Stop";
        Big(btnStop, UI.Px(100), UI.Px(44));
        btnStop.Click += delegate { StopSession(); };
        actionRow.Controls.Add(btnInf);
        actionRow.Controls.Add(btnExtend);
        actionRow.Controls.Add(btnStop);
        pageTimer.Controls.Add(actionRow);


        chkScreen = MakeToggle("Allow the screen to turn off", screenOffSetting, 6);
        chkScreen.CheckedChanged += delegate { SaveSettings(); ApplyState(); };
        pageSettings.Controls.Add(chkScreen);

        chkStartup = MakeToggle("Start with Windows (hidden in the tray)", IsStartupEnabled(), 6);
        chkStartup.CheckedChanged += delegate { SetStartup(chkStartup.Checked); };
        pageSettings.Controls.Add(chkStartup);

        btnHotkey = new RoundButton();
        btnHotkey.LeftAlign = true;
        btnHotkey.Margin = new Padding(UI.Px(3), UI.Px(6), UI.Px(3), UI.Px(0));
        Big(btnHotkey, CW, UI.Px(40));
        btnHotkey.Click += delegate { BeginCapture(); };
        btnHotkey.Leave += delegate { if (hkCapturing) EndCapture(false, 0, 0); };
        pageSettings.Controls.Add(btnHotkey);

        Label lblTheme = new Label();
        lblTheme.AutoSize = true;
        lblTheme.Text = "Theme color:";
        lblTheme.Margin = new Padding(UI.Px(3), UI.Px(12), UI.Px(3), UI.Px(2));
        pageSettings.Controls.Add(lblTheme);

        swatchRow = new FlowLayoutPanel();
        swatchRow.AutoSize = true;
        swatchRow.WrapContents = true;
        swatchRow.Width = CW;
        swatchRow.MaximumSize = new Size(CW, UI.Px(0));
        swatchRow.Margin = new Padding(UI.Px(0), UI.Px(0), UI.Px(3), UI.Px(0));
        for (int i = 0; i < Theme.All.Length; i++)
        {
            int idx = i;
            Swatch sw = new Swatch(i);
            sw.Click += delegate { themeIndex = idx; accentOverride = null; SaveSettings(); ApplyTheme(true); ApplyState(); };
            tip.SetToolTip(sw, Theme.All[i].Name);
            swatches.Add(sw);
            swatchRow.Controls.Add(sw);
        }
        Swatch custom = new Swatch(-1);
        custom.Click += delegate { PickAccent(); };
        tip.SetToolTip(custom, "Custom accent color...");
        swatches.Add(custom);
        swatchRow.Controls.Add(custom);
        pageSettings.Controls.Add(swatchRow);

        ni = new NotifyIcon();
        ni.Icon = appIcon;
        ni.Text = "Keep Awake";
        ni.DoubleClick += delegate { ShowWindow(); };
        menu = new ContextMenuStrip();
        ni.ContextMenuStrip = menu;
        ni.Visible = true;

        timer = new Timer();
        timer.Interval = 1000;
        timer.Tick += delegate { OnTick(); };

        HandleCreated += delegate { SetTitleBar(); hkOk = RegisterHotkey(); UpdateHotkeyText(); };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) Hide(); };
        FormClosing += OnFormClosing;
        FormClosed += delegate
        {
            try { Native.UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            Native.SetThreadExecutionState(ES_CONTINUOUS);
            ni.Visible = false;
            ni.Dispose();
        };

        BuildSchedulePage();
        BuildAboutPage();
        schedTimer = new Timer();
        schedTimer.Interval = 15000;
        schedTimer.Tick += delegate { CheckSchedules(); };
        schedTimer.Start();

        SaveSettings();
        RebuildPresets();
        RebuildRules();
        UpdateHotkeyText();
        UpdatePagesSize();
        ApplyTheme();
        ApplyState();
        CheckSchedules();

        if (args.Length == 0)
        {
            Opacity = 0;
            Shown += delegate { FadeIn(); };
        }

        // Command-line: KeepAwake.exe 90  (minutes) | inf | tray   - all start hidden in the tray
        if (args.Length > 0)
        {
            string a = args[0].Trim().ToLowerInvariant();
            int mins;
            if (a == "inf" || a == "0") StartSession(null);
            else if (int.TryParse(a, out mins) && mins > 0) StartSession(mins);
            startHidden = true;
        }
    }

    // ---------- look & feel ----------
    RoundToggle MakeToggle(string text, bool isChecked, int topMargin)
    {
        RoundToggle c = new RoundToggle();
        c.Size = new Size(CW, UI.Px(40));
        c.Margin = new Padding(UI.Px(3), UI.Px(topMargin), UI.Px(3), UI.Px(0));
        c.Text = text;
        c.Checked = isChecked;
        return c;
    }

    static void Big(Button b, int minW, int minH)
    {
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.Padding = new Padding(UI.Px(12), UI.Px(4), UI.Px(12), UI.Px(4));
        b.MinimumSize = new Size(minW, minH);
    }

    void StyleTree(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            if (c is RoundButton || c is RoundToggle || c is BarControl || c is Swatch || c is RoundPanel || c is TabBar) c.Invalidate();
            else if (c is TextBox) { c.BackColor = Theme.Btn; c.ForeColor = Theme.Text; }
            else if (c is Label) { if (c != status && c != countdown) c.ForeColor = (c.Tag as string) == "muted" ? Theme.Muted : Theme.Text; }
            else c.BackColor = Theme.Bg;
            StyleTree(c);
        }
    }

    void ApplyTheme() { ApplyTheme(false); }

    void ApplyTheme(bool animate)
    {
        Color[] from = Theme.Capture();
        Theme.Set(Theme.All[themeIndex], accentOverride);
        Color[] to = Theme.Capture();
        if (themeTween != null) themeTween.Cancelled = true;
        menu.Renderer = new ToolStripProfessionalRenderer(new ThemeColors());
        foreach (Swatch sw in swatches)
            sw.Selected = sw.Index >= 0 ? (sw.Index == themeIndex && !accentOverride.HasValue) : accentOverride.HasValue;
        SetTitleBar();
        if (!animate || !IsHandleCreated) { RefreshThemeVisuals(); return; }
        Theme.Restore(from);
        themeTween = new Tween(0.3f, delegate (float e)
        {
            Theme.Restore(Theme.Lerp(from, to, e));
            RefreshThemeVisuals();
        }, null);
    }

    void RefreshThemeVisuals()
    {
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        StyleTree(this);
        menu.BackColor = Theme.Bg;
        menu.ForeColor = Theme.Text;
        UpdateStatusColors();
    }

    void UpdateStatusColors()
    {
        status.ForeColor = Theme.Mix(Theme.Muted, Theme.Good, statusT);
        countdown.ForeColor = Theme.Mix(Theme.Muted, Theme.Text, statusT);
    }

    void SetStatusTarget(bool on)
    {
        float target = on ? 1f : 0f;
        if (statusTarget == target) { UpdateStatusColors(); return; }
        statusTarget = target;
        float from = statusT;
        if (statusTween != null) statusTween.Cancelled = true;
        if (!IsHandleCreated) { statusT = target; UpdateStatusColors(); return; }
        statusTween = new Tween(0.3f, delegate (float e)
        {
            statusT = from + (target - from) * e;
            UpdateStatusColors();
        }, null);
    }

    void FadeIn()
    {
        new Tween(0.22f, delegate (float e) { Opacity = e; }, delegate { Opacity = 1.0; });
    }

    void SetTitleBar()
    {
        if (!IsHandleCreated) return;
        try
        {
            int v = Theme.Dark ? 1 : 0;
            if (Native.DwmSetWindowAttribute(Handle, 20, ref v, 4) != 0)
                Native.DwmSetWindowAttribute(Handle, 19, ref v, 4);
        }
        catch { }
    }

    void PickAccent()
    {
        using (ColorDialog cd = new ColorDialog())
        {
            cd.FullOpen = true;
            cd.Color = Theme.Accent;
            if (cd.ShowDialog(this) == DialogResult.OK)
            {
                accentOverride = cd.Color;
                SaveSettings();
                ApplyTheme(true);
                ApplyState();
            }
        }
    }

    FlowLayoutPanel NewPage()
    {
        FlowLayoutPanel p = new FlowLayoutPanel();
        p.FlowDirection = FlowDirection.TopDown;
        p.WrapContents = false;
        p.AutoSize = true;
        p.Location = new Point(0, 0);
        p.Margin = new Padding(0);
        return p;
    }

    // Keep the window the same size on every tab (the tallest page decides).
    void UpdatePagesSize()
    {
        if (pages == null || pageList.Count == 0) return;
        int w = 0, h = 0;
        foreach (FlowLayoutPanel pg in pageList)
        {
            pg.Visible = true;
            Size sz = pg.GetPreferredSize(Size.Empty);
            w = Math.Max(w, sz.Width);
            h = Math.Max(h, sz.Height);
        }
        pages.Size = new Size(w, h);
        LayoutPages();
    }

    void LayoutPages()
    {
        int w = pages.Width;
        for (int i = 0; i < pageList.Count; i++)
        {
            FlowLayoutPanel pg = pageList[i];
            float d = i - slide;
            pg.Left = (int)Math.Round(d * w);
            pg.Visible = Math.Abs(d) < 0.999f;
        }
        tabBar.Pos = slide;
    }

    void SwitchTab(int idx)
    {
        if (idx == tabIndex) return;
        tabIndex = idx;
        tabBar.Current = idx;
        if (tabTween != null) tabTween.Cancelled = true;
        float from = slide, to = idx;
        if (!IsHandleCreated) { slide = to; LayoutPages(); return; }
        tabTween = new Tween(0.3f, delegate (float e)
        {
            slide = from + (to - from) * e;
            LayoutPages();
        }, delegate { slide = to; LayoutPages(); });
    }

    // ---------- core ----------
    void StartSession(int? minutes)
    {
        active = true;
        startTime = DateTime.Now;
        lastMinutes = minutes;
        bar.Reset();
        endTime = minutes.HasValue ? (DateTime?)DateTime.Now.AddMinutes(minutes.Value) : null;
        ApplyState();
        SaveSettings();
    }

    void ExtendSession(int minutes)
    {
        if (!active || !endTime.HasValue) return;
        endTime = endTime.Value.AddMinutes(minutes);
        ApplyState();
    }

    void StopSession()
    {
        active = false;
        endTime = null;
        ApplyState();
    }

    void ApplyState()
    {
        uint flags = ES_CONTINUOUS;
        if (active)
        {
            flags |= ES_SYSTEM_REQUIRED;
            if (!chkScreen.Checked) flags |= ES_DISPLAY_REQUIRED;
        }
        Native.SetThreadExecutionState(flags);

        timer.Enabled = active && endTime.HasValue;
        btnStop.Enabled = active;
        btnExtend.Enabled = active && endTime.HasValue;
        bool timedNow = active && endTime.HasValue;
        bar.Live = timedNow ? (Func<double>)LiveRatio : null;
        if (!timedNow) bar.SetTarget(active ? 1.0 : 0.0);   // empty when idle, full when there is no time limit
        else bar.Wake();
        status.Text = active ? "Staying awake: ON" : "Staying awake: OFF";
        SetStatusTarget(active);
        ni.Icon = active ? iconOn : iconOff;
        UpdateCountdown();
        RebuildMenu();
    }

    void OnTick()
    {
        if (!active || !endTime.HasValue) return;
        if (DateTime.Now >= endTime.Value)
        {
            StopSession();
            ni.ShowBalloonTip(5000, "Keep Awake", "Time is up. Your PC can sleep normally again.", ToolTipIcon.Info);
            return;
        }
        UpdateCountdown();
    }

    void UpdateCountdown()
    {
        bool timed = active && endTime.HasValue;
        string text;
        if (!active) text = "--:--:--";
        else if (!timed) text = "No time limit";
        else
        {
            TimeSpan left = endTime.Value - DateTime.Now;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            text = string.Format("{0}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds);
        }
        countdown.Text = text;
        Text = timed ? "Keep Awake - " + text : "Keep Awake";
        string t = active ? "Keep Awake: " + (timed ? text + " left" : "ON") : "Keep Awake: OFF";
        ni.Text = t.Length > 63 ? t.Substring(0, 63) : t;
    }

    double LiveRatio()
    {
        if (!active || !endTime.HasValue) return 0.0;
        double total = (endTime.Value - startTime).TotalSeconds;
        if (total <= 0) return 0.0;
        double left = (endTime.Value - DateTime.Now).TotalSeconds;
        return Math.Max(0.0, Math.Min(1.0, left / total));
    }

    // ---------- global hotkey ----------
    bool RegisterHotkey()
    {
        if (!IsHandleCreated) return true;
        try { Native.UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
        if (hkVk == 0) return true;
        try { return Native.RegisterHotKey(Handle, HOTKEY_ID, hkMods | 0x4000u, hkVk); }
        catch { return false; }
    }

    static string HotkeyText(uint mods, uint vk)
    {
        string s = "";
        if ((mods & 2) != 0) s += "Ctrl+";
        if ((mods & 1) != 0) s += "Alt+";
        if ((mods & 4) != 0) s += "Shift+";
        string n = ((Keys)vk).ToString();
        if (n.Length == 2 && n[0] == 'D' && char.IsDigit(n[1])) n = n.Substring(1);
        return s + n;
    }

    void UpdateHotkeyText()
    {
        if (hkCapturing) btnHotkey.Text = "Press a shortcut...   Esc = cancel, Del = turn off";
        else if (hkVk == 0) btnHotkey.Text = "Global hotkey: off   (click to set)";
        else btnHotkey.Text = "Global hotkey: " + HotkeyText(hkMods, hkVk) + (hkOk ? "" : "  (in use)") + "   (click to change)";
        btnHotkey.Invalidate();
        if (lblAboutHotkey != null)
            lblAboutHotkey.Text = "Global hotkey: " + (hkVk == 0 ? "off" : HotkeyText(hkMods, hkVk)) + "  (start / stop from anywhere)";
    }

    void BeginCapture()
    {
        hkCapturing = true;
        try { Native.UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
        UpdateHotkeyText();
    }

    void EndCapture(bool apply, uint mods, uint vk)
    {
        hkCapturing = false;
        if (apply)
        {
            uint om = hkMods, ov = hkVk;
            hkMods = mods; hkVk = vk;
            hkOk = RegisterHotkey();
            if (!hkOk)
            {
                MessageBox.Show(this, "That shortcut is already used by another program. Try a different one.", "Keep Awake");
                hkMods = om; hkVk = ov;
                hkOk = RegisterHotkey();
            }
            SaveSettings();
        }
        else hkOk = RegisterHotkey();
        UpdateHotkeyText();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (hkCapturing)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey || key == Keys.LWin || key == Keys.RWin) return true;
            if (key == Keys.Escape) { EndCapture(false, 0, 0); return true; }
            if (key == Keys.Delete && (keyData & Keys.Modifiers) == Keys.None) { EndCapture(true, 0, 0); return true; }
            uint mods = 0;
            if ((keyData & Keys.Control) != Keys.None) mods |= 2;
            if ((keyData & Keys.Alt) != Keys.None) mods |= 1;
            if ((keyData & Keys.Shift) != Keys.None) mods |= 4;
            if ((mods & 3) == 0)
            {
                btnHotkey.Text = "Include Ctrl or Alt, then a key...";
                btnHotkey.Invalidate();
                return true;
            }
            EndCapture(true, mods, (uint)(int)key);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
        {
            if (active)
            {
                StopSession();
                ni.ShowBalloonTip(1500, "Keep Awake", "Stopped. Your PC can sleep normally.", ToolTipIcon.Info);
            }
            else
            {
                StartSession(lastMinutes);
                ni.ShowBalloonTip(1500, "Keep Awake",
                    lastMinutes.HasValue ? "Staying awake for " + Fmt(lastMinutes.Value) + "." : "Staying awake until you stop it.", ToolTipIcon.Info);
            }
            return;
        }
        base.WndProc(ref m);
    }

    // ---------- presets ----------
    static string Fmt(int m)
    {
        int h = m / 60, mm = m % 60;
        if (h > 0 && mm > 0) return h + " hr " + mm + " min";
        if (h > 0) return h + " hr";
        return mm + " min";
    }

    void RebuildPresets()
    {
        presetPanel.Controls.Clear();
        foreach (Preset p in presets)
        {
            RoundButton b = new RoundButton();
            b.Text = Fmt(p.Minutes);
            b.Tint = p.Tint;
            Big(b, UI.Px(130), UI.Px(42));
            Preset pr = p;
            b.MouseUp += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { if (b.ClientRectangle.Contains(e.Location)) StartSession(pr.Minutes); }
                else if (e.Button == MouseButtons.Right) ShowPresetMenu(b, pr, e.Location);
            };
            presetPanel.Controls.Add(b);
        }
        if (presets.Count == 0)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = "(none - use Save preset below)";
            l.Tag = "muted";
            presetPanel.Controls.Add(l);
        }
        presetPanel.BackColor = Theme.Bg;
        foreach (Control c in presetPanel.Controls)
            if (c is Label) c.ForeColor = Theme.Muted;
        UpdatePagesSize();
    }

    void ShowPresetMenu(Control anchor, Preset p, Point at)
    {
        ContextMenuStrip cm = new ContextMenuStrip();
        cm.BackColor = Theme.Bg;
        cm.ForeColor = Theme.Text;
        cm.Renderer = new ToolStripProfessionalRenderer(new ThemeColors());
        ToolStripMenuItem setC = new ToolStripMenuItem("Set color...");
        setC.Click += delegate
        {
            using (ColorDialog cd = new ColorDialog())
            {
                cd.FullOpen = true;
                cd.Color = p.Tint.HasValue ? p.Tint.Value : Theme.Accent;
                if (cd.ShowDialog(this) == DialogResult.OK) { p.Tint = cd.Color; SaveSettings(); RebuildPresets(); }
            }
        };
        ToolStripMenuItem clr = new ToolStripMenuItem("Clear color");
        clr.Enabled = p.Tint.HasValue;
        clr.Click += delegate { p.Tint = null; SaveSettings(); RebuildPresets(); };
        ToolStripMenuItem rem = new ToolStripMenuItem("Remove preset");
        rem.Click += delegate { presets.Remove(p); SaveSettings(); RebuildPresets(); RebuildMenu(); };
        cm.Items.Add(setC);
        cm.Items.Add(clr);
        cm.Items.Add(new ToolStripSeparator());
        cm.Items.Add(rem);
        cm.Show(anchor, at);
    }

    int CustomMinutes() { return stepH.Value * 60 + stepM.Value; }

    void StartCustom()
    {
        int m = CustomMinutes();
        if (m <= 0) { MessageBox.Show(this, "Pick a time greater than zero.", "Keep Awake"); return; }
        StartSession(m);
    }

    void SaveCustomAsPreset()
    {
        int m = CustomMinutes();
        if (m <= 0) { MessageBox.Show(this, "Pick a time greater than zero.", "Keep Awake"); return; }
        if (!presets.Any(x => x.Minutes == m))
        {
            presets.Add(new Preset(m, null));
            presets = presets.OrderBy(x => x.Minutes).ToList();
            SaveSettings();
            RebuildPresets();
            RebuildMenu();
        }
    }

    // ---------- small UI helpers ----------
    FlowLayoutPanel NewRow()
    {
        FlowLayoutPanel f = new FlowLayoutPanel();
        f.AutoSize = true;
        f.WrapContents = false;
        f.Margin = new Padding(UI.Px(0), UI.Px(0), UI.Px(0), UI.Px(6));
        return f;
    }

    Label MakeLabel(string text, bool muted, int top, int bottom)
    {
        Label l = new Label();
        l.AutoSize = true;
        l.MaximumSize = new Size(CW, UI.Px(0));
        l.Text = text;
        if (muted) l.Tag = "muted";
        l.Margin = new Padding(UI.Px(3), UI.Px(top), UI.Px(3), UI.Px(bottom));
        return l;
    }

    Label RowLabel(string text)
    {
        Label l = new Label();
        l.AutoSize = false;
        l.Size = new Size(UI.Px(72), UI.Px(38));
        l.TextAlign = ContentAlignment.MiddleLeft;
        l.Text = text;
        l.Margin = new Padding(UI.Px(3), UI.Px(3), UI.Px(3), UI.Px(3));
        return l;
    }

    Label Sep(string text)
    {
        Label l = new Label();
        l.AutoSize = true;
        l.Text = text;
        l.Margin = new Padding(UI.Px(0), UI.Px(11), UI.Px(10), UI.Px(0));
        return l;
    }

    static void BigStepper(Stepper st)
    {
        Big(st.Minus, UI.Px(38), UI.Px(38));
        Big(st.Plus, UI.Px(38), UI.Px(38));
    }

    // ---------- schedule ----------
    static string Hm(int minutes)
    {
        minutes = ((minutes % 1440) + 1440) % 1440;
        return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
    }

    static string DaysText(int mask)
    {
        if (mask == 127) return "Every day";
        if (mask == 0x3E) return "Weekdays";
        if (mask == 0x41) return "Weekends";
        string[] n = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        int[] order = { 1, 2, 3, 4, 5, 6, 0 };
        List<string> parts = new List<string>();
        foreach (int d in order) if ((mask & (1 << d)) != 0) parts.Add(n[d]);
        return string.Join(" ", parts.ToArray());
    }

    static string RuleText(Rule r)
    {
        int end = r.StartMin + r.Dur;
        return DaysText(r.Days) + "   " + Hm(r.StartMin) + " - " + Hm(end) + (end >= 1440 ? " (+1)" : "");
    }

    void BuildSchedulePage()
    {
        lblNext = MakeLabel("", true, 8, 8);
        pageSchedule.Controls.Add(lblNext);

        rulesPanel = new FlowLayoutPanel();
        rulesPanel.FlowDirection = FlowDirection.TopDown;
        rulesPanel.WrapContents = false;
        rulesPanel.AutoSize = true;
        rulesPanel.Margin = new Padding(UI.Px(0));
        pageSchedule.Controls.Add(rulesPanel);

        pageSchedule.Controls.Add(MakeLabel("Add a schedule:", false, 8, 4));

        FlowLayoutPanel chipRow = NewRow();
        string[] letters = { "M", "T", "W", "T", "F", "S", "S" };
        chips = new RoundButton[7];
        for (int i = 0; i < 7; i++)
        {
            RoundButton c = new RoundButton();
            c.Text = letters[i];
            c.Accent = i < 5;
            Big(c, UI.Px(46), UI.Px(38));
            RoundButton cc = c;
            c.Click += delegate { cc.Accent = !cc.Accent; cc.Invalidate(); };
            chips[i] = c;
            chipRow.Controls.Add(c);
        }
        pageSchedule.Controls.Add(chipRow);

        FlowLayoutPanel startRow = NewRow();
        stStartH = new Stepper(0, 23, 9, true, 1);
        stStartM = new Stepper(0, 59, 0, true, 5);
        BigStepper(stStartH); BigStepper(stStartM);
        startRow.Controls.Add(RowLabel("Start"));
        startRow.Controls.Add(stStartH);
        startRow.Controls.Add(Sep(":"));
        startRow.Controls.Add(stStartM);
        pageSchedule.Controls.Add(startRow);

        FlowLayoutPanel lenRow = NewRow();
        stLenH = new Stepper(0, 23, 8, false, 1);
        stLenM = new Stepper(0, 59, 0, false, 5);
        BigStepper(stLenH); BigStepper(stLenM);
        lenRow.Controls.Add(RowLabel("Length"));
        lenRow.Controls.Add(stLenH);
        lenRow.Controls.Add(Sep("hr"));
        lenRow.Controls.Add(stLenM);
        lenRow.Controls.Add(Sep("min"));
        pageSchedule.Controls.Add(lenRow);

        RoundButton add = new RoundButton();
        add.Text = "Add schedule";
        add.Accent = true;
        add.Margin = new Padding(UI.Px(3), UI.Px(4), UI.Px(3), UI.Px(0));
        Big(add, UI.Px(170), UI.Px(42));
        add.Click += delegate { AddRule(); };
        pageSchedule.Controls.Add(add);
    }

    void AddRule()
    {
        int mask = 0;
        for (int i = 0; i < 7; i++) if (chips[i].Accent) mask |= 1 << chipBits[i];
        int start = stStartH.Value * 60 + stStartM.Value;
        int dur = stLenH.Value * 60 + stLenM.Value;
        if (mask == 0) { MessageBox.Show(this, "Pick at least one day.", "Keep Awake"); return; }
        if (dur <= 0) { MessageBox.Show(this, "Pick a length greater than zero.", "Keep Awake"); return; }
        if (rules.Count >= 3) { MessageBox.Show(this, "You can have up to 3 schedules. Remove one first.", "Keep Awake"); return; }
        Rule r = new Rule();
        r.Days = mask; r.StartMin = start; r.Dur = dur;
        rules.Add(r);
        SaveSettings();
        RebuildRules();
        CheckSchedules();
    }

    void RebuildRules()
    {
        if (rulesPanel == null) return;
        rulesPanel.Controls.Clear();
        if (rules.Count == 0)
            rulesPanel.Controls.Add(MakeLabel("No schedules yet.", true, 0, 4));
        foreach (Rule r in rules)
        {
            Rule rr = r;
            FlowLayoutPanel row = NewRow();
            RoundToggle t = new RoundToggle();
            t.Size = new Size(CW - UI.Px(48), UI.Px(40));
            t.Margin = new Padding(UI.Px(3), UI.Px(0), UI.Px(3), UI.Px(0));
            t.Text = RuleText(r);
            t.Checked = r.On;
            t.CheckedChanged += delegate { rr.On = t.Checked; rr.Fired = null; SaveSettings(); CheckSchedules(); };
            RoundButton del = new RoundButton();
            del.Text = "x";
            Big(del, UI.Px(40), UI.Px(40));
            del.Margin = new Padding(UI.Px(3), UI.Px(0), UI.Px(3), UI.Px(0));
            del.Click += delegate { rules.Remove(rr); SaveSettings(); RebuildRules(); UpdateNextLabel(); };
            row.Controls.Add(t);
            row.Controls.Add(del);
            rulesPanel.Controls.Add(row);
        }
        StyleTree(rulesPanel);
        rulesPanel.BackColor = Theme.Bg;
        UpdatePagesSize();
        UpdateNextLabel();
    }

    void CheckSchedules()
    {
        DateTime now = DateTime.Now;
        foreach (Rule r in rules)
        {
            if (!r.On || r.Days == 0 || r.Dur <= 0) continue;
            for (int off = 0; off >= -1; off--)
            {
                DateTime day = now.Date.AddDays(off);
                if ((r.Days & (1 << (int)day.DayOfWeek)) == 0) continue;
                DateTime start = day.AddMinutes(r.StartMin);
                DateTime end = start.AddMinutes(r.Dur);
                if (now >= start && now < end)
                {
                    string key = start.ToString("yyyyMMddHHmm");
                    if (r.Fired != key) { r.Fired = key; StartScheduled(end); }
                }
            }
        }
        UpdateNextLabel();
    }

    void StartScheduled(DateTime end)
    {
        if (active && (!endTime.HasValue || endTime.Value >= end)) return;   // already covered
        active = true;
        startTime = DateTime.Now;
        endTime = end;
        bar.Reset();
        ApplyState();
        ni.ShowBalloonTip(3000, "Keep Awake", "Schedule started. Staying awake until " + end.ToString("HH:mm") + ".", ToolTipIcon.Info);
    }

    void UpdateNextLabel()
    {
        if (lblNext == null) return;
        DateTime now = DateTime.Now;
        DateTime? best = null;
        DateTime? activeEnd = null;
        int bestDur = 0;
        foreach (Rule r in rules)
        {
            if (!r.On || r.Days == 0 || r.Dur <= 0) continue;
            for (int off = -1; off <= 7; off++)
            {
                DateTime day = now.Date.AddDays(off);
                if ((r.Days & (1 << (int)day.DayOfWeek)) == 0) continue;
                DateTime start = day.AddMinutes(r.StartMin);
                DateTime end = start.AddMinutes(r.Dur);
                if (now >= start && now < end) { if (!activeEnd.HasValue || end > activeEnd.Value) activeEnd = end; }
                else if (start > now && (!best.HasValue || start < best.Value)) { best = start; bestDur = r.Dur; }
            }
        }
        if (activeEnd.HasValue) lblNext.Text = "Schedule active now - until " + activeEnd.Value.ToString("HH:mm") + ".";
        else if (best.HasValue)
        {
            string when = best.Value.Date == now.Date ? "Today" : (best.Value.Date == now.Date.AddDays(1) ? "Tomorrow" : best.Value.ToString("ddd"));
            lblNext.Text = "Next: " + when + " " + best.Value.ToString("HH:mm") + " for " + Fmt(bestDur) + ".";
        }
        else lblNext.Text = rules.Count == 0 ? "Keep your PC awake automatically at set times." : "No upcoming schedules (all are switched off).";
    }

    // ---------- about ----------
    void BuildAboutPage()
    {
        FlowLayoutPanel head = NewRow();
        PictureBox pic = new PictureBox();
        pic.Size = new Size(UI.Px(52), UI.Px(52));
        pic.SizeMode = PictureBoxSizeMode.Zoom;
        pic.Margin = new Padding(UI.Px(3), UI.Px(6), UI.Px(12), UI.Px(6));
        try { using (Icon ic = new Icon(iconOn, 64, 64)) pic.Image = ic.ToBitmap(); } catch { }
        head.Controls.Add(pic);
        FlowLayoutPanel col = new FlowLayoutPanel();
        col.FlowDirection = FlowDirection.TopDown;
        col.WrapContents = false;
        col.AutoSize = true;
        col.Margin = new Padding(UI.Px(0), UI.Px(6), UI.Px(0), UI.Px(0));
        Label title = new Label();
        title.Text = "Keep Awake";
        title.AutoSize = true;
        title.Font = new Font("Segoe UI", fontSize + 5F, FontStyle.Bold);
        col.Controls.Add(title);
        Label ver = MakeLabel("Version " + AppVersion, true, 0, 0);
        col.Controls.Add(ver);
        head.Controls.Add(col);
        pageAbout.Controls.Add(head);

        pageAbout.Controls.Add(MakeLabel("Stops Windows from sleeping or turning off the screen. Start a preset or custom timer, schedule it, or toggle it from anywhere with the global hotkey.", false, 4, 6));
        lblAboutHotkey = MakeLabel("", false, 4, 2);
        pageAbout.Controls.Add(lblAboutHotkey);
        pageAbout.Controls.Add(MakeLabel("Tray icon: double-click to open, right-click for quick presets.", true, 2, 2));
        pageAbout.Controls.Add(MakeLabel("Command line: KeepAwake.exe 90  |  inf  |  tray", true, 2, 2));
        pageAbout.Controls.Add(MakeLabel("Settings are stored in %APPDATA%\\KeepAwake", true, 2, 10));

        FlowLayoutPanel btns = NewRow();
        RoundButton open = new RoundButton();
        open.Text = "Open settings folder";
        Big(open, UI.Px(200), UI.Px(42));
        open.Click += delegate { OpenSettingsFolder(); };
        RoundButton reset = new RoundButton();
        reset.Text = "Reset all settings";
        Big(reset, UI.Px(180), UI.Px(42));
        reset.Click += delegate { ResetSettings(); };
        btns.Controls.Add(open);
        btns.Controls.Add(reset);
        pageAbout.Controls.Add(btns);
    }

    void OpenSettingsFolder()
    {
        try
        {
            string dir = Path.GetDirectoryName(settingsPath);
            Directory.CreateDirectory(dir);
            Process.Start("explorer.exe", "\"" + dir + "\"");
        }
        catch { }
    }

    void ResetSettings()
    {
        if (MessageBox.Show(this, "Reset presets, schedules, hotkey and theme to their defaults?", "Keep Awake",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        presets = DefaultPresets();
        rules.Clear();
        themeIndex = 0;
        accentOverride = null;
        hkMods = 3; hkVk = 0x4B;
        lastMinutes = null;
        chkScreen.Checked = false;
        hkOk = RegisterHotkey();
        UpdateHotkeyText();
        RebuildPresets();
        RebuildRules();
        RebuildMenu();
        ApplyTheme(true);
        ApplyState();
        SaveSettings();
    }

    // ---------- tray ----------
    void RebuildMenu()
    {
        menu.Items.Clear();
        ToolStripMenuItem show = new ToolStripMenuItem("Show window");
        show.Click += delegate { ShowWindow(); };
        menu.Items.Add(show);
        menu.Items.Add(new ToolStripSeparator());
        foreach (Preset p in presets)
        {
            int minutes = p.Minutes;
            ToolStripMenuItem it = new ToolStripMenuItem("Stay awake " + Fmt(minutes));
            it.Click += delegate { StartSession(minutes); };
            menu.Items.Add(it);
        }
        ToolStripMenuItem inf = new ToolStripMenuItem("Stay awake until I stop");
        inf.Click += delegate { StartSession(null); };
        menu.Items.Add(inf);
        ToolStripMenuItem stop = new ToolStripMenuItem("Stop");
        stop.Enabled = active;
        stop.Click += delegate { StopSession(); };
        menu.Items.Add(stop);
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exit = new ToolStripMenuItem("Exit");
        exit.Click += delegate { reallyExit = true; Close(); };
        menu.Items.Add(exit);
    }

    void ShowWindow()
    {
        bool wasShown = Visible && WindowState != FormWindowState.Minimized;
        if (!wasShown) Opacity = 0;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        if (!wasShown) FadeIn();
        bar.Wake();
    }

    void OnFormClosing(object sender, FormClosingEventArgs e)
    {
        // Closing with X while active hides to the tray instead of quitting.
        if (!reallyExit && active && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            ni.ShowBalloonTip(3000, "Keep Awake", "Still running in the tray. Right-click the icon to exit.", ToolTipIcon.Info);
        }
    }

    // ---------- misc ----------
    protected override void SetVisibleCore(bool value)
    {
        if (startHidden)
        {
            startHidden = false;
            value = false;
            if (!IsHandleCreated) CreateHandle();
        }
        base.SetVisibleCore(value);
    }

    static Icon MakeGray(Icon src)
    {
        try
        {
            using (Bitmap bmp = src.ToBitmap())
            {
                Bitmap g = new Bitmap(bmp.Width, bmp.Height);
                ColorMatrix cm = new ColorMatrix(new float[][] {
                    new float[] { .3f, .3f, .3f, 0, 0 },
                    new float[] { .59f, .59f, .59f, 0, 0 },
                    new float[] { .11f, .11f, .11f, 0, 0 },
                    new float[] { 0, 0, 0, 1, 0 },
                    new float[] { 0, 0, 0, 0, 1 } });
                using (ImageAttributes ia = new ImageAttributes())
                using (Graphics gr = Graphics.FromImage(g))
                {
                    ia.SetColorMatrix(cm);
                    gr.DrawImage(bmp, new Rectangle(0, 0, g.Width, g.Height), 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, ia);
                }
                return Icon.FromHandle(g.GetHicon());
            }
        }
        catch { return src; }
    }

    static bool IsStartupEnabled()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && k.GetValue("KeepAwake") != null;
        }
        catch { return false; }
    }

    static void SetStartup(bool on)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (k == null) return;
                if (on) k.SetValue("KeepAwake", "\"" + Application.ExecutablePath + "\" tray");
                else k.DeleteValue("KeepAwake", false);
            }
        }
        catch { }
    }

    // ---------- settings ----------
    void LoadSettings()
    {
        try
        {
            if (!File.Exists(settingsPath)) return;
            foreach (string line in File.ReadAllLines(settingsPath))
            {
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();
                if (key == "screenoff") screenOffSetting = val == "1";
                else if (key == "theme")
                {
                    string v = val.ToLowerInvariant();
                    if (v == "dark") v = "dark teal";
                    else if (v == "light") v = "light teal";
                    for (int i = 0; i < Theme.All.Length; i++)
                        if (Theme.All[i].Name.ToLowerInvariant() == v) themeIndex = i;
                }
                else if (key == "accent")
                {
                    Color c;
                    if (Gfx.TryHex(val, out c)) accentOverride = c;
                }
                else if (key == "fontsize")
                {
                    float fs;
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fs) && fs >= 8F && fs <= 30F) fontSize = fs;
                }
                else if (key == "hotkey")
                {
                    if (val.ToLowerInvariant() == "off") { hkMods = 0; hkVk = 0; }
                    else
                    {
                        string[] parts = val.Split(',');
                        uint m, k;
                        if (parts.Length == 2 && uint.TryParse(parts[0], out m) && uint.TryParse(parts[1], out k) && k > 0 && (m & 3) != 0)
                        { hkMods = m; hkVk = k; }
                    }
                }
                else if (key == "last")
                {
                    int mm;
                    if (int.TryParse(val, out mm) && mm > 0) lastMinutes = mm;
                }
                else if (key == "rule")
                {
                    string[] rp = val.Split(',');
                    int on, days, st, du;
                    if (rp.Length == 4 && int.TryParse(rp[0], out on) && int.TryParse(rp[1], out days) && int.TryParse(rp[2], out st) && int.TryParse(rp[3], out du)
                        && days > 0 && days < 128 && st >= 0 && st < 1440 && du > 0 && du < 2880 && rules.Count < 6)
                    {
                        Rule r = new Rule();
                        r.On = on != 0; r.Days = days; r.StartMin = st; r.Dur = du;
                        rules.Add(r);
                    }
                }
                else if (key == "presets")
                {
                    List<Preset> list = new List<Preset>();
                    foreach (string tok in val.Split(','))
                    {
                        string[] pc = tok.Trim().Split(':');
                        int v;
                        if (pc.Length > 0 && int.TryParse(pc[0], out v) && v > 0 && !list.Any(x => x.Minutes == v))
                        {
                            Color? tint = null;
                            Color c;
                            if (pc.Length > 1 && Gfx.TryHex(pc[1], out c)) tint = c;
                            list.Add(new Preset(v, tint));
                        }
                    }
                    presets = list;
                }
            }
        }
        catch { }
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
            List<string> lines = new List<string>();
            lines.Add("screenoff=" + (chkScreen != null && chkScreen.Checked ? "1" : (chkScreen == null && screenOffSetting ? "1" : "0")));
            lines.Add("theme=" + Theme.All[themeIndex].Name);
            lines.Add("accent=" + (accentOverride.HasValue ? Gfx.Hex(accentOverride.Value) : ""));
            lines.Add("fontsize=" + fontSize.ToString(CultureInfo.InvariantCulture));
            lines.Add("hotkey=" + (hkVk == 0 ? "off" : hkMods + "," + hkVk));
            lines.Add("last=" + (lastMinutes.HasValue ? lastMinutes.Value.ToString() : "inf"));
            lines.Add("presets=" + string.Join(",", presets.Select(x => x.Minutes.ToString() + (x.Tint.HasValue ? ":" + Gfx.Hex(x.Tint.Value) : "")).ToArray()));
            foreach (Rule r in rules)
                lines.Add("rule=" + (r.On ? 1 : 0) + "," + r.Days + "," + r.StartMin + "," + r.Dur);
            File.WriteAllLines(settingsPath, lines.ToArray());
        }
        catch { }
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        try { Native.SetProcessDPIAware(); } catch { }
        try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) UI.S = Math.Max(1f, g.DpiX / 96f); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            Application.Run(new MainForm(args));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "Keep Awake error");
        }
    }
}
