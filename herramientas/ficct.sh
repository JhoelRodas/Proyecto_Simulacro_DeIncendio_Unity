#!/usr/bin/env bash
# Manda órdenes al PuenteComandos de Unity y espera la respuesta.
# Uso:  herramientas/ficct.sh refresh
#       herramientas/ficct.sh "menu FICCT/12 - Luces del edificio y señalización de emergencia" guardar
# Cada argumento es una orden; se envían una por una, esperando el resultado de cada una (hasta 90 s).
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
CMD="$RAIZ/Temp/ficct_comando.txt"
RES="$RAIZ/Temp/ficct_resultado.txt"
mkdir -p "$RAIZ/Temp"

for orden in "$@"; do
  rm -f "$RES"
  printf '%s\n' "$orden" > "$CMD"
  espera=0
  traido=0
  while [ ! -f "$RES" ]; do
    sleep 1
    espera=$((espera + 1))
    # Unity en segundo plano revisa archivos muy de vez en cuando: se trae al frente una vez.
    if [ "$espera" -eq 4 ] && [ "$traido" -eq 0 ]; then
      traido=1
      powershell.exe -NoProfile -Command "Add-Type -AssemblyName Microsoft.VisualBasic; \$p = Get-Process -Name Unity -ErrorAction SilentlyContinue | Where-Object { \$_.MainWindowTitle -ne '' } | Select-Object -First 1; if (\$p) { [Microsoft.VisualBasic.Interaction]::AppActivate(\$p.Id) }" >/dev/null 2>&1
    fi
    if [ "$espera" -ge 90 ]; then
      echo "SIN RESPUESTA en 90 s: ¿Unity cerrado, con errores de compilación o con un diálogo abierto?"
      exit 1
    fi
  done
  cat "$RES"
done
