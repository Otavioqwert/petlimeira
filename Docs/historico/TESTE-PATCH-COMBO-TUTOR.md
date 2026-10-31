# Patch: ComboBox de tutores no cadastro de animais

**Data:** 17/10/2026
**Escopo:** substituir o campo numérico "Código do cliente" por um ComboBox com os tutores
na tela **Cadastro → Pets**, gravando `pets.id_cliente` corretamente (chave estrangeira).

---

## 1. O que foi alterado

| # | Arquivo | O que mudou | Por quê |
|---|---------|-------------|---------|
| 1 | `Services/CrudService.cs` | Enum `TipoCampo` ganhou `SelecaoRegistro`; `CampoCrud` ganhou os parâmetros opcionais `TabelaOrigem`, `ColunaId`, `ColunaTexto` | Permitir um ComboBox populado a partir de outra tabela, sem quebrar os forms existentes |
| 2 | `Forms/CrudForm.cs` | Novas classes `ComboRegistro` e `OpcaoRegistro`; métodos `CriarComboRegistro`, `CarregarOpcoesRegistro`, `SelecionarOpcao`, `RecarregarSelecoesDeRegistro`; `ObterValor`/`DefinirValor` com casos para `ComboRegistro`; `AtualizarAplicação` repovoa os combos | Toda a mecânica fica no CRUD genérico e reutilizável |
| 3 | `Forms/Cadastro/PetsForms.cs` | Campo `id_cliente` virou `TipoCampo.SelecaoRegistro` com rótulo **"Tutor (cliente)"**, obrigatório, apontando para `clientes` / `id_cliente` / `nome` | Entrega do pedido: ComboBox com os tutores |

**Arquivos NÃO alterados:** `Data/*`, `Models/*`, `MainForm.cs`, demais forms.

### Comportamento do ComboBox

| Situação | Comportamento esperado |
|----------|------------------------|
| Snapshot com clientes ativos e inativos | Lista só os `ativo = 1` |
| Dois tutores com o mesmo nome | Aparece `Nome (ID 12)` para desambiguar |
| Nenhum tutor / JSON ausente | Aparece `⚠ Falha ao carregar: ...` ou `(nenhum registro em clientes)`; `ObterValor` retorna `null` e o salvamento é bloqueado |
| Seleção vazia em campo obrigatório | MessageBox: "O campo obrigatório 'Tutor (cliente)' está vazio ou inválido." |
| Abrir um pet existente | O combo mostra o **nome** do tutor, não o número |
| Botão "Atualizar aplicação" | Combos são repovoados, mantendo a seleção atual |
| Gravação | O banco recebe o `id_cliente` (long) — nunca o texto do nome |

---

## 2. Teste automático (rápido, sem interface)

Pré-requisito: .NET SDK 10+ (builda net8.0-windows) e o projeto já compilado.

```bash
# 1) Compila o projeto principal (deve fechar com 0 Erros)
cd "$HOME/Documents/PetLimeira-modo-usuario-novo-fix"
dotnet build -v minimal

# 2) Roda o harness que instancia o PetsForms de verdade e valida o ComboBox
cd "$HOME/petlimeira-teste-combo"
dotnet run
```

Saída esperada (fim do log):

```
[OK] Controle: ComboRegistro (DropDownStyle=DropDownList)
[OK] 5 tutores ativos carregados (inativos excluídos)
[OK] ObterValor devolve long (id_cliente) nos 5 itens
[OK] DefinirValor(id) marca o tutor correto
[OK] Sem seleção, ObterValor retorna null (validação obrigatória trava o salvamento)
...
RESULTADO: TODAS AS VERIFICAÇÕES PASSARAM   (exit code 0)
```

> Observação: o número de tutores (5) vem do snapshot `bin/Debug/net8.0-windows/Data/petlimeira-reverso.json`.
> Se você cadastrar/atualizar clientes, rode o botão **Atualizar aplicação** (X.js) e ajuste a constante
> `ativosEsperados` em `Program.cs` do harness, se necessário.

### Fase de banco (opcional, requer MySQL na porta 3307)

O mesmo harness cria o schema, insere um pet com FK e limpa tudo na sequência.
Se quiser rodar só essa parte depois, o caminho é:

1. Suba um MySQL na porta 3307 (config em `bin/.../Data/database.json`).
2. `dotnet run` no harness → verifica `INSERT`, leitura de volta e recusa de FK inválida.

Para recriar o MySQL temporário usado no teste (datadir próprio, não mexe no WAMP):

```bash
MYSQL=/c/wamp64/bin/mysql/mysql8.4.7/bin
DATA="$HOME/petlimeira-teste-combo/mysqldata"
$MYSQL/mysqld.exe --no-defaults --initialize-insecure --datadir="C:/Users/otavio.mlopes1/petlimeira-teste-combo/mysqldata" --console
$MYSQL/mysqld.exe --no-defaults --datadir="C:/Users/otavio.mlopes1/petlimeira-teste-combo/mysqldata" --port=3307 --bind-address=127.0.0.1 --console   # deixa rodando
# encerrar:
$MYSQL/mysqladmin.exe --no-defaults -h127.0.0.1 -P3307 -uroot shutdown
```

---

## 3. Teste manual na interface (obrigatório para aprovar o patch)

1. Garanta MySQL escutando em `localhost:3307` (o `dotnet build`/`run` do app chama `Database.Initialize()` na largada e falha se não houver banco).
2. `cd "$HOME/Documents/PetLimeira-modo-usuario-novo-fix" && dotnet run`
3. Faça login (se não houver usuário, clique em **"Criar uma"** e cadastre).
4. Menu **Cadastro → Clientes**: confirme que há ao menos 1 cliente ativo (se não houver, cadastre um).
5. Menu **Cadastro → Pets**.
6. Clique em **Novo**.

Checklist da tela:

| # | Passo | Resultado esperado | OK? |
|---|-------|--------------------|-----|
| 1 | Olhar o primeiro campo do editor | Rótulo **"Tutor (cliente): *"** com um ComboBox (não caixa de números) | ☐ |
| 2 | Abrir o ComboBox | Lista os **nomes** dos clientes ativos, em ordem alfabética; sem clientes inativos | ☐ |
| 3 | Salvar sem escolher tutor | MessageBox "O campo obrigatório 'Tutor (cliente)' está vazio ou inválido." e o foco vai para o combo | ☐ |
| 4 | Escolher um tutor + preencher Nome e Espécie → **Salvar Alterações** | "Registro adicionado: ID n." | ☐ |
| 5 | Clicar no pet recém-criado no grid | O combo volta a mostrar o **nome** do tutor escolhido | ☐ |
| 6 | Trocar o tutor de um pet existente → Salvar | "Registro atualizado: ID n. Campos: Tutor (cliente)." | ☐ |
| 7 | Botão **Atualizar aplicação** | Grid recarrega e o combo mantém/relê os tutores sem erro | ☐ |
| 8 | Conferir no MySQL: `SELECT id_pet, id_cliente, nome FROM pets;` | `id_cliente` com o ID do tutor (número), não o texto | ☐ |
| 9 | Trocar o rótulo do combo para digitação (DropDown) | Não deve ser possível digitar: é `DropDownList` | ☐ |
| 10 | Botão **Exportar CSV** de Pets | Primeira coluna exporta o `id_cliente` numérico | ☐ |

---

## 4. Critério de aprovação

- [ ] `dotnet build` → **0 erros**
- [ ] Harness → **TODAS AS VERIFICAÇÕES PASSARAM** (exit 0)
- [ ] Checklist da seção 3 com todos os itens marcados

## 5. Rollback

O projeto **não é um repositório git**, então a reversão é manual. São 3 arquivos e o patch
não altera schema nem nenhum outro arquivo.

**(a) `Forms/Cadastro/PetsForms.cs`** — trocar o primeiro campo de volta para:

```csharp
new CampoCrud("id_cliente", "Código do cliente", TipoCampo.Numero, true),
```

**(b) `Services/CrudService.cs`** — remover do enum e do record os trechos novos:

```csharp
// enum: voltar a
public enum TipoCampo { Texto, Numero, Decimal, Data, DataHora, TextoLongo, Selecao }

// record: remover as 3 linhas finais (TabelaOrigem, ColunaId, ColunaTexto) e os /// <param>
```

**(c) `Forms/CrudForm.cs`** — remover, nesta ordem:

1. O bloco completo entre `// ─── ComboBox de chave estrangeira (ex.: tutor do pet) ───` e o fim de `RecarregarSelecoesDeRegistro()` (classes `ComboRegistro`/`OpcaoRegistro` + 4 métodos).
2. A linha `TipoCampo.SelecaoRegistro => CriarComboRegistro(campo),` dentro de `CriarControle`.
3. Em `ObterValor`: as 2 linhas do caso `ComboRegistro comboRegistro => ...`.
4. Em `DefinirValor`: o bloco `case ComboRegistro comboRegistro:` (7 linhas).
5. Em `AtualizarAplicacao`: a linha `RecarregarSelecoesDeRegistro();` e o comentário acima dela.
6. Opcional: a linha `using PetLimeira.Data;` (sobrar using não quebra a compilação).

Confirme com `dotnet build -v minimal` → 0 erros.

Banco: o patch **não altera schema** — `petlimeira.sql` continua idêntico.