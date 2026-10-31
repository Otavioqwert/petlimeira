using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PetLimeira.UI;

/// <summary>
/// Paleta + geometria + helpers visuais do PetLimeira.
/// Tema: teal amigável + âmbar (pet shop moderno).
/// </summary>
public static class UiKit
{
    // ─── Primária (teal — "pet friendly") ─────────────
    public static readonly Color Primary       = Color.FromArgb( 14, 165, 233); // sky-500
    public static readonly Color PrimaryHover  = Color.FromArgb(  2, 132, 199); // sky-600
    public static readonly Color PrimaryActive = Color.FromArgb(  3, 105, 161); // sky-700
    public static readonly Color PrimarySoft   = Color.FromArgb(224, 242, 254); // sky-100

    // ─── Secundária (âmbar — pata / calor) ────────────
    public static readonly Color Accent        = Color.FromArgb(245, 158,  11); // amber-500
    public static readonly Color AccentHover   = Color.FromArgb(217, 119,   6); // amber-600

    // ─── Semânticas ───────────────────────────────────
    public static readonly Color Success = Color.FromArgb( 16, 185, 129);
    public static readonly Color Danger  = Color.FromArgb(239,  68,  68);
    public static readonly Color Warning = Color.FromArgb(245, 158,  11);

    // ─── Texto ────────────────────────────────────────
    public static readonly Color TextPrimary   = Color.FromArgb( 15,  23,  42); // slate-900
    public static readonly Color TextSecondary = Color.FromArgb( 71,  85, 105); // slate-600
    public static readonly Color TextMuted     = Color.FromArgb(148, 163, 184); // slate-400
    public static readonly Color TextInverse   = Color.White;

    // ─── Superfícies ──────────────────────────────────
    public static readonly Color Surface     = Color.White;
    public static readonly Color SurfaceAlt  = Color.FromArgb(248, 250, 252); // slate-50
    public static readonly Color Background  = Color.FromArgb(241, 245, 249); // slate-100
    public static readonly Color BorderLight = Color.FromArgb(226, 232, 240); // slate-200
    public static readonly Color BorderFocus = Primary;

    // ─── Tema escuro ──────────────────────────────────
    public static readonly Color DarkBg      = Color.FromArgb( 15,  23,  42);
    public static readonly Color DarkSurface = Color.FromArgb( 30,  41,  59);
    public static readonly Color DarkBorder  = Color.FromArgb( 51,  65,  85);
    public static readonly Color DarkText    = Color.FromArgb(241, 245, 249);
    public static readonly Color DarkMuted   = Color.FromArgb(148, 163, 184);

    // ─── Fontes em cache (evita leak GDI+) ────────────
    public static readonly Font FontH1     = new("Segoe UI", 20f, FontStyle.Bold);
    public static readonly Font FontH2     = new("Segoe UI", 12f, FontStyle.Bold);
    public static readonly Font FontBody   = new("Segoe UI",  9.5f);
    public static readonly Font FontSmall  = new("Segoe UI",  8.5f);
    public static readonly Font FontButton = new("Segoe UI", 10.5f, FontStyle.Bold);

    // ─── Geometria ────────────────────────────────────
    public static GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        if (d > r.Width)  d = r.Width;
        if (d > r.Height) d = r.Height;
        if (d <= 0) { path.AddRectangle(r); return path; }

        path.AddArc(r.X,         r.Y,         d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y,         d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d,   0, 90);
        path.AddArc(r.X,         r.Bottom - d, d, d,  90, 90);
        path.CloseFigure();
        return path;
    }

    public static void ApplyRoundedRegion(Control c, int radius)
    {
        if (c.Width <= 0 || c.Height <= 0) return;
        using var path = RoundedPath(new Rectangle(0, 0, c.Width, c.Height), radius);
        c.Region?.Dispose();
        c.Region = new Region(path);
    }

    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}