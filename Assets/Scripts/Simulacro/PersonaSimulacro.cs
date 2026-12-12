using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Qué clase de persona es.
public enum TipoPersona
{
    Normal,         // evacúa sola cuando suena la alarma
    Desorientada,   // se queda quieta (confundida) hasta que el jugador la guía
    Atrapada        // se queda quieta (atrapada en una sala) hasta que el jugador la guía
}

public enum EstadoPersona
{
    Rutina,      // antes de la alarma: camina por el piso y entra y sale de las salas
    Evacuando,   // va a una salida y luego al punto de encuentro
    Esperando,   // desorientada o atrapada: necesita ayuda (tecla E)
    Siguiendo,   // el jugador la guía: lo sigue hasta la salida
    Salvada      // llegó al punto de encuentro
}

// El comportamiento de cada persona del simulacro. Se mueve con un NavMeshAgent.
[RequireComponent(typeof(NavMeshAgent))]
public class PersonaSimulacro : MonoBehaviour
{
    public int piso = 1;                       // 1 a 4
    public TipoPersona tipo = TipoPersona.Normal;
    public RuntimeAnimatorController controlador;   // lo asigna el menú FICCT → 6

    public EstadoPersona Estado { get; private set; } = EstadoPersona.Rutina;
    public bool NecesitaAyuda => Estado == EstadoPersona.Esperando;
    public bool Festejando => festejando;

    // Todas las personas activas en la escena (se llena solas en OnEnable).
    public static readonly List<PersonaSimulacro> Todas = new List<PersonaSimulacro>();

    NavMeshAgent agente;
    Animator animador;
    Renderer[] visuales;
    Transform jugador;
    readonly List<Vector3> destinos = new List<Vector3>();

    Transform salidaElegida;
    Transform puntoEncuentro;
    Vector3 destinoPatio;
    bool tieneDestinoPatio;

    // Cada persona termina en un lugar distinto del patio (no todas en el mismo punto).
    Vector3 DestinoPatio
    {
        get
        {
            if (!tieneDestinoPatio && puntoEncuentro != null)
            {
                Vector2 giro = Random.insideUnitCircle * 5f;
                destinoPatio = puntoEncuentro.position + new Vector3(giro.x, 0f, giro.y);
                tieneDestinoPatio = true;
            }
            return destinoPatio;
        }
    }
    Transform salidaPrincipal;
    Transform salidaEmergencia;
    bool pasoPorSalida;
    bool fueRescatada;
    float espera;          // segundos que se queda quieta en la rutina
    float retardo;         // lo que tarda en reaccionar a la alarma
    float proximaRuta;     // para no recalcular la ruta en cada cuadro

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        visuales = GetComponentsInChildren<Renderer>();
        animador = GetComponentInChildren<Animator>();   // existe solo si el prefab es un personaje animado
        if (animador != null)
        {
            // El enlace del controlador guardado dentro del prefab se pierde en el juego: se asigna aquí.
            if (animador.runtimeAnimatorController == null && controlador != null)
            {
                animador.runtimeAnimatorController = controlador;
            }
            animador.applyRootMotion = false;   // lo mueve el NavMeshAgent, no la animación
        }
    }

    void OnEnable()
    {
        Todas.Add(this);
    }

    void OnDisable()
    {
        Todas.Remove(this);
    }

    void Start()
    {
        // Pega al agente al NavMesh por si el marcador quedó un poco desfasado.
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
        {
            agente.Warp(hit.position);
        }
        else
        {
            Debug.LogWarning(name + " no encontró NavMesh cerca. ¿Horneaste el NavMesh?");
        }

        if (animador != null)
        {
            if (!animador.isInitialized)
            {
                animador.Rebind();   // intenta arrancarlo otra vez
            }
            if (animador.runtimeAnimatorController == null || !animador.isInitialized)
            {
                Debug.LogWarning(name + ": el Animator no arrancó. Controlador: "
                    + (animador.runtimeAnimatorController != null ? animador.runtimeAnimatorController.name : "NINGUNO")
                    + ", avatar: " + (animador.avatar != null ? animador.avatar.name + " válido=" + animador.avatar.isValid : "NINGUNO")
                    + ", objeto activo: " + animador.gameObject.activeInHierarchy + ", animador activo: " + animador.enabled);
            }
        }

        BuscarDestinos();
        // Un tinte suave para que los modelos repetidos no se vean iguales.
        if (animador == null)
        {
            Colorear(Color.Lerp(Color.white, Random.ColorHSV(0f, 1f, 0.4f, 0.8f, 0.7f, 1f), 0.4f));
        }
        agente.speed = Random.Range(1.1f, 1.7f);   // caminan tranquilas antes de la alarma
        espera = Random.Range(0f, 4f);

        ControladorPrimeraPersona controlador = FindFirstObjectByType<ControladorPrimeraPersona>();
        jugador = controlador != null ? controlador.transform : null;

        puntoEncuentro = Buscar("PuntoEncuentro");
        salidaPrincipal = Buscar("SalidaPrincipal");
        salidaEmergencia = Buscar("SalidaEmergencia");
    }

    // Los destinos de la rutina son los marcadores del piso (salas y pasillo).
    void BuscarDestinos()
    {
        GameObject raiz = GameObject.Find("FICCT");
        Transform grupo = raiz != null ? raiz.transform.Find("Piso_" + piso) : null;
        if (grupo == null)
        {
            return;
        }

        string prefijo = "P" + piso + "_";
        foreach (Transform m in grupo)
        {
            bool esMarcador = m.childCount == 0 && m.GetComponent<MeshRenderer>() == null;
            if (!esMarcador || !m.name.StartsWith(prefijo))
            {
                continue;
            }
            if (m.name.Contains("Escalera") || m.name.Contains("Limpieza"))
            {
                continue;
            }
            if (CercaDeUnaMision(m.position))
            {
                continue;   // el aula de la misión debe seguir vacía
            }
            destinos.Add(m.position);
        }
    }

    static bool CercaDeUnaMision(Vector3 posicion)
    {
        foreach (PuntoMision p in PuntoMision.Todos)
        {
            if (Vector3.Distance(p.transform.position, posicion) < 5f)
            {
                return true;
            }
        }
        return false;
    }

    static Transform Buscar(string nombre)
    {
        GameObject o = GameObject.Find(nombre);
        return o != null ? o.transform : null;
    }

    // ---------- La alarma ----------
    // La llama el GestorSimulacro cuando empieza la emergencia.
    public void Evacuar()
    {
        if (Estado == EstadoPersona.Salvada || Estado == EstadoPersona.Esperando || Estado == EstadoPersona.Siguiendo)
        {
            return;   // las que ya esperan ayuda (o ya vienen con el jugador) no vuelven a empezar
        }

        agente.ResetPath();

        if (tipo != TipoPersona.Normal)
        {
            // Se queda quieta y se pinta: amarilla = desorientada, roja = atrapada.
            Estado = EstadoPersona.Esperando;
            Colorear(tipo == TipoPersona.Desorientada ? new Color(1f, 0.9f, 0.1f) : new Color(0.95f, 0.15f, 0.1f));
            return;
        }

        Estado = EstadoPersona.Evacuando;
        agente.speed = Random.value < 0.2f ? Random.Range(4.2f, 5.0f) : Random.Range(1.9f, 3.4f);   // algunas corren, la mayoría camina rápido
        retardo = Random.Range(0f, 9f);                        // unas reaccionan antes que otras
        preferencia = Random.Range(0.85f, 1.2f);               // y no todas favorecen la misma salida
        salidaElegida = null;
        salidaElegida = ElegirSalida();                        // la de camino más corto por el NavMesh
        if (salidaElegida == null)
        {
            salidaElegida = salidaPrincipal != null ? salidaPrincipal : salidaEmergencia;
        }
        pasoPorSalida = false;
        sinSalida = false;
        proximaRevision = Time.time + Random.value;
    }

    // Una autoridad atrapada se queda asustada dentro de su sala desde el principio, esperando que la rescaten.
    public void EsperarAyuda()
    {
        agente.ResetPath();
        Estado = EstadoPersona.Esperando;
        Colorear(tipo == TipoPersona.Desorientada ? new Color(1f, 0.9f, 0.1f) : new Color(0.95f, 0.15f, 0.1f));
    }

    // Cuando el jugador pulsa E cerca de ella.
    public void Rescatar(Transform quien)
    {
        if (!NecesitaAyuda)
        {
            return;
        }
        jugador = quien;
        fueRescatada = true;
        Estado = EstadoPersona.Siguiendo;
        agente.isStopped = false;
        agente.speed = 3.4f;
        Colorear(new Color(0.2f, 0.85f, 0.3f));
    }

    // ---------- Cada cuadro ----------
    void Update()
    {
        Animar();

        if (!agente.isOnNavMesh)
        {
            return;
        }

        switch (Estado)
        {
            case EstadoPersona.Rutina:
                HacerRutina();
                break;
            case EstadoPersona.Evacuando:
                HacerEvacuacion();
                break;
            case EstadoPersona.Siguiendo:
                SeguirAlJugador();
                break;
        }
    }

    // Le dice al Animator qué hacer: la velocidad real del agente mezcla quieta/caminar/correr.
    void Animar()
    {
        // Si el Animator no tiene controlador o no arrancó, no se le habla: evita un error por cuadro.
        if (animador == null || animador.runtimeAnimatorController == null || !animador.isInitialized)
        {
            return;
        }
        animador.SetFloat("Velocidad", agente.velocity.magnitude, 0.15f, Time.deltaTime);
        animador.SetBool("Asustada", Estado == EstadoPersona.Esperando);
        bool herida = Estado == EstadoPersona.Siguiendo || (fueRescatada && Estado == EstadoPersona.Evacuando);
        animador.SetBool("Herida", herida);
        ActualizarPose();
    }

    // ---------- Poses (preocupación, conversación, festejo) ----------
    // 0 = ninguna, 1 = asustada/preocupada, 2 = teléfono, 3 = hablando, 4 = festejo, 5 = negando con la cabeza. Las define el Animator.
    int poseRutina;       // lo que hace mientras espera en su rutina
    int poseLlegada;      // cómo espera al llegar al punto de encuentro (preocupada por el edificio)
    bool festejando;
    static readonly Vector3 CentroEdificio = new Vector3(31f, 0f, 8f);

    void ElegirPoseRutina()
    {
        float r = Random.value;
        poseRutina = r < 0.5f ? 0 : (r < 0.8f ? 3 : 2);
    }

    // Hay que celebrar cuando se salvó todo el mundo, o la misión terminó con éxito.
    public static bool ForzarFestejo;   // solo para pruebas desde el puente de comandos

    static bool HayQueFestejar()
    {
        GestorSimulacro g = GestorSimulacro.Instancia;
        if (ForzarFestejo) { return true; }
        return g != null && g.Total > 0 && (g.Salvadas >= g.Total || (g.Terminado && g.Exito));
    }

    void ActualizarPose()
    {
        int pose = 0;
        bool quieta = agente.velocity.sqrMagnitude < 0.04f;

        if (Estado == EstadoPersona.Rutina && quieta)
        {
            pose = poseRutina;
        }
        else if (Estado == EstadoPersona.Salvada)
        {
            if (poseLlegada == 0)
            {
                float r = Random.value;
                poseLlegada = r < 0.35f ? 1 : (r < 0.55f ? 5 : (r < 0.8f ? 2 : 3));
            }
            if (!festejando && HayQueFestejar())
            {
                festejando = true;
                animador.speed = Random.Range(0.9f, 1.1f);   // que no bailen todas al mismo compás
            }
            pose = festejando ? 4 : poseLlegada;

            // Mira hacia el edificio (con preocupación) o, si festeja, también hacia él.
            Vector3 hacia = CentroEdificio - transform.position;
            hacia.y = 0f;
            if (hacia.sqrMagnitude > 0.01f && quieta)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(hacia), 120f * Time.deltaTime);
            }
        }
        animador.SetInteger("Pose", pose);
    }

    void HacerRutina()
    {
        if (agente.pathPending)
        {
            return;
        }

        bool llego = !agente.hasPath || agente.remainingDistance <= agente.stoppingDistance + 0.2f;
        if (!llego)
        {
            return;
        }

        // Se queda un rato y después va a otra sala o a otro tramo del pasillo.
        espera -= Time.deltaTime;
        if (espera <= 0f && destinos.Count > 0)
        {
            espera = Random.Range(2f, 6f);
            ElegirPoseRutina();
            Ir(destinos[Random.Range(0, destinos.Count)]);
        }
    }

    // ---------- Decidir por dónde salir ----------
    // Todas las veces que una persona cambió de ruta porque algo se bloqueó (lo muestra el HUD).
    public static int CambiosDeRuta { get; private set; }
    public static void ReiniciarContadores() { CambiosDeRuta = 0; }

    float preferencia = 1f;      // cada persona favorece un poco una u otra salida (no todas piensan igual)
    float proximaRevision;
    bool sinSalida;              // ninguna salida es alcanzable ahora mismo

    // Longitud del camino real (por el NavMesh) hasta una salida; infinito si no se puede llegar.
    float LongitudRuta(Transform salida)
    {
        if (salida == null) { return float.PositiveInfinity; }
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit desde, 3f, NavMesh.AllAreas)) { return float.PositiveInfinity; }
        if (!NavMesh.SamplePosition(salida.position, out NavMeshHit hasta, 3f, NavMesh.AllAreas)) { return float.PositiveInfinity; }

        var camino = new NavMeshPath();
        if (!NavMesh.CalculatePath(desde.position, hasta.position, NavMesh.AllAreas, camino) || camino.status != NavMeshPathStatus.PathComplete)
        {
            return float.PositiveInfinity;
        }
        float largo = 0f;
        for (int i = 1; i < camino.corners.Length; i++)
        {
            largo += Vector3.Distance(camino.corners[i - 1], camino.corners[i]);
        }
        return largo;
    }

    // La salida cuyo camino es más corto (con un pequeño sesgo personal). Null si ninguna es alcanzable.
    Transform ElegirSalida()
    {
        float a = LongitudRuta(salidaPrincipal) * (salidaPrincipal == salidaElegida ? 0.9f : 1f);   // el 0.9 evita dudar entre dos rutas casi iguales
        float b = LongitudRuta(salidaEmergencia) * (salidaEmergencia == salidaElegida ? 0.9f : 1f);
        if (float.IsInfinity(a) && float.IsInfinity(b)) { return null; }
        return a * preferencia <= b ? salidaPrincipal : salidaEmergencia;
    }

    // Cada cierto tiempo vuelve a pensar: si su ruta se bloqueó, cambia a otra salida.
    void RevisarRuta()
    {
        if (Time.time < proximaRevision) { return; }
        proximaRevision = Time.time + 0.8f + Random.value * 0.4f;

        Transform mejor = ElegirSalida();
        if (mejor == null)
        {
            if (!sinSalida)
            {
                sinSalida = true;
                agente.ResetPath();
                Colorear(new Color(1f, 0.5f, 0f));   // naranja: no encuentra ninguna salida
            }
            return;
        }
        if (sinSalida)
        {
            sinSalida = false;
            if (animador != null && indicador != null) { Destroy(indicador); indicador = null; }
            else if (animador == null) { Colorear(Color.white); }
            salidaElegida = mejor;
            Ir(mejor.position);
            return;
        }
        if (mejor != salidaElegida)
        {
            salidaElegida = mejor;
            CambiosDeRuta++;
            Ir(mejor.position);
        }
    }

    void HacerEvacuacion()
    {
        if (retardo > 0f)
        {
            retardo -= Time.deltaTime;
            if (retardo <= 0f)
            {
                Transform mejor = ElegirSalida();   // piensa de nuevo: pudo bloquearse algo mientras reaccionaba
                if (mejor != null) { salidaElegida = mejor; }
                if (salidaElegida != null) { Ir(salidaElegida.position); }
            }
            return;
        }

        // Mientras no haya llegado a la salida, vuelve a pensar su ruta: si algo la bloquea (derrumbe, fuego o un
        // bloque que puso el jugador), elige la otra salida. Si no hay ninguna alcanzable, espera.
        if (!pasoPorSalida)
        {
            RevisarRuta();
            if (sinSalida)
            {
                return;
            }
        }

        if (agente.pathPending)
        {
            return;
        }

        Transform meta = pasoPorSalida ? puntoEncuentro : salidaElegida;
        if (meta == null)
        {
            return;
        }

        bool cerca = pasoPorSalida ? DistanciaPlana(DestinoPatio) < 1.5f : DistanciaPlana(meta.position) < 2.5f;
        bool llego = agente.hasPath && agente.pathStatus == NavMeshPathStatus.PathComplete && agente.remainingDistance <= agente.stoppingDistance + 0.3f;
        if (cerca || llego)
        {
            if (!pasoPorSalida)
            {
                pasoPorSalida = true;
                if (puntoEncuentro != null)
                {
                    Ir(DestinoPatio);
                }
            }
            else
            {
                Salvar();
            }
        }
        else if (!agente.hasPath)
        {
            Ir(meta.position);   // reintenta si perdió la ruta (por ejemplo, por una ruta bloqueada)
        }
    }

    void SeguirAlJugador()
    {
        if (jugador == null)
        {
            return;
        }

        if (Time.time >= proximaRuta)
        {
            proximaRuta = Time.time + 0.3f;
            if (DistanciaPlana(jugador.position) > 2.2f)
            {
                Ir(jugador.position);
            }
            else
            {
                agente.ResetPath();   // ya está cerca: espera
            }
        }

        // Si llegaron a una salida, sigue sola hasta el punto de encuentro.
        if (CercaDe(salidaPrincipal, 3f) || CercaDe(salidaEmergencia, 3f))
        {
            Estado = EstadoPersona.Evacuando;
            pasoPorSalida = true;
            retardo = 0f;
            agente.speed = 3.4f;
            if (puntoEncuentro != null)
            {
                Ir(DestinoPatio);
            }
        }
    }

    void Salvar()
    {
        Estado = EstadoPersona.Salvada;
        agente.ResetPath();
        Colorear(new Color(0.55f, 0.95f, 0.6f));
        if (GestorSimulacro.Instancia != null)
        {
            GestorSimulacro.Instancia.PersonaSalvada(fueRescatada);
            CargoPersona autoridad = GetComponent<CargoPersona>();
            if (autoridad != null) { GestorSimulacro.Instancia.SumarPuntos(autoridad.puntos, autoridad.cargo.ToString()); }
        }
    }

    // ---------- Utilidades ----------
    void Ir(Vector3 destino)
    {
        if (NavMesh.SamplePosition(destino, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            agente.SetDestination(hit.position);
        }
    }

    float DistanciaPlana(Vector3 otro)
    {
        Vector3 d = otro - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    bool CercaDe(Transform t, float radio)
    {
        return t != null && DistanciaPlana(t.position) < radio;
    }

    // Muestra el estado de la persona. Con un modelo 3D se pone una bolita de color sobre la cabeza
    // (para no teñir la ropa y conservar el estilo de cada personaje); con la cápsula básica se tiñe el cuerpo.
    GameObject indicador;

    void Colorear(Color color)
    {
        if (animador != null)
        {
            if (indicador == null)
            {
                indicador = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                indicador.name = "Indicador_estado";
                Destroy(indicador.GetComponent<Collider>());
                indicador.transform.SetParent(transform);
                indicador.transform.localPosition = new Vector3(0f, 2.15f, 0f);
                indicador.transform.localScale = Vector3.one * 0.28f;
            }
            indicador.GetComponent<Renderer>().material.color = color;
            return;
        }

        foreach (Renderer r in visuales)
        {
            r.material.color = color;
        }
    }
}
