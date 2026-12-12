using UnityEngine;

// El humo hace daño al jugador: MÁS si está de pie y MENOS si se agacha (el humo sube, abajo hay mejor aire).
[RequireComponent(typeof(SaludJugador))]
public class HumoJugador : MonoBehaviour
{
    [SerializeField] float danoMaximoPorSegundo = 8f;
    [SerializeField] float factorAgachado = 0.25f;   // agachado recibe solo la cuarta parte

    SaludJugador salud;
    ControladorPrimeraPersona control;
    float danoActual;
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
        SistemaFuego sistema = SistemaFuego.Instancia;
        if (sistema == null)
        {
            return;
        }
        agachado = control != null && control.Agachado;
        float humo = sistema.HumoEn(transform.position);
        danoActual = danoMaximoPorSegundo * humo * (agachado ? factorAgachado : 1f);
        if (danoActual > 0.01f)
        {
            salud.DanoHumo(danoActual);
        }
    }

    void OnGUI()
    {
        if (danoActual < 0.3f)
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
