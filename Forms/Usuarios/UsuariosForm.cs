using PetLimeira.Services;
using PetLimeira.UI;

namespace PetLimeira.Forms.Usuarios;

/// <summary>
/// Tela de criação de usuário. Aparência apenas — toda a regra de negócio
/// está em <see cref="UserClass"/>.
/// </summary>
public sealed class UsuariosForm : Form
{
    // ─── Regra de negócio ─────────────────────────────
    private readonly UserClass _userClass = new();

    // ─── Controles ────────────────────────────────────
    private readonly TextBox    _login = null!;
    private readonly TextBox    _senha = null!;
    private readonly TextBox    _confirmar = null!;
    private readonly PictureBox _olhoSenha = null!;
    private readonly PictureBox _olhoConfirmar = null!;
    private readonly CheckBox   _ativo;
    private readonly Label      _erro;

    private bool _senhaVisivel;
    private bool _confirmarVisivel;

    public UsuariosForm()
    {
        Text = "Novo usuário";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 460);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleMode = AutoScaleMode.Font;

        const int left  = 40;
        const int width = 340;

        // ── Cabeçalho ──────────────────────────────────
        Controls.Add(new Label
        {
            Text = "Criar usuário",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.FromArgb(28, 30, 33),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(left, 30),
            Size = new Size(width, 32)
        });

        Controls.Add(new Label
        {
            Text = "A senha será gravada como SHA-256.",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(96, 103, 112),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(left, 64),
            Size = new Size(width, 20)
        });

        // ── Usuário ────────────────────────────────────
        Controls.Add(Rotulo("Usuário", left, 108));
        var painelLogin = Campo(
            "Digite o login", "user.png",
            left, 130, width, out _login, out _);
        Controls.Add(painelLogin);

        // ── Senha ──────────────────────────────────────
        Controls.Add(Rotulo("Senha", left, 186));
        var painelSenha = Campo(
            "Digite a senha", "eye_close.png",
            left, 208, width, out _senha, out _olhoSenha,
            senha: true,
            onClickIcone: () => Alternar(_senha, _olhoSenha, ref _senhaVisivel));
        Controls.Add(painelSenha);

        // ── Confirmar ──────────────────────────────────
        Controls.Add(Rotulo("Confirmar senha", left, 264));
        var painelConfirmar = Campo(
            "Repita a senha", "eye_close.png",
            left, 286, width, out _confirmar, out _olhoConfirmar,
            senha: true,
            onClickIcone: () => Alternar(_confirmar, _olhoConfirmar, ref _confirmarVisivel));
        Controls.Add(painelConfirmar);

        // ── Ativo ──────────────────────────────────────
        _ativo = new CheckBox
        {
            Text = "Usuário ativo",
            Checked = true,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(28, 30, 33),
            Location = new Point(left, 342),
            Size = new Size(width, 22)
        };
        Controls.Add(_ativo);

        // ── Erro ───────────────────────────────────────
        _erro = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(220, 53, 69),
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(left, 368),
            Size = new Size(width, 20)
        };
        Controls.Add(_erro);

        // ── Botões ─────────────────────────────────────
        var btnCriar = new Button
        {
            Text = "Criar usuário",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(24, 119, 242),
            FlatStyle = FlatStyle.Flat,
            Size = new Size(164, 40),
            Location = new Point(left, 396),
            Cursor = Cursors.Hand
        };
        btnCriar.FlatAppearance.BorderSize = 0;
        btnCriar.FlatAppearance.MouseOverBackColor = Color.FromArgb(13, 100, 210);
        btnCriar.Click += (_, _) => Criar();
        Controls.Add(btnCriar);

        var btnCancelar = new Button
        {
            Text = "Cancelar",
            Font = new Font("Segoe UI", 10f),
            ForeColor = Color.FromArgb(28, 30, 33),
            BackColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(164, 40),
            Location = new Point(left + 176, 396),
            Cursor = Cursors.Hand
        };
        btnCancelar.FlatAppearance.BorderColor = Color.FromArgb(221, 223, 226);
        btnCancelar.FlatAppearance.BorderSize = 1;
        btnCancelar.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        Controls.Add(btnCancelar);

        AcceptButton = btnCriar;
        CancelButton = btnCancelar;
        Shown += (_, _) => _login.Focus();
    }

    // ─────────────────────────────────────────────────
    //  Delegação: form → UserClass
    // ─────────────────────────────────────────────────
    private void Criar()
    {
        _erro.Text = "";

        var resultado = _userClass.Criar(
            _login.Text,
            _senha.Text,
            _confirmar.Text,
            _ativo.Checked);

        if (!resultado.Sucesso)
        {
            _erro.Text = resultado.Mensagem;
            // Foca o campo mais provável do erro
            if (resultado.Mensagem.Contains("login", StringComparison.OrdinalIgnoreCase))
                _login.Focus();
            else if (resultado.Mensagem.Contains("senha", StringComparison.OrdinalIgnoreCase))
                _senha.Focus();
            return;
        }

        MessageBox.Show(
            this,
            resultado.Mensagem,
            "Usuários",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        DialogResult = DialogResult.OK;
        Close();
    }

    // ─────────────────────────────────────────────────
    //  UI pura (sem regra)
    // ─────────────────────────────────────────────────
    private void Alternar(TextBox campo, PictureBox olho, ref bool visivel)
    {
        visivel = !visivel;
        int pos = campo.SelectionStart;
        campo.UseSystemPasswordChar = !visivel;
        campo.SelectionStart = pos;
        campo.Focus();

        var novo = Icons.Load(visivel ? "eye_open.png" : "eye_close.png");
        olho.Image?.Dispose();
        if (novo != null) olho.Image = novo;
        else { olho.Tag = visivel ? "eye_open" : "eye_close"; olho.Invalidate(); }
    }

    private static Label Rotulo(string texto, int x, int y) => new()
    {
        Text = texto,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        ForeColor = Color.FromArgb(96, 103, 112),
        Location = new Point(x, y),
        Size = new Size(340, 18)
    };

    private static Panel Campo(
        string placeholder, string icone,
        int x, int y, int width,
        out TextBox caixa, out PictureBox iconePic,
        bool senha = false, Action? onClickIcone = null)
    {
        var painel = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(width, 40),
            BackColor = Color.White,
            Padding = new Padding(1),
            Cursor = Cursors.IBeam
        };

        var txt = new TextBox
        {
            Font = new Font("Segoe UI", 11f),
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Color.Black,
            PlaceholderText = placeholder,
            UseSystemPasswordChar = senha,
            Location = new Point(12, 11),
            Width = width - 48
        };

        var pic = Icons.Criar(icone, 20, Color.FromArgb(96, 103, 112));
        pic.Location = new Point(width - 20 - 10, 10);
        pic.Anchor = AnchorStyles.Right | AnchorStyles.Top;

        painel.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var cor = txt.Focused ? Color.FromArgb(24, 119, 242) : Color.FromArgb(221, 223, 226);
            using var path = UiKit.RoundedPath(
                new Rectangle(0, 0, painel.Width - 1, painel.Height - 1), 6);
            using var p = new Pen(cor, txt.Focused ? 1.6f : 1f);
            e.Graphics.DrawPath(p, path);
        };

        txt.GotFocus  += (_, _) => painel.Invalidate();
        txt.LostFocus += (_, _) => painel.Invalidate();
        painel.Click  += (_, _) => txt.Focus();

        if (onClickIcone != null)
        {
            pic.Cursor = Cursors.Hand;
            pic.Click += (_, _) => onClickIcone();
        }
        else pic.Click += (_, _) => txt.Focus();

        painel.Controls.Add(txt);
        painel.Controls.Add(pic);
        pic.BringToFront();

        caixa = txt;
        iconePic = pic;
        return painel;
    }
}