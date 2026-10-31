#!/usr/bin/env bash
# Verificação do PetLimeira: build + harness.
# Uso:  bash verificar.sh
# O harness roda em banco descartável (cria e apaga) e, no fim, faz leitura
# somente-leitura no banco real para provar que as telas abrem.
set -uo pipefail

AQUI="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
HARNESS="${PETLIMEIRA_HARNESS:-$HOME/petlimeira-teste-fixes}"
falhas=0

ok()  { echo "[OK] $1"; }
bad() { echo "[FALHA] $1"; falhas=$((falhas + 1)); }

if [ ! -d "$HARNESS" ]; then
    echo "Harness não encontrado em $HARNESS"
    echo "Defina PETLIMEIRA_HARNESS=/caminho/do/harness e rode de novo."
    exit 1
fi

echo "=== build ==="
saida=$(cd "$AQUI" && dotnet build -v minimal 2>&1) || true
echo "$saida" | tail -3
echo "$saida" | grep -q "0 Erro(s)"  && ok "compilou"          || bad "erro de compilação"
echo "$saida" | grep -q "0 Aviso(s)" && ok "sem avisos"        || bad "avisos no build"

echo
echo "=== harness: banco descartável ==="
descartavel=$(cd "$HARNESS" && dotnet run 2>&1) || true
echo "$descartavel" | grep -E "^\[FALHA\]|RESULTADO"
echo "$descartavel" | grep -q "TODAS AS VERIFICACOES PASSARAM" && ok "banco descartável" || bad "banco descartável"
echo "$descartavel" | grep -q "banco de teste removido"         && ok "limpeza do banco"  || bad "banco de teste sobrou"

echo
echo "=== harness: leitura no banco real ==="
real=$(cd "$HARNESS" && dotnet run -- real 2>&1) || true
echo "$real" | grep -E "^\[FALHA\]|RESULTADO"
echo "$real" | grep -q "TODAS AS VERIFICACOES PASSARAM" && ok "telas abrem com dados reais" || bad "leitura real"

echo
if [ "$falhas" -eq 0 ]; then
    echo "RESULTADO: TUDO VERDE"
else
    echo "RESULTADO: $falhas FALHA(S)"
fi
exit "$falhas"
