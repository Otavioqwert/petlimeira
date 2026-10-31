using System.Drawing;
using System.Windows.Forms;

namespace PetLimeira.Forms.Ajuda;

public sealed class AjudaForm : Form
{
    private readonly RichTextBox _texto = new() { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White, Font = new Font("Segoe UI", 10) };
    public AjudaForm()
    {
        Text = "Ajuda — PetLimeira"; StartPosition = FormStartPosition.CenterParent; Size = new Size(850, 600);
        var abas = new TabControl { Dock = DockStyle.Fill };
        foreach (var item in new[] { ("Início", "index.md"), ("Cadastro", "cadastro.md"), ("Agendamento", "agendamento.md"), ("Database", "database.md"), ("Problemas", "problemas.md"), ("Soluções", "solucoes.md"), ("Status", "status.md") })
        {
            var pagina = new TabPage(item.Item1); var caixa = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White, Font = _texto.Font, Text = Carregar(item.Item2) }; pagina.Controls.Add(caixa); abas.TabPages.Add(pagina);
        }
        Controls.Add(abas);
    }
    private static string Carregar(string arquivo)
    {
        var candidatos = new[] { Path.Combine(AppContext.BaseDirectory, "Help", arquivo), Path.Combine(AppContext.BaseDirectory, arquivo), Path.Combine(Environment.CurrentDirectory, "Help", arquivo) };
        var caminho = candidatos.FirstOrDefault(File.Exists);
        return caminho is null ? $"Manual '{arquivo}' não encontrado na pasta Help.\r\n\r\nColoque os arquivos Markdown do projeto em Help para exibir a documentação completa." : File.ReadAllText(caminho);
    }
}
