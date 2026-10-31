using System.Drawing;
using System.Text;
using System.Windows.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Database;

public sealed class ExportarForm : Form
{
    private static readonly string[] Tabelas = { "clientes", "pets", "fornecedores", "produtos", "servicos", "funcionarios", "agendamentos" };
    private readonly ComboBox _tabela = new();
    public ExportarForm()
    {
        Text = "Exportar banco"; StartPosition = FormStartPosition.CenterParent; Size = new Size(600, 280);
        var p = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1 };
        p.Controls.Add(new Label { Text = "Exportar uma tabela para CSV", Font = new Font(Font, FontStyle.Bold), AutoSize = true });
        _tabela.DataSource = Tabelas.ToList(); _tabela.DropDownStyle = ComboBoxStyle.DropDownList; p.Controls.Add(_tabela);
        var b = new Button { Text = "Escolher destino e exportar", AutoSize = true }; b.Click += Exportar; p.Controls.Add(b); Controls.Add(p);
    }
    private void Exportar(object? sender, EventArgs e)
    {
        var tabela = _tabela.SelectedItem?.ToString(); if (tabela is null) return;
        using var d = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = tabela + ".csv" }; if (d.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var dt = new DatabaseCsvService().LerTabela(tabela);
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(',', dt.Columns.Cast<System.Data.DataColumn>().Select(c => Esc(c.ColumnName))));
            foreach (System.Data.DataRow row in dt.Rows) sb.AppendLine(string.Join(',', dt.Columns.Cast<System.Data.DataColumn>().Select(c => Esc(row[c] == DBNull.Value ? "" : row[c]?.ToString() ?? ""))));
            File.WriteAllText(d.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show(this, $"{dt.Rows.Count} registro(s) exportado(s).", "Exportação", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception erro) { MessageBox.Show(this, erro.Message, "Exportação", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private static string Esc(string s) => $"\"{s.Replace("\"", "\"\"")}\"";
}
