using System.Drawing;
using System.Windows.Forms;

namespace PetLimeira.Forms.Sobre;

public sealed class SobreForm : Form
{
    public SobreForm()
    {
        Text = "Sobre o PetLimeira"; StartPosition = FormStartPosition.CenterParent; Size = new Size(520, 330);
        var p = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(25), ColumnCount = 1 };
        p.Controls.Add(new Label { Text = "PetLimeira", Font = new Font("Segoe UI", 22, FontStyle.Bold), AutoSize = true });
        p.Controls.Add(new Label { Text = "Sistema de gestão para pet shop", Font = new Font("Segoe UI", 11), AutoSize = true });
        p.Controls.Add(new Label { Text = "Cadastro • Pets • Estoque • Fornecedores\r\nServiços • Funcionários • Agendamentos\r\nBanco de dados • CSV • Backup", AutoSize = true, Margin = new Padding(0, 20, 0, 10) });
        p.Controls.Add(new Label { Text = $"Versão: 1.0\r\n.NET / Windows Forms / MySQL\r\n{DateTime.Now.Year}", AutoSize = true, ForeColor = Color.DimGray });
        Controls.Add(p);
    }
}
