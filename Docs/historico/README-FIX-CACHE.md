Correção específica:
O UPDATE estático continua enviando ao SQL somente os campos que mudaram.
Após o UPDATE, o cache recebe a linha completa (valores antigos + alterados).
Isso impede que uma linha parcialmente existente no cache seja criada com
NULL em coluna NOT NULL, causando falso erro depois que o MySQL já salvou.
