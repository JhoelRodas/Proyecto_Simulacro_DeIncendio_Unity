using UnityEngine;

// El humo hace daño al jugador solo cuando está DENTRO de una nube de humo (ZonaHumo):
// MÁS si está de pie y MENOS si se agacha (el humo sube, abajo hay mejor aire).
// Además se dibuja un velo gris sobre la pantalla que depende de cuánto humo respira.
[RequireComponent(typeof(SaludJugador))]
public class HumoJugador : MonoBehaviour
{
    [SerializeField] float danoMaximoPorSegundo = 8f;
    [SerializeField] float factorAgachado = 0.25f;   // agachado recibe solo la cuarta parte

    public float DanoPorSegundo => danoActual;   // para pruebas y HUD
    public float Velo => velo;

    SaludJugador salud;
    ControladorPrimeraPersona control;
    float danoActual;
    float velo;          // 0 a 1, suavizado
    bool agachado;
    GUIStyle estilo;

    void Awake()
    {
        salud = GetComponent<SaludJugador>();
        control = GetComponent<ControladorPrimeraPersona>();
    }

    void Update()
    {
        danoActual = 0f;
        float humo = 0f;
        SistemaFuego sistema = SistemaFuego.Instancia;
        agachado = control != null && control.Agachado;
        if (sistema != null)
        {
            humo = sistema.HumoEn(transform.position);
        }
        danoActual = danoMaximoPorSegundo * humo * (agachado ? factorAgachado : 1f);
        if (danoActual > 0.01f)
        {
            salud.DanoHumo(danoActual);
        }
        // El velo se acerca poco a poco al nivel de humo (y es más ligero agachado).
        float objetivo = humo * (agachado ? 0.5f : 1f);
        velo = Mathf.MoveTowards(velo, objetivo, Time.deltaTime * 0.6f);
    }

    void OnGUI()
    {
        if (velo > 0.01f)
        {
            Color anterior = GUI.color;
            GUI.color = new Color(0.22f, 0.22f, 0.24f, Mathf.Clamp01(velo) * 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = anterior;
        }

        if (danoActual < 0.3f || (GestorSimulacro.Instancia != null && GestorSimulacro.Instancia.Terminado))
        {
            return;
        }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }
        estilo.normal.textColor = agachado ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.45f, 0.3f);
        string texto = agachado ? "Hay humo: agachado respiras mejor" : "¡HUMO! Agáchate (tecla C o Ctrl)";
        GUI.Label(new Rect(0, Screen.height * 0.22f, Screen.width, 40), texto, estilo);
    }
}
