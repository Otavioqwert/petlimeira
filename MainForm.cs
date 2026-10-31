using System.Drawing;
using PetLimeira.Forms.Agendamento;
using PetLimeira.Forms.Ajuda;
using PetLimeira.Forms.Cadastro;
using PetLimeira.Forms.Database;
using PetLimeira.Forms.Sobre;
using PetLimeira.Forms.Usuarios;
using PetLimeira.UI;

namespace PetLimeira.Forms;

public sealed class MainForm : Form
{
    private readonly ToolStripStatusLabel _statusBanco = new();
    private readonly System.Windows.Forms.Timer _timerBanco = new() { Interval = 30_000 };

    public MainForm()
    {
        Text = "PetLimeira — Gestão de Pet Shop";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1050, 680);
        MinimumSize = new Size(900, 580);
        BackColor = UiKit.Background;
        Font = UiKit.FontBody;
        DoubleBuffered = true;

        // ⚠️ ORDEM IMPORTA:
        //   Controls.Add(Fill)  → primeiro
        //   Controls.Add(Top)   → depois
        //   Controls.Add(Bottom)→ por último
        Controls.Add(ConstruirBemVindo());

        var menu = ConstruirMenu();
        MainMenuStrip = menu;
        Controls.Add(menu);

        Controls.Add(ConstruirStatus());

        _timerBanco.Tick += (_, _) => VerificarBanco(mostrarMensagem: false);
        _timerBanco.Start();

        Shown += (_, _) => VerificarBanco(mostrarMensagem: false);
    }

    // ─────────────────────────────────────────────────
    //  Boas-vindas
    // ─────────────────────────────────────────────────
    private static Control ConstruirBemVindo()
    {
        var fundo = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiKit.Surface
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));

        var logo = new PictureBox
        {
            Size = new Size(140, 140),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Anchor = AnchorStyles.None,
            Image = Icons.PawLogo(280, UiKit.Primary, Color.White)
        };
        layout.Controls.Add(logo, 0, 1);

        var titulo = new Label
        {
            Text = "PetLimeira",
            Font = new Font("Segoe UI", 30f, FontStyle.Bold),
            ForeColor = UiKit.TextPrimary,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            BackColor = Color.Transparent
        };
        layout.Controls.Add(titulo, 0, 2);

        var subtitulo = new Label
        {
            Text = "Sistema de gestão para pet shop",
            Font = new Font("Segoe UI", 12f),
            ForeColor = UiKit.TextSecondary,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 6, 0, 0)
        };
        layout.Controls.Add(subtitulo, 0, 3);

        fundo.Controls.Add(layout);
        return fundo;
    }

    // ─────────────────────────────────────────────────
    //  Menu
    // ─────────────────────────────────────────────────
    private static MenuStrip ConstruirMenu()
    {
        var menu = new MenuStrip
        {
            BackColor = UiKit.Surface,
            ForeColor = UiKit.TextPrimary,
            Padding = new Padding(8, 3, 0, 3)
        };

        menu.Items.AddRange(new ToolStripItem[]
        {
            Menu("Cadastro", new ToolStripItem[]
            {
                Item("Clientes",     () => new ClientesForm()),
                Item("Pets",         () => new PetsForms()),
                Item("Estoque",      () => new EstoqueForm()),
                Item("Fornecedores", () => new FornecedoresForm()),
                Item("Serviços",     () => new ServicosForm()),
            }),
            Menu("Agendamento", new ToolStripItem[]
            {
                Item("Consultas / Agendamentos", () => new ConsultasForm()),
                Item("Funcionários",             () => new FuncionariosForm()),
            }),
            Menu("Database", new ToolStripItem[]
            {
                Item("Importar CSV", () => new ImportarForm()),
                Item("Exportar CSV", () => new ExportarForm()),
                Item("Backup",       () => new BackupForm()),
            }),
            Menu("Sistema", new ToolStripItem[]
            {
                Item("Usuários do sistema", () => new UsuariosForm()),
            }),
            Item("Ajuda", () => new AjudaForm()),
            Item("Sobre", () => new SobreForm()),
        });

        return menu;
    }

    private static ToolStripMenuItem Menu(string texto, ToolStripItem[] filhos)
    {
        var item = new ToolStripMenuItem(texto);
        item.DropDownItems.AddRange(filhos);
        return item;
    }

    private static ToolStripMenuItem Item(string texto, Func<Form> criar)
    {
        var item = new ToolStripMenuItem(texto);
        item.Click += (_, _) =>
        {
            using var f = criar();
            f.ShowDialog();
        };
        return item;
    }

    // ─────────────────────────────────────────────────
    //  StatusStrip
    // ─────────────────────────────────────────────────
    private StatusStrip ConstruirStatus()
    {
        var strip = new StatusStrip
        {
            BackColor = UiKit.SurfaceAlt,
            ForeColor = UiKit.TextSecondary,
            SizingGrip = false
        };

        _statusBanco.Text = "● Verificando banco...";
        _statusBanco.ForeColor = UiKit.TextMuted;
        _statusBanco.Spring = true;
        _statusBanco.TextAlign = ContentAlignment.MiddleLeft;

        var btnVerificar = new ToolStripButton("Verificar agora")
        {
            ForeColor = UiKit.Primary
        };
        btnVerificar.Click += (_, _) => VerificarBanco(mostrarMensagem: true);

        strip.Items.Add(_statusBanco);
        strip.Items.Add(btnVerificar);
        return strip;
    }

    // ─────────────────────────────────────────────────
    //  Banco
    // ─────────────────────────────────────────────────
    private void VerificarBanco(bool mostrarMensagem)
    {
        _statusBanco.Text = "● Verificando...";
        _statusBanco.ForeColor = UiKit.TextMuted;

        string mensagem = "";
        bool ok;
        try
        {
            ok = PetLimeira.Data.Database.TestarConexao(out mensagem);
        }
        catch (Exception ex)
        {
            ok = false;
            mensagem = ex.Message;
        }

        _statusBanco.Text = ok ? "● Banco: conectado" : "● Banco: desconectado";
        _statusBanco.ForeColor = ok ? UiKit.Success : UiKit.Danger;

        if (!mostrarMensagem) return;

        MessageBox.Show(
            this,
            string.IsNullOrWhiteSpace(mensagem)
                ? (ok ? "Conexão OK." : "Sem detalhes do erro.")
                : mensagem,
            "Banco de dados",
            MessageBoxButtons.OK,
            ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
    }
}