Correção específica do INSERT no cache:
o DataRow era inserido no DataTable antes de receber os campos obrigatórios.
Como a tabela em memória possui colunas AllowDBNull=false, o InsertAt disparava
"Column 'nome' does not allow null" depois que o MySQL já havia salvado o registro.

Agora, em uma linha nova:
1. cria DataRow;
2. define Id;
3. preenche todos os campos disponíveis;
4. somente então adiciona a linha ao DataTable.

O UPDATE continua alterando somente os campos informados.
