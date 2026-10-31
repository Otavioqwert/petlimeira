using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PetLimeira.UI;

public enum ModernButtonStyle { Primary, Secondary, Ghost, Danger }

/// <summary>Botão com cantos arredondados e hover suave.</summary>
public sealed class ModernButton : Button
{
    public ModernButtonStyle Estilo { get; set; } = ModernButtonStyle.Primary;
    public int Radius { get; set; } = 8;

    private bool _hover;
    private bool _pressionado;

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = UiKit.FontButton;
        Cursor = Cursors.Hand;
        Height = 42;
    }

    protected override void OnMouseEnter(System.EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(System.EventArgs e) { _hover = false; _pressionado = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)    { _pressionado = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e)      { _pressionado = false; Invalidate(); base.OnMouseUp(e); }

    private (Color fundo, Color texto, Color borda) Cores()
    {
        return Estilo switch
        {
            ModernButtonStyle.Primary => (
                _pressionado ? UiKit.PrimaryActive :
                _hover       ? UiKit.PrimaryHover  : UiKit.Primary,
                Color.White, Color.Empty),

            ModernButtonStyle.Danger => (
                _pressionado ? Color.FromArgb(180, 40, 40) :
                _hover       ? Color.FromArgb(220, 55, 55) : UiKit.Danger,
                Color.White, Color.Empty),

            ModernButtonStyle.Secondary => (
                _hover ? UiKit.SurfaceAlt : UiKit.Surface,
                UiKit.TextPrimary, UiKit.BorderLight),

            _ => (Color.Transparent, UiKit.Primary, Color.Empty) // Ghost
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? UiKit.Surface);

        var (fundo, texto, borda) = Cores();
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);

        using var path = UiKit.RoundedPath(rect, Radius);

        if (fundo != Color.Transparent)
        {
            using var b = new SolidBrush(fundo);
            g.FillPath(b, path);
        }
        if (borda != Color.Empty)
        {
            using var p = new Pen(borda, 1f);
            g.DrawPath(p, path);
        }

        TextRenderer.DrawText(g, Text, Font, rect, texto,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}