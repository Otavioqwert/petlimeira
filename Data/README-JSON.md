# Snapshot da aplicação

`petlimeira-reverso.json` é gerado pelo `X.js` quando o usuário clica em **Atualizar aplicação**.

O C# não mantém cache persistente: `JsonDataService.Listar()` lê o arquivo atual do disco a cada chamada.
