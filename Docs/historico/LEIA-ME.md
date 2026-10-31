# Histórico

Estes arquivos são registros das iterações anteriores do projeto e **não descrevem mais
o comportamento atual**. Foram movidos para cá para preservar o histórico (o projeto não
usa git).

| Arquivo | O que era |
|---|---|
| `README-ANALISE.md` | análise da sincronização de cache que existiu antes da leitura por JSON |
| `README-CACHE-REENGENHARIA.md` | desenho do cache em memória (removido) |
| `README-FIX-CACHE.md` / `README-FIX-INSERT.md` | correções pontuais daquela arquitetura |
| `README-NOVA-SINCRONIA.md` | sincronização de snapshots a cada 2 s (removida) |
| `README-SAVE-REBUILD.md` | reconstrução do fluxo de salvamento |
| `README-TOOLTIP-FIX.md` | correção do tooltip de célula (continua válida no código) |
| `README-VERIFICACAO-ESTATICA.md` | checklist de verificação estática |
| `README.md` | versão antiga da visão geral (descrevia o cache e o X.js como parte do app) |
| `TESTE-PATCH-COMBO-TUTOR.md` | roteiro de teste do ComboBox de tutor (continua válido como teste manual) |
| `Usuariocadastro.md` | documentação da tela de cadastro de usuário |

**Referência atual:** `../DOCUMENTACAO.md`.

Observação: o JSON (`petlimeira-reverso.json`) e o `X.js` deixaram de participar da leitura
de dados. Hoje o grid lê direto do MySQL e o botão "Gerar snapshot" apenas exporta um JSON
para diagnóstico.
