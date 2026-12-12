#!/bin/bash
# Guion del video: conduce una partida completa con el puente y la graba con Unity Recorder.
# Uso: herramientas/demo_video.sh [nombre]   (con Unity abierto y fuera de Play)
cd "$(dirname "$0")/.."
F=herramientas/ficct.sh
tp()   { $F "teletransportar $*" >/dev/null; }
tecla(){ $F "tecla $*" >/dev/null; }
paso() { echo "[$(date +%M:%S)] $*"; }
juego(){ $F juego; }
estado(){ juego | grep -E "Simulacro:|Jugador:|Fuegos:" | cut -c1-135; }
campo() { juego | grep -o "$1=[A-Za-z0-9.]*" | head -1 | cut -d= -f2; }

$F "velocidad 1" >/dev/null 2>&1; $F stop >/dev/null; sleep 5
$F play >/dev/null; sleep 9
$F "grabar ${1:-simulacro_FICCT}" | tail -1

paso "1. Patio y fachada"
tp -14 0.1 8 90 -3; sleep 3
tp -9 0.1 8 90 0; tecla "W 5"
paso "2. Entrada y pasillo planta baja"
tp 3 0.1 8 90 0; tecla "W 4"
tp 16 0.1 8 140 0; sleep 2; tp 16 0.1 8 40 0; sleep 2

paso "3. Recorrido por los pisos"
tp 28 3.3 8 90 0; tecla "W 3"
tp 30 3.3 13 90 6; sleep 3
tp 30 6.5 13 90 6; sleep 3
tp 30 9.7 13 90 6; sleep 3

paso "4. Extintor"
for i in 1 2 3; do
  tp 14.7 0.1 7.2 180 0; sleep 3; tecla "E 0.3"; sleep 2
  [ "$(campo extintor)" = "True" ] && break
done
estado

paso "5. ALARMA"
$F emergencia >/dev/null
tp 14 0.1 8 90 0; sleep 2
tp 14 0.1 8 180 -10; sleep 2
tp 14 0.1 8 0 -10; sleep 2

paso "6. Apagar el fuego"
for i in 1 2 3; do
  tp 33 0.1 12.4 78 17; sleep 2; $F "raton izq 6" >/dev/null; sleep 1
  juego | grep "Fuegos:" | grep -q "apagados=[1-9]" && break
done
estado

rescatar() {   # rescatar <numero de persona>
  local n=$1 antes l x y z
  antes=0
  for off in "0 -1.8" "-1.8 0" "0 1.8" "1.8 0"; do
    l=$($F personas | grep "^Persona_${n}_" | head -1)
    pos=$(echo "$l" | sed -E 's/.*pos=\(([^,]*),([^,]*),([^)]*)\).*/\1 \2 \3/')
    x=$(echo $pos | cut -d' ' -f1); y=$(echo $pos | cut -d' ' -f2); z=$(echo $pos | cut -d' ' -f3)
    set -- $off
    read px py pz yaw <<< $(awk -v x=$x -v y=$y -v z=$z -v dx=$1 -v dz=$2 'BEGIN{printf "%.2f %.2f %.2f %.0f", x+dx, y+0.1, z+dz, atan2(-dx,-dz)*180/3.14159}')
    tp $px $py $pz $yaw 0; sleep 1.5; tecla "E 0.3"; sleep 1.2
    l=$($F personas | grep "^Persona_${n}_" | head -1)
    [ "$(echo "$l" | cut -d"|" -f2 | tr -d " ")" != "Rutina" ] && { echo "   persona $n rescatada: $(echo "$l" | cut -d"|" -f2)"; return; }
  done
  echo "   persona $n NO se pudo rescatar"
}

paso "7. Rescates"
rescatar 23
rescatar 22
rescatar 21
rescatar 24
rescatar 25
estado

paso "8. Aula vacia"
tp 50 3.3 11.5 0 0; sleep 2; tecla "E 0.3"; sleep 3
estado

paso "9. Bloques"
tp 8 0.1 8 90 25; sleep 1; tecla "Q 0.3"; sleep 2
$F "raton izq 0.2" >/dev/null; sleep 3
tecla "Q 0.3"

paso "10. Salida al patio"
tp -6 0.1 8 90 0; sleep 1
tp -14 0.05 8 90 0
$F "velocidad 3" >/dev/null
for i in $(seq 1 40); do
  juego | grep "Simulacro:" | grep -q "terminado=True" && break; sleep 3
done
$F "velocidad 1" >/dev/null
paso "11. Resultados"
sleep 7
estado
$F detener | tail -1
sleep 3; $F stop >/dev/null
paso "fin"
