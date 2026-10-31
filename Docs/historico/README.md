# PetLimeira — build reconstruída

Projeto WinForms .NET 8 com MySQL/MariaDB, CRUD padronizado, CSV espelho e cache local.

## Fluxo de dados

O MySQL continua sendo a fonte persistente. O aplicativo não depende de um SELECT de ida e volta para redesenhar a interface depois de cada operação.

1. A primeira abertura de um cadastro carrega a tabela do MySQL para um snapshot em memória.
2. A tela consulta esse snapshot local para pesquisa e visualização.
3. Um atualizador em segundo plano sincroniza os snapshots com o MySQL a cada 2 segundos.
4. Depois de um INSERT/UPDATE/DELETE confirmado pelo MySQL, o snapshot local é atualizado imediatamente com os valores que acabaram de ser persistidos.
5. O CSV espelho é atualizado a partir do snapshot local, sem exigir uma nova consulta ao banco logo após salvar.
6. Se uma leitura periódica do MySQL falhar, um snapshot já carregado permanece disponível para consulta; uma tentativa explícita de gravação continua exigindo o MySQL.

## Diagnóstico

O menu **Dados locais** contém:
- **Sincronizar cache com MySQL**: força uma nova leitura das tabelas registradas.
- **Diagnóstico de dados**: explica o estado da arquitetura local.

O menu **Banco: ...** verifica uma conexão nova e executa `SELECT VERSION()`.

## Observação

O projeto exige .NET 8 SDK e MySQL/MariaDB acessível conforme `Data/database.json`.
