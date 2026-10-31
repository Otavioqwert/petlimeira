using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using MySqlConnector;

namespace PetLimeira.Data;

public sealed class DatabaseSettings
{
    public string Server { get; set; } = "localhost";
    public uint Port { get; set; } = 3307;
    public string User { get; set; } = "root";
    public string Password { get; set; } = "";
    public string Database { get; set; } = "petlimeira";
    public uint ConnectionTimeout { get; set; } = 5;
}

public static class Database
{
    private static readonly object Sync = new();
    private static DatabaseSettings? _settings;

    public static DatabaseSettings Settings
    {
        get
        {
            lock (Sync)
                return _settings ??= CarregarConfiguracao();
        }
    }

    public static string ConnectionString => MontarConnectionString(incluirBanco: true);

    /// <summary>
    /// Monta a string de conexão. Com <paramref name="incluirBanco"/> = false,
    /// conecta no servidor sem selecionar banco — necessário para criar a base
    /// na primeira execução.
    /// </summary>
    private static string MontarConnectionString(bool incluirBanco)
    {
        var builder = new MySqlConnectionStringBuilder
        {
            Server = Settings.Server,
            Port = Settings.Port,
            UserID = Settings.User,
            Password = Settings.Password,
            CharacterSet = "utf8mb4",
            AllowUserVariables = true,
            ConnectionTimeout = Settings.ConnectionTimeout,
            DefaultCommandTimeout = 30,
            SslMode = MySqlSslMode.None
        };

        if (incluirBanco) builder.Database = Settings.Database;
        return builder.ConnectionString;
    }

    public static MySqlConnection OpenConnection()
    {
        var connection = new MySqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public static bool TestarConexao(out string mensagem)
    {
        try
        {
            using var connection = new MySqlConnection(ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT VERSION()";
            var versao = Convert.ToString(command.ExecuteScalar());
            mensagem = $"Conexão OK — MySQL/MariaDB {versao}";
            return true;
        }
        catch (Exception ex)
        {
            mensagem = ex.Message;
            return false;
        }
    }

    public static void RecarregarConfiguracao()
    {
        lock (Sync)
            _settings = CarregarConfiguracao();
    }

    /// <summary>
    /// Prepara o banco na inicialização:
    /// 1) conecta SEM banco e cria a base se ela não existir;
    /// 2) conecta dentro da base e aplica o schema (idempotente).
    /// Assim a primeira execução em uma máquina limpa funciona.
    /// </summary>
    public static void Initialize()
    {
        var banco = Settings.Database;

        if (!NomeSeguro(banco))
            throw new InvalidOperationException(
                $"Nome de banco inválido: \"{banco}\". Use apenas letras, números e _ (ex.: petlimeira).");

        CriarBancoSeNecessario(banco);

        var caminho = CaminhoScript();
        var comandos = ComandosDoScript(File.ReadAllText(caminho));

        using var connection = OpenConnection();
        foreach (var sql in comandos)
        {
            using var command = new MySqlCommand(sql, connection) { CommandTimeout = 60 };
            command.ExecuteNonQuery();
        }
    }

    /// <summary>Lê uma tabela inteira do MySQL em um DataTable já tipado.</summary>
    public static DataTable ListarTabela(string tabela, string filtro = "")
    {
        if (!NomeSeguro(tabela))
            throw new ArgumentException($"Nome de tabela inválido: \"{tabela}\".", nameof(tabela));

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT * FROM `{tabela}`";

        var tabelaDados = new DataTable(tabela);
        using var reader = command.ExecuteReader();
        tabelaDados.Load(reader);

        if (string.IsNullOrWhiteSpace(filtro)) return tabelaDados;

        var filtrada = tabelaDados.Clone();
        foreach (DataRow linha in tabelaDados.Rows)
        {
            foreach (DataColumn coluna in tabelaDados.Columns)
            {
                var valor = linha[coluna];
                if (valor is null || valor == DBNull.Value) continue;

                var texto = valor is DateTime data
                    ? data.ToString("dd/MM/yyyy HH:mm")
                    : Convert.ToString(valor, System.Globalization.CultureInfo.CurrentCulture) ?? "";

                if (texto.Contains(filtro, StringComparison.OrdinalIgnoreCase))
                {
                    filtrada.ImportRow(linha);
                    break;
                }
            }
        }

        return filtrada;
    }

    // ─────────────────── Internos ───────────────────

    private static void CriarBancoSeNecessario(string banco)
    {
        using var connection = new MySqlConnection(MontarConnectionString(incluirBanco: false));
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText =
            $"CREATE DATABASE IF NOT EXISTS `{banco}` " +
            "CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";
        command.ExecuteNonQuery();
    }

    private static string CaminhoScript()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "petlimeira.sql");
        if (!File.Exists(path)) path = Path.Combine(AppContext.BaseDirectory, "petlimeira.sql");
        if (!File.Exists(path))
            throw new FileNotFoundException("Arquivo Data/petlimeira.sql não encontrado.", path);
        return path;
    }

    /// <summary>
    /// Quebra o script em comandos e descarta `CREATE DATABASE` / `USE`, porque o
    /// banco alvo vem de database.json / variável de ambiente — e não do texto do script.
    /// </summary>
    private static IEnumerable<string> ComandosDoScript(string sql)
    {
        foreach (var comando in sql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var texto = string.Join(' ', comando
                .Split('\n')
                .Select(linha => linha.Trim())
                .Where(linha => !linha.StartsWith("--", StringComparison.Ordinal)));

            if (string.IsNullOrWhiteSpace(texto)) continue;
            if (texto.StartsWith("CREATE DATABASE", StringComparison.OrdinalIgnoreCase)) continue;
            if (texto.StartsWith("USE ", StringComparison.OrdinalIgnoreCase)) continue;

            yield return comando;
        }
    }

    private static bool NomeSeguro(string nome)
        => !string.IsNullOrWhiteSpace(nome) && Regex.IsMatch(nome, "^[A-Za-z0-9_]+$");

    private static DatabaseSettings CarregarConfiguracao()
    {
        var caminho = Path.Combine(AppContext.BaseDirectory, "Data", "database.json");
        DatabaseSettings configuracao = new();

        if (File.Exists(caminho))
        {
            try
            {
                configuracao = JsonSerializer.Deserialize<DatabaseSettings>(File.ReadAllText(caminho),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new DatabaseSettings();
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"O arquivo database.json possui JSON inválido: {ex.Message}", ex);
            }
        }

        configuracao.Server = Environment.GetEnvironmentVariable("PETLIMEIRA_DB_SERVER") ?? configuracao.Server;
        if (uint.TryParse(Environment.GetEnvironmentVariable("PETLIMEIRA_DB_PORT"), out var porta)) configuracao.Port = porta;
        configuracao.User = Environment.GetEnvironmentVariable("PETLIMEIRA_DB_USER") ?? configuracao.User;
        configuracao.Password = Environment.GetEnvironmentVariable("PETLIMEIRA_DB_PASSWORD") ?? configuracao.Password;
        configuracao.Database = Environment.GetEnvironmentVariable("PETLIMEIRA_DB_NAME") ?? configuracao.Database;

        return configuracao;
    }
}
