using System.Drawing;
using System.Windows.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Database;

public sealed class BackupForm : Form
{
    public BackupForm()
    {
        Text = "Backup do banco de dados";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(620, 300);
        var painel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 5 };
        painel.Controls.Add(new Label { Text = "Backup do PetLimeira", Font = new Font(Font, FontStyle.Bold), AutoSize = true });
        painel.Controls.Add(new Label { Text = "Gera um arquivo SQL completo usando o cliente mysqldump.", AutoSize = true });
        var caminho = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Caminho do arquivo .sql" };
        painel.Controls.Add(caminho);
        var procurar = new Button { Text = "Escolher arquivo...", AutoSize = true };
        procurar.Click += (_, _) => { using var d = new SaveFileDialog { Filter = "SQL (*.sql)|*.sql", FileName = $"petlimeira-backup-{DateTime.Now:yyyyMMdd-HHmmss}.sql" }; if (d.ShowDialog(this) == DialogResult.OK) caminho.Text = d.FileName; };
        painel.Controls.Add(procurar);
        var executar = new Button { Text = "Criar backup", AutoSize = true };
        executar.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(caminho.Text)) { MessageBox.Show(this, "Escolha o arquivo de destino."); return; }
            try { new BackupService().CriarBackup(caminho.Text); MessageBox.Show(this, "Backup criado com sucesso.", "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch (Exception erro) { MessageBox.Show(this, erro.Message, "Backup", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        painel.Controls.Add(executar);
        Controls.Add(painel);
    }
}
