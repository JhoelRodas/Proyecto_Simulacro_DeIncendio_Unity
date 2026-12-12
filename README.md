# Simulacro de incendio en la FICCT (Unity)

Segundo parcial de Programación Gráfica. Simulacro de evacuación en primera persona dentro de un edificio de
4 pisos de la FICCT: suena la alarma, el fuego se propaga, la gente evacúa y tú debes ayudar a los que no pueden.

- **Motor:** Unity 6000.4.9f1, URP, Input System, AI Navigation (NavMesh), ProBuilder.
- **Escena principal:** `Assets/Scenes/Escenario.unity`.

## Cómo se juega

Al empezar hay unos 25 segundos de calma: las personas hacen sus actividades. Luego suena la alarma y empieza la
emergencia. El tiempo límite es de **4 minutos** desde la alarma.

### Controles

| Tecla / ratón | Acción |
|---|---|
| **W A S D** | Moverse |
| **Ratón** | Mirar |
| **Shift izquierdo** | Correr |
| **C** o **Ctrl** | Agacharse (el humo hace menos daño; se camina más lento) |
| **E** | Tomar un extintor; guiar a una persona; cumplir la misión del aula |
| **Clic izquierdo** (mantener) | Disparar el extintor |
| **Q** | Modo construcción: muestra un recuadro verde/rojo donde caería un bloque |
| **Clic izquierdo** (modo construcción) | Colocar un bloque que bloquea el paso (las personas buscan otra ruta) |
| **Clic derecho** (modo construcción) | Quitar el bloque que miras |
| **F** | Soltar el extintor (conserva la carga que le quede) |
| **R** | Reiniciar (en la pantalla de resultados o si te quemas) |

### Misiones

1. **Guiar a 3 personas atrapadas o desorientadas** hasta la salida. Se reconocen por la bolita roja (atrapadas) o
   amarilla (desorientada) sobre la cabeza. Acércate (menos de 3.5 m) y pulsa **E**: te siguen hasta la salida
   (cojeando). Los desorientados se quedan quietos asustados hasta que los guías.
2. **Revisar el aula vacía del piso 2.** Cuando suene la alarma, ve al cubo amarillo y pulsa **E**.
3. **Salvar al menos al 75 % de las personas** (que lleguen al punto de encuentro en el patio).

Al final se muestra la **pantalla de resultados**: tiempo, personas salvadas, misiones cumplidas, éxito o fracaso, y
botón para reiniciar. Fracasas si se acaba el tiempo, si no salvas suficientes personas o si te quemas.

### Peligros y ayudas

- **Fuego:** quema si lo tocas. **Se propaga** con el tiempo (un foco nuevo cada ~14 s, hasta 8).
- **Humo:** la niebla se espesa con los fuegos y hace daño en el piso donde hay fuego; **de pie duele más que agachado**.
- **Extintor:** hay uno por piso junto al ascensor. Apunta al fuego y mantén el clic izquierdo.
- **Ruta bloqueada:** a los ~18 s de la alarma la salida de emergencia (fondo del pasillo sur, planta baja) se
  bloquea con escombros; el NavMesh se recalcula y la gente usa la salida principal.
- **Luces:** al sonar la alarma las lámparas normales parpadean y se cortan; se encienden las luces rojas de
  emergencia y los carteles de salida brillan en verde (en rojo "BLOQUEADA" si la salida está cerrada).

## Dónde está cada requerimiento del enunciado

| # | Requerimiento | Dónde está |
|---|---|---|
| 1 | Ambiente FICCT (≥4 pisos, aulas, laboratorio, escalera, patio, ≥2 salidas, colisiones) | Generado por `Assets/Editor/GeneradorFICCT.cs` (menú FICCT 1–5); objeto `FICCT` y miniciudad en la escena |
| 2 | ≥20 personas con NavMesh, actividad propia, evacuación variable, desorientada | `Assets/Scripts/Simulacro/PersonaSimulacro.cs` (25 personas); NavMesh en el objeto `NavMesh` |
| 3 | Misiones (≥3 rescates con E + misión extra) y pantalla de resultados | `GestorSimulacro.cs`, `InteraccionJugador.cs`, `PuntoMision.cs` |
| 4a | Extintor con raycast y partículas | `Extintor.cs` (SphereCast + `Extintor_Chorro.prefab`), `ExtintorRecogible.cs`, `Fuego.cs` (se apaga) |
| 4b | Propagación de fuego y humo con corrutinas; más daño de pie que agachado | `SistemaFuego.cs` (corrutina `Propagar`), `HumoJugador.cs`, `ControladorPrimeraPersona.cs` (agacharse) |
| 4c | Ruta bloqueada con `NavMeshObstacle` (carve) y recálculo | `RutaBloqueada.cs`; la barrera tiene `NavMeshObstacle` con *Carving*; `PersonaSimulacro.cs` cambia de salida |
| 4d | Señalización e iluminación de emergencia con Shader Graph; corte de luces normales | `LucesEdificio.cs`, `SenalSalida.cs`, Shader Graph `Assets/Shaders/SG_Emergencia` (estados normal / emergencia / bloqueada) |

La documentación detallada de cada etapa y la tabla de cumplimiento están en `DOCUMENTACION.md`.

## Cómo regenerar la escena (herramientas del menú FICCT)

El edificio y casi todo el simulacro se crean con scripts de editor (menú **FICCT** de Unity). Orden:

1. `1` a `5`: terreno, pisos, techo, jugador y miniciudad.
2. Hornear el NavMesh (objeto `NavMesh`, botón *Bake*).
3. `7 - Armar personajes animados`, luego `6 - Crear personas y misiones`.
4. `10 - Extintores`, `11 - Fuego que se propaga, humo y ruta bloqueada`, `12 - Luces del edificio y señalización`.

## Créditos

- Personajes y animaciones: [Mixamo](https://www.mixamo.com) (Adobe), uso educativo.
- Base del proyecto (controlador en primera persona, fuego, salud, alarma): hecha en clase.
