# Reengenharia do cache baseada no X.js

A lógica de varredura do X.js foi portada para C# em DatabaseSnapshotService.

O aplicativo agora pode gerar Data/petlimeira-reverso.json contendo:
- banco;
- todas as tabelas;
- todas as colunas;
- tipo real da coluna;
- NULL/NOT NULL;
- DEFAULT;
- AUTO_INCREMENT;
- PRIMARY KEY;
- UNIQUE;
- FOREIGN KEY e tabela/coluna referenciada;
- contagem de registros;
- registros completos.

O JSON é um espelho/auditoria do MySQL/MariaDB. Ele NÃO substitui o banco
como fonte de verdade. O cache de execução continua em memória.

Isso separa claramente:
MySQL = fonte persistente
Cache C# = estado de execução
JSON reverso = snapshot verificável/diagnóstico


Correção: o snapshot usa `Database.OpenConnection()` já existente no projeto; não depende de `OpenConnectionAsync()`.
