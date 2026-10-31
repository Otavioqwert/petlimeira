# Relatório de Teste — Cadastro de Produtos (Tela "Estoque")

**Projeto:** PetLimeira (WinForms .NET 8, MySQL 8.4 / porta 3307, EF Core 9 no plano original)
**Ambiente de execução:** Windows 10, Visual Studio build `bin/Debug/net8.0-windows`, MySQL WAMP 8.4.7 (porta 3307), banco `petlimeira`
**Data da execução:** 30/10/2026
**Executor:** automação de UI (`Testes/teste_dinamico.py`) + verificação direta no MySQL

---

## 1. Mapeamento: arquivos do plano de teste → arquivos reais do projeto

O plano foi escrito para um CRUD "Modelos/…, FormProduto.cs, Dados/…". No PetLimeira os
equivalentes são:

| Arquivo do plano | Equivalente no projeto | Observação |
|---|---|---|
| `Modelos/ValidacaoProduto.cs` | **`Models/ValidacaoProduto.cs` (criado)** | Antes não existia arquivo de validação: as regras estavam embutidas e genéricas em `Forms/CrudForm.cs` |
| `FormProduto.cs` | `Forms/Cadastro/EstoqueForm.cs` | Tela que instancia o CRUD genérico (`CrudForm`) para a tabela `produtos` |
| `Dados/ProdutoDAO.cs` | `Services/CrudService.cs` | INSERT/UPDATE/DELETE diretos via MySqlConnector (não usa EF nem `SaveChanges`) |
| `Modelos/Produto.cs` | `Models/Produto.cs` | **Fora do fluxo** — a tela usa `DefinicaoCrud`/`CampoCrud`, não esta classe (ver questão 7) |
| `banco.sql` | `Data/petlimeira.sql` (tabela `produtos`) | — |

## 2. Correções aplicadas (arquivos alterados)

| Arquivo | O que mudou |
|---|---|
| `Models/ValidacaoProduto.cs` (novo) | Regras 1–3 com as **mensagens exatas** dos critérios: `"O nome é obrigatório."`, `"O preço deve ser maior que zero."`, `"A quantidade não pode ser negativa."` + `"Produto cadastrado com sucesso!"` |
| `Forms/Cadastro/EstoqueForm.cs` | Sobrescreve o novo ponto de extensão `ValidarRegrasDeNegocio()` (roda **antes** de qualquer gravação), informa `MensagemCriado`, libera a digitação de valor negativo em preço/estoque (para o CT03/CT04 dispararem a mensagem) e marca estoque/estoque mínimo como campos que **aceitam zero** |
| `Forms/CrudForm.cs` | Novo hook `protected virtual ValidarRegrasDeNegocio(...)` chamado no início de `Salvar()` (antes da validação genérica e antes do serviço); mensagem de sucesso agora pode ser customizada (`MensagemCriado`); numéricos com `AceitaZero` aceitam 0 e só rejeitam negativos; `NumericUpDown.Minimum` respeita `CampoCrud.Minimo` |
| `Services/CrudService.cs` | `CampoCrud` ganhou `Minimo` e `AceitaZero`; `DefinicaoCrud` ganhou `MensagemCriado` |

Build: `dotnet build` → **0 erros, 0 avisos.**

## 3. Teste estático (revisão de código)

| # | Pergunta | Arquivo | Sim/Não | Observação |
|---|---|---|---|---|
| 1 | Existe verificação para o nome vazio? | `Models/ValidacaoProduto.cs` (`ValidarNome`) | **Sim** | Chamado por `EstoqueForm.ValidarRegrasDeNegocio`, invocado em `CrudForm.Salvar()` antes do INSERT |
| 2 | A comparação do preço corresponde a "maior que zero"? | `Models/ValidacaoProduto.cs` (`ValidarPreco`) | **Sim** | `preco <= 0` → erro (zero e negativos rejeitados) |
| 3 | A comparação da quantidade corresponde a "não pode ser negativa"? | `Models/ValidacaoProduto.cs` (`ValidarQuantidade`) | **Sim** | `quantidade < 0` → erro; **zero é aceito** ("sem estoque" é válido) |
| 4 | As mensagens de erro são iguais às dos critérios? | `Models/ValidacaoProduto.cs` | **Sim (após correção)** | Antes: `"O campo obrigatório 'Nome do produto' está vazio ou inválido."` — divergente (defeito D01) |
| 5 | A tela chama a validação **antes** de gravar? | `Forms/CrudForm.cs` (`Salvar()`) | **Sim** | Hook roda antes do laço de obrigatórios e antes de `_servico.SalvarEstado(...)`; se retornar erro, exibe o MessageBox e faz `return` |
| 6 | Após `Add`/`Remove` a persistência acontece? | `Services/CrudService.cs` | **Sim (adaptado)** | Não há `SaveChanges` (o projeto não usa EF Core): `SalvarEstado()` executa `INSERT`/`UPDATE` e `Excluir()` executa `UPDATE ativo=0` (exclusão lógica) com `ExecuteNonQuery()` |
| 7 | `[Table]`/`[Column]` conferem com `banco.sql`? | `Models/Produto.cs` vs `Data/petlimeira.sql` | **Não se aplica** | O projeto não usa atributos de mapeamento. O mapeamento real é `DefinicaoCrud`/`CampoCrud` em `EstoqueForm.cs`: colunas `nome, unidade, estoque, estoque_minimo, preco_custo, preco_venda, categoria, codigo_barras, observacoes, id_fornecedor` → **todas existem** em `produtos`. Observação: `Models/Produto.cs` não é usado pela tela (candidato a remoção) |
| 8 | A exclusão pede confirmação? | `Forms/CrudForm.cs` (`Excluir()`) | **Sim** | `MessageBox Yes/No`: "Excluir este registro? Ele será movido para Reciclados." — verificado no CT06 |
| 9 | Nomes de variáveis/métodos claros? | Todos | **Sim** | Português consistente (`Salvar`, `Excluir`, `ValidarPreco`, `MsgNomeObrigatorio`). Risco: `CrudForm` é genérico — as regras de produto agora estão isoladas em `ValidacaoProduto`, evitando acoplamento |

## 4. Teste dinâmico (executado na tela real)

Verificação dupla: texto do MessageBox lido da janela nativa + consulta ao MySQL
(`select ... from produtos`) para confirmar gravação/não-gravação.

| ID | Regra | Entrada | Resultado esperado | Resultado obtido | Passou? |
|---|---|---|---|---|---|
| CT01 | 1 | Nome vazio, Preço 10, Qtd 5 | "O nome é obrigatório." + não grava | "O nome é obrigatório."; produtos ativos permaneceu 1 | **Sim** |
| CT02 | 2 | Nome Caneta, Preço **0**, Qtd 5 | "O preço deve ser maior que zero." + não grava | "O preço deve ser maior que zero."; ativos = 1 | **Sim** |
| CT03 | 2 | Nome Caneta, Preço **-5**, Qtd 5 | "O preço deve ser maior que zero." + não grava | "O preço deve ser maior que zero."; ativos = 1 | **Sim** |
| CT04 | 3 | Nome Caneta, Preço 10, Qtd **-1** | "A quantidade não pode ser negativa." + não grava | "A quantidade não pode ser negativa."; ativos = 1 | **Sim** |
| CT05 | 4 | Nome Caderno, Preço 25,90, Qtd 10 | "Produto cadastrado com sucesso!" + aparece na lista | "Produto cadastrado com sucesso!"; `select ... where nome='Caderno' and ativo=1` → **1 linha** (ativos = 2) | **Sim** |
| CT06 | 4 | Selecionar Caderno, Excluir, **Sim** | Caderno sai da lista | Confirmação exibida ("Excluir este registro? Ele será movido para Reciclados.") → respondido Sim → `ativo=0` no banco (ativos voltou a 1) | **Sim** |

**Resultado: 6/6 casos de teste passaram.**

Arquivo com os resultados brutos: `Testes/resultados_CT.json`
Automação reexecutável: `python Testes/teste_dinamico.py` (com o aplicativo aberto na tela de Estoque, ou fechado — o script faz login e abre o menu sozinho).

## 5. Relatório de defeitos

| ID | Severidade | Defeito | Situação |
|---|---|---|---|
| D01 | Alta | Mensagens de validação não correspondiam às dos critérios de aceitação (mensagem genérica "O campo obrigatório 'X' está vazio ou inválido.") | **Corrigido** — `Models/ValidacaoProduto.cs` |
| D02 | Alta | Regra 3 inexistente: quantidade usava o mesmo critério "maior que zero" (zerar estoque era bloqueado) e o `NumericUpDown` com `Minimum=0` impedia sequer digitar negativo (CT04 não executável) | **Corrigido** — `AceitaZero` + `Minimo` em `CampoCrud` |
| D03 | Média | Mensagem de sucesso era "Registro adicionado: ID x." em vez de "Produto cadastrado com sucesso!" | **Corrigido** — `DefinicaoCrud.MensagemCriado` |
| D04 | Baixa | `Models/Produto.cs` não é usado pela tela de cadastro (candidato a remoção ou a uso no lugar de `dynamic`/dicionários) | **Aberto** — fora do escopo das regras 1–4 |
| D05 | Baixa | Exclusão é **lógica** (`ativo=0`, vai para "Reciclados"), não remove a linha — o critério "sai da lista" é atendido (some da listagem padrão), mas o registro permanece no banco | **Conforme** — comportamento intencional do sistema; registrado para o avaliador |

## 6. Higiene dos dados de teste

A execução deixou registros de teste no reciclado (Caderno `id 2,3,4` com `ativo=0`).
Para limpar:

```sql
DELETE FROM produtos WHERE nome = 'Caderno';
```

(A linha `id 1 — Ração` é dado real e foi preservada.)
