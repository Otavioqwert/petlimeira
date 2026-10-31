Fluxo reconstruído:
- Ao carregar/selecionar um registro, o editor tira uma fotografia (baseline) dos valores.
- O botão Salvar lê os controles novamente no instante do clique.
- Para registro existente, compara valor atual x baseline, campo por campo.
- Campos sem alteração não entram no UPDATE.
- Campo alterado entra no UPDATE.
- Para novo registro, todos os campos entram no INSERT.
- Após o banco confirmar, a linha exata do servidor é relida e enviada ao cache.
- A mensagem visual só confirma a adição/alteração depois da confirmação do banco.
- O cache não é usado para decidir quais campos o usuário alterou.
