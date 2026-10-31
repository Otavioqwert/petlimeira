using PetLimeira.Forms.Usuarios;
using PetLimeira.Models;
using PetLimeira.Services;
using PetLimeira.UI;
using Db = PetLimeira.Data.Database;

namespace PetLimeira.Forms.Login;

public sealed class LoginFormClaro : Form
{
    private readonly TextBox    _usuario;
    private readonly TextBox    _senha;
    private readonly PictureBox _olho;
    private readonly Label      _status;
    private bool _senhaVisivel;

    public Usuario? UsuarioAutenticado { get; private set; }

    public LoginFormClaro()
    {
        Text = "Acesso ao Sistema";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 640);
        BackColor = UiKit.Surface;
        Font = UiKit.FontBody;
        Icon = SystemIcons.Shield;
        AutoScaleMode = AutoScaleMode.Font;

        const int left = 40;
        const int width = 340;

        // ── Logo ───────────────────────────────────────
        var logo = new PictureBox
        {
            Size = new Size(96, 96),
            Location = new Point((ClientSize.Width - 96) / 2, 40),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Image = Icons.PawLogo(192, UiKit.Primary, Color.White)
        };
        Controls.Add(logo);

        Controls.Add(new Label
        {
            Text = "Bem-vindo",
            Font = UiKit.FontH1,
            ForeColor = UiKit.TextPrimary,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(left, 152),
            Size = new Size(width, 42)
        });

        Controls.Add(new Label
        {
            Text = "Acesse com sua conta para continuar",
            Font = UiKit.FontSmall,
            ForeColor = UiKit.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(left, 196),
            Size = new Size(width, 22)
        });

        // ── Usuário ────────────────────────────────────
        Controls.Add(Rotulo("Usuário", left, 240));
        var painelUsuario = Campo(
            "Digite seu usuário", "user.png",
            left, 262, width,
            out _usuario, out _, senha: false, onClickIcone: null);
        Controls.Add(painelUsuario);

        // ── Senha ──────────────────────────────────────
        Controls.Add(Rotulo("Senha", left, 312));
        var painelSenha = Campo(
            "Digite sua senha", "eye_close.png",
            left, 334, width,
            out _senha, out _olho, senha: true,
            onClickIcone: AlternarVisibilidadeSenha);
        Controls.Add(painelSenha);

        // ── Status ─────────────────────────────────────
        _status = new Label
        {
            Text = "",
            Font = UiKit.FontSmall,
            ForeColor = UiKit.Danger,
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(left, 380),
            Size = new Size(width, 20)
        };
        Controls.Add(_status);

        // ── Botões ─────────────────────────────────────
        var btnEntrar = new ModernButton
        {
            Text = "Entrar",
            Estilo = ModernButtonStyle.Primary,
            Location = new Point(left, 410),
            Size = new Size(width, 44)
        };
        btnEntrar.Click += (_, _) => TentarEntrar();
        Controls.Add(btnEntrar);

        var btnCancelar = new ModernButton
        {
            Text = "Cancelar",
            Estilo = ModernButtonStyle.Secondary,
            Location = new Point(left, 464),
            Size = new Size(width, 44)
        };
        btnCancelar.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        Controls.Add(btnCancelar);

        // ── Link: criar conta ──────────────────────────
        var lblSemConta = new Label
        {
            Text = "Não tem conta?",
            Font = UiKit.FontSmall,
            ForeColor = UiKit.TextMuted,
            TextAlign = ContentAlignment.MiddleRight,
            Location = new Point(left, 524),
            Size = new Size(180, 24)
        };
        Controls.Add(lblSemConta);

        var lnkCriar = new LinkLabel
        {
            Text = "Criar uma",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            LinkColor = UiKit.Primary,
            ActiveLinkColor = UiKit.PrimaryHover,
            VisitedLinkColor = UiKit.Primary,
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(left + 182, 524),
            Size = new Size(158, 24),
            Cursor = Cursors.Hand
        };
        lnkCriar.LinkClicked += (_, _) => AbrirCadastro();
        Controls.Add(lnkCriar);

        AcceptButton = btnEntrar;
        CancelButton = btnCancelar;
        Shown += (_, _) => _usuario.Focus();
    }

    // ─────────────────────────────────────────────────
    //  Cadastro
    // ─────────────────────────────────────────────────
    private void AbrirCadastro()
    {
        using var f = new UsuariosForm();
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            // Deixa pronto pra logar com o usuário recém-criado.
            _usuario.Clear();
            _senha.Clear();
            _usuario.Focus();
        }
    }

    // ─────────────────────────────────────────────────
    //  Helpers de UI
    // ─────────────────────────────────────────────────
    private static Label Rotulo(string texto, int x, int y) => new()
    {
        Text = texto,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        ForeColor = UiKit.TextSecondary,
        Location = new Point(x, y),
        Size = new Size(340, 18)
    };

    private static Panel Campo(
        string placeholder,
        string icone,
        int x, int y, int width,
        out TextBox caixa,
        out PictureBox iconePic,
        bool senha = false,
        Action? onClickIcone = null)
    {
        // ⚠️ Não capture `out` em lambda: usa locals e só atribui no fim.
        var painel = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(width, 40),
            BackColor = UiKit.Surface,
            Padding = new Padding(1),
            Cursor = Cursors.IBeam
        };

        var txt = new TextBox
        {
            Font = new Font("Segoe UI", 11f),
            BorderStyle = BorderStyle.None,
            BackColor = UiKit.Surface,
            ForeColor = UiKit.TextPrimary,
            PlaceholderText = placeholder,
            UseSystemPasswordChar = senha,
            Location = new Point(12, 11),
            Width = width - 48
        };

        var pic = Icons.Criar(icone, 20, UiKit.TextSecondary);
        pic.Location = new Point(width - 20 - 10, 10);
        pic.Anchor = AnchorStyles.Right | AnchorStyles.Top;

        painel.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            bool foco = txt.Focused;
            var cor = foco ? UiKit.BorderFocus : UiKit.BorderLight;
            using var path = UiKit.RoundedPath(
                new Rectangle(0, 0, painel.Width - 1, painel.Height - 1), 6);
            using var p = new Pen(cor, foco ? 1.6f : 1f);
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
        else
        {
            pic.Click += (_, _) => txt.Focus();
        }

        painel.Controls.Add(txt);
        painel.Controls.Add(pic);
        pic.BringToFront();

        caixa = txt;
        iconePic = pic;
        return painel;
    }

    // ─────────────────────────────────────────────────
    //  Senha
    // ─────────────────────────────────────────────────
    private void AlternarVisibilidadeSenha()
    {
        _senhaVisivel = !_senhaVisivel;
        int pos = _senha.SelectionStart;
        _senha.UseSystemPasswordChar = !_senhaVisivel;
        _senha.SelectionStart = pos;
        _senha.Focus();

        var novo = Icons.Load(_senhaVisivel ? "eye_open.png" : "eye_close.png");
        _olho.Image?.Dispose();
        if (novo != null) _olho.Image = novo;
        else
        {
            _olho.Tag = _senhaVisivel ? "eye_open" : "eye_close";
            _olho.Invalidate();
        }
    }

    // ─────────────────────────────────────────────────
    //  Login
    // ─────────────────────────────────────────────────
    private void TentarEntrar()
    {
        var login = _usuario.Text.Trim();
        var senha = _senha.Text;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(senha))
        {
            _status.Text = "Informe usuário e senha.";
            _usuario.Focus();
            return;
        }

        Usuario? usuario;
        try { usuario = Autenticar(login, senha); }
        catch (Exception ex)
        {
            _status.Text = "Falha ao consultar o banco.";
            MessageBox.Show(this, ex.Message, "Acesso ao Sistema",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (usuario is null)
        {
            _status.Text = "Usuário ou senha inválidos.";
            _senha.Clear();
            _senha.Focus();
            return;
        }

        _status.Text = "";
        UsuarioAutenticado = usuario;
        DialogResult = DialogResult.OK;
        Close();
    }

    private static Usuario? Autenticar(string login, string senha)
    {
        var senhaHash = HashService.Sha256(senha);

        using var connection = Db.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id_usuario, usuario, senha, ativo " +
            "FROM usuarios " +
            "WHERE usuario=@u AND senha=@s AND ativo=1 LIMIT 1";
        command.Parameters.AddWithValue("@u", login);
        command.Parameters.AddWithValue("@s", senhaHash);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        return new Usuario
        {
            id_usuario = reader.GetInt64(0),
            usuario    = reader.GetString(1),
            Senha      = reader.GetString(2),
            Ativo      = reader.GetBoolean(3)
        };
    }
}