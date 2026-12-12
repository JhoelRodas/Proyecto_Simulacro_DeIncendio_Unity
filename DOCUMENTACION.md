# Documentación del proyecto: Simulacro de incendio en la FICCT

Diario de lo que se fue haciendo, etapa por etapa, y por qué. Sirve para estudiar el proyecto antes de la presentación.
Proyecto Unity 6000.4.9f1 (URP, Input System, AI Navigation). Escena principal: `Assets/Scenes/Escenario.unity`.

## Tabla de cumplimiento del enunciado (actualizada: 11 de diciembre)

Leyenda: ✅ hecho y probado · 🟡 escrito pero **sin probar en Unity** · ❌ falta.

| # | Requerimiento del PDF | Estado | Dónde está / qué falta |
|---|---|---|---|
| 1 | Edificio ≥4 pisos, aulas, laboratorio, escalera, patio como punto de encuentro | ✅ | Etapa 1. El "laboratorio" son las salas de cómputo del piso 4 |
| 1 | ≥2 salidas (una de emergencia) | ✅ | Salida principal (pórtico) y de emergencia (fondo del pasillo sur) |
| 1 | Colisiones coherentes y no salir del escenario | ✅ | Colliders de los cubos, muros del perímetro y `LimiteEscenario` |
| 2 | ≥20 personas con NavMesh en distintas aulas y pisos | 🟡 | Etapa 4: 25 personas. Falta probar que suban y bajen escaleras |
| 2 | Actividad propia antes de la alarma | 🟡 | `PersonaSimulacro`, estado Rutina (25 s antes de la alarma) |
| 2 | Evacuan con la alarma, velocidad y ruta variables | 🟡 | Estado Evacuando: velocidad, retardo y salida al azar. **Evacúan, pero falta pulir (se deja para el final, junto con las animaciones)** |
| 2 | ≥1 persona desorientada hasta que el jugador la guía | 🟡 | Tipo Desorientada (amarilla) + tecla E |
| 3 | Salvar ≥3 personas atrapadas con E, que te siguen a la salida | 🟡 | 4 atrapadas (rojas) + estado Siguiendo |
| 3 | ≥1 misión adicional | 🟡 | Revisar el aula vacía del piso 2 |
| 3 | Pantalla de resultados (tiempo, salvadas, misiones, éxito/fracaso, reiniciar) | 🟡 | `GestorSimulacro` (OnGUI) |
| 4a | Extintor con raycast y partículas | 🟡 | `Extintor`, `ExtintorRecogible`, menú FICCT → 10. Un extintor por piso junto al ascensor; E recoge, clic izq. dispara, G suelta |
| 4b | Propagación de fuego y humo con corrutinas; más daño de pie que agachado | 🟡 | `SistemaFuego` (corrutina de brotes + humo), `HumoJugador`, agacharse con C o Ctrl. Menú FICCT → 11 |
| 4c | Ruta bloqueada con NavMeshObstacle (carve) y recálculo | 🟡 | `RutaBloqueada`: barrera con carve en el pasillo sur a los 18 s de la alarma; `PersonaSimulacro` cambia de salida. Menú FICCT → 11 |
| 4d | Señalización/iluminación de emergencia con Shader Graph (normal, emergencia, salida bloqueada) y corte de luces normales | 🟡 | `LucesEdificio` + `SenalSalida` (menú FICCT → 12): lámparas de techo, corte con parpadeo, luces rojas, carteles verdes y cartel rojo "BLOQUEADA". **Falta crear el Shader Graph `SG_Emergencia`** (mientras tanto usa URP con emisión) |
| — | Repositorio Git con historial de commits | ✅ | 3 commits subidos a GitHub (la etapa 4 aún sin commit) |
| — | README (controles, misiones, dónde está cada requerimiento) | ❌ | Se escribe al final con esta tabla |
| — | Build para Windows | ❌ | Falta |
| — | Video de 2 a 3 minutos | ❌ | Falta |

**Orden pendiente:** probar etapa 4 → extintor (4a) → propagación y agacharse (4b) → ruta bloqueada (4c) → Shader Graph (4d) → README, build y video.

---

## Cómo está organizado el proyecto

| Carpeta | Qué contiene |
|---|---|
| `Assets/Scripts/` | Scripts de clase: `ControladorPrimeraPersona`, `LimiteEscenario`, y en `Emergencia/` el `GestorEmergencia`, `Fuego`, `SaludJugador`, `HumoAmbiente`, `LucesAlarma`, `PersonaEvacuando` |
| `Assets/Scripts/Simulacro/` | Scripts nuevos: personas, misiones, tecla E, resultados (etapa 4) |
| `Assets/Editor/` | Scripts que **solo corren en el editor**, desde el menú **FICCT**. Construyen el edificio y colocan las personas |
| `Assets/Prefabs/` | `Persona`, `Fuego`, `Banca_Tablones`, etc. |
| `Assets/Materiales/FICCT/` | Materiales de colores creados por código |

**Idea clave:** el edificio no está modelado a mano: lo genera por código `GeneradorFICCT.cs` con cubos. Ventaja: si algo no gusta, se cambia el número en el código y se vuelve a ejecutar el menú. Los scripts de `Editor` no se arrastran a ningún objeto, se ejecutan desde el menú.

---

## Etapa 0 — Base de clase y repositorio
- Se partió del proyecto hecho en clase (jugador en primera persona, fuego, humo, luces de alarma, una persona con NavMeshAgent).
- Se creó el repositorio Git y se subió a GitHub (`JhoelRodas/Proyecto_Simulacro_DeIncendio_Unity`, rama `main`).
- **Requerimiento del PDF:** entregable "repositorio Git con historial de commits".

## Etapa 1 — El edificio (requerimiento 1)
- **Archivo:** `Assets/Editor/GeneradorFICCT.cs`. Menús `FICCT → 1 Terreno`, `2 Todos los pisos` (o `2a..2d` por piso), `3 Techo`, `4 Colocar jugador`.
- **Ejes:** X = largo del edificio (62 m), Z = ancho (16 m), Y = altura (4 pisos de 3.2 m).
- **Qué tiene:** 4 pisos, pasillo central, escalera de granito con 2 tramos que llega frente al ascensor, ascensor como columna cuadrada, aulas largas (piso 4 = salas de cómputo), oficinas de administración con puerta de vidrio, pórtico/patio de ladrillo al frente (punto de encuentro), 2 salidas (principal por el pórtico; emergencia al fondo del pasillo sur de la planta baja).
- **Planta baja:** lobby, caja con 2 ventanillas, biblioteca con puerta doble de vidrio, tienda con vitrina, cuartos, y un pasillo sur de columnas libres (arcada).
- **Colisiones:** cada cubo de Unity trae su Box Collider, así que paredes y suelo bloquean al jugador sin más pasos. Hay 4 muros altos en el perímetro y `LimiteEscenario` devuelve al jugador si sale.
- **Marcadores:** objetos vacíos con nombre (`P2_Aula_S4`, `P1_Caja`, `SalidaPrincipal`, `PuntoEncuentro`...). No se ven; sirven para colocar personas y misiones.
- **Requerimiento del PDF:** 1 (ambiente FICCT).

## Etapa 2 — Miniciudad
- **Menú:** `FICCT → 5 Miniciudad`. Calles (oeste, sur, norte) con líneas y cruce peatonal, garaje con techo azul y autos, cancha, árboles, postes y edificios vecinos.
- Solo es ambientación; no cuenta para el PDF, pero ayuda a la presentación.

## Etapa 3 — NavMesh
- **Qué es:** un mapa de las zonas por donde se puede caminar. El `NavMeshAgent` de cada persona busca rutas sobre él.
- Objeto `NavMesh` con el componente **NavMesh Surface** (Agent Type Humanoid, Collect Objects = All Game Objects). Se pulsa **Bake**.
- Radio 0.3 m (no pasa por huecos de menos de 0.6 m), altura 1.8 m, escalón máximo 0.75 m (los peldaños miden 0.16), pendiente máxima 45°.
- **Si se cambia el edificio, hay que volver a pulsar Bake.**
- **Requerimiento del PDF:** 2 (personas con NavMesh).

## Etapa 4 — Personas, misiones y resultados (requerimientos 2 y 3)
- **Menú:** `FICCT → 6 Crear personas y misiones`. Crea 25 personas, la misión del aula vacía, el `GestorSimulacro` y pone la tecla E al jugador.

### Scripts nuevos (`Assets/Scripts/Simulacro/`)
| Script | Qué hace |
|---|---|
| `PersonaSimulacro` | Máquina de estados de cada persona: **Rutina** (camina entre salas y pasillo de su piso, se queda 2–6 s en cada sitio) → **Evacuando** (va a una salida, 65 % principal / 35 % emergencia, y luego al punto de encuentro; velocidad 2.8–5.2 y retardo 0–3 s distintos para cada una) → **Salvada**. Las de tipo *Desorientada* o *Atrapada* quedan **Esperando** (amarilla/roja) hasta que el jugador pulsa E: pasan a **Siguiendo** (verde) y lo siguen hasta la salida |
| `GestorSimulacro` | Cuenta el tiempo desde la alarma, las personas salvadas y las misiones. Muestra el HUD y la pantalla de resultados. Reproduce la alarma |
| `InteraccionJugador` | En el jugador: con E guía a la persona cercana que necesita ayuda (alcance 3.5 m) o cumple la misión |
| `PuntoMision` | Un lugar donde E cumple una misión (revisar el aula vacía) |

### Cambios pequeños a scripts de clase
- `GestorEmergencia`: añadí `public static event Action EmergenciaIniciada` que se dispara junto al UnityEvent. Así el `GestorSimulacro` se entera de la alarma sin conectarlo en el Inspector.
- `SaludJugador`: añadí la propiedad `Derrotado` para que el gestor sepa si el jugador murió.
- La emergencia ahora empieza a los **25 s** (antes 5) para que se vea la actividad previa.

### Reglas del simulacro
- **Personas:** 20 normales (5 por piso) + 1 desorientada (piso 3, pasillo) + 4 atrapadas (piso 1 tienda, piso 2 aula, piso 3 aula, piso 4 sala de cómputo).
- **Misión 1:** guiar a 3 personas hasta la salida. **Misión 2:** revisar el aula vacía del piso 2.
- **Éxito:** 3 rescates + misión 2 + al menos el 75 % de las personas salvadas. **Fracaso:** el jugador se quema, o se acaba el tiempo (240 s) sin cumplir lo anterior.
- **Pantalla de resultados:** tiempo, personas salvadas, guiadas por el jugador, misión 2, éxito/fracaso y botón **Reiniciar** (tecla R). Está hecha con `OnGUI` (la forma más rápida de dibujar texto y botones).
- Los dos fuegos de clase se movieron dentro del edificio (biblioteca y pasillo del piso 2).
- **Requerimientos del PDF:** 2 (≥20 personas, actividad previa, evacuación con velocidad y ruta variables, persona desorientada) y 3 (misiones con E, pantalla de resultados).

### Cómo probarlo
1. Esperar a que compile. 2. Menú `FICCT → 6`. 3. Ctrl+S. 4. Play: durante 25 s las personas caminan; luego suena la alarma, evacúan y las amarillas/rojas se quedan quietas hasta pulsar E cerca de ellas.

## Etapa 5 — Personajes animados (mejora visual, sin voces todavía)
- **Origen:** modelos y animaciones de **Mixamo** (gratis, FBX for Unity). Se usan 3 modelos (`Remy`, `Ch03`, `Ch46`; se descartó `Aj`, ver "Problema encontrado") y 5 animaciones: Idle, Running, Terrified, Injured Walking y Start Walking. Los otros 8 modelos descargados se dejaron fuera porque pesan 20–58 MB cada uno y llenarían el repositorio.
- **Importante:** el modelo `Ch21` solo se usó para bajar las animaciones; al ser **Humanoid**, las animaciones sirven para cualquier personaje (Unity las "reajusta" al esqueleto de cada uno).
- **`ImportadorPersonajes.cs`** (Editor): al importar archivos de `Assets/Personajes` los pone en Humanoid, activa el bucle de las animaciones y convierte los materiales al shader de URP (si no, se verían rosados).
- **`GeneradorAnimaciones.cs`** (menú `FICCT → 7`): crea el **Animator Controller** y un prefab por personaje (`Persona_Remy`, `Persona_Ch03`, `Persona_Ch46`).
  - Estado *Locomoción*: un **Blend Tree** 1D según la velocidad del agente (0 = quieta, 1.4 = camina, 4.2 = corre).
  - Estado *Herida*: igual pero con la animación de caminar herido (la persona que rescatas).
  - Estado *Asustada*: animación Terrified (atrapadas y desorientada).
- **Cómo se controla:** `PersonaSimulacro.Animar()` mira la velocidad del `NavMeshAgent` y el estado de la persona y actualiza los parámetros `Velocidad`, `Asustada` y `Herida`. El Animator no mueve a la persona (`applyRootMotion = false`): la mueve el NavMesh.
- **Estatura:** los FBX llegan con escalas distintas (algunos salieron gigantes). El menú 7 mide cada modelo y lo escala a 1.75 m con los pies en el suelo.
- **Variedad:** cada persona recibe un tinte suave al azar para que los 4 modelos no se vean repetidos. Al ser atrapada/desorientada el tinte cambia a rojo/amarillo.
- **Problema encontrado (y cómo se resolvió):** con los modelos puestos, la pantalla del juego se llenaba de un color plano y parpadeaba. Pasos para encontrar la causa: (1) se leyó el log del editor `%LOCALAPPDATA%\Unity\Editor\Editor.log` y se vio un torrente de errores "Animator is not playing an AnimatorController" (se cortó con una protección en `PersonaSimulacro.Animar`); (2) se desactivó el objeto `Personas` y el problema desapareció, así que las personas eran la causa; (3) se midieron los modelos con un diagnóstico (todos de 1.75 m, la cámara no estaba dentro de ninguno); (4) se creó un menú de prueba por personaje y se descubrió que **solo `Aj` fallaba**. Se eliminó `Aj`. Lección: para encontrar un fallo, aislar una variable a la vez.
- **Texturas y traje:** "Without Skin" solo se aplicó a las animaciones; los personajes sí traen ropa y texturas incrustadas en el FBX, pero Unity no las usaba (salían de un solo color). El menú 7 las extrae a `Assets/Personajes/Texturas`, crea un material URP por cada material del FBX (`Assets/Personajes/Materiales`) y se lo asigna al FBX con `AddRemap`. Ya no se tiñe a las personas: el estado (desorientada, atrapada, rescatada) se muestra con una **bolita de color sobre la cabeza** (amarilla, roja, verde).
- **Animaciones en T-pose:** el log mostraba "Controlador: NINGUNO": el enlace al Animator Controller guardado dentro del prefab se pierde en el juego. Se asigna ahora por código en `PersonaSimulacro.Awake` desde un campo que rellena el menú 6.
- **Limitación conocida:** falta la animación `Walking` normal; la rutina usa `Start Walking`, que se nota un poco cortada. Si se descarga `Walking.fbx` (In Place) y se pone en `Assets/Personajes/Animaciones`, el menú 7 la usa sola.
- **Cómo aplicarlo:** esperar a que Unity importe → `FICCT → 7` → `FICCT → 6` → Ctrl+S → Play.

---
*Pendiente (se documenta al hacerlo):* extintor, propagación de fuego y humo + agacharse, ruta bloqueada, señalización con Shader Graph, README, build y video.

### Etapa 5b — Ajuste de animaciones (aprendido, 11 de diciembre)
Herramientas de prueba: `FICCT → 8` (desfile de personajes numerados) y `FICCT → 9` (un personaje que reproduce las 9 animaciones con cartel; flechas ↑/↓ ajustan la altura del modelo en vivo).
- **Texturas:** los materiales se enlazan por palabra clave (`Bodymat` ↔ `Remy_Body_Diffuse`) o por número (`_1001` cuerpo, `_1002` pelo). Las texturas se reducen a 1024 px.
- **Animaciones que se congelaban:** el bucle (*Loop Time*) no se guardaba porque `OnPreprocessModel` reescribía la lista de clips vacía en cada reimportación. Ahora lo activa `ImportadorPersonajes.ActivarBucles()` (lo llaman los menús 7 y 9).
- **Pies en el aire:** el modelo se baja 5 cm (`AjusteAltura = 0.05` en `GeneradorAnimaciones`; medido a ojo: de 0.12 a 0.07).
- **Intentos que NO funcionaron (no repetir):** (1) Root Transform "Feet" + bloqueos de rotación/XZ empeoró la caminata; (2) hacer que las animaciones copien el avatar de Ch03 dejó los FBX sin clips y el personaje atascado en una pose. `ActivarBucles` restaura `CreateFromThisModel` si ve ese estado.
- **Pendiente (estético, bajo impacto):** la caminata de Mixamo se ve "de marcha" y el fémur se deforma un poco. Posible solución: otra caminata de Mixamo (In Place) o bajar las animaciones con un personaje de proporciones parecidas.
