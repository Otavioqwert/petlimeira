# PetLimeira — sincronização síncrona

A camada de dados foi simplificada para eliminar a fila de sincronização, `Task` em voo,
`Timer` global, `ConcurrentDictionary` de entradas e o padrão single-flight.

## Arquitetura

O MySQL é a fonte de verdade.

O cache mantém, por tabela, um array de objetos:

```text
cache[tabela] = [
  { Id: 1, nome: "...", ... },
  { Id: 2, nome: "...", ... }
]
```

Em C#, cada registro é um `Dictionary<string, object?>`. A `DataTable` é criada somente
na borda da interface para alimentar o `DataGridView`; ela não é mais a estrutura primária
do cache.

## Sincronização

Existe uma única operação central:

```csharp
CrudCacheService.Sincronizar(definicao);
```

Ela é síncrona e faz:

1. abre uma conexão com o MySQL;
2. executa o `SELECT` da tabela;
3. converte cada linha em objeto;
4. substitui o array do cache;
5. incrementa a versão do cache.

Não há solicitação pendente, fila ou processamento assíncrono.

## CRUD

Depois de `INSERT`, `UPDATE` ou `DELETE`, a operação SQL é confirmada e o cache é
reconstruído a partir do banco.

Nas importações CSV, várias gravações podem ocorrer seguidas sem sincronizar a cada linha;
ao final é feita uma única leitura completa da tabela. Isso evita `N` SELECTs para `N` linhas.

## Interface

Cada tela CRUD possui o botão **Atualizar do MySQL**. A atualização é deliberadamente
síncrona e não pode sobrescrever silenciosamente um editor em andamento.

A pesquisa continua sendo local: filtra o snapshot que já está em memória e não dispara
uma consulta ao MySQL a cada tecla.

## Vantagem

O fluxo ficou determinístico:

```text
Usuário
  ↓
CRUD síncrono
  ↓
MySQL
  ↓
Sincronizar()
  ↓
array de objetos em memória
  ↓
DataTable somente para a UI
```

Isso remove as condições de corrida introduzidas pela antiga sincronização em background.
