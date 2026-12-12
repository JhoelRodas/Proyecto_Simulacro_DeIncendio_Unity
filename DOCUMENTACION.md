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
| 2 | ≥20 personas con NavMesh en distintas aulas y pisos | ✅ | Etapa 4: 25 personas. Probado: 5 normales por piso + 4 atrapadas + 1 desorientada; las de los pisos 2 a 4 bajan por las escaleras |
| 2 | Actividad propia antes de la alarma | ✅ | `PersonaSimulacro`, estado Rutina (25 s antes de la alarma) |
| 2 | Evacuan con la alarma, velocidad y ruta variables | ✅ | Estado Evacuando: velocidad, retardo y salida al azar. Probado: algunas caminan y otras corren, con retardo de reacción y elección de salida por la ruta más corta |
| 2 | ≥1 persona desorientada hasta que el jugador la guía | ✅ | Tipo Desorientada (amarilla) + tecla E |
| 3 | Salvar ≥3 personas atrapadas con E, que te siguen a la salida | ✅ | 4 atrapadas (rojas) + estado Siguiendo |
| 3 | ≥1 misión adicional | ✅ | Revisar el aula vacía del piso 2 |
| 3 | Pantalla de resultados (tiempo, salvadas, misiones, éxito/fracaso, reiniciar) | ✅ | `GestorSimulacro` (OnGUI) |
| 4a | Extintor con raycast y partículas | ✅ | `Extintor`, `ExtintorRecogible`, menú FICCT → 10. Un extintor por piso junto al ascensor; E recoge, clic izq. dispara, G suelta |
| 4b | Propagación de fuego y humo con corrutinas; más daño de pie que agachado | ✅ | `SistemaFuego` (corrutina de brotes) + `ZonaHumo` (nube de humo por foco que crece y baja, sin niebla global) + `HumoJugador` (daño según la zona; agachado ×0,25; velo gris local). Menú FICCT → 11 |
| 4c | Ruta bloqueada con NavMeshObstacle (carve) y recálculo | ✅ | `RutaBloqueada`: derrumbe con carve en la escalera central a los 18 s; `ConstructorBloques`: el jugador coloca bloques (B, clic derecho, X) que también recortan el NavMesh; `PersonaSimulacro` recalcula la ruta por el NavMesh cada ~0,8 s y cambia de salida. Menús FICCT → 11 y 15 |
| 4d | Señalización/iluminación de emergencia con Shader Graph (normal, emergencia, salida bloqueada) y corte de luces normales | ✅ | `Assets/Shaders/SG_Emergencia.shadergraph` (generado por FICCT → 13) + `LucesEdificio` + `SenalSalida` (FICCT → 12). Probado con capturas: cartel verde, verde pulsante, rojo "BLOQUEADA"; lámparas se cortan y salen las rojas |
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

### Etapa 6 — Shader Graph, luces y control del editor (12 de diciembre)
- **Luces (FICCT → 12):** 75 lámparas de techo (panel emisivo + luz de punto) sobre las salas y pasillos; al sonar la alarma parpadean y se cortan (`LucesEdificio`), baja la luz ambiente y se encienden 21 luces rojas. Carteles con TextMeshPro (el `TextMesh` clásico se dibuja siempre encima de todo y se veía cruzado).
- **Shader Graph `SG_Emergencia` (FICCT → 13):** el archivo `.shadergraph` se generó por código (es JSON) y Unity lo importó sin errores. Recibe `_Estado` (0 normal, 1 emergencia, 2 bloqueada) y calcula `lerp(lerp(ColorNormal, ColorEmergencia, saturate(Estado)), ColorBloqueada, saturate(Estado−1))`, multiplicado por un pulso `sin(Tiempo×Velocidad)×Amplitud+Base` que solo actúa desde la emergencia, y por `Intensidad`. Son 22 nodos y 9 propiedades.
- **Puente de comandos (`PuenteComandos.cs` + `herramientas/ficct.sh`):** permite ejecutar menús, guardar, dar Play y sacar capturas desde la línea de comandos para probar sin hacer clic. Solo se usa en desarrollo.

### Etapa 7 — Segunda escalera, derrumbe y bloques del jugador (12 de diciembre)
**Problema detectado:** solo había una escalera, así que desde los pisos 2 a 4 todos bajaban por el mismo lugar y la "ruta bloqueada" (cubos en el suelo de la planta baja) no tenía sentido.

- **Escalera de emergencia exterior (este):** `GeneradorFICCT.EscaleraEste`, dos tramos con descanso por piso, pegada a la pared del fondo (X = 62). En los pisos 2 a 4 hay una puerta al final del pasillo que da a una plataforma. Con esto cada piso tiene **dos rutas reales**. Se regenera con FICCT → 2 y se vuelve a hornear con FICCT → 14.
- **Decisión de ruta inteligente (`PersonaSimulacro`):** cada persona calcula con `NavMesh.CalculatePath` la **longitud real** del camino a cada salida (con un pequeño sesgo personal) y elige la más corta. Cada ~0,8 s vuelve a pensar: si su ruta quedó bloqueada, cambia a la otra; si ninguna es alcanzable, espera con una bolita naranja. El HUD cuenta "Personas que cambiaron de ruta".
- **Derrumbe (`RutaBloqueada`):** a los 18 s de la alarma cae un derrumbe sobre el descanso de la escalera central (NavMeshObstacle con *carve*). Los carteles "SALIDA" de esa escalera pasan al estado rojo "BLOQUEADA" del Shader Graph, y en cada piso hay un cartel verde "SALIDA EMERGENCIA" junto a la puerta de la escalera este.
- **Bloques del jugador (`ConstructorBloques`):** tecla **Q** activa el modo construcción (aparece el recuadro de vista previa, verde si se puede y rojo si no); **clic derecho** coloca un cubo de 1 m alineado a una cuadrícula y que se puede apilar; **X** quita el que miras. Cada bloque tiene `NavMeshObstacle` con *carve*, así que las personas recalculan al instante. Máximo 60. Menú FICCT → 15.
- **Pruebas con el puente:** con el derrumbe, 5 personas cambiaron de ruta y las 20 normales se salvaron; con 4 bloques sobre el descanso de la escalera este, otra persona cambió de ruta y, al cerrarse también la central, las de arriba quedaron esperando (naranja).

### Etapa 8 — Humo por zonas e iluminación de la emergencia (12 de diciembre)
**Problema detectado:** el humo era niebla global de Unity (`RenderSettings.fog`), así que se espesaba en todo el escenario y oscurecía hasta el cielo. Además la emergencia quedaba muy oscura y teñida de rojo (luz ambiente 0,3, sol bajado a 0,4 y luces rojas de alarma muy intensas y de largo alcance).

- **`ZonaHumo` (nuevo):** cada fuego tiene su propia nube de humo. Empieza como una capa fina junto al techo, y durante unos 45 s crece (radio hasta 6,5 m) y baja hacia el suelo. Solo afecta al mismo piso, las paredes la frenan casi por completo, y al apagar el fuego se disipa.
- **`SistemaFuego`:** se quitó la niebla global (se fuerza `RenderSettings.fog = false`) y `HumoEn(posición)` toma la nube más densa que cubre ese punto.
- **`HumoJugador`:** el daño y un velo gris sobre la pantalla dependen solo de estar dentro de una nube. Agachado recibe un cuarto del daño y un velo más ligero.
- **Iluminación:** luz ambiente de emergencia 0,7; el sol baja solo un 20 % (afuera sigue siendo de día); las luces rojas de alarma tienen alcance máximo de 10 m e intensidad máxima de 1,8.
- Prueba con el puente a los ~40 s: humo localizado en la biblioteca y en el pasillo del piso 2, el resto del edificio y el cielo sin cambios.

### Etapa 9 — Sala de docentes y bancas de la planta baja (12 de diciembre)
- **Sala de docentes (cuarto nuevo):** está al oeste de la escalera central, bajo la terraza (X de 6 a 12, Z de 10 a 16). Tiene paredes propias, una puerta hacia el patio (X = 7), una ventana al norte y un cartel "SALA DE DOCENTES" (TextMeshPro) sobre la puerta. Dentro hay una mesa de reuniones con 5 sillas, dos escritorios con silla, casilleros, estante y una pizarra blanca. Se genera en `GeneradorFICCT.SalaDocentes` (FICCT → 2a), con el marcador `P1_Docentes`. El cuarto del este (X 20–26) se queda como estaba.
- **Bancas:** el prefab `Banca_Tablones` se coloca ahora a lo largo de Z (de cara al patio, como en la terraza) y un 30 % más grande (`EscalaBancas`). Planta baja: 3 en el patio cubierto y 2 en la plaza sur. Piso 2 (terraza): 5 (3 junto al borde y 2 más atrás). Se generan en `BancasPlantaBaja` y `Portico`.
- Tras regenerar la planta baja se vuelve a hornear el NavMesh (FICCT → 14) y se regeneran las luces (FICCT → 12).

### Etapa 10 — Pruebas a fondo (12 de diciembre)
Se probó el juego de punta a punta con el puente de comandos, que ahora simula **teclado y ratón reales** (Input System): `tecla`, `raton`, `teletransportar x y z giro inclinación`, `velocidad`, `personas` y `juego` (estado del simulacro, vida, fuegos, misión, daño por humo).

| Prueba | Resultado |
|---|---|
| Reparto de personas antes de la alarma | ✅ 25 personas: 5 normales por piso (4 pisos), 4 atrapadas, 1 desorientada. Las 25 se mueven con su rutina |
| Evacuación y escaleras | ✅ Las 20 normales llegan al punto de encuentro, incluidas las de los pisos 2 a 4 (bajan por las escaleras) |
| Ruta bloqueada | ✅ A los 18 s cae el derrumbe en la escalera central; entre 2 y 5 personas cambian de ruta |
| Extintor (E, clic izquierdo, G) | ✅ Se toma con E, apaga el fuego con el clic izquierdo, se suelta con G y se vuelve a recoger |
| Propagación del fuego | ✅ Brotan fuegos nuevos cerca de uno encendido, en el mismo piso |
| Humo: más daño de pie que agachado | ✅ Misma densidad: 8,0 de daño/s de pie y 2,0 agachado. Lejos del humo: 0 |
| Rescates con E | ✅ Las 3 personas rescatadas siguen al jugador y se salvan en la salida; cuenta 3/3 |
| Misión extra con E | ✅ Revisar el aula vacía (piso 2) |
| Pantalla de resultados | ✅ Éxito (tiempo, salvadas, rescates, misión), fracaso por tiempo ("Faltaron rescates. No revisaste el aula vacía"), fracaso por quemarse |
| Reiniciar con R | ✅ Vuelve todo al inicio (25 personas en rutina, 0 salvadas, fuegos apagados) |
| Bloques del jugador (Q, clic izquierdo coloca, clic derecho quita) | ✅ El recuadro verde aparece solo en modo construcción; se coloca y se quita |
| Excepciones en la consola durante las pruebas | ✅ Ninguna |

**Errores encontrados y corregidos en estas pruebas**
1. **El humo hacía menos daño de pie que agachado** (al revés de lo pedido): el rayo que decide si hay una pared entre el fuego y el jugador chocaba con la cápsula del propio jugador de pie. Ahora ignora personajes y fuegos (`ZonaHumo.HayPared`).
2. **La alarma podía dispararse dos veces** (la automática de 25 s más otra) y reiniciaba a las personas que ya seguían al jugador: `GestorEmergencia` ahora solo suena una vez.
3. **El NavMesh horneado no se guardaba como archivo** (solo en memoria): `FICCT → 14` ahora lo escribe en `Assets/Scenes/Escenario/NavMesh-NavMesh.asset`.
4. **Textos encimados en la pantalla de resultados** ("¡HUMO!", "TE QUEMASTE", ayuda de construcción): se ocultan al terminar.

### Etapa 11 — Puertas funcionales y equipamiento de salas (12 de diciembre)
1. **Sala de docentes:** el cuarto sobresale 1,4 m hacia el patio (su pared sur pasó de Z = 10 a Z = 8,6), así la puerta está en la pared lateral este del cuarto (la que mira a la escalera, 1 m de ancho) y se abre hacia adentro; el letrero está encima de ella.
2. **Puertas funcionales** (`PuertaFuncional.cs`, generadas dentro de `ParedXConPuerta` en `GeneradorMobiliario.cs`): cada puerta tiene hoja y bisagra y se abre hacia el lado contrario del pasillo.
   - El jugador la abre o cierra con **E** (mensaje "Presiona E para abrir/cerrar la puerta"); sólo aparece cuando no hay otra acción con E (rescate, extintor, misión).
   - Las personas la abren solas al acercarse (a menos de 2,2 m) y se cierra cuando se alejan.
   - La hoja se excluye del NavMesh (`NavMeshModifier`), así la evacuación no depende de que la puerta esté abierta.
3. **Aulas (pisos 2 y 3):** 24 pupitres por aula (mesa con patas y silla), pizarra con marco y escritorio del docente con su silla. Las sillas miran a la pizarra, en el lado este.
4. **Salas de cómputo (piso 4):** 24 puestos por sala (mesa larga, monitor, teclado y silla), pizarra y escritorio del docente.

| Prueba | Resultado |
|---|---|
| Puerta de la sala de docentes lejos de la escalera | ✅ capturas del patio |
| Abrir una puerta con E y se cierra con E | ✅ mensaje y movimiento de la hoja |
| Evacuación con los nuevos muebles y puertas | ✅ 20/20 normales salvadas, sin personas atascadas |

### Etapa 12 — Animaciones nuevas, puertas sin atravesar y voces (12 de diciembre)
**Animaciones (Quaternius, licencia CC0).** Se descargaron los packs gratuitos *Universal Animation Library* 1 y 2 de [OpenGameArt](https://opengameart.org/content/universal-animation-library) (carpeta `Assets/Personajes/Quaternius`, con su licencia). Menú **FICCT → 16** los importa como Humanoid y **FICCT → 17** agrega al Animator de las personas el parámetro `Pose` con estas animaciones:
| Pose | Animación | Cuándo |
|---|---|---|
| 1 | Terrified (Mixamo) | al llegar al patio: asustadas, mirando al edificio |
| 5 | Idle_No_Loop | al llegar: niegan con la cabeza |
| 2 | Idle_TalkingPhone_Loop | al llegar o en la rutina: llaman por teléfono |
| 3 | Idle_Talking_Loop | al llegar o en la rutina: conversan |
| 4 | Dance_Loop | festejo cuando se salvan todos (o el simulacro termina con éxito) |
Las personas ya no quedan quietas: durante la rutina, cuando se detienen, conversan o llaman por teléfono, y al llegar al patio se giran hacia el edificio y repiten una animación continua.

**Puertas.** La hoja abierta es ahora un obstáculo del NavMesh (se activa sólo cuando está del todo abierta), así las personas la rodean en vez de atravesarla; además la puerta se abre desde 3 m, a mayor velocidad.

**Voces (3D).** Audios en español generados con la voz *Microsoft Sabina* (`Assets/Resources/Voces`): pedidos de ayuda, gritos de pánico, alivio y agradecimiento. `VocesPersona` los reproduce con sonido espacial: las personas atrapadas o desorientadas piden ayuda cada 6 a 11 s, para que el jugador las **encuentre por el sonido**; los que evacúan gritan de vez en cuando; al rescatar a alguien dice "gracias"; al llegar y al festejar hay voces de alivio.

| Prueba | Resultado |
|---|---|
| Poses al llegar al patio (capturas) | ✅ variadas y con movimiento |
| Festejo (baile) | ✅ |
| Voces durante la alarma | ✅ entre 3 y 6 sonando a la vez de 25 personas |

### Etapa 13 — Sirena en altavoces y voces reales (12 de diciembre)
- **Sirena 3D:** antes era un solo sonido a volumen máximo en cualquier lugar. Ahora hay 8 altavoces (2 por piso, en X = 16 y 46 del pasillo) con sonido espacial (`GestorSimulacro.CrearSirenas`): suena más fuerte cerca de un altavoz y casi nada lejos o afuera. Además no suena sin parar: 5 s fuerte y 7 s casi en silencio. Medido con el puente: volumen que oye el jugador entre 0,02 y 0,19 (antes 1,0 en todas partes).
- **Voces reales:** se descartó la voz sintética (sonaba mal) y se usan grabaciones libres: gritos y quejidos de [HaelDB (OpenGameArt, CC0)](https://opengameart.org/content/male-gruntyelling-sounds), el [Voiceover Pack de Kenney (CC0)](https://opengameart.org/content/voiceover-pack-40-lines) y ovaciones de [Mixkit](https://mixkit.co/free-sound-effects/crowd/) (licencia Mixkit, uso libre). Créditos en `Assets/Resources/Voces/LEEME_CREDITOS.txt`. Las voces de las personas atrapadas o desorientadas tienen más alcance (6 m a volumen máximo, audibles hasta 50 m) para poder encontrarlas por el sonido; al festejar suena una ovación.

### Etapa 14 — Se quitan las voces de los personajes (12 de diciembre)
Las voces de las personas (pedidos de ayuda, pánico, alivio) no quedaron bien, así que se quitaron: se eliminaron `VocesPersona.cs` y los audios de `Assets/Resources/Voces`. Se conserva la **sirena 3D** de la Etapa 13 y el aviso en pantalla. (Las secciones anteriores de voces quedan como registro del intento.)

### Etapa 15 — Teclas definidas por el jugador (12 de diciembre)
El PDF solo fija la tecla **E** (interactuar con las personas atrapadas); el resto se eligió libremente:
- **Q**: entrar/salir del modo construcción. **Clic izquierdo**: colocar bloque. **Clic derecho**: quitar el bloque que miras.
- **F**: soltar el extintor.
- En modo construcción el extintor no dispara (el clic izquierdo es para colocar), así no se mezclan.
- README actualizado con la tabla de controles.

### Etapa 16 — Build de Windows (12 de diciembre)
Menú **FICCT → 21 - Compilar build de Windows** (`CompilarBuild.cs`): genera `Builds/Simulacro_FICCT/Simulacro_FICCT.exe` (Windows 64 bits, 183 MB, escena `Escenario`). Probado: abre y responde sin Unity. La carpeta `Builds/` no se sube a Git (está en `.gitignore`); se entrega comprimida aparte.

### Etapa 17 — Video de la partida (12 de diciembre)
- Paquete **Unity Recorder** 5.1.2 (`Packages/manifest.json`) y `GrabadorVideo.cs`: graba la vista del juego en MP4 1920×1080, 30 fps, con audio. Órdenes nuevas del puente: `grabar <nombre>` y `detener`.
- `herramientas/demo_video.sh`: guion que conduce una partida completa con el puente (patio, recorrido por los 4 pisos, extintor, alarma, apagar fuego, rescatar a las 5 personas con E, misión del aula, bloques, evacuación y resultados) y verifica cada paso.
- Resultado: ~2:48 de video, 25/25 salvadas, 5 rescatadas, misión extra cumplida, éxito. Se guarda en `Grabaciones/simulacro_FICCT.mp4` (carpeta ignorada por Git por su tamaño).
- Menús nuevos: FICCT → 21 (build), 22 (resolver paquetes).
