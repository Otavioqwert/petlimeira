# Módulo de Usuários — PetLimeira

Documentação técnica do subsistema de contas de login do sistema PetLimeira.

---

## Visão geral

O módulo de usuários é responsável por **criar e autenticar contas de acesso ao sistema**. É uma ilha isolada dentro do projeto — não tem relação com os cadastros de Clientes, Pets, Funcionários ou qualquer outra entidade do pet shop.

Tabela no banco: `usuarios`
Colunas: `id_usuario`, `usuario`, `senha`, `ativo`

---

## Arquitetura em camadas

```
┌──────────────────────────────────────────────────────┐
│  UI (WinForms)                                       │
│  Forms/Usuarios/UsuariosForm.cs                      │
│  Forms/Login/LoginFormClaro.cs                       │
│  Forms/Login/LoginFormEscuro.cs                      │
└────────────────────┬─────────────────────────────────┘
                     │ chama
                     ▼
┌──────────────────────────────────────────────────────┐
│  Negócio                                             │
│  Services/UserClass.cs                               │
│  - validação                                         │
│  - regra de duplicidade                              │
│  - orquestra chamadas ao banco                       │
└────────────────────┬─────────────────────────────────┘
                     │ chama
                     ▼
┌──────────────────────────────────────────────────────┐
│  Persistência                                        │
│  Services/UsuarioService.cs                          │
│  - CRUD puro na tabela usuarios                      │
│  - hasheia senha antes de gravar                     │
└────────────────────┬─────────────────────────────────┘
                     │ usa
                     ▼
┌──────────────────────────────────────────────────────┐
│  Hashing                                             │
│  Services/HashService.cs                             │
│  - SHA-256 hex minúsculo                             │
│  - compatível com SHA2(texto, 256) do MySQL          │
└──────────────────────────────────────────────────────┘
```

Cada camada só conhece a de baixo. O form **nunca** monta SQL. O `UsuarioService` **nunca** valida regra de negócio. O `HashService` **nunca** toca em banco.

---

## `HashService.cs`

### Responsabilidade

Gera o hash SHA-256 de uma senha em texto puro, em hexadecimal minúsculo. O formato é idêntico ao que o MySQL/MariaDB produz com `SHA2(texto, 256)`, o que permite que o C# valide senhas gravadas diretamente no banco por scripts SQL.

### Assinatura

```csharp
public static string Sha256(string texto)
```

| Parâmetro | Tipo | Descrição |
|---|---|---|
| `texto` | `string` | Senha em texto puro. Não pode ser `null`. |

**Retorno:** string hexadecimal de 64 caracteres (minúsculos).

### Exemplo

```csharp
string hash = HashService.Sha256("1234");
// → "03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4"
```

### Observação de segurança

SHA-256 puro **não tem salt**. É melhor que texto puro, mas ainda vulnerável a ataques de dicionário pré-computado (rainbow tables). O ideal para um sistema novo seria PBKDF2 + salt aleatório por linha, ou bcrypt/Argon2. Como o login já está acoplado ao `SHA2(..., 256)` do MySQL, migrar exigiria:

1. Alterar a coluna `senha` (adicionar `salt`).
2. Reescrever este `HashService`.
3. Recalcular todos os hashes existentes.
4. Ajustar os `LoginForm*`.

Não dá pra fazer pela metade.

---

## `UsuarioService.cs`

### Responsabilidade

CRUD puro da tabela `usuarios`. **Toda** senha que passa por aqui é hasheada antes de tocar o banco — o texto puro nunca é persistido. É uma classe estática, sem estado.

### Métodos

#### `Listar(bool incluirInativos = false)`

Retorna a lista de usuários.

- `incluirInativos = false` (padrão): só usuários com `ativo = 1`.
- `incluirInativos = true`: inclui os reciclados também.

Ordenada alfabeticamente por `usuario`.

```csharp
var ativos = UsuarioService.Listar();
var todos  = UsuarioService.Listar(incluirInativos: true);
```

#### `BuscarPorId(long id)`

Retorna um `Usuario` ou `null` se não existir.

```csharp
var u = UsuarioService.BuscarPorId(42);
if (u is null) { /* não existe */ }
```

#### `Existe(string login, long? ignorarId = null)`

Verifica se já há um login cadastrado.

- `ignorarId`: em edição, use o próprio ID para não acusar duplicidade com o registro atual.

```csharp
bool jaTem = UsuarioService.Existe("joao");
bool outroTem = UsuarioService.Existe("joao", ignorarId: 42);
```

#### `Criar(string login, string senha, bool ativo = true)`

Insere um novo usuário. Hasheia a senha internamente.

**Retorna:** o `id_usuario` gerado pelo banco.

```csharp
long id = UsuarioService.Criar("joao", "1234", ativo: true);
```

#### `AtualizarDados(long id, string login, bool ativo)`

Atualiza `usuario` e `ativo` **sem mexer na senha**.

#### `TrocarSenha(long id, string novaSenha)`

Troca só a senha. Hasheia antes de gravar.

#### `Desativar(long id)` / `Reativar(long id)`

Soft delete. O usuário continua no banco, mas com `ativo = 0`, o que o tira do login e da listagem padrão.

---

## `UserClass.cs`

### Responsabilidade

Regras de negócio para criação de usuários. **Separa a lógica da aparência**: o form só coleta dados e exibe resultado, nada de `if` dentro de `OnClick`.

Toda operação retorna um `ResultadoUsuario` — que evita usar exceções para fluxos esperados (validação, duplicidade).

### Constantes

| Constante | Valor | Uso |
|---|---|---|
| `LoginMinimo` | `3` | Mínimo de caracteres no login |
| `SenhaMinima` | `4` | Mínimo de caracteres na senha |

### Método `Criar`

```csharp
public ResultadoUsuario Criar(string login, string senha, string confirmar, bool ativo)
```

Executa o fluxo completo:

1. Normaliza as strings (trim, `?? ""`).
2. Chama `Validar` — se retornar erro, devolve `Falha`.
3. Chama `UsuarioService.Existe` — se duplicado, devolve `Falha`.
4. Chama `UsuarioService.Criar` — persiste.
5. Devolve `Ok(id, "criado com sucesso")`.

Erros de banco são capturados e empacotados em `ResultadoUsuario.Falha` — o form não precisa de `try/catch`.

**Exemplo de uso:**

```csharp
var user = new UserClass();
var r = user.Criar("joao", "1234", "1234", ativo: true);

if (!r.Sucesso)
{
    MessageBox.Show(r.Mensagem);
    return;
}

MessageBox.Show($"Usuário criado com ID {r.Id}.");
```

### Método `Validar`

```csharp
public string? Validar(string login, string senha, string confirmar)
```

Valida **sem tocar no banco**. Útil para habilitar/desabilitar o botão de salvar em tempo real, ou para mostrar erro antes de tentar persistir.

**Retorna:** `null` se tudo OK; string de erro caso contrário.

**Regras aplicadas:**

| Regra | Mensagem |
|---|---|
| Login < 3 caracteres | "Usuário precisa ter ao menos 3 caracteres." |
| Login contém espaço | "Usuário não pode conter espaços." |
| Senha < 4 caracteres | "Senha precisa ter ao menos 4 caracteres." |
| Senha ≠ confirmação | "As senhas não coincidem." |

---

## `ResultadoUsuario`

Classe de transporte que representa o resultado de uma operação.

| Propriedade | Tipo | Descrição |
|---|---|---|
| `Sucesso` | `bool` | Se deu certo |
| `Mensagem` | `string` | Texto pronto para exibir ao usuário |
| `Id` | `long?` | ID gerado (só quando `Sucesso = true`) |

**Fábricas:**

```csharp
ResultadoUsuario.Ok(id, "mensagem de sucesso");
ResultadoUsuario.Falha("mensagem de erro");
```

---

## `Usuario` (model)

Classe que mapeia 1 linha da tabela `usuarios`.

```csharp
public sealed class Usuario
{
    public long id_usuario { get; set; }
    public string usuario { get; set; } = "";
    public string Senha { get; set; } = "";
    public bool Ativo { get; set; } = true;
}
```

> O nome `Senha` é usado tanto para o hash armazenado quanto para o campo no model. O valor em memória **sempre** é o hash — nunca o texto puro.

---

## Fluxo completo de criação

```
┌──────────────────────────────────────────────────────┐
│  UsuariosForm.Criar()  (evento do botão)             │
└────────────────────┬─────────────────────────────────┘
                     │
                     ▼
┌──────────────────────────────────────────────────────┐
│  UserClass.Criar(login, senha, confirmar, ativo)     │
│  ┌────────────────────────────────────────────────┐  │
│  │ 1. Normaliza strings                           │  │
│  │ 2. Validar() → erro? → Falha                   │  │
│  │ 3. UsuarioService.Existe() → duplicado? Falha  │  │
│  │ 4. UsuarioService.Criar()                      │  │
│  └────────────────────────────────────────────────┘  │
└────────────────────┬─────────────────────────────────┘
                     │
                     ▼
┌──────────────────────────────────────────────────────┐
│  UsuarioService.Criar()                              │
│  ┌────────────────────────────────────────────────┐  │
│  │ 1. HashService.Sha256(senha)                   │  │
│  │ 2. INSERT INTO usuarios ...                    │  │
│  │ 3. SELECT LAST_INSERT_ID()                     │  │
│  └────────────────────────────────────────────────┘  │
└────────────────────┬─────────────────────────────────┘
                     │
                     ▼
┌──────────────────────────────────────────────────────┐
│  HashService.Sha256(senha)                           │
│  → bytes UTF-8 → SHA-256 → hex minúsculo             │
└──────────────────────────────────────────────────────┘
```

---

## Fluxo de autenticação (login)

```
LoginFormClaro/Escuro.TentarEntrar()
        │
        │  calcula o hash da senha digitada
        ▼
HashService.Sha256(senha)
        │
        │  SELECT ... WHERE usuario=@u AND senha=@s AND ativo=1
        ▼
Database.OpenConnection() → retorna 1 linha ou null
        │
        ▼
UsuarioAutenticado = usuario (ou null)
```

> **Nota de melhoria futura:** este fluxo ainda está inline nos forms de login. O ideal seria mover para um método `UserClass.Autenticar(login, senha)`, mantendo a mesma separação de camadas que existe na criação.

---

## Banco de dados — schema esperado

```sql
CREATE TABLE usuarios (
    id_usuario  BIGINT       NOT NULL AUTO_INCREMENT,
    usuario     VARCHAR(50)  NOT NULL,
    senha       CHAR(64)     NOT NULL,   -- SHA-256 em hex = 64 chars
    ativo       TINYINT(1)   NOT NULL DEFAULT 1,
    PRIMARY KEY (id_usuario),
    UNIQUE KEY uk_usuario (usuario)
);
```

- `senha` guarda **sempre** o hash de 64 caracteres.
- `ativo` implementa soft delete (`0` = reciclado).
- A `UNIQUE` em `usuario` é redundante com `UsuarioService.Existe`, mas serve de rede de segurança.

---

## Como testar sem abrir o sistema

Como a lógica está separada da UI, dá pra testar `UserClass` sem formulário nenhum:

```csharp
var user = new UserClass();

// Login curto → falha
var r1 = user.Criar("ab", "1234", "1234", ativo: true);
Assert.False(r1.Sucesso);
Assert.Contains("3 caracteres", r1.Mensagem);

// Senha curta → falha
var r2 = user.Criar("joao", "12", "12", ativo: true);
Assert.False(r2.Sucesso);
Assert.Contains("4 caracteres", r2.Mensagem);

// Senhas diferentes → falha
var r3 = user.Criar("joao", "1234", "4321", ativo: true);
Assert.False(r3.Sucesso);
Assert.Contains("não coincidem", r3.Mensagem);
```

Isso só é possível porque a regra **não está enterrada dentro de um `Click` de botão**.

---

## Checklist de manutenção

Se um dia você precisar...

| Tarefa | Onde mexer |
|---|---|
| Trocar SHA-256 por PBKDF2 | `HashService.Sha256`, `UsuarioService` (2 lugares: `Criar`, `TrocarSenha`), `LoginForm*` (2 lugares), schema SQL |
| Adicionar campo `email` | Model `Usuario`, `UsuarioService.Listar/BuscarPorId/Criar/AtualizarDados`, `UsuariosForm` |
| Adicionar validação de força de senha | `UserClass.Validar` |
| Permitir login com e-mail | `LoginForm*.Autenticar` + `UsuarioService` (novo método) |
| Registrar log de tentativas | `UserClass.Autenticar` (método a criar) + nova tabela |
| Migrar para Identity do ASP.NET | Reescrever a camada toda — não vale a pena para WinForms |

---

## Resumo de arquivos

| Arquivo | Namespace | Papel |
|---|---|---|
| `Services/HashService.cs` | `PetLimeira.Services` | Hashing |
| `Services/UsuarioService.cs` | `PetLimeira.Services` | CRUD da tabela |
| `Services/UserClass.cs` | `PetLimeira.Services` | Regras de negócio |
| `Models/Usuario.cs` | `PetLimeira.Models` | Modelo (linha) |
| `Forms/Usuarios/UsuariosForm.cs` | `PetLimeira.Forms.Usuarios` | UI de cadastro |
| `Forms/Login/LoginFormClaro.cs` | `PetLimeira.Forms.Login` | UI de login |
| `Forms/Login/LoginFormEscuro.cs` | `PetLimeira.Forms.Login` | UI de login |