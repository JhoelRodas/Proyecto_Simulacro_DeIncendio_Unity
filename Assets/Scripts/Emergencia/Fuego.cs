using System.Collections.Generic;
using UnityEngine;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia.
// Encendido, quema al jugador que entra en su zona. El extintor lo puede apagar.
public class Fuego : MonoBehaviour
{
    // Todos los fuegos de la escena (para contarlos en el HUD).
    public static readonly List<Fuego> Todos = new List<Fuego>();

    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
 
    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;

    [Header("Extintor")]
    [SerializeField] float resistencia = 100f;   // cuánto "extintor" hace falta para apagarlo

    bool encendido;
    float restante;
    Vector3 escalaLlamas;
    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego

    public bool Encendido => encendido;
    public bool Apagado { get; private set; }
 
    void Awake()
    {
        luz.enabled = false;
        restante = resistencia;
        escalaLlamas = llamas.transform.localScale;
    }

    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    public void Encender()
    {
        if (Apagado)
        {
            return;
        }
        encendido = true;
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        sonido.Play();
    }

    // La llama el extintor mientras el chorro apunta al fuego. "cantidad" son unidades por segundo ya multiplicadas.
    public void RecibirExtintor(float cantidad)
    {
        if (!encendido || Apagado)
        {
            return;
        }
        restante -= cantidad;
        // Las llamas se achican a medida que se apaga.
        float fuerza = Mathf.Clamp01(restante / resistencia);
        llamas.transform.localScale = escalaLlamas * Mathf.Lerp(0.25f, 1f, fuerza);
        if (restante <= 0f)
        {
            Apagar();
        }
    }

    void Apagar()
    {
        Apagado = true;
        encendido = false;
        jugadorDentro = null;
        llamas.Stop();
        humo.Stop();
        luz.enabled = false;
        sonido.Stop();
        foreach (Collider c in GetComponents<Collider>())
        {
            c.enabled = false;
        }
        GestorSimulacro gestor = GestorSimulacro.Instancia;
        if (gestor != null)
        {
            gestor.Avisar("¡Fuego apagado!");
        }
    }
 
    void Update()
    {
        if (!encendido)
        {
            return;
        }
 
        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido) * Mathf.Clamp01(restante / resistencia + 0.2f);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }
 
    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null && !Apagado)
        {
            jugadorDentro = salud;
        }
    }
 
    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
