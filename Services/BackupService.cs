using System.Diagnostics;
using PetLimeira.Data;

namespace PetLimeira.Services;

public sealed class BackupService
{
    public void CriarBackup(string caminho, string? executavel = null)
    {
        var settings = Database.Settings;
        var mysqldump = executavel ?? "mysqldump";
        var argumentos = string.Join(' ', new[]
        {
            $"--host=\"{settings.Server}\"",
            $"--port={settings.Port}",
            $"--user=\"{settings.User}\"",
            string.IsNullOrEmpty(settings.Password) ? "--skip-password" : $"--password=\"{settings.Password}\"",
            "--routines",
            "--events",
            "--single-transaction",
            $"\"{settings.Database}\""
        });

        var inicio = new ProcessStartInfo
        {
            FileName = mysqldump,
            Arguments = argumentos,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var processo = Process.Start(inicio)
            ?? throw new InvalidOperationException("Não foi possível iniciar o mysqldump. Instale o cliente MySQL/MariaDB ou informe o caminho do executável.");

        var saida = processo.StandardOutput.ReadToEnd();
        var erro = processo.StandardError.ReadToEnd();
        processo.WaitForExit();

        if (processo.ExitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(erro) ? "O mysqldump terminou com erro." : erro.Trim());

        File.WriteAllText(caminho, saida, new System.Text.UTF8Encoding(false));
    }
}
