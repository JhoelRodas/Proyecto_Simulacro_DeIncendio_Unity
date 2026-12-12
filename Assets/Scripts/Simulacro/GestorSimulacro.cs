using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// El director del simulacro: cuenta el tiempo, las personas salvadas y las misiones,
// y muestra el HUD y la pantalla de resultados.
public class GestorSimulacro : MonoBehaviour
{
    public static GestorSimulacro Instancia { get; private set; }

    [Header("Reglas")]
    [SerializeField] float segundosLimite = 240f;    // tiempo máximo desde que suena la alarma
    [SerializeField] int rescatesNecesarios = 3;     // personas que hay que guiar hasta la salida
    [SerializeField] float porcentajeSalvadas = 0.75f;   // para ganar, debe salvarse al menos este porcentaje

    [Header("Sonido")]
    public AudioSource sonidoAlarma;

    public bool EmergenciaActiva { get; private set; }
    public string MensajeInteraccion { get; set; } = "";

    int total;
    int salvadas;
    int rescatadas;
    bool terminado;
    public bool Terminado => terminado;
    public int Salvadas => salvadas;
    public int Rescatadas => rescatadas;
    public int Total => total;
    public bool MisionExtraHecha => misionExtra;
    public bool Exito => exito;
    public string Motivo => motivo;
    public float Tiempo => tiempo;
    bool exito;
    string motivo = "";
    float tiempo;
    float avisoHasta;
    string aviso = "";

    SaludJugador salud;
    ControladorPrimeraPersona controlador;
    GUIStyle estiloTexto, estiloTitulo, estiloBoton;

    void Awake()
    {
        Instancia = this;
        PersonaSimulacro.ReiniciarContadores();
    }

    void OnEnable()
    {
        GestorEmergencia.EmergenciaIniciada += IniciarEmergencia;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= IniciarEmergencia;
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    void Start()
    {
        salud = FindFirstObjectByType<SaludJugador>();
        controlador = FindFirstObjectByType<ControladorPrimeraPersona>();
        total = PersonaSimulacro.Todas.Count;

        // Puntaje máximo posible: la suma de los puntos de todas las autoridades.
        puntosMaximos = 0;
        foreach (CargoPersona c in FindObjectsByType<CargoPersona>(FindObjectsSortMode.None)) { puntosMaximos += c.puntos; }
    }

    // ---------- Puntaje por jerarquía ----------
    int puntos;
    int puntosMaximos;
    string ultimaAutoridad = "";
    public int Puntos => puntos;
    public int PuntosMaximos => puntosMaximos;

    public void SumarPuntos(int cantidad, string cargo)
    {
        puntos += cantidad;
        ultimaAutoridad = cargo;
        Avisar("¡" + cargo + " a salvo! +" + cantidad + " puntos");
    }


    // ---------- La sirena ----------
    // En vez de un solo sonido "en tu oído", hay altavoces repartidos por los pasillos de cada piso (sonido 3D):
    // la sirena se oye fuerte cerca de un altavoz y casi nada cuando estás lejos o afuera.
    readonly System.Collections.Generic.List<AudioSource> sirenas = new System.Collections.Generic.List<AudioSource>();

    void CrearSirenas()
    {
        if (sonidoAlarma == null || sonidoAlarma.clip == null) { return; }
        float[] xs = { 16f, 46f };
        for (int piso = 0; piso < 4; piso++)
        {
            foreach (float x in xs)
            {
                GameObject o = new GameObject("Altavoz_alarma_P" + (piso + 1) + "_" + x);
                o.transform.SetParent(transform);
                o.transform.position = new Vector3(x, piso * 3.2f + 2.6f, 8f);
                AudioSource a = o.AddComponent<AudioSource>();
                a.clip = sonidoAlarma.clip;
                a.loop = true;
                a.spatialBlend = 1f;                              // sonido 3D
                a.rolloffMode = AudioRolloffMode.Logarithmic;
                a.minDistance = 4f;                               // hasta 3 m suena al máximo; luego baja con la distancia
                a.maxDistance = 45f;
                a.dopplerLevel = 0f;
                a.volume = VolumenSirena;
                a.time = Random.Range(0f, 0.05f) * a.clip.length; // que no estén perfectamente en fase
                a.Play();
                sirenas.Add(a);
            }
        }
    }

    const float VolumenSirena = 0.09f;

    // La sirena no suena sin parar (agobia): 5 s fuerte y 7 s casi en silencio, con subida y bajada suaves.
    void ModularSirenas()
    {
        if (sirenas.Count == 0) { return; }
        float ciclo = Mathf.Repeat(Time.time, 12f);
        float ganancia = ciclo < 5f ? 1f : 0.1f;
        foreach (AudioSource a in sirenas)
        {
            if (a != null) { a.volume = Mathf.MoveTowards(a.volume, VolumenSirena * ganancia, Time.deltaTime * 0.15f); }
        }
    }

    void PararSirenas()
    {
        foreach (AudioSource a in sirenas) { if (a != null) { a.Stop(); } }
    }
    // La llama el GestorEmergencia cuando suena la alarma.
    void IniciarEmergencia()
    {
        EmergenciaActiva = true;
        tiempo = 0f;
        total = PersonaSimulacro.Todas.Count;
        if (sonidoAlarma != null)
        {
            CrearSirenas();
        }
        foreach (PersonaSimulacro p in PersonaSimulacro.Todas.ToArray())
        {
            p.Evacuar();
        }
        Avisar("¡ALARMA! Evacúen el edificio. Guía a las personas que no pueden salir solas.");
    }

    public void PersonaSalvada(bool fueRescatada)
    {
        salvadas++;
        if (fueRescatada)
        {
            rescatadas++;
            Avisar("Rescataste a una persona (" + rescatadas + "/" + rescatesNecesarios + ")");
        }
    }

    bool misionExtra;
    public void MisionCumplida(string descripcion)
    {
        misionExtra = true;
        Avisar("Misión cumplida: " + descripcion);
    }

    public void Avisar(string texto)
    {
        aviso = texto;
        avisoHasta = Time.time + 4f;
    }

    void Update()
    {
        ModularSirenas();
        if (terminado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                Reiniciar();
            }
            return;
        }
        if (!EmergenciaActiva)
        {
            return;
        }

        tiempo += Time.deltaTime;

        if (salud != null && salud.Derrotado)
        {
            Terminar(false, "Te quemaste con el fuego.");
        }
        else if (total > 0 && salvadas >= total)
        {
            Evaluar("Todas las personas llegaron al punto de encuentro.");
        }
        else if (tiempo >= segundosLimite)
        {
            Evaluar("Se acabó el tiempo.");
        }
    }

    void Evaluar(string causa)
    {
        bool rescatesOk = rescatadas >= rescatesNecesarios;
        bool salvadasOk = total > 0 && salvadas >= Mathf.CeilToInt(total * porcentajeSalvadas);
        if (rescatesOk && misionExtra && salvadasOk)
        {
            Terminar(true, causa);
        }
        else
        {
            string falta = "";
            if (!rescatesOk) { falta += " Faltaron rescates."; }
            if (!misionExtra) { falta += " No revisaste el aula vacía."; }
            if (!salvadasOk) { falta += " Se salvaron muy pocas personas."; }
            Terminar(false, causa + falta);
        }
    }

    void Terminar(bool ganaste, string causa)
    {
        terminado = true;
        exito = ganaste;
        motivo = causa;
        if (sonidoAlarma != null)
        {
            sonidoAlarma.Stop();
            PararSirenas();
        }
        if (controlador != null)
        {
            controlador.enabled = false;   // libera el ratón para el botón
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- HUD y resultados (IMGUI: rápido de hacer) ----------
    void CrearEstilos()
    {
        if (estiloTexto != null)
        {
            return;
        }
        estiloTexto = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        estiloTexto.normal.textColor = Color.white;
        estiloTitulo = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        estiloBoton = new GUIStyle(GUI.skin.button) { fontSize = 24 };
    }

    void OnGUI()
    {
        CrearEstilos();

        if (terminado)
        {
            DibujarResultados();
            return;
        }

        // Panel de estado, arriba a la izquierda.
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(10, 40, 470, 150), Texture2D.whiteTexture);
        GUI.color = Color.white;

        string cabecera = EmergenciaActiva ? "Tiempo: " + Formato(tiempo) + " / " + Formato(segundosLimite) : "Simulacro en curso... atento a la alarma";
        GUI.Label(new Rect(20, 45, 460, 30), cabecera, estiloTexto);
        GUI.Label(new Rect(20, 75, 460, 30), "Personas salvadas: " + salvadas + "/" + total, estiloTexto);
        GUI.Label(new Rect(20, 105, 460, 30), "Misión 1: guiar a " + rescatesNecesarios + " personas (" + rescatadas + "/" + rescatesNecesarios + ")", estiloTexto);
        GUI.Label(new Rect(20, 135, 460, 30), "Misión 2: revisar el aula vacía (piso 2) " + (misionExtra ? "[HECHA]" : "[pendiente]"), estiloTexto);
        if (PersonaSimulacro.CambiosDeRuta > 0)
        {
            GUI.Label(new Rect(20, 165, 560, 30), "Personas que cambiaron de ruta: " + PersonaSimulacro.CambiosDeRuta, estiloTexto);
        }

        // Barra de puntaje (autoridades salvadas), arriba a la derecha.
        if (puntosMaximos > 0)
        {
            float ancho = 320f, x = Screen.width - ancho - 20f, y = 40f;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x - 10, y, ancho + 20, 78), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y + 4, ancho, 30), "Puntaje: " + puntos + " / " + puntosMaximos, estiloTexto);
            GUI.color = new Color(0.25f, 0.25f, 0.25f, 1f);
            GUI.DrawTexture(new Rect(x, y + 42, ancho, 22), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.8f, 0.15f, 1f);
            GUI.DrawTexture(new Rect(x, y + 42, ancho * Mathf.Clamp01(puntos / (float)puntosMaximos), 22), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (Time.time < avisoHasta)
        {
            GUI.Label(new Rect(0, 12, Screen.width, 36), aviso, new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter, fontSize = 24 });
        }
        if (!string.IsNullOrEmpty(MensajeInteraccion))
        {
            GUI.Label(new Rect(0, Screen.height - 110, Screen.width, 40), MensajeInteraccion, new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter, fontSize = 26 });
        }
    }

    void DibujarResultados()
    {
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float cx = Screen.width / 2f;
        float y = Screen.height / 2f - 230f;

        estiloTitulo.normal.textColor = exito ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.35f, 0.3f);
        GUI.Label(new Rect(cx - 400, y, 800, 70), exito ? "¡ÉXITO!" : "FRACASO", estiloTitulo);

        GUIStyle centro = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(cx - 400, y + 80, 800, 30), motivo, centro);
        GUI.Label(new Rect(cx - 400, y + 130, 800, 30), "Tiempo: " + Formato(tiempo), centro);
        GUI.Label(new Rect(cx - 400, y + 165, 800, 30), "Personas salvadas: " + salvadas + " de " + total, centro);
        GUI.Label(new Rect(cx - 400, y + 200, 800, 30), "Personas guiadas por ti: " + rescatadas + " (necesarias: " + rescatesNecesarios + ")", centro);
        GUI.Label(new Rect(cx - 400, y + 235, 800, 30), "Misión 2 (revisar el aula vacía): " + (misionExtra ? "cumplida" : "no cumplida"), centro);

        if (puntosMaximos > 0)
        {
            GUI.Label(new Rect(cx - 400, y + 270, 800, 30), "Puntaje por autoridades salvadas: " + puntos + " de " + puntosMaximos, centro);
        }

        if (GUI.Button(new Rect(cx - 130, y + 320, 260, 60), "Reiniciar (R)", estiloBoton))
        {
            Reiniciar();
        }
    }

    static string Formato(float segundos)
    {
        int s = Mathf.FloorToInt(segundos);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}
