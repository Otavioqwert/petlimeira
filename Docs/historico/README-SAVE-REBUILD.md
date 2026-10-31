Reconstrução do fluxo de adicionar/salvar:
- O valor do editor é lido diretamente no clique; o snapshot de 333 ms não decide a operação.
- INSERT/UPDATE/DELETE continuam serializados pela fila.
- UPDATE compara banco x entrada campo a campo e só envia os campos diferentes.
- Após a escrita, o serviço relê a linha exata do banco.
- O cache é atualizado com a linha server-side completa; nenhum DataRow parcial é criado.
- A interface só marca o registro como adicionado/salvo depois da confirmação do banco.
- Se nenhum campo mudou, nenhum UPDATE é executado.
