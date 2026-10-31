using System.Data;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using PetLimeira.Data;
using PetLimeira.Services;

namespace PetLimeira.Forms;

public class CrudForm : Form
{
    private readonly DefinicaoCrud _definicao;
    private readonly CrudService _servico;
    private readonly DataGridView _grid = new();
    private readonly TextBox _pesquisa = new();
    private readonly Dictionary<string, Control> _campos = new();
    private Button? _botaoExcluir;
    private Button? _botaoSalvar;
    private Button? _botaoNovo;
    private Button? _botaoModoUsuario;
    private Label? _tituloEditor;
    private bool _modoUsuario;
    private bool _modoNovo;
    private long? _idAtual;
    private long? _idBaseEditor;
    private Dictionary<string, object?> _valoresBaseEditor = new();
    private bool _carregandoDados;
    private DataTable? _dadosUltimoCarregamento;
    private bool _mostrarReciclados;
    private Label _cabecalhoDados = null!;
    private readonly ToolTip _tooltipCelula = new();
    private readonly System.Windows.Forms.Timer _timerTooltip = new() { Interval = 500 };
    private readonly System.Windows.Forms.Timer _timerPesquisa = new() { Interval = 300 };
    private int _celulaHoverLinha = -1;
    private int _celulaHoverColuna = -1;
    private readonly Label _indicadorStatus = new()
    {
        Text = "● Dados carregados",
        AutoSize = true,
        Font = new Font("Segoe UI", 10, FontStyle.Bold),
        ForeColor = Color.Green,
        Margin = new Padding(10, 6, 4, 0)
    };

    public CrudForm(DefinicaoCrud definicao)
    {
        _definicao = definicao;
        _servico = new CrudService(definicao);
        Text = definicao.Titulo;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 650);
        MinimumSize = new Size(820, 500);
        BackColor = Color.FromArgb(238, 238, 238);

        var barra = new Panel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        var acoes = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, Height = 34, WrapContents = false };
        acoes.Controls.Add(Botao("Importar CSV", (_, _) => Importar()));
        acoes.Controls.Add(Botao("Exportar CSV", (_, _) => Exportar()));
        acoes.Controls.Add(Botao("Gerar snapshot", (_, _) => GerarSnapshot()));
        acoes.Controls.Add(Botao("Reciclados", (_, _) => AlternarReciclados()));
        acoes.Controls.Add(_indicadorStatus);
        acoes.Controls.Add(new Label { Text = "Pesquisar:", AutoSize = true, Margin = new Padding(12, 8, 3, 0) });
        _pesquisa.Width = 220;
        _pesquisa.PlaceholderText = "Digite para filtrar";
        _pesquisa.TextChanged += (_, _) =>
        {
            _timerPesquisa.Stop();
            _timerPesquisa.Start();
        };
        _timerPesquisa.Tick += (_, _) =>
        {
            _timerPesquisa.Stop();
            AplicarFiltroLocal();
        };
        _pesquisa.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                _timerPesquisa.Stop();
                AplicarFiltroLocal();
                e.SuppressKeyPress = true;
            }
        };
        acoes.Controls.Add(_pesquisa);
        _botaoModoUsuario = Botao("Modo usuário", (_, _) => AlternarModoUsuario());
        _botaoModoUsuario.Dock = DockStyle.Right;
        _botaoModoUsuario.Margin = new Padding(8, 0, 0, 0);
        barra.Controls.Add(acoes);
        barra.Controls.Add(_botaoModoUsuario);
        Controls.Add(barra);

        var split = new SplitContainer { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 8) };
        split.Resize += (_, _) => AjustarDivisor(split);
        ConfigurarGrid();

        var painelDados = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };
        var cabecalhoDados = new Label
        {
            Dock = DockStyle.Top,
            Height = 54,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Color.FromArgb(225, 225, 225),
            Padding = new Padding(10, 6, 10, 6),
            Text = "Dados"
        };
        _cabecalhoDados = cabecalhoDados;
        painelDados.Controls.Add(_grid);
        painelDados.Controls.Add(cabecalhoDados);

        split.Panel1.Controls.Add(painelDados);
        split.Panel2.AutoScroll = true;
        split.Panel2.Controls.Add(CriarEditor());
        Controls.Add(split);
        Shown += (_, _) =>
        {
            CarregarDados();
            StatusPronto();
        };
    }

    private void DefinirStatus(string texto, Color cor)
    {
        if (IsDisposed) return;
        _indicadorStatus.Text = $"● {texto}";
        _indicadorStatus.ForeColor = cor;
    }

    private void StatusPronto() => DefinirStatus("Dados carregados", Color.Green);
    private void StatusAlterando() => DefinirStatus("Alterações não salvas", Color.Goldenrod);
    private void StatusSalvando() => DefinirStatus("Salvando...", Color.DarkOrange);
    private void StatusErro() => DefinirStatus("Erro / verificar dados", Color.Red);

    private static Button Botao(string texto, EventHandler acao)
    {
        var botao = new Button { Text = texto, AutoSize = true, Height = 30 };
        botao.Click += acao;
        return botao;
    }

    private static void AjustarDivisor(SplitContainer split)
    {
        if (split.ClientSize.Width < 300) return;
        var distancia = Math.Max(300, Math.Min(split.ClientSize.Width - 280, (int)(split.ClientSize.Width * .62)));
        if (split.SplitterDistance != distancia) split.SplitterDistance = distancia;
    }

    private void ConfigurarGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AutoGenerateColumns = true;
        _grid.ColumnHeadersVisible = true;
        _grid.ColumnHeadersHeight = 36;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            BackColor = Color.FromArgb(220, 220, 220),
            ForeColor = Color.Black,
            SelectionBackColor = Color.FromArgb(220, 220, 220),
            SelectionForeColor = Color.Black
        };
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _grid.ShowCellToolTips = false;
        _grid.MultiSelect = false;
        _grid.KeyDown += GridKeyDown;
        _grid.MouseMove += GridMouseMove;
        _grid.MouseLeave += (_, _) => OcultarTooltipCelula();
        _grid.CellMouseLeave += (_, _) => OcultarTooltipCelula();

        _timerTooltip.Tick += (_, _) => MostrarTooltipCelula();
        _tooltipCelula.AutoPopDelay = 30000;
        _tooltipCelula.InitialDelay = 0;
        _tooltipCelula.ReshowDelay = 0;
        _tooltipCelula.ShowAlways = true;
        _grid.BackgroundColor = Color.FromArgb(165, 165, 165);
        _grid.SelectionChanged += (_, _) => { if (!_carregandoDados) PreencherEditor(); };
    }

    private Control CriarEditor()
    {
        var painel = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(10) };
        _tituloEditor = new Label { Text = $"Gerenciar / Editar {_definicao.Titulo}", Font = new Font(Font, FontStyle.Bold), AutoSize = true };
        painel.Controls.Add(_tituloEditor);
        painel.Controls.Add(new Label { Text = "Preencha os campos obrigatórios antes de salvar.", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(0, 4, 0, 8) });
        foreach (var campo in _definicao.Campos)
        {
            var controle = CriarControle(campo);
            _campos[campo.Nome] = controle;
            MarcarAlteracaoQuandoEditar(controle);
            painel.Controls.Add(new Label { Text = campo.Obrigatorio ? $"{campo.Rotulo}: *" : $"{campo.Rotulo}:", AutoSize = true, Margin = new Padding(0, 5, 0, 2) });
            controle.Dock = DockStyle.Top;
            painel.Controls.Add(controle);
        }

        // ◀ NOVO: depois que todos os controles existem, conecta dependências
        // (filtro pai→filho e auto-preenchimento).
        ConfigurarDependenciasDeCampos();

        _botaoSalvar = Botao("Salvar Alterações", (_, _) => Salvar());
        _botaoNovo = Botao("Novo", (_, _) => Limpar());
        _botaoExcluir = Botao("Excluir", (_, _) => Excluir());
        painel.Controls.Add(_botaoSalvar);
        painel.Controls.Add(_botaoNovo);
        painel.Controls.Add(_botaoExcluir);
        return painel;
    }

    private void MarcarAlteracaoQuandoEditar(Control controle)
    {
        void Alterou()
        {
            if (!_carregandoDados)
            {
                StatusAlterando();
            }
        }

        switch (controle)
        {
            case TextBox texto:
                texto.TextChanged += (_, _) => Alterou();
                break;
            case NumericUpDown numero:
                numero.ValueChanged += (_, _) => Alterou();
                break;
            case DateTimePicker data:
                data.ValueChanged += (_, _) => Alterou();
                if (data.ShowCheckBox)
                    data.MouseUp += (_, _) => Alterou();
                break;
            case ComboBox combo:
                combo.SelectedIndexChanged += (_, _) => Alterou();
                break;
        }
    }

    private static ComboBox CriarComboBox(CampoCrud campo)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList
        };

        combo.Items.AddRange((campo.Opcoes ?? Array.Empty<string>()).Cast<object>().ToArray());
        combo.SelectedIndex = -1;
        return combo;
    }

    // ─── ComboBox de chave estrangeira (ex.: tutor do pet) ───
    private sealed class ComboRegistro : ComboBox
    {
        public ComboRegistro() => DropDownStyle = ComboBoxStyle.DropDownList;
    }

    private sealed record OpcaoRegistro(long Id, string Texto)
    {
        public override string ToString() => Texto;
    }

    // ◀ NOVO: agora é de instância (usa _definicao p/ mensagem de placeholder).
    private ComboBox CriarComboRegistro(CampoCrud campo)
    {
        var combo = new ComboRegistro();
        CarregarOpcoesRegistro(combo, campo);
        return combo;
    }

    /// <summary>
    /// Carrega/recarrega as opções de um ComboRegistro.
    /// <para>
    /// <paramref name="filtroId"/> só faz sentido quando o campo declara
    /// <c>FiltroColuna</c>: nesse caso, se o pai estiver vazio, mostramos
    /// o item-placeholder e não listamos nada.
    /// </para>
    /// </summary>
    private void CarregarOpcoesRegistro(ComboRegistro combo, CampoCrud campo, long? filtroId = null)   // ◀ NOVO: não é mais static
    {
        var temFiltro = !string.IsNullOrWhiteSpace(campo.FiltroColuna);

        // ◀ NOVO: campo dependente sem o pai escolhido → placeholder.
        if (temFiltro && (filtroId is null or <= 0))
        {
            var rotuloPai = _definicao.Campos
                .FirstOrDefault(c => string.Equals(c.Nome, campo.FiltroDependeDe, StringComparison.OrdinalIgnoreCase))
                ?.Rotulo ?? "registro pai";

            combo.Items.Clear();
            combo.Items.Add(new OpcaoRegistro(0, $"(selecione {rotuloPai} primeiro)"));
            combo.SelectedIndex = 0;
            return;
        }

        var idSelecionado = (combo.SelectedItem as OpcaoRegistro)?.Id;
        combo.Items.Clear();

        try
        {
            if (string.IsNullOrWhiteSpace(campo.TabelaOrigem) || string.IsNullOrWhiteSpace(campo.ColunaTexto))
                throw new InvalidOperationException(
                    $"O campo '{campo.Rotulo}' não informa TabelaOrigem/ColunaTexto.");

            var colunaId = string.IsNullOrWhiteSpace(campo.ColunaId) ? campo.Nome : campo.ColunaId!;
            var tabela = PetLimeira.Data.Database.ListarTabela(campo.TabelaOrigem!);

            if (!tabela.Columns.Contains(colunaId) || !tabela.Columns.Contains(campo.ColunaTexto!))
                throw new InvalidDataException(
                    $"A tabela '{campo.TabelaOrigem}' não possui as colunas '{colunaId}' / '{campo.ColunaTexto}'.");

            if (temFiltro && filtroId.HasValue && !tabela.Columns.Contains(campo.FiltroColuna!))
                throw new InvalidDataException(
                    $"A tabela '{campo.TabelaOrigem}' não possui a coluna de filtro '{campo.FiltroColuna}'.");

            var opcoes = new List<OpcaoRegistro>();
            foreach (DataRow linha in tabela.Rows)
            {
                // Exclusão lógica: só ativos entram no ComboBox.
                if (tabela.Columns.Contains("ativo"))
                {
                    var ativo = linha["ativo"] != DBNull.Value &&
                                Convert.ToInt32(linha["ativo"], CultureInfo.InvariantCulture) == 1;
                    if (!ativo) continue;
                }

                // ◀ NOVO: filtro pai→filho (ex.: pets do cliente escolhido).
                if (temFiltro && filtroId.HasValue)
                {
                    if (linha[campo.FiltroColuna!] == DBNull.Value) continue;
                    if (!long.TryParse(Convert.ToString(linha[campo.FiltroColuna!], CultureInfo.InvariantCulture), out var fk))
                        continue;
                    if (fk != filtroId.Value) continue;
                }

                if (linha[colunaId] == DBNull.Value) continue;
                if (!long.TryParse(Convert.ToString(linha[colunaId], CultureInfo.InvariantCulture), out var id))
                    continue;

                var texto = Convert.ToString(linha[campo.ColunaTexto!], CultureInfo.CurrentCulture)?.Trim() ?? "";
                if (texto.Length == 0) texto = $"(sem {campo.ColunaTexto} — ID {id})";
                opcoes.Add(new OpcaoRegistro(id, texto));
            }

            // Nomes repetidos ganham o ID para o usuário distinguir.
            var repetidos = opcoes
                .GroupBy(o => o.Texto, StringComparer.CurrentCultureIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToHashSet(StringComparer.CurrentCultureIgnoreCase);

            for (var i = 0; i < opcoes.Count; i++)
                if (repetidos.Contains(opcoes[i].Texto))
                    opcoes[i] = opcoes[i] with { Texto = $"{opcoes[i].Texto} (ID {opcoes[i].Id})" };

            opcoes.Sort((a, b) => string.Compare(a.Texto, b.Texto, CultureInfo.GetCultureInfo("pt-BR"), CompareOptions.None));
            foreach (var opcao in opcoes)
                combo.Items.Add(opcao);

            if (opcoes.Count == 0)
            {
                var msg = temFiltro && filtroId.HasValue
                    ? $"(nenhum registro para este {_definicao.Campos.FirstOrDefault(c => string.Equals(c.Nome, campo.FiltroDependeDe, StringComparison.OrdinalIgnoreCase))?.Rotulo ?? "pai"})"
                    : $"(nenhum registro em {campo.TabelaOrigem})";
                combo.Items.Add(new OpcaoRegistro(0, msg));
            }

            if (idSelecionado is long idSelecionadoValor)
                SelecionarOpcao(combo, idSelecionadoValor);
        }
        catch (Exception erro)
        {
            combo.Items.Add(new OpcaoRegistro(0, $"⚠ Falha ao carregar: {erro.Message}"));
        }
    }

    private static bool SelecionarOpcao(ComboRegistro combo, long id)
    {
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is not OpcaoRegistro opcao || opcao.Id != id) continue;
            combo.SelectedIndex = i;
            return true;
        }
        return false;
    }

    // ◀ NOVO: conexão de dependências (filtro pai→filho e auto-preenchimento).
    private void ConfigurarDependenciasDeCampos()
    {
        foreach (var campo in _definicao.Campos)
        {
            // (A) Filtro dependente: recarrega o filho quando o pai muda.
            if (!string.IsNullOrWhiteSpace(campo.FiltroDependeDe)
                && !string.IsNullOrWhiteSpace(campo.FiltroColuna))
            {
                if (!_campos.TryGetValue(campo.Nome, out var cFilho) || cFilho is not ComboRegistro comboFilho) continue;
                if (!_campos.TryGetValue(campo.FiltroDependeDe, out var cPai) || cPai is not ComboRegistro comboPai) continue;

                comboPai.SelectedIndexChanged += (_, _) =>
                {
                    if (_carregandoDados) return;

                    var pid = (comboPai.SelectedItem as OpcaoRegistro)?.Id;
                    CarregarOpcoesRegistro(comboFilho, campo, pid is > 0 ? pid : null);
                };
            }

            // (B) Auto-preenchimento: quando a origem muda, copia a coluna alvo.
            if (!string.IsNullOrWhiteSpace(campo.PreencherCampo)
                && !string.IsNullOrWhiteSpace(campo.PreencherColuna))
            {
                if (!_campos.TryGetValue(campo.Nome, out var cOrigem) || cOrigem is not ComboRegistro comboOrigem) continue;
                if (!_campos.TryGetValue(campo.PreencherCampo, out var cDestino)) continue;
                if (string.IsNullOrWhiteSpace(campo.TabelaOrigem)) continue;

                var tabelaOrigem = campo.TabelaOrigem!;
                var colunaId = string.IsNullOrWhiteSpace(campo.ColunaId) ? campo.Nome : campo.ColunaId!;
                var colunaAlvo = campo.PreencherColuna!;
                var destino = cDestino;

                comboOrigem.SelectedIndexChanged += (_, _) =>
                {
                    if (_carregandoDados) return;

                    var oid = (comboOrigem.SelectedItem as OpcaoRegistro)?.Id;
                    if (oid is null or <= 0) return;

                    var valor = BuscarValorRegistro(tabelaOrigem, colunaId, oid.Value, colunaAlvo);
                    if (valor is null) return;

                    DefinirValor(destino, valor);
                    StatusAlterando();
                };
            }
        }
    }

    /// <summary>
    /// Reaplica o filtro dos combos dependentes com base no que está
    /// selecionado agora. Chamado após preencher/limpar o editor.
    /// </summary>
    private void ReaplicarFiltrosDependentes()   // ◀ NOVO
    {
        var anterior = _carregandoDados;
        _carregandoDados = true;
        try
        {
            foreach (var campo in _definicao.Campos)
            {
                if (campo.Tipo != TipoCampo.SelecaoRegistro) continue;
                if (string.IsNullOrWhiteSpace(campo.FiltroDependeDe)) continue;
                if (string.IsNullOrWhiteSpace(campo.FiltroColuna)) continue;

                if (!_campos.TryGetValue(campo.Nome, out var cFilho) || cFilho is not ComboRegistro comboFilho) continue;
                if (!_campos.TryGetValue(campo.FiltroDependeDe, out var cPai) || cPai is not ComboRegistro comboPai) continue;

                var pid = (comboPai.SelectedItem as OpcaoRegistro)?.Id;
                CarregarOpcoesRegistro(comboFilho, campo, pid is > 0 ? pid : null);
            }
        }
        finally
        {
            _carregandoDados = anterior;
        }
    }

    /// <summary>Lê, em uma tabela JSON, a coluna <paramref name="colunaAlvo"/> do registro <paramref name="id"/>.</summary>
    private static object? BuscarValorRegistro(string tabelaNome, string colunaId, long id, string colunaAlvo)   // ◀ NOVO
    {
        var tabela = PetLimeira.Data.Database.ListarTabela(tabelaNome);
        if (!tabela.Columns.Contains(colunaId) || !tabela.Columns.Contains(colunaAlvo)) return null;

        foreach (DataRow linha in tabela.Rows)
        {
            if (linha[colunaId] == DBNull.Value) continue;
            if (!long.TryParse(Convert.ToString(linha[colunaId], CultureInfo.InvariantCulture), out var rid)) continue;
            if (rid != id) continue;

            return linha[colunaAlvo] == DBNull.Value ? null : linha[colunaAlvo];
        }
        return null;
    }

    /// <summary>Recarrega os ComboBox de registros após "Atualizar aplicação".</summary>
    private void RecarregarSelecoesDeRegistro()
    {
        // ◀ NOVO: guard para não disparar handler pai→filho durante o reload.
        var anterior = _carregandoDados;
        _carregandoDados = true;
        try
        {
            foreach (var campo in _definicao.Campos.Where(c => c.Tipo == TipoCampo.SelecaoRegistro))
            {
                if (!_campos.TryGetValue(campo.Nome, out var controle) || controle is not ComboRegistro combo) continue;

                long? filtroId = null;
                if (!string.IsNullOrWhiteSpace(campo.FiltroDependeDe)
                    && !string.IsNullOrWhiteSpace(campo.FiltroColuna)
                    && _campos.TryGetValue(campo.FiltroDependeDe, out var cPai)
                    && cPai is ComboRegistro comboPai
                    && (comboPai.SelectedItem as OpcaoRegistro)?.Id is long pid && pid > 0)
                {
                    filtroId = pid;
                }

                CarregarOpcoesRegistro(combo, campo, filtroId);
            }
        }
        finally
        {
            _carregandoDados = anterior;
        }
    }

    // ◀ NOVO: não é mais static (CriarComboRegistro agora é de instância).
    private Control CriarControle(CampoCrud campo) => campo.Tipo switch
    {
        TipoCampo.Data => new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true },
        TipoCampo.DataHora => new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy HH:mm", ShowUpDown = true },
        TipoCampo.Numero => new NumericUpDown { Minimum = campo.Minimo, Maximum = 999999999, DecimalPlaces = 0, ThousandsSeparator = false },
        TipoCampo.Decimal => new NumericUpDown { Minimum = campo.Minimo, Maximum = 999999999, DecimalPlaces = Math.Clamp(campo.Decimais, 0, 4), Increment = campo.Decimais >= 3 ? .001m : .01m },
        TipoCampo.TextoLongo => new TextBox { Multiline = true, Height = 70, ScrollBars = ScrollBars.Vertical, PlaceholderText = campo.Rotulo },
        TipoCampo.Selecao => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DataSource = (campo.Opcoes ?? Array.Empty<string>()).ToList() },
        TipoCampo.SelecaoRegistro => CriarComboRegistro(campo),
        _ => new TextBox { PlaceholderText = campo.Rotulo }
    };

    private void CarregarDados(long? selecionarId = null)
    {
        try
        {
            _carregandoDados = true;
            _dadosUltimoCarregamento = _servico.Listar();
            _idAtual = null;
            AplicarFiltroLocal();
        }
        catch (Exception erro) { MostrarErro("Dados da aplicação", erro); }
        finally { _carregandoDados = false; }

        if (selecionarId is long id)
            SelecionarIdNoGrid(id);
        if (selecionarId is long idSelecionado)
            PreencherPorId(idSelecionado);
    }

    private void AplicarFiltroLocal()
    {
        if (_dadosUltimoCarregamento is null) return;

        _carregandoDados = true;
        try
        {
            var fonte = _dadosUltimoCarregamento;
            var filtrada = fonte.Clone();

            var termo = Normalizar(_pesquisa.Text?.Trim() ?? string.Empty);
            var temTermo = termo.Length > 0;

            var camposPesquisaveis = _definicao.Campos
                .Select(c => c.Nome)
                .Where(nome => fonte.Columns.Contains(nome))
                .ToArray();

            foreach (DataRow linha in fonte.Rows)
            {
                if (fonte.Columns.Contains("ativo"))
                {
                    var ativo = linha["ativo"] != DBNull.Value &&
                                Convert.ToInt32(linha["ativo"], CultureInfo.InvariantCulture) == 1;
                    if ((_mostrarReciclados && ativo) || (!_mostrarReciclados && !ativo))
                        continue;
                }

                if (!temTermo)
                {
                    filtrada.ImportRow(linha);
                    continue;
                }

                var encontrou = false;
                foreach (var nome in camposPesquisaveis)
                {
                    var valor = linha[nome];
                    if (valor is null || valor == DBNull.Value) continue;

                    var texto = ConverterParaPesquisa(valor);
                    if (texto.Length == 0) continue;

                    if (Normalizar(texto).Contains(termo, StringComparison.Ordinal))
                    {
                        encontrou = true;
                        break;
                    }
                }

                if (encontrou)
                    filtrada.ImportRow(linha);
            }

            _grid.DataSource = filtrada;
            ConfigurarCabecalhosDasColunas();
            AtualizarCabecalhoDados(filtrada);
            OcultarColunaAtivo();
            _grid.ClearSelection();
            _grid.CurrentCell = null;
        }
        finally
        {
            _carregandoDados = false;
        }
    }

    private void ConfigurarCabecalhosDasColunas()
    {
        foreach (DataGridViewColumn coluna in _grid.Columns)
        {
            var definicao = _definicao.Campos.FirstOrDefault(c =>
                string.Equals(c.Nome, coluna.DataPropertyName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Nome, coluna.Name, StringComparison.OrdinalIgnoreCase));

            coluna.HeaderText = definicao is not null
                ? $"{definicao.Rotulo} ({coluna.DataPropertyName})"
                : coluna.DataPropertyName;

            coluna.HeaderCell.ToolTipText = coluna.DataPropertyName;
        }
    }

    private void AtualizarCabecalhoDados(DataTable tabela)
    {
        var modo = _mostrarReciclados ? "Reciclados — ativado = 0" : "Ativos — ativado = 1";

        var termo = _pesquisa.Text?.Trim() ?? string.Empty;
        var filtro = string.IsNullOrEmpty(termo)
            ? string.Empty
            : $"  |  Filtro: \"{termo}\"";

        var total = _dadosUltimoCarregamento?.Rows.Count ?? 0;
        var exibidos = tabela.Rows.Count;
        var contagem = total == exibidos
            ? $"{exibidos} registro(s)"
            : $"{exibidos} de {total} registro(s)";

        _cabecalhoDados.Text =
            $"{_definicao.Titulo}  |  {modo}  |  {contagem}{filtro}";
    }

    private void OcultarColunaAtivo()
    {
        if (_grid.Columns.Contains("ativo"))
            _grid.Columns["ativo"].Visible = false;
    }

    private void SelecionarIdNoGrid(long id)
    {
        if (!_grid.Columns.Contains(_definicao.Chave)) return;
        foreach (DataGridViewRow linha in _grid.Rows)
        {
            if (linha.IsNewRow || linha.Cells[_definicao.Chave].Value is null) continue;
            if (Convert.ToInt64(linha.Cells[_definicao.Chave].Value, CultureInfo.InvariantCulture) != id) continue;
            var primeira = _grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.Visible);
            if (primeira is not null)
                _grid.CurrentCell = linha.Cells[primeira.Index];
            break;
        }
    }

    private void GridKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Control || e.KeyCode != Keys.C) return;

        var celula = _grid.CurrentCell;
        if (celula is null) return;

        var valor = celula.Value == null || celula.Value == DBNull.Value
            ? string.Empty
            : Convert.ToString(celula.Value, CultureInfo.CurrentCulture) ?? string.Empty;

        try
        {
            Clipboard.SetText(valor);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        catch (ExternalException)
        {
        }
    }

    private void GridMouseMove(object? sender, MouseEventArgs e)
    {
        var hit = _grid.HitTest(e.X, e.Y);
        if (hit.RowIndex < 0 || hit.ColumnIndex < 0)
        {
            OcultarTooltipCelula();
            return;
        }

        if (hit.RowIndex == _celulaHoverLinha && hit.ColumnIndex == _celulaHoverColuna)
            return;

        OcultarTooltipCelula();
        _celulaHoverLinha = hit.RowIndex;
        _celulaHoverColuna = hit.ColumnIndex;
        _timerTooltip.Start();
    }

    private void MostrarTooltipCelula()
    {
        _timerTooltip.Stop();

        if (_celulaHoverLinha < 0 || _celulaHoverColuna < 0 ||
            _celulaHoverLinha >= _grid.Rows.Count ||
            _celulaHoverColuna >= _grid.Columns.Count)
            return;

        var celula = _grid[_celulaHoverColuna, _celulaHoverLinha];
        var valor = celula.Value == null || celula.Value == DBNull.Value
            ? string.Empty
            : Convert.ToString(celula.Value, CultureInfo.CurrentCulture) ?? string.Empty;

        if (string.IsNullOrEmpty(valor)) return;

        var ponto = _grid.PointToClient(Cursor.Position);
        var hit = _grid.HitTest(ponto.X, ponto.Y);
        if (hit.RowIndex != _celulaHoverLinha || hit.ColumnIndex != _celulaHoverColuna)
        {
            OcultarTooltipCelula();
            return;
        }

        var retangulo = _grid.GetCellDisplayRectangle(_celulaHoverColuna, _celulaHoverLinha, true);
        var posicao = new Point(retangulo.Left + 4, retangulo.Bottom + 4);
        _tooltipCelula.Hide(_grid);
        _tooltipCelula.Show(valor, _grid, posicao, 30000);
    }

    private void OcultarTooltipCelula()
    {
        _timerTooltip.Stop();
        _tooltipCelula.Hide(_grid);
        _celulaHoverLinha = -1;
        _celulaHoverColuna = -1;
    }

    private void PreencherPorId(long id)
    {
        foreach (DataGridViewRow linha in _grid.Rows)
        {
            if (linha.IsNewRow || linha.Cells[_definicao.Chave].Value is null) continue;
            if (Convert.ToInt64(linha.Cells[_definicao.Chave].Value, CultureInfo.InvariantCulture) != id) continue;
            _idAtual = id;
            if (linha.DataBoundItem is DataRowView view)
            {
                // ◀ NOVO: guard durante o preenchimento; filtros aplicados depois.
                var anterior = _carregandoDados;
                _carregandoDados = true;
                try
                {
                    foreach (var campo in _definicao.Campos)
                        DefinirValor(_campos[campo.Nome], view[campo.Nome] == DBNull.Value ? null : view[campo.Nome]);
                }
                finally { _carregandoDados = anterior; }

                ReaplicarFiltrosDependentes();
                CapturarBaseDoEditor();
                _modoNovo = false;
                AtualizarEstadoEditorPorModo();
            }
            return;
        }
    }

    private void PreencherEditor()
    {
        if (_modoUsuario && _modoNovo) return;
        if (_grid.CurrentRow?.DataBoundItem is not DataRowView linha) return;
        _idAtual = Convert.ToInt64(linha[_definicao.Chave], CultureInfo.InvariantCulture);

        // ◀ NOVO: guard durante preenchimento; filtros aplicados depois.
        var anterior = _carregandoDados;
        _carregandoDados = true;
        try
        {
            foreach (var campo in _definicao.Campos)
                DefinirValor(_campos[campo.Nome], linha[campo.Nome] == DBNull.Value ? null : linha[campo.Nome]);
        }
        finally { _carregandoDados = anterior; }

        ReaplicarFiltrosDependentes();
        CapturarBaseDoEditor();
        _modoNovo = false;
        AtualizarEstadoEditorPorModo();
    }

    private void CapturarBaseDoEditor()
    {
        _valoresBaseEditor = new Dictionary<string, object?>();
        foreach (var campo in _definicao.Campos)
            _valoresBaseEditor[campo.Nome] = ObterValor(_campos[campo.Nome]);

        _idBaseEditor = _idAtual;

        StatusPronto();
    }

    private static bool ValoresIguaisEditor(object? a, object? b, TipoCampo tipo)
    {
        if (a is DBNull) a = null;
        if (b is DBNull) b = null;

        if (a is null || b is null)
            return a is null && b is null;

        if (tipo is TipoCampo.Numero or TipoCampo.Decimal)
        {
            if (decimal.TryParse(Convert.ToString(a, CultureInfo.InvariantCulture),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out var da) &&
                decimal.TryParse(Convert.ToString(b, CultureInfo.InvariantCulture),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out var db))
                return da == db;
        }

        if (tipo is TipoCampo.Data or TipoCampo.DataHora)
        {
            if (a is DateTime dta && b is DateTime dtb)
                return dta == dtb;
        }

        return string.Equals(
            Convert.ToString(a, CultureInfo.InvariantCulture),
            Convert.ToString(b, CultureInfo.InvariantCulture),
            StringComparison.Ordinal);
    }

    private Dictionary<string, object?> LerEditorAgora()
    {
        var valores = new Dictionary<string, object?>();
        foreach (var campo in _definicao.Campos)
            valores[campo.Nome] = ObterValor(_campos[campo.Nome]);
        return valores;
    }

    private List<string> DetectarCamposAlterados(
        IReadOnlyDictionary<string, object?> valores)
    {
        var alterados = new List<string>();

        foreach (var campo in _definicao.Campos)
        {
            _valoresBaseEditor.TryGetValue(campo.Nome, out var baseValor);
            valores.TryGetValue(campo.Nome, out var atualValor);

            if (!ValoresIguaisEditor(baseValor, atualValor, campo.Tipo))
                alterados.Add(campo.Nome);
        }

        return alterados;
    }

    private void AlternarModoUsuario()
    {
        _modoUsuario = !_modoUsuario;

        if (_botaoModoUsuario is not null)
            _botaoModoUsuario.Text = _modoUsuario ? "Modo administrador" : "Modo usuário";

        if (_tituloEditor is not null)
            _tituloEditor.Text = _modoUsuario
                ? $"Adicionar {_definicao.Titulo}"
                : $"Gerenciar / Editar {_definicao.Titulo}";

        if (_botaoExcluir is not null)
            _botaoExcluir.Visible = !_modoUsuario;

        if (_modoUsuario)
        {
            _modoNovo = true;
            Limpar();
        }
        else
        {
            DefinirEditorHabilitado(true);
            if (_botaoSalvar is not null)
            {
                _botaoSalvar.Visible = true;
                _botaoSalvar.Enabled = true;
                _botaoSalvar.Text = "Salvar Alterações";
            }
            if (_botaoNovo is not null)
                _botaoNovo.Enabled = true;
        }

        DefinirStatus(_modoUsuario ? "Modo usuário" : "Modo administrador",
            _modoUsuario ? Color.SteelBlue : Color.Green);
    }

    private void DefinirEditorHabilitado(bool habilitado)
    {
        foreach (var controle in _campos.Values)
            controle.Enabled = habilitado;
    }

    private void AtualizarEstadoEditorPorModo()
    {
        if (!_modoUsuario)
        {
            DefinirEditorHabilitado(true);
            if (_botaoSalvar is not null)
            {
                _botaoSalvar.Visible = true;
                _botaoSalvar.Enabled = true;
                _botaoSalvar.Text = "Salvar Alterações";
            }
            return;
        }

        var podeAdicionar = _modoNovo;
        DefinirEditorHabilitado(podeAdicionar);

        if (_botaoSalvar is not null)
        {
            _botaoSalvar.Visible = true;
            _botaoSalvar.Enabled = podeAdicionar;
            _botaoSalvar.Text = "Adicionar";
        }
    }

    private void AlternarReciclados()
    {
        if (!_definicao.ExclusaoLogica)
        {
            MessageBox.Show(this, "Esta tabela não utiliza exclusão lógica.", "Reciclados", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _mostrarReciclados = !_mostrarReciclados;
        if (_botaoExcluir is not null)
            _botaoExcluir.Text = _mostrarReciclados ? "Reativar" : "Excluir";
        AplicarFiltroLocal();
        DefinirStatus(_mostrarReciclados ? "Visualizando reciclados" : "Dados carregados", _mostrarReciclados ? Color.DarkOrange : Color.Green);
    }

    /// <summary>
    /// Gera o snapshot JSON (Data/petlimeira-reverso.json) a partir do MySQL.
    /// Opcional: serve para inspeção/diagnóstico. A tela lê direto do banco,
    /// então nada depende deste arquivo para funcionar.
    /// </summary>
    private async void GerarSnapshot()
    {
        try
        {
            StatusSalvando();
            var arquivo = await Task.Run(() => DatabaseSnapshotService.GerarJsonAsync());
            CarregarDados();
            RecarregarSelecoesDeRegistro();
            StatusPronto();

            MessageBox.Show(
                this,
                $"Snapshot gerado em:\n{arquivo}",
                "Gerar snapshot",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception erro)
        {
            StatusErro();
            MostrarErro("Não foi possível gerar o snapshot", erro);
        }
    }

    // ◀ TESTE: ponto de extensão para regras de negócio específicas da tela.
    // É executado ANTES da validação genérica de campos obrigatórios, o que
    // permite que a tela de produtos exiba as mensagens exatas previstas nos
    // critérios de aceitação (Regras 1–3). Retorna null quando não há erro.
    protected virtual string? ValidarRegrasDeNegocio(
        IReadOnlyDictionary<string, object?> valores,
        out string? campoFoco)
    {
        campoFoco = null;
        return null;
    }

    private void Salvar()
    {
        var valores = LerEditorAgora();
        var idParaSalvar = _idAtual;
        var criando = idParaSalvar is null;

        if (_modoUsuario && !criando)
        {
            StatusErro();
            MessageBox.Show(this,
                "No modo usuário, registros existentes não podem ser editados. Clique em 'Novo' para adicionar um registro.",
                "Modo usuário", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // ◀ TESTE: regras de negócio da tela (ex.: produto) antes de qualquer gravação.
        var erroRegra = ValidarRegrasDeNegocio(valores, out var campoFoco);
        if (erroRegra is not null)
        {
            StatusErro();
            MessageBox.Show(this, erroRegra, "Validação",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (campoFoco is not null && _campos.TryGetValue(campoFoco, out var controleFoco))
                controleFoco.Focus();
            return;
        }

        foreach (var campo in _definicao.Campos)
        {
            valores.TryGetValue(campo.Nome, out var valor);

            bool vazio = valor is null ||
                         valor == DBNull.Value ||
                         (valor is string texto && string.IsNullOrWhiteSpace(texto));

            if (campo.Obrigatorio &&
                (campo.Tipo == TipoCampo.Numero || campo.Tipo == TipoCampo.Decimal))
            {
                // ◀ TESTE: campos com AceitaZero aceitam 0 (ex.: estoque zerado = "sem
                // estoque") e só rejeitam valores negativos. Os demais mantêm "> que zero".
                if (valor is decimal numero) vazio = campo.AceitaZero ? numero < 0 : numero <= 0;
                else if (valor is long longo) vazio = campo.AceitaZero ? longo < 0 : longo <= 0;
                else if (valor is int inteiro) vazio = campo.AceitaZero ? inteiro < 0 : inteiro <= 0;
            }

            if (campo.Obrigatorio && vazio)
            {
                StatusErro();
                MessageBox.Show(
                    this,
                    $"O campo obrigatório '{campo.Rotulo}' está vazio ou inválido.",
                    "Validação",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                _campos[campo.Nome].Focus();
                return;
            }
        }

        var camposAlterados = criando
            ? _definicao.Campos.Select(c => c.Nome).ToList()
            : DetectarCamposAlterados(valores);

        if (!criando && camposAlterados.Count == 0)
        {
            StatusPronto();
            MessageBox.Show(
                this,
                $"Nenhuma alteração detectada no editor.\nID: {idParaSalvar}",
                "Salvar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        try
        {
            StatusSalvando();

            var resultado = _servico.SalvarEstado(
                valores,
                idParaSalvar,
                camposAlterados);

            if (criando)
                _pesquisa.Clear();

            // Recarrega do MySQL e mantém o foco no registro que acabou de ser salvo.
            _modoNovo = false;
            CarregarDados(resultado.Id);
            AtualizarEstadoEditorPorModo();

            var camposAlteradosTexto = string.Join(
                ", ",
                resultado.CamposAlterados.Select(nome =>
                    _definicao.Campos.FirstOrDefault(c =>
                        string.Equals(c.Nome, nome, StringComparison.OrdinalIgnoreCase))?.Rotulo
                    ?? nome));

            var mensagem = resultado.Criado
                ? _definicao.MensagemCriado ?? $"Registro adicionado: ID {resultado.Id}."
                : $"Registro atualizado: ID {resultado.Id}.{Environment.NewLine}Campos: {camposAlteradosTexto}.";

            MessageBox.Show(
                this,
                mensagem,
                "Salvar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception erro)
        {
            StatusErro();
            MostrarErro("Não foi possível salvar", erro);
        }
    }

    private void Excluir()
    {
        if (_idAtual is null) return;

        try
        {
            if (_mostrarReciclados)
            {
                if (MessageBox.Show(this, "Reativar este registro?", "Reativar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                _servico.Reativar(_idAtual.Value);
                CarregarDados();
                Limpar();
                return;
            }

            if (MessageBox.Show(this, "Excluir este registro? Ele será movido para Reciclados.", "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            _servico.Excluir(_idAtual.Value);
            CarregarDados();
            Limpar();
        }
        catch (Exception erro) { MostrarErro(_mostrarReciclados ? "Não foi possível reativar" : "Não foi possível excluir", erro); }
    }

    private void Limpar()
    {
        _carregandoDados = true;
        try
        {
            _idAtual = null;
            _idBaseEditor = null;
            _valoresBaseEditor.Clear();
            _modoNovo = true;

            _grid.ClearSelection();
            _grid.CurrentCell = null;

            foreach (var campo in _definicao.Campos)
                DefinirValor(_campos[campo.Nome], null);
        }
        finally
        {
            _carregandoDados = false;
        }

        // ◀ NOVO: com os campos vazios, força combos dependentes a
        // voltar ao estado "selecione o pai primeiro".
        ReaplicarFiltrosDependentes();

        AtualizarEstadoEditorPorModo();
        if (_modoUsuario && _botaoSalvar is not null)
        {
            _botaoSalvar.Visible = true;
            _botaoSalvar.Enabled = true;
            _botaoSalvar.Text = "Adicionar";
        }

        var primeiroCampo = _definicao.Campos
            .Select(c => _campos[c.Nome])
            .FirstOrDefault(c => c.Enabled && c.Visible);
        primeiroCampo?.Focus();
        StatusPronto();
    }

    private void Exportar()
    {
        using var dialogo = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"{_definicao.Tabela}.csv" };
        if (dialogo.ShowDialog(this) == DialogResult.OK && _grid.DataSource is DataTable tabela)
        {
            try { CsvCrudService.Exportar(dialogo.FileName, tabela, _definicao.Campos); }
            catch (Exception erro) { MostrarErro("Não foi possível exportar", erro); }
        }
    }

    private void Importar()
    {
        using var dialogo = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (dialogo.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var registros = new List<IReadOnlyDictionary<string, object?>>();

            foreach (var linha in CsvCrudService.Ler(dialogo.FileName))
            {
                var valores = _definicao.Campos
                    .Select((campo, indice) => new KeyValuePair<string, object?>(
                        campo.Nome,
                        indice < linha.Length && !string.IsNullOrWhiteSpace(linha[indice])
                            ? ConverterImportacao(campo, linha[indice])
                            : null))
                    .ToDictionary();

                foreach (var campo in _definicao.Campos.Where(x => x.Obrigatorio))
                {
                    if (!valores.TryGetValue(campo.Nome, out var v) || v is null)
                        throw new InvalidDataException(
                            $"O CSV contém uma linha sem o campo obrigatório '{campo.Rotulo}'.");
                }

                registros.Add(valores);
            }

            // Uma única transação: se qualquer linha falhar, nada é gravado.
            var total = _servico.InserirLote(registros);

            CarregarDados();
            MessageBox.Show(this, $"Importação concluída: {total} registro(s).", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception erro) { MostrarErro("Não foi possível importar", erro); }
    }

    private static object? ConverterImportacao(CampoCrud campo, string valor)
    {
        valor = valor.Trim();
        if (campo.Nome.StartsWith("id_", StringComparison.OrdinalIgnoreCase) && long.TryParse(valor, out var id)) return id;
        return campo.Tipo switch
        {
            TipoCampo.Numero => decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : valor,
            TipoCampo.Decimal => decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : valor,
            TipoCampo.Data or TipoCampo.DataHora => DateTime.TryParse(valor, CultureInfo.GetCultureInfo("pt-BR"), DateTimeStyles.None, out var dt) ? dt : valor,
            _ => valor
        };
    }

    private static object? ObterValor(Control controle) => controle switch
    {
        ComboRegistro comboRegistro =>
            (comboRegistro.SelectedItem as OpcaoRegistro) is { Id: > 0 } opcao ? opcao.Id : null,
        TextBox texto => string.IsNullOrWhiteSpace(texto.Text) ? null : texto.Text.Trim(),
        ComboBox combo => combo.SelectedItem?.ToString(),
        NumericUpDown numero => numero.Value,
        DateTimePicker data when data.ShowCheckBox => data.Checked ? data.Value : null,
        DateTimePicker data => data.Value,
        _ => null
    };

    private static void DefinirValor(Control controle, object? valor)
    {
        switch (controle)
        {
            case TextBox texto: texto.Text = valor?.ToString() ?? ""; break;
            case ComboRegistro comboRegistro:
                comboRegistro.SelectedIndex = -1;
                if (valor is null || valor == DBNull.Value)
                    break;
                if (long.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), out var idRegistro))
                    SelecionarOpcao(comboRegistro, idRegistro);
                break;
            case ComboBox combo:
                combo.SelectedIndex = -1;
                if (valor is null || valor == DBNull.Value)
                    break;

                var textoCombo = Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
                var indice = combo.Items.Cast<object>()
                    .Select((item, index) => new { item, index })
                    .FirstOrDefault(x => string.Equals(
                        Convert.ToString(x.item, CultureInfo.InvariantCulture),
                        textoCombo,
                        StringComparison.OrdinalIgnoreCase))
                    ?.index;

                if (indice is int i)
                    combo.SelectedIndex = i;
                break;
            case NumericUpDown numero:
                if (valor is null) numero.Value = 0;
                else if (decimal.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out var n)) numero.Value = Math.Min(numero.Maximum, Math.Max(numero.Minimum, n));
                break;
            case DateTimePicker data:
                if (data.ShowCheckBox) data.Checked = valor is not null;
                if (valor is not null && DateTime.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) data.Value = dt;
                break;
        }
    }

    private static string Normalizar(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;

        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposto.Length);

        foreach (var c in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return builder.ToString()
                      .Normalize(NormalizationForm.FormC)
                      .ToLowerInvariant();
    }

    private static string ConverterParaPesquisa(object valor) => valor switch
    {
        DateTime dt => dt.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("pt-BR")),
        decimal d   => d.ToString(CultureInfo.GetCultureInfo("pt-BR")),
        double d    => d.ToString(CultureInfo.GetCultureInfo("pt-BR")),
        float f     => f.ToString(CultureInfo.GetCultureInfo("pt-BR")),
        _           => Convert.ToString(valor, CultureInfo.CurrentCulture) ?? string.Empty
    };

    private void MostrarErro(string titulo, Exception erro) => MessageBox.Show(this, erro.Message, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
}