using System.Drawing;
using System.Windows.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Database;

public sealed class ImportarForm : Form
{
    private static readonly string[] Tabelas = { "clientes", "pets", "fornecedores", "produtos", "servicos", "funcionarios", "agendamentos" };
    private readonly ComboBox _tabela = new();
    public ImportarForm()
    {
        Text = "Importar CSV"; StartPosition = FormStartPosition.CenterParent; Size = new Size(620, 300);
        var p = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1 };
        p.Controls.Add(new Label { Text = "Importar dados de CSV", Font = new Font(Font, FontStyle.Bold), AutoSize = true });
        _tabela.DataSource = Tabelas.ToList(); _tabela.DropDownStyle = ComboBoxStyle.DropDownList; p.Controls.Add(_tabela);
        p.Controls.Add(new Label { Text = "O cabeçalho do CSV deve usar os nomes das colunas do banco. Chaves auto_increment devem ser omitidas.", AutoSize = true });
        var b = new Button { Text = "Selecionar CSV e importar", AutoSize = true }; b.Click += Importar; p.Controls.Add(b); Controls.Add(p);
    }
    private void Importar(object? sender, EventArgs e)
    {
        var tabela = _tabela.SelectedItem?.ToString(); if (tabela is null) return;
        using var d = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" }; if (d.ShowDialog(this) != DialogResult.OK) return;
        try { var total = new DatabaseCsvService().Importar(tabela, d.FileName); MessageBox.Show(this, $"{total} registro(s) importado(s).", "Importação", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (Exception erro) { MessageBox.Show(this, erro.Message, "Importação", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
