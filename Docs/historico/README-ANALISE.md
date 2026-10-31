Correção de sincronização

Causa identificada: o timer de sincronização do cache (2 s) podia chamar CarregarDados enquanto o usuário criava um registro novo. Como _idAtual ainda era null, a proteção existente não considerava o editor ocupado. Isso podia substituir os controles e o snapshot por dados antigos do cache.

A correção adiciona _editorSujo. Alterações nos controles marcam o editor como sujo; enquanto estiver sujo, a sincronização automática atualiza apenas o cache e não redesenha a tela. Após salvar com sucesso, o editor é marcado como sincronizado.
