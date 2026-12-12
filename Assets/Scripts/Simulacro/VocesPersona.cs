using System.Linq;
using UnityEngine;

// La voz de una persona del simulacro, en 3D: se oye más fuerte cuanto más cerca estás y desde la dirección
// donde está. Así puedes encontrar a las personas atrapadas o desorientadas siguiendo sus pedidos de ayuda.
// Los audios están en Assets/Resources/Voces (ayuda_*, panico_*, alivio_*, rescatado_*).
[RequireComponent(typeof(PersonaSimulacro))]
public class VocesPersona : MonoBehaviour
{
    static AudioClip[] ayuda, panico, alivio, rescatado;
    static AudioClip festejo;      // ovación de la multitud, una sola vez
    static bool festejoSonado;
    static float ultimaVozPanico;   // para que no griten todas a la vez

    PersonaSimulacro persona;
    AudioSource fuente;
    EstadoPersona anterior;
    float proxima;
    bool festejoDicho;

    static void Cargar()
    {
        if (ayuda != null) { return; }
        AudioClip[] todos = Resources.LoadAll<AudioClip>("Voces");
        ayuda = todos.Where(c => c.name.StartsWith("ayuda_")).ToArray();
        panico = todos.Where(c => c.name.StartsWith("panico_")).ToArray();
        alivio = todos.Where(c => c.name.StartsWith("alivio_")).ToArray();
        rescatado = todos.Where(c => c.name.StartsWith("rescatado_")).ToArray();
        festejo = todos.FirstOrDefault(c => c.name == "festejo_1");
    }

    void Awake()
    {
        Cargar();
        festejoSonado = false;   // al empezar la escena (también tras reiniciar con R)
        persona = GetComponent<PersonaSimulacro>();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 1f;                          // sonido 3D
        fuente.rolloffMode = AudioRolloffMode.Logarithmic;
        fuente.minDistance = 6f;
        fuente.maxDistance = 50f;
        fuente.dopplerLevel = 0f;
        fuente.pitch = Random.Range(0.9f, 1.15f);          // cada persona suena un poco distinta
        proxima = Time.time + Random.Range(1f, 5f);
        anterior = persona.Estado;
    }

    void Decir(AudioClip[] grupo, float volumen = 1f)
    {
        if (grupo == null || grupo.Length == 0 || fuente.isPlaying) { return; }
        fuente.PlayOneShot(grupo[Random.Range(0, grupo.Length)], volumen);
    }

    void Update()
    {
        EstadoPersona estado = persona.Estado;
        bool cambio = estado != anterior;
        anterior = estado;

        switch (estado)
        {
            case EstadoPersona.Esperando:
                // Pide ayuda cada pocos segundos, fuerte, para que el jugador la encuentre por el sonido.
                if (Time.time >= proxima)
                {
                    Decir(ayuda, 1f);
                    proxima = Time.time + Random.Range(6f, 11f);
                }
                break;

            case EstadoPersona.Evacuando:
                if (Time.time >= proxima)
                {
                    proxima = Time.time + Random.Range(6f, 14f);
                    if (Random.value < 0.4f && Time.time - ultimaVozPanico > 1.5f)
                    {
                        ultimaVozPanico = Time.time;
                        Decir(panico, 0.7f);
                    }
                }
                break;

            case EstadoPersona.Siguiendo:
                if (cambio) { fuente.Stop(); Decir(rescatado, 1f); }
                break;

            case EstadoPersona.Salvada:
                if (cambio && Random.value < 0.4f) { Decir(alivio, 0.6f); }
                if (persona.Festejando && !festejoDicho)
                {
                    festejoDicho = true;
                    if (!festejoSonado && festejo != null)
                    {
                        festejoSonado = true;
                        AudioSource.PlayClipAtPoint(festejo, Camera.main != null ? Camera.main.transform.position : transform.position, 0.5f);
                    }
                    if (Random.value < 0.6f) { fuente.Stop(); Decir(alivio, 0.8f); }
                }
                break;
        }
    }
}
