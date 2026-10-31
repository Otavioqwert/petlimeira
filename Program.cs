using PetLimeira.Data;
using PetLimeira.Forms;
using PetLimeira.Forms.Login;
using PetLimeira.Models;

namespace PetLimeira;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            Database.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Não foi possível inicializar o banco de dados.\n\n" + ex.Message,
                "PetLimeira — Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // ─── Escolha uma das duas linhas abaixo ───

        using var login = new LoginFormClaro();
        // using var login = new LoginFormEscuro();

        if (login.ShowDialog() != DialogResult.OK)
            return;

        Usuario? usuarioLogado = login.UsuarioAutenticado;
        if (usuarioLogado is null)
            return;

        Application.Run(new MainForm());
    }
}