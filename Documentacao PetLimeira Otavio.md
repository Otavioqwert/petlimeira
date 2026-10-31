# PetLimeira — Documentação Técnica

> Sistema de gestão de pet shops (C# / .NET 8 / MySQL)
> Documento técnico para desenvolvedores — **projeto educacional**
>
> **Versão:** 2.0 · **Data:** 2026-10 · **Autor:** equipe PetLimeira

---

## Sumário

1. [Visão geral](#1-visão-geral)
2. [Stack e tecnologias](#2-stack-e-tecnologias)
3. [Estrutura de pastas](#3-estrutura-de-pastas)
4. [Como rodar](#4-como-rodar)
5. [Banco de dados — tabelas e colunas](#5-banco-de-dados--tabelas-e-colunas)
6. [Como o CRUD conversa com as colunas](#6-como-o-crud-conversa-com-as-colunas)
7. [Bootstrap — o que acontece no `dotnet run`](#7-bootstrap--o-que-acontece-no-dotnet-run)
8. [Fluxo de uma operação](#8-fluxo-de-uma-operação)
9. [Recursos da tela](#9-recursos-da-tela)
10. [Regras de validação e criação](#10-regras-de-validação-e-criação)
11. [Tratamento de erros](#11-tratamento-de-erros)
12. [Concorrência e campos NULL](#12-concorrência-e-campos-null-limitações)
13. [Dívida técnica / legado](#13-dívida-técnica--legado)
14. [Glossário](#14-glossário)

---

## 1. Visão geral

O PetLimeira é um sistema de gestão de pet shops desenvolvido em **C#** sobre **.NET 8** (Windows Forms) e **MySQL**. O sistema organiza três grandes blocos:

- **Cadastros** — Clientes (tutores), Pets, Fornecedores, Produtos (estoque), Serviços, Funcionários e Usuários de login.
- **Operações** — Agendamentos (consultas) e backup/importação/exportação de dados.
- **Apoio** — Tela de ajuda, tela "Sobre" e materiais de referência.

Todas as telas de cadastro compartilham o mesmo motor genérico: `Forms/CrudForm.cs`. Isso evita duplicação: cada tela nova só declara seus campos (`CampoCrud`) e o motor monta grid, busca, ordenação, editor e comandos SQL.

> **Observação:** este documento descreve uma **aplicação educacional**. Algumas escolhas (ex.: SHA-256 sem salt nas senhas, ausência de controle de concorrência) são adequadas ao escopo do trabalho e não a um ambiente de produção — isso é apontado explicitamente nas seções 11, 12 e 13.

---

## 2. Stack e tecnologias

| Peça | Versão | Papel |
|---|---|---|
| .NET | 8.0 (`net8.0-windows`) | Plataforma / SDK |
| Windows Forms | nativo | Interface desktop |
| C# | 12 | Linguagem |
| MySqlConnector | 2.4.0 | Driver ADO.NET (sem ORM) |
| MySQL / MariaDB | 8.x, porta **3307** | Banco de dados |
| SHA-256 | `System.Security.Cryptography` | Hash das senhas |
| Node.js + X.js | opcional | **Legado**: gerava JSON de leitura |

### Por que a porta 3307 e não 3306?

A escolha da porta **3307** evita conflito com uma instalação local padrão do MySQL na 3306, caso o avaliador já tenha um servidor rodando na máquina. Se o banco estiver em outra porta, basta ajustar em `Data/database.json`.

---

## 3. Estrutura de pastas

```
PetLimeira/
├── Program.cs                 entrada: banco → login → janela principal
├── MainForm.cs                menus, status do banco (timer de 30 s), boas-vindas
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
│   ├── CrudService.cs         definição de tela + SQL parametrizado + lote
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
│   ├── Login/LoginFormClaro.cs, LoginFormEscuro.cs
│   ├── Ajuda/AjudaForm.cs, Sobre/SobreForm.cs
│
├── Models/                    POCOs auxiliares (o CRUD genérico usa DataTable)
├── UI/                        UiKit (paleta/geometria), ModernButton, Icons
├── Help/*.md                  textos da tela de ajuda
├── Docs/historico/            READMEs antigos, mantidos como histórico
└── asset/fundologin.png
```

---

## 4. Como rodar

### Pré-requisitos

1. **.NET SDK 8** ou superior (verificar com `dotnet --version`).
2. **MySQL/MariaDB** escutando em `127.0.0.1:3307`.
3. **`mysqldump`** no `PATH` (necessário apenas para a tela de Backup).

### Passo a passo

1. Subir o MySQL/MariaDB na porta **3307**.
2. Ajustar `Data/database.json` (servidor, porta, usuário, senha, base).
3. Executar o projeto:

   ```
   dotnet run
   ```

4. O app cria o banco e as tabelas sozinho (ver [seção 7](#7-bootstrap--o-que-acontece-no-dotnet-run)).
5. Abre a tela de login (`LoginFormClaro`).

### Configuração do banco — `Data/database.json`

Este arquivo é copiado para a pasta do executável no build.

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

> **Observação:** a senha vazia no exemplo é apenas didática. No seu ambiente local, preencha com a senha real do seu MySQL. Para manter o arquivo versionado sem expor credenciais, use `database.example.json` e configure o real fora do Git.

### Primeiro login

O bootstrap (seção 7) cria as tabelas, mas **não cria usuário administrador**. Duas opções para o primeiro acesso:

**a) Inserir um usuário direto no banco** (senha em SHA-256 hex minúsculo):

```sql
INSERT INTO usuarios (usuario, senha, ativo)
VALUES ('admin', LOWER(SHA2('admin123', 256)), 1);
```

**b) Usar a tela de usuários** (`Forms/Usuarios/UsuariosForm.cs`), caso o bootstrap seja ajustado para abrir primeiro sem login em um modo de configuração inicial (comportamento opcional; ver seção 13).

---

## 5. Banco de dados — tabelas e colunas

O schema completo e idempotente está em `Data/petlimeira.sql`. Abaixo, um resumo das colunas principais de cada tabela (as colunas refletem o uso feito pelo CRUD; a fonte da verdade continua sendo o `.sql`).

### `clientes` — tutores

| Coluna | Tipo / Restrição |
|---|---|
| `id_cliente` | PK, auto |
| `nome` | texto, obrigatório |
| `cpf` | texto, UNIQUE |
| `telefone` | texto |
| `email` | texto |
| `endereco` | texto |
| `ativo` | booleano (1 = ativo, 0 = excluído logicamente) |
| `created_at`, `updated_at` | timestamp |

### `pets` — animais

| Coluna | Tipo / Restrição |
|---|---|
| `id_pet` | PK, auto |
| `id_cliente` | FK → `clientes.id_cliente` |
| `nome` | texto, obrigatório |
| `especie` | texto |
| `raca` | texto |
| `data_nascimento` | data |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

### `fornecedores`

| Coluna | Tipo / Restrição |
|---|---|
| `id_fornecedor` | PK, auto |
| `nome` | texto, obrigatório |
| `cnpj` | texto, UNIQUE |
| `contato` | texto |
| `telefone` | texto |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

### `produtos` — estoque

| Coluna | Tipo / Restrição |
|---|---|
| `id_produto` | PK, auto |
| `id_fornecedor` | FK → `fornecedores` (opcional, pode ser NULL) |
| `nome` | texto, obrigatório |
| `descricao` | texto |
| `preco` | decimal |
| `quantidade` | inteiro |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

### `servicos`

| Coluna | Tipo / Restrição |
|---|---|
| `id_servico` | PK, auto |
| `nome` | texto, obrigatório |
| `descricao` | texto |
| `duracao_minutos` | inteiro |
| `preco` | decimal |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

### `funcionarios`

| Coluna | Tipo / Restrição |
|---|---|
| `id_funcionario` | PK, auto |
| `nome` | texto, obrigatório |
| `cpf` | texto, UNIQUE |
| `cargo` | texto |
| `telefone` | texto |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

### `agendamentos` — consultas

| Coluna | Tipo / Restrição |
|---|---|
| `id_agendamento` | PK, auto |
| `id_cliente` | FK → `clientes` |
| `id_pet` | FK → `pets` |
| `id_funcionario` | FK → `funcionarios` |
| `id_servico` | FK → `servicos` |
| `data_hora` | datetime |
| `status` | texto (ex.: agendado, concluído, cancelado) |
| `valor` | decimal |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

### `usuarios` — login do sistema

| Coluna | Tipo / Restrição |
|---|---|
| `id_usuario` | PK, auto |
| `usuario` | texto, UNIQUE |
| `senha` | texto = SHA-256 em hex minúsculo |
| `nome` | texto (opcional) |
| `ativo` | booleano |
| `created_at`, `updated_at` | timestamp |

---

## 6. Como o CRUD conversa com as colunas

O CRUD **não usa classes de modelo** para mapear tabelas: ele usa o **nome da coluna** como chave. A tela declara:

```csharp
new CampoCrud("preco", "Preço", TipoCampo.Decimal, true)
```

e o `CrudService` monta:

```sql
INSERT INTO servicos (nome, descricao, duracao_minutos, preco)
VALUES (@nome, @descricao, @duracao_minutos, @preco)
```

> **Consequência prática:** o nome no `CampoCrud` **precisa** ser idêntico ao da coluna no banco. Se houver divergência, o SQL falha em tempo de execução — não há validação automática do nome contra o schema.

---

## 7. Bootstrap — o que acontece no `dotnet run`

```
1. Database.Initialize()
   a) conecta SEM banco  → CREATE DATABASE IF NOT EXISTS `petlimeira`
   b) conecta NO banco   → executa Data/petlimeira.sql comando por comando
      (o script é idempotente: tudo é CREATE TABLE IF NOT EXISTS)
2. LoginFormClaro exige usuário e senha válidos
3. MainForm abre; a cada 30 s testa a conexão e pinta o rodapé de verde/vermelho
```

### Detalhes importantes

- **Nome do banco** — vem de `database.json` ou da variável de ambiente `PETLIMEIRA_DB_NAME`. O `CREATE DATABASE` e o `USE` que existem dentro do script `.sql` são **descartados** antes da execução, para que o alvo seja sempre o configurado. Implementação: o leitor do script pula essas linhas ao dividir o arquivo em comandos.

- **"Conecta SEM banco"** — a string de conexão inicial aponta para o servidor sem especificar `Database=...`. Se a conexão falhar (porta errada, serviço parado), o `Database.Initialize()` lança exceção; o `Program.cs` captura, mostra uma MessageBox explicando que o banco não está acessível e encerra. **Não há retry automático** — o usuário precisa corrigir e rodar de novo. Isso é intencional: erro de configuração deve ser visível.

- **Status do rodapé** — reavaliado a cada 30 s (timer no `MainForm`). Se o banco cair depois da inicialização, o rodapé fica vermelho mas o app não fecha; a próxima operação que tocar o banco reportará erro ao usuário.

---

## 8. Fluxo de uma operação

```
[Salvar Alterações]
   │
   ├─ LerEditorAgora()             lê todos os controles e converte tipos
   ├─ valida obrigatórios          (campo vazio / número ≤ 0)
   ├─ DetectarCamposAlterados()    compara com o snapshot do editor
   ├─ CrudService.SalvarEstado()   INSERT (id nulo) ou UPDATE (só alterados)
   │     └─ MySQL, tudo parametrizado (@nome, @preco...)
   ├─ CarregarDados(id)            SELECT * → DataTable → grid
   ├─ AtualizarEstadoEditorPorModo()
   └─ MessageBox "Registro adicionado: ID 12"
```

O **snapshot do editor** é uma cópia dos valores atuais dos controles feita ao carregar um registro. Quando o usuário clica em "Salvar", o motor compara o snapshot com o estado atual e monta um `UPDATE` **apenas com os campos alterados**. Isso reduz tráfego e evita sobrescrever campos que o usuário não tocou — mas **não** substitui controle de concorrência (ver seção 12).

---

## 9. Recursos da tela

| Recurso | Como aparece |
|---|---|
| **Busca** | campo "Pesquisar" com *debounce* de 300 ms; ignora acentos e caixa |
| **Ordenação** | clique no cabeçalho da coluna |
| **Inativos (lixeira)** | alterna entre ativos (`ativo=1`) e excluídos (`ativo=0`); o botão "Reciclados" vira "Reativar" nesse modo |
| **Importar/Exportar** | CSV da própria tela (cabeçalho = rótulos dos campos, não os nomes das colunas) |
| **Snapshot** | grava `Data/petlimeira-reverso.json` (diagnóstico, opcional). Não confundir com Backup (ver glossário) |
| **Status** | indicador "Dados carregados / Alterações não salvas / Salvando / Erro" |
| **Tooltip** | hover na célula mostra o conteúdo completo |
| **Ctrl+C** | copia o valor da célula |
| **Modo usuário** | alterna para um modo em que só é possível **adicionar** (não edita nem exclui) |

---

## 10. Regras de validação e criação

O `UserClass.cs` concentra as regras aplicadas ao criar/editar usuários:

- `usuario` precisa ser **único** (validado contra `usuarios.usuario`).
- `usuario` e `senha` são **obrigatórios**; campos vazios são rejeitados antes de chegar ao banco.
- A senha é sempre convertida para **SHA-256 hex minúsculo** pelo `HashService` antes do INSERT/UPDATE — o texto puro nunca é gravado.
- O usuário criado é marcado como `ativo = 1` por padrão.
- O **modo usuário** (seção 9) restringe as operações possíveis; no caso do cadastro de usuários, apenas adicionar é permitido nesse modo.

> **Observação didática:** SHA-256 é rápido e determinístico, o que serve ao escopo educacional. Em produção, hashes de senha usam algoritmos lentos com salt (bcrypt, scrypt, Argon2). O projeto **não** implementa salt — está registrado como limitação consciente, não como bug.

---

## 11. Tratamento de erros

- **Falha de conexão no bootstrap**
  `Program.cs` captura a exceção do `Database.Initialize()`, mostra MessageBox com a mensagem do driver e encerra. Não há retry automático.

- **Erro de SQL durante uma operação**
  Cada operação do `CrudService` roda em `try/catch`. Em caso de falha, a transação é revertida e o grid/editor não é atualizado; o indicador de status mostra "Erro" e uma MessageBox exibe a mensagem. O snapshot do editor permanece no estado anterior para permitir nova tentativa.

- **CSV inválido (importação)**
  O `DatabaseCsvService` valida o cabeçalho do arquivo contra os rótulos esperados pela tabela. Cabeçalho divergente ou linhas malformadas abortam a importação inteira (lote transacional). Nenhuma linha parcial é gravada.

- **`mysqldump` ausente**
  A tela de Backup detecta a ausência do executável **antes** de tentar rodar o processo e mostra uma mensagem clara (instalar o cliente do MySQL ou colocar o `mysqldump` no `PATH`). Não há tentativa silenciosa.

- **Banco cai depois de logado**
  O timer de 30 s detecta a perda e pinta o rodapé de vermelho. O app não fecha; a próxima operação que precisar do banco reportará erro ao usuário pelo mesmo caminho acima.

---

## 12. Concorrência e campos NULL (limitações)

### Concorrência

O projeto tem a coluna `updated_at`, mas o `UPDATE` gerado pelo `CrudService` **não** a usa em cláusula `WHERE` para controle otimista. Isso significa que, se dois usuários editarem o mesmo registro, o último "Salvar" vence (*last writer wins*) e o primeiro não é avisado.

Isso é aceitável no contexto educacional (uso *single-user*, sem sessões simultâneas). Para evoluir: incluir `AND updated_at = @snapshot_updated_at` no `WHERE` e tratar "0 linhas afetadas" como conflito, exibindo mensagem ao usuário.

### Campos NULL no UPDATE "só alterados"

O motor trata "campo vazio no editor" de duas formas, dependendo do `CampoCrud`:

- Se o campo for **obrigatório** → bloqueia antes de ir ao banco.
- Se o campo for **opcional** e estiver vazio → grava `NULL`.

Portanto, esvaziar um campo opcional no editor e salvar envia `NULL` explicitamente; não esvaziar mantém o valor anterior (não aparece no `UPDATE` porque o snapshot é igual).

---

## 13. Dívida técnica / legado

Vários arquivos antigos continuam no repositório fora do fluxo principal. Situação atual:

| Arquivo | O que era | Status |
|---|---|---|
| `Data/X.js` + `Data/package.json` | Script Node.js que lia o banco e gerava o JSON "de leitura" usado pelo app antigo. | Legado. **Pode ser apagado.** |
| `Data/JsonDataService.cs` | Lia aquele JSON "de leitura" no C#. | Legado. **Pode ser apagado.** |
| `Services/AutoCsvService` | Exportação CSV antes do `CsvCrudService`. | Legado. |
| `Services/ClientesService` | CRUD específico de clientes, antes do `CrudForm` genérico. | Legado. |
| `Services/ImportService` | Importação antes do `DatabaseCsvService`. | Legado. |
| `Services/ExportService` | Exportação antes do `DatabaseCsvService`. | Legado. |

**O que ainda é compilado:** todos os arquivos acima (fazem parte do `.csproj`), mas nenhum é referenciado pelo fluxo principal (`Program` → `Login` → `MainForm` → `CrudForm` → `CrudService`).

**O que pode ser apagado sem impacto no app:** `X.js`, `package.json`, `JsonDataService.cs` e os quatro Services legados — desde que se confirme que nenhuma tela ainda os referencia (busca por nome no código).

**O que ainda é necessário:** nada deles. A funcionalidade equivalente já está nos arquivos atuais (`CsvCrudService`, `DatabaseCsvService`, `CrudService`).

**Por que ficou:** histórico do projeto. `Docs/historico/` mantém os READMEs antigos de propósito, para mostrar a evolução.

> **Observação didática:** `AutoCsvService`, `ClientesService`, `ImportService` e `ExportService` foram substituídos por versões genéricas quando o `CrudForm` foi unificado. Já `X.js` + `JsonDataService` foram substituídos pelo acesso direto ao MySQL via `MySqlConnector` + `DataTable`.

---

## 14. Glossário

### A. Plataforma e tecnologia

| Termo | Significado |
|---|---|
| **.NET 8** | Plataforma/runtime e SDK da Microsoft usados para compilar e executar o app. |
| **net8.0-windows** | Target framework do projeto; indica .NET 8 voltado para Windows (necessário para WinForms). |
| **C# 12** | Versão da linguagem usada no projeto. |
| **Windows Forms** | Biblioteca nativa de interface desktop do .NET (janelas, grids, botões). |
| **PetLimeira.csproj** | Arquivo MSBuild que declara o alvo `net8.0-windows` e as dependências. |
| **SDK** | Software Development Kit; conjunto de ferramentas (`dotnet`) para compilar/rodar. |
| **`dotnet run`** | Comando que compila e inicia o programa a partir da pasta do projeto. |
| **Program.cs** | Ponto de entrada: inicializa banco, abre login e depois a janela principal. |
| **MainForm.cs** | Janela principal: menus, tela de boas-vindas e status do banco a cada 30 s. |

### B. Banco de dados

| Termo | Significado |
|---|---|
| **MySQL / MariaDB 8.x** | SGBD relacional usado como armazenamento. |
| **Porta 3307** | Porta TCP onde o banco escuta; evita conflito com a 3306 padrão. |
| **MySqlConnector 2.4.0** | Driver ADO.NET do MySQL usado **sem** ORM. |
| **ADO.NET** | API do .NET para acesso a dados relacionais (conexões, comandos, `DataTable`). |
| **ORM** | *Object-Relational Mapper* (ex.: Entity Framework). **Não usado** neste projeto. |
| **SQL parametrizado** | SQL com `@nome`, `@preco` etc., evitando injeção. |
| **`DataTable`** | Estrutura em memória que recebe o resultado de um `SELECT` e alimenta o grid. |
| **PK / Chave** | *Primary Key* — coluna identificadora única da linha. |
| **FK** | *Foreign Key* — referência a outra tabela. |
| **`mysqldump`** | Utilitário de linha de comando que exporta o banco; usado pela tela de Backup. |
| **`PATH`** | Variável de ambiente do SO; o `mysqldump` precisa estar nela para ser encontrado. |
| **Schema** | Estrutura de tabelas/colunas do banco (`petlimeira.sql`). |
| **Idempotente** | Que pode ser executado várias vezes sem efeito colateral (`CREATE TABLE IF NOT EXISTS`). |
| **Bootstrap do banco** | Sequência automática de criação do banco e das tabelas no início do app. |
| **`database.json`** | Arquivo de configuração de conexão. |
| **`PETLIMEIRA_DB_NAME`** | Variável de ambiente que sobrescreve o nome da base configurada. |
| **`CREATE DATABASE` / `USE`** | Comandos SQL ignorados pelo bootstrap para respeitar sempre o alvo configurado. |

### C. Arquitetura e padrões

| Termo | Significado |
|---|---|
| **CRUD** | *Create, Read, Update, Delete* — operações básicas de cadastro. |
| **`CrudForm`** | Motor genérico (~1.270 linhas) do qual as telas de cadastro herdam. |
| **`CrudService`** | Classe que monta SQL parametrizado a partir da definição de uma tela. |
| **`CampoCrud`** | Declaração de um campo da tela: nome da coluna, rótulo, tipo e obrigatoriedade. |
| **`TipoCampo`** | Enumeração dos tipos aceitos (ex.: `Decimal`, texto, data). |
| **POCO** | *Plain Old CLR Object* — classe simples de dados sem infraestrutura. |
| **Snapshot do editor** | Cópia dos valores atuais dos controles usada para detectar o que mudou antes do `UPDATE`. |
| **Lote transacional** | Várias operações SQL em uma transação única (tudo ou nada). |
| **Inativos / lixeira** | Registros com `ativo=0` (excluídos logicamente) que podem ser reativados. |
| **Modo usuário** | Modo restrito em que só é permitido **adicionar** registros. |
| **Legado** | Código mantido no repositório mas fora do fluxo principal (ex.: `X.js`, `JsonDataService`). |

### D. Interface e experiência

| Termo | Significado |
|---|---|
| **Debounce de 300 ms** | A busca só dispara 300 ms após o usuário parar de digitar. |
| **Tooltip** | Balão que mostra o conteúdo completo da célula ao passar o mouse. |
| **Indicador de status** | Rótulo "Dados carregados / Alterações não salvas / Salvando / Erro". |
| **`UiKit`** | Módulo interno com paleta de cores e geometria dos controles. |
| **`ModernButton` / `Icons`** | Componentes visuais customizados do projeto. |
| **Rodapé verde/vermelho** | Indicador de status da conexão, atualizado a cada 30 s pelo timer. |
| **Ctrl+C** | Atalho que copia o valor da célula. |
| **Inativos (botão)** | Alterna entre ativos (`ativo=1`) e excluídos (`ativo=0`); vira "Reativar" nesse modo. |

### E. Segurança e dados sensíveis

| Termo | Significado |
|---|---|
| **SHA-256** | Função de hash criptográfico; senhas em `usuarios.senha` ficam em hex minúsculo. |
| **CPF / CNPJ únicos** | Restrições UNIQUE no banco para evitar duplicidade de cadastro. |
| **`ativo`** | Coluna booleana usada para exclusão lógica (não se apaga a linha). |
| **`created_at` / `updated_at`** | Colunas de data/hora de criação e alteração. |
| **`HashService.cs`** | Serviço que gera SHA-256 em hex minúsculo. |
| **`UsuarioService.cs`** | CRUD de usuários. |
| **`UserClass.cs`** | Validação + regra de criação de usuário (ver seção 10). |

### F. Recursos de dados

| Termo | Significado |
|---|---|
| **CSV da tela** | Exportação cuja primeira linha (cabeçalho) usa os **rótulos** dos campos, não os nomes das colunas. |
| **CSV por tabela** | Importação/exportação no nível da tabela, em transação. |
| **Snapshot JSON** | Arquivo `Data/petlimeira-reverso.json` gerado para diagnóstico (opcional). |
| **`DatabaseSnapshotService`** | Serviço que produz o snapshot JSON. |
| **`BackupService`** | Envolve o `mysqldump` para gerar backup. |
| **`CsvCrudService`** | CSV de uma tela (cabeçalho = rótulos). |
| **`DatabaseCsvService`** | CSV por tabela (importação transacional). |

### G. Domínio e termos soltos

| Termo | Significado |
|---|---|
| **Consulta** | No domínio: atendimento/agendamento (tabela `agendamentos`). |
| **Tutor** | Dono do pet (registro em `clientes`). |
| **Inativos** | Registros com `ativo=0` (ver seção 9). |
| **JSON de leitura** | Legado: gerado pelo `X.js`, lido pelo `JsonDataService`. |
| **Snapshot JSON** | Arquivo de diagnóstico atual (**não** é backup). |
| **Backup** | Dump SQL gerado pelo `mysqldump`. |
| **Modo usuário** | Ver seção 9. |
| **Regra de criação** | Regras de `UserClass.cs` (ver seção 10). |
