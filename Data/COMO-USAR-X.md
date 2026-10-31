# Atualizar aplicação

O botão **Atualizar aplicação** executa `node X.js` dentro da pasta `Data`.

O `X.js` consulta o MySQL e gera `petlimeira-reverso.json`. Somente depois que o script termina com sucesso, o C# lê o JSON e atribui os dados ao `DataGridView`.

Primeiro uso no computador: abra um terminal nesta pasta e execute:

```powershell
npm install
```

Depois, não é necessário chamar o X.js manualmente: cada clique em **Atualizar aplicação** executa o script.
