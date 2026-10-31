using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace PetLimeira.UI;

/// <summary>Ícones vetoriais + carregamento de PNGs opcionais.</summary>
public static class Icons
{
    // ─── Carregamento ─────────────────────────────────
    public static Image? Load(string nome)
    {
        string[] tentativas =
        {
            Path.Combine(AppContext.BaseDirectory, "Assets", nome),
            Path.Combine(AppContext.BaseDirectory, "asset",  nome),
            Path.Combine(AppContext.BaseDirectory, nome),
        };
        foreach (var p in tentativas)
        {
            if (!File.Exists(p)) continue;
            try
            {
                using var ms = new MemoryStream(File.ReadAllBytes(p));
                return Image.FromStream(ms);
            }
            catch { }
        }
        return null;
    }

    // ─── Bitmap de pata (logo circular) ───────────────
    public static Bitmap PawLogo(int size, Color fundo, Color pata)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using (var b = new SolidBrush(fundo))
            g.FillEllipse(b, 0, 0, size - 1, size - 1);

        DesenharPata(g, new RectangleF(0, 0, size, size), pata);
        return bmp;
    }

    // ─── Ícones em PictureBox ─────────────────────────
    public static PictureBox Criar(string nome, int tamanho, Color cor)
    {
        var pic = new PictureBox
        {
            Size = new Size(tamanho, tamanho),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent
        };

        var img = Load(nome);
        if (img != null) { pic.Image = img; return pic; }

        pic.Paint += (_, e) => Pintar(e.Graphics, nome, pic.Width, pic.Height, cor);
        return pic;
    }

    public static void Pintar(Graphics g, string nome, int w, int h, Color cor)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var n = nome.ToLowerInvariant();

        if (n.Contains("paw") || n.Contains("pata"))       DesenharPata(g, new RectangleF(0, 0, w, h), cor);
        else if (n.Contains("user") || n.Contains("usu"))  DesenharUsuario(g, w, h, cor);
        else if (n.Contains("lock") || n.Contains("cade")) DesenharCadeado(g, w, h, cor);
        else if (n.Contains("mail") || n.Contains("env"))  DesenharEnvelope(g, w, h, cor);
        else if (n.Contains("eye_open")  || n.Contains("olho_ab")) DesenharOlho(g, w, h, cor, riscado: false);
        else if (n.Contains("eye_close") || n.Contains("olho_fe")) DesenharOlho(g, w, h, cor, riscado: true);
    }

    // ─── Formas ───────────────────────────────────────
    private static void DesenharPata(Graphics g, RectangleF r, Color cor)
    {
        using var b = new SolidBrush(cor);
        float unit = Math.Min(r.Width, r.Height);
        float cx = r.X + r.Width  / 2f;
        float cy = r.Y + r.Height / 2f;

        float padW = unit * 0.50f, padH = unit * 0.38f;
        g.FillEllipse(b, cx - padW / 2, cy + unit * 0.06f, padW, padH);

        float toeR = unit * 0.088f;
        float[] xs = { cx - unit*0.30f, cx - unit*0.11f, cx + unit*0.11f, cx + unit*0.30f };
        float[] ys = { cy - unit*0.10f, cy - unit*0.22f, cy - unit*0.22f, cy - unit*0.10f };
        for (int i = 0; i < 4; i++)
            g.FillEllipse(b, xs[i] - toeR, ys[i] - toeR, toeR * 2, toeR * 2);
    }

    private static void DesenharUsuario(Graphics g, int w, int h, Color cor)
    {
        using var b = new SolidBrush(cor);
        float rCabeca = w * 0.22f;
        g.FillEllipse(b, w / 2f - rCabeca, h * 0.14f, rCabeca * 2, rCabeca * 2);

        float rCorpo = w * 0.40f;
        g.FillPie(b, w / 2f - rCorpo, h * 0.50f, rCorpo * 2, rCorpo * 1.6f, 180, 180);
    }

    private static void DesenharCadeado(Graphics g, int w, int h, Color cor)
    {
        using var caneta = new Pen(cor, 1.6f);
        float corpoW = w * 0.55f, corpoH = h * 0.45f;
        float corpoX = (w - corpoW) / 2f, corpoY = h * 0.42f;

        g.DrawRectangle(caneta, corpoX, corpoY, corpoW, corpoH);
        g.DrawArc(caneta,
            corpoX + corpoW * 0.20f, corpoY - corpoH * 0.55f,
            corpoW * 0.60f, corpoH * 1.10f, 180, 180);
    }

    private static void DesenharEnvelope(Graphics g, int w, int h, Color cor)
    {
        using var caneta = new Pen(cor, 1.5f);
        var rect = new Rectangle(2, h / 2 - 6, w - 4, 12);
        g.DrawRectangle(caneta, rect);
        g.DrawLine(caneta, rect.Left + 1, rect.Top + 1, rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
        g.DrawLine(caneta, rect.Right - 1, rect.Top + 1, rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
    }

    private static void DesenharOlho(Graphics g, int w, int h, Color cor, bool riscado)
    {
        using var caneta = new Pen(cor, 1.6f);
        using var path = new GraphicsPath();
        path.AddBezier(2, h / 2f, w * .35f, 2, w * .65f, 2, w - 2, h / 2f);
        path.AddBezier(w - 2, h / 2f, w * .65f, h - 2, w * .35f, h - 2, 2, h / 2f);
        g.DrawPath(caneta, path);

        using var pincel = new SolidBrush(cor);
        float r = w * 0.15f;
        g.FillEllipse(pincel, w / 2f - r, h / 2f - r, r * 2, r * 2);

        if (!riscado) return;
        using var canetaRisco = new Pen(cor, 1.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(canetaRisco, 3, 3, w - 3, h - 3);
    }
}