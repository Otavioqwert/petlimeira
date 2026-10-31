# PetLimeira — Documentação Técnica

> Sistema de gestão para pet shop (Windows Forms + C#/.NET 8 + MySQL).
> Documento educativo: explica o que cada peça faz, por que ela existe e como estender
> o sistema sem quebrar o padrão.
>
> **Revisão de outubro/2026** — inclui a correção dos bugs de bootstrap, de leitura de
> dados e de importação (seção 12). Estado atual: build limpo, verificações passando.

---

## 1. O que é o sistema

Aplicativo desktop para o dia a dia de um pet shop:

- **Cadastros:** clientes (tutores), pets, fornecedores, produtos (estoque), serviços.
- **Operação:** agendamentos/consultas e funcionários.
- **Administração:** usuários do sistema, importação/exportação CSV, backup do banco.
- **Apoio:** ajuda embutida, tela "Sobre", status da conexão.

Um detalhe importante de arquitetura: **existe um único formulário de CRUD** (`CrudForm`)
e cada tela de cadastro é só uma *declaração de campos*. Isso é o coração do projeto e
está explicado na seção 7.

**Fluxo em uma frase:** o programa inicializa o banco → abre o login (SHA-256 no MySQL) →
abre a janela principal → cada item de menu instancia um `CrudForm` já configurado.

---

## 2. Tecnologias

| Peça | Versão | Papel |
|---|---|---|
| .NET | 8.0 (`net8.0-windows`) | Plataforma |
| Windows Forms | nativo | Interface desktop |
| C# | 12 | Linguagem |
| MySqlConnector | 2.4.0 | Driver ADO.NET do MySQL (sem ORM) |
| MySQL / MariaDB | 8.x na porta **3307** | Banco de dados |
| SHA-256 | `System.Security.Cryptography` | Hash das senhas |
| Node.js + X.js | opcional | **Legado**: gerava o JSON de leitura. Não é mais necessário para o app rodar |

**Por que ADO.NET e não EF Core?** Porque o CRUD é genérico: as telas montam `INSERT`/`UPDATE`
dinamicamente a partir de uma lista de campos (`CampoCrud`). Com SQL parametrizado isso é
direto e previsível; um ORM atrapalharia mais do que ajudaria nesse desenho.

---

## 3. Como executar

**Pré-requisitos**

1. .NET SDK 8 ou superior (`dotnet --version`).
2. MySQL/MariaDB escutando em `127.0.0.1:3307`.
3. `mysqldump` no PATH (só para a tela de Backup).

**Rodar**

```bash
cd C:\Users\<voce>\Documents\PetLimeira-modo-usuario-novo-fix
dotnet build
dotnet run
```

Na primeira execução em uma máquina limpa o próprio app cria o banco e as tabelas
(seção 6.3). Depois é só cadastrar o primeiro usuário em **Sistema → Usuários do sistema**
e entrar.

**Configuração do banco** — `Data/database.json` (copiado para a pasta do executável):

```json
{
  "Server": "localhost",
  "Port": 3307,
  "User": "root",
  "Password": "",
  "Database": "petlimeira",
  "ConnectionTimeout": 5
}
```

Qualquer chave pode ser sobrescrita por variável de ambiente, útil para testes sem
mexer no arquivo: `PETLIMEIRA_DB_SERVER`, `PETLIMEIRA_DB_PORT`, `PETLIMEIRA_DB_USER`,
`PETLIMEIRA_DB_PASSWORD`, `PETLIMEIRA_DB_NAME`.

---

## 4. Arquitetura em camadas

```
┌──────────────────────────────────────────────────────────────────┐
│ Program.cs                                                       │
│   Database.Initialize()  → cria banco/tabelas se faltarem         │
│   LoginFormClaro         → autentica (SHA-256)                    │
│   MainForm               → menu, status bar, abre as telas        │
└──────────────────────────┬───────────────────────────────────────┘
                           │
┌──────────────────────────▼───────────────────────────────────────┐
│ Forms                                                            │
│   CrudForm .............. motor genérico de CRUD                  │
│   <Tela>Form ............ só declara DefinicaoCrud + campos       │
│   Database/*Form ........ importar, exportar, backup              │
│   Usuarios/UsuariosForm . criação de usuário                      │
└──────────────────────────┬───────────────────────────────────────┘
                           │ usa
┌──────────────────────────▼───────────────────────────────────────┐
│ Services                                                         │
│   CrudService ........... SELECT/INSERT/UPDATE/DELETE parametrizados│
│   CsvCrudService ........ CSV posicional (import/export de tela)  │
│   DatabaseCsvService .... CSV por tabela + transação              │
│   BackupService ......... mysqldump                               │
│   DatabaseSnapshotService  gera JSON de diagnóstico               │
│   HashService ........... SHA-256                                 │
│   UsuarioService/UserClass  regras de usuário                     │
└──────────────────────────┬───────────────────────────────────────┘
                           │
┌──────────────────────────▼───────────────────────────────────────┐
│ Data                                                             │
│   Database .............. conexão, bootstrap, ListarTabela        │
│   JsonDataService ....... legado (leitura de snapshots antigos)   │
└──────────────────────────┬───────────────────────────────────────┘
                           │
                    MySQL `petlimeira`
```

**Regra de ouro:** a tela nunca escreve SQL. Ela declara campos e chama `CrudService`.

---

## 5. Estrutura de pastas

```
PetLimeira/
├── Program.cs                 entrada: banco → login → janela principal
├── MainForm.cs                menus, status do banco (timer de 30 s), tela de boas-vindas
├── PetLimeira.csproj          alvo net8.0-windows + MySqlConnector 2.4.0
├── DOCUMENTACAO.md            este arquivo
├── README.md                  visão rápida
│
├── Data/
│   ├── Database.cs            conexão, bootstrap, ListarTabela, TestarConexao
│   ├── petlimeira.sql         schema completo (idempotente)
│   ├── database.json          configuração de conexão
│   ├── X.js / package.json    legado: gerava o JSON de leitura
│   └── JsonDataService.cs     legado: lia aquele JSON
│
├── Services/
│   ├── CrudService.cs         definição de tela + SQL parametrizado + lote transacional
│   ├── CsvCrudService.cs      CSV de uma tela (cabeçalho = rótulos)
│   ├── DatabaseCsvService.cs  CSV por tabela (importação transacional)
│   ├── BackupService.cs       mysqldump
│   ├── DatabaseSnapshotService.cs  snapshot JSON (diagnóstico)
│   ├── HashService.cs         SHA-256 → hex minúsculo
│   ├── UsuarioService.cs      CRUD de usuários
│   ├── UserClass.cs           validação + regra de criação
│   └── (legado) AutoCsvService, ClientesService, ImportService, ExportService
│
├── Forms/
│   ├── CrudForm.cs            motor genérico (~1.270 linhas)
│   ├── Cadastro/*.cs          Clientes, Pets, Estoque, Fornecedores, Serviços
│   ├── Agendamento/*.cs       Consultas, Funcionários
│   ├── Database/*.cs          Importar, Exportar, Backup
│   ├── Usuarios/UsuariosForm.cs
│   ├── login/LoginFormClaro.cs, LoginFormEscuro.cs
│   ├── Ajuda/AjudaForm.cs, Sobre/SobreForm.cs
│
├── Models/                    POCOs auxiliares (o CRUD genérico usa DataTable)
├── UI/                        UiKit (paleta/geometria), ModernButton, Icons
├── Help/*.md                  textos da tela de ajuda
├── Docs/historico/            READMEs antigos, mantidos como histórico
└── asset/fundologin.png
```

---

## 6. Banco de dados

### 6.1 Tabelas

| Tabela | Papel | Chave | Observações |
|---|---|---|---|
| `clientes` | tutores | `id_cliente` | `cpf` único, `ativo`, timestamps |
| `pets` | animais | `id_pet` | FK `id_cliente` → `clientes` |
| `fornecedores` | fornecedores | `id_fornecedor` | `cnpj` único |
| `produtos` | estoque | `id_produto` | FK `id_fornecedor` (opcional) |
| `servicos` | serviços prestados | `id_servico` | preço, duração |
| `funcionarios` | equipe | `id_funcionario` | `cpf` único |
| `agendamentos` | consultas | `id_agendamento` | 4 FKs, `status`, `valor` |
| `usuarios` | login do sistema | `id_usuario` | `usuario` único, `senha` = SHA-256 |

Todas as tabelas de negócio têm `ativo TINYINT(1)` — a exclusão é **lógica**
(`UPDATE ... SET ativo=0`), nunca `DELETE`. Isso preserva histórico e integridade.

### 6.2 Como o CRUD conversa com as colunas

O CRUD não usa classes de modelo: ele usa o **nome da coluna** como chave. A tela declara
`new CampoCrud("preco", "Preço", TipoCampo.Decimal, true)` e o `CrudService` monta
`INSERT INTO servicos (nome, descricao, duracao_minutos, preco) VALUES (...)`.
Consequência prática: o nome no `CampoCrud` **precisa** ser idêntico ao da coluna.

### 6.3 Bootstrap (o que acontece no `dotnet run`)

```
1. Database.Initialize()
   a) conecta SEM banco  → CREATE DATABASE IF NOT EXISTS `petlimeira`
   b) conecta NO banco   → executa Data/petlimeira.sql comando por comando
      (o script é idempotente: tudo é CREATE TABLE IF NOT EXISTS)
2. LoginFormClaro exige usuário e senha válidos
3. MainForm abre; a cada 30 s testa a conexão e pinta o rodapé de verde/vermelho
```

O nome do banco vem de `database.json` / `PETLIMEIRA_DB_NAME`; o `CREATE DATABASE` e o
`USE` que existem dentro do script são **descartados** na execução, justamente para que
o alvo seja sempre o configurado.

---

## 7. O coração do sistema: CRUD genérico

### 7.1 Declaração de uma tela

```csharp
public sealed class ServicosForm : CrudForm
{
    public ServicosForm() : base(new DefinicaoCrud(
        "Cadastro de Serviços",      // título da janela
        "servicos",                  // tabela
        "id_servico",                // chave primária
        new[]                        // campos, na ordem que aparecem
        {
            new CampoCrud("nome", "Nome do serviço", TipoCampo.Texto, true),
            new CampoCrud("descricao", "Descrição", TipoCampo.TextoLongo),
            new CampoCrud("duracao_minutos", "Duração (minutos)", TipoCampo.Numero),
            new CampoCrud("preco", "Preço", TipoCampo.Decimal, true)
        })) { }
}
```

Isso é a tela inteira. Grid, busca, editor, validação, importar/exportar, reciclados e
mensagens vêm do `CrudForm`.

### 7.2 `DefinicaoCrud` e `CampoCrud`

```csharp
record DefinicaoCrud(string Titulo, string Tabela, string Chave,
                     IReadOnlyList<CampoCrud> Campos, bool ExclusaoLogica = true);

record CampoCrud(
    string Nome,                 // coluna no banco
    string Rotulo,               // texto na tela
    TipoCampo Tipo = Texto,      // Texto, Numero, Decimal, Data, DataHora, TextoLongo, Selecao, SelecaoRegistro
    bool Obrigatorio = false,
    int Decimais = 2,
    IReadOnlyList<string>? Opcoes = null,
    string? TabelaOrigem = null, string? ColunaId = null, string? ColunaTexto = null,
    string? FiltroColuna = null, string? FiltroDependeDe = null,
    string? PreencherCampo = null, string? PreencherColuna = null);
```

### 7.3 Os três recursos "inteligentes"

**(a) Combo de chave estrangeira** — mostra texto, grava id:

```csharp
// Pets: escolhe o tutor pelo nome, grava pets.id_cliente
new CampoCrud("id_cliente", "Tutor (cliente)", TipoCampo.SelecaoRegistro, true,
    TabelaOrigem: "clientes", ColunaId: "id_cliente", ColunaTexto: "nome")
```

Só lista registros `ativo=1`; nomes repetidos aparecem como `Nome (ID 12)`.

**(b) Filtro pai → filho** — o filho depende do pai:

```csharp
// Agendamentos: o combo de pets só mostra os pets do cliente escolhido
new CampoCrud("id_pet", "Pet", TipoCampo.SelecaoRegistro, true,
    TabelaOrigem: "pets", ColunaId: "id_pet", ColunaTexto: "nome",
    FiltroColuna: "id_cliente", FiltroDependeDe: "id_cliente")
```

**(c) Auto-preenchimento** — copia uma coluna da origem para outro campo:

```csharp
// Ao escolher o serviço, copia servicos.preco para o campo "valor"
new CampoCrud("id_servico", "Serviço", TipoCampo.SelecaoRegistro,
    TabelaOrigem: "servicos", ColunaId: "id_servico", ColunaTexto: "nome",
    PreencherCampo: "valor", PreencherColuna: "preco")
```

### 7.4 Recursos da tela

| Recurso | Como aparece |
|---|---|
| Busca | campo "Pesquisar" com *debounce* de 300 ms, ignora acentos e caixa |
| Ordenação | clique no cabeçalho da coluna |
| Reciclados | alterna entre ativos (`ativo=1`) e excluídos (`ativo=0`); o botão vira "Reativar" |
| Importar/Exportar CSV | CSV da própria tela (cabeçalho = rótulos dos campos) |
| Gerar snapshot | grava `Data/petlimeira-reverso.json` (diagnóstico, opcional) |
| Status | indicador "Dados carregados / Alterações não salvas / Salvando / Erro" |
| Tooltip | hover na célula mostra o conteúdo completo |
| Ctrl+C | copia o valor da célula |
| Modo usuário | alterna para um modo em que só é possível **adicionar** (ver 12.6) |

---

## 8. Fluxo de uma operação (clique → banco → tela)

```
[Salvar Alterações]
   │
   ├─ LerEditorAgora()             lê todos os controles e converte tipos
   ├─ valida obrigatórios          (campo vazio / número ≤ 0)
   ├─ DetectarCamposAlterados()    compara com o snapshot do editor
   ├─ CrudService.SalvarEstado()   INSERT (id nulo) ou UPDATE (só campos alterados)
   │     └─ MySQL, tudo parametrizado (@nome, @preco...)
   ├─ CarregarDados(id)            SELECT * → DataTable → grid  ← aqui o grid se atualiza
   ├─ AtualizarEstadoEditorPorModo()
   └─ MessageBox "Registro adicionado: ID 12"
```

Pontos didáticos:

- **UPDATE só com o que mudou** (`camposAlterados`), evitando sobrescrever dados alheios.
- **A leitura é sempre do MySQL**, então o que está na tela é o que está no banco.
- Se o UPDATE não afetar nenhuma linha, o serviço lança exceção em vez de "fingir" sucesso.

---

## 9. Login e segurança

```
LoginFormClaro
  └─ HashService.Sha256(senha)          → 64 caracteres hex
  └─ SELECT id_usuario, usuario, senha, ativo
       FROM usuarios WHERE usuario=@u AND senha=@h AND ativo=1
```

- Senha em texto puro nunca é gravada nem logada.
- `ativo=0` bloqueia o acesso mesmo com senha certa.
- Tela **Sistema → Usuários do sistema** cria usuários (login ≥ 3 caracteres, senha ≥ 4).

**Limitações conscientes (didáticas):** SHA-256 puro não tem *salt* e é rápido demais para
senhas; o próximo passo seria PBKDF2/bcrypt. Ver seção 13.

---

## 10. Receita: criar uma tela nova

1. **Confirme a tabela** em `Data/petlimeira.sql` (colunas, FK, `ativo`).
2. **Crie o arquivo** em `Forms/Cadastro/MinhaCoisaForm.cs`:

```csharp
using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Cadastro;

public sealed class MinhaCoisaForm : CrudForm
{
    public MinhaCoisaForm() : base(new DefinicaoCrud("Minha Coisa", "minha_tabela", "id_minha", new[]
    {
        new CampoCrud("nome", "Nome", TipoCampo.Texto, true),
        new CampoCrud("id_cliente", "Tutor", TipoCampo.SelecaoRegistro, true,
            TabelaOrigem: "clientes", ColunaId: "id_cliente", ColunaTexto: "nome")
    })) { }
}
```

3. **Adicione ao menu** em `MainForm.ConstruirMenu()`:

```csharp
Item("Minha Coisa", () => new MinhaCoisaForm()),
```

4. `dotnet build` → 0 erros. Pronto: grid, busca, editor, validação e CSV já funcionam.

> Não existe `.Designer.cs` nas telas de cadastro: o layout é construído em código pelo
> `CrudForm`. Isso é proposital — uma tela nova custa ~15 linhas.

---

## 11. Como verificar o sistema

O harness fica **fora** do repositório, mas a verificação tem um comando único:

```bash
cd C:\Users\<voce>\Documents\PetLimeira-modo-usuario-novo-fix
bash verificar.sh          # build + banco descartável + leitura no banco real
```

Equivalente a rodar o harness na mão:

```bash
cd C:\Users\<voce>\petlimeira-teste-fixes
dotnet run                 # banco descartável: cria, testa e apaga
dotnet run -- real         # somente leitura no banco real, abrindo as telas
```

Se o harness estiver em outro caminho: `PETLIMEIRA_HARNESS=/caminho bash verificar.sh`.

O que é coberto: bootstrap em base nova, tabela `usuarios`, leitura/escrita pelo
`CrudService`, tipagem das colunas, importação em lote (commit e rollback), exclusão
lógica, abertura de `ClientesForm`/`PetsForms` e população do combo de tutor.

Resultado esperado no fim: `RESULTADO: TODAS AS VERIFICACOES PASSARAM`.

Existe também o harness antigo `~/petlimeira-teste-combo`, que valida só o combo de tutor.

---

## 12. Bugs corrigidos nesta revisão

| # | Sintoma | Causa | Correção |
|---|---|---|---|
| 1 | Instalação nova não passava do login | `petlimeira.sql` não criava a tabela `usuarios` (ela existia só no banco de desenvolvimento, criada à mão) | `CREATE TABLE IF NOT EXISTS usuarios` no schema |
| 2 | Banco inexistente derrubava o app | `Initialize()` abria conexão **com** `Database=petlimeira` antes de rodar `CREATE DATABASE` | conecta sem banco, cria a base, depois aplica o schema |
| 3 | `PETLIMEIRA_DB_NAME` não funcionava | o script tinha `USE petlimeira` fixo | `CREATE DATABASE`/`USE` do script são ignorados; o alvo vem da configuração (com validação do nome) |
| 4 | Registro salvo "sumia" da tela | o grid lia um JSON gerado por um processo Node; `Salvar`/`Excluir`/`Importar` não recarregavam | leitura direta do MySQL (`ListarTabela`) + `CarregarDados()` após cada operação, mantendo a seleção |
| 5 | Dependência de Node.js para ler dados | `X.js` + `mysql2` em `node_modules` fora do projeto | removida do caminho de leitura; o botão "Atualizar aplicação" virou **"Gerar snapshot"** (C#, opcional, `DatabaseSnapshotService`) |
| 6 | Importação CSV podia gravar pela metade | cada linha era um `INSERT` independente | `CrudService.InserirLote` com **transação**: ou entra tudo, ou nada |
| 7 | Ordenação do grid errada em números/datas | colunas do `DataTable` vinham como `object` do JSON | `DataTable.Load(reader)` cria colunas tipadas (`Int32`, `DateTime`, `String`…) |
| 8 | Combos de FK reliam o JSON a cada clique | `JsonDataService.Listar` | passaram a consultar o MySQL |
| 9 | Avisos `CS8604` no build | campos `TextBox`/`PictureBox` sem inicializador | inicializados com `null!` (build sem avisos) |

O harness da seção 11 prova cada um desses pontos.

---

## 13. Dívidas conhecidas (o que ainda não está resolvido)

| # | Ponto | Risco | Próximo passo sugerido |
|---|---|---|---|
| 1 | "Modo usuário" é um botão, não permissão | qualquer login pode voltar ao modo administrador e excluir | coluna `perfil` em `usuarios` + esconder menus por perfil |
| 2 | SHA-256 sem salt | se o banco vazar, senhas caem fácil | PBKDF2/bcrypt com salt, re-hash no próximo login |
| 3 | `root` sem senha e `SslMode=None` | qualquer processo local acessa o banco | usuário de aplicação + senha + TLS interno |
| 4 | Senha mínima de 4 caracteres | senhas fracas | subir para 8 e exigir complexidade |
| 5 | Exclusão lógica sem checar dependentes | excluir cliente com pet ativo deixa o pet "órfão" no filtro | bloquear exclusão quando houver filhos ativos |
| 6 | Serviços legados sem uso | confusão para quem lê o código | remover `AutoCsvService`, `ClientesService`, `ImportService`, `ExportService`, `JsonDataService` |
| 7 | `Models/*` não são usados pelo CRUD | duplicação de conceito | manter só o que o login usa (`Usuario`) ou adotar mapeamento por classe |
| 8 | Sem git e sem testes no repo | histórico e regressão | `git init` + mover o harness para `tests/` |
| 9 | Importação de tela é posicional | CSV com colunas trocadas grava errado | ler o cabeçalho por nome (como a tela de Cidades do TabelaCopa) |
| 10 | Backup depende de `mysqldump` no PATH | falha silenciosa em máquina sem o cliente | detectar o caminho e avisar antes de tentar |

---

## 14. Erros comuns e solução

| Sintoma | Causa provável | Solução |
|---|---|---|
| "Não foi possível inicializar o banco" | MySQL parado / porta errada | subir o serviço e conferir `127.0.0.1:3307` |
| "Access denied for user 'root'" | senha definida no MySQL | ajustar `database.json` (`Password`) |
| Login sempre inválido | usuário não existe ou está `ativo=0` | criar em **Sistema → Usuários** |
| Grid vazio mas banco tem dados | conexão caiu no meio | rodar "Verificar agora" no rodapé do `MainForm` |
| Combo de tutor vazio | nenhum cliente `ativo=1` | cadastrar/reativar cliente |
| "O campo obrigatório X está vazio" | campo obrigatório ou número ≤ 0 | preencher; números obrigatórios precisam ser > 0 |
| Backup falha | `mysqldump` fora do PATH | instalar o cliente MySQL ou informar o caminho |
| `X.js` / `node` reclamando | legado | ignorar: o app não usa mais |

---

## 15. Glossário

- **WinForms** — biblioteca de UI do .NET para desktop Windows.
- **ADO.NET** — acesso a banco por conexão/comando (`MySqlConnection`, `MySqlCommand`).
- **DataTable / DataView** — tabela em memória; é o `DataSource` do grid.
- **CRUD** — Create, Read, Update, Delete.
- **Exclusão lógica** — marcar `ativo=0` em vez de apagar a linha.
- **Parametrização** — enviar valores como `@param`, não concatenar na string SQL (evita injeção).
- **Transação** — bloco "tudo ou nada" (`BeginTransaction`/`Commit`/`Rollback`).
- **Hash** — impressão digital irreversível de um texto.
- **Salt** — valor aleatório por usuário somado à senha antes do hash.
- **Debounce** — esperar o usuário parar de digitar antes de filtrar.
- **Bootstrap** — preparação inicial (criar banco/tabelas) antes de usar o sistema.
- **Snapshot** — cópia do estado do banco em JSON, usada aqui só para diagnóstico.
- **Harness** — programa de teste separado que exercita o sistema de fora.
