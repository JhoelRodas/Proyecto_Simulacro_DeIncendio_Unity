using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Una puerta con bisagra. Se abre sola cuando una persona se acerca (los NPC no usan las manos),
// y el jugador la abre o cierra con la tecla E (lo decide InteraccionJugador).
// El objeto con este script es la BISAGRA: la hoja de la puerta es su hijo y gira con él.
public class PuertaFuncional : MonoBehaviour
{
    public static readonly List<PuertaFuncional> Todas = new List<PuertaFuncional>();

    public float anguloAbierta = 90f;    // cuánto gira (con signo: define hacia qué lado se abre)
    public float velocidad = 260f;       // grados por segundo
    public float ancho = 1.6f;           // lo que mide la hoja
    public Vector3 ejeHoja = Vector3.right;   // hacia dónde se extiende la hoja desde la bisagra (en local)
    Vector3 centroCerrado;

    bool abiertaPorJugador;
    bool personaCerca;
    float angulo;
    float proximoChequeo;

    public bool Abierta { get { return abiertaPorJugador || personaCerca; } }

    // El punto medio de la hoja cerrada, para medir distancias.
    public Vector3 Centro { get { return centroCerrado; } }

    NavMeshObstacle obstaculo;

    // La hoja abierta es un obstáculo para los NavMeshAgent (que no sienten los colliders): así la rodean en vez de atravesarla.
    void Awake()
    {
        centroCerrado = transform.TransformPoint(ejeHoja * (ancho / 2f) + Vector3.up);

        GameObject o = new GameObject("Obstaculo_hoja");
        o.transform.SetParent(transform, false);
        o.transform.localPosition = ejeHoja * (ancho / 2f) + Vector3.up;
        o.transform.localRotation = Quaternion.LookRotation(ejeHoja);   // su eje Z sigue la hoja
        obstaculo = o.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = new Vector3(0.1f, 2f, ancho * 0.9f);
        obstaculo.carving = true;
        obstaculo.enabled = false;
    }

    void OnEnable() { Todas.Add(this); }
    void OnDisable() { Todas.Remove(this); }

    public void Alternar() { abiertaPorJugador = !abiertaPorJugador; }

    void Update()
    {
        if (Time.time >= proximoChequeo)
        {
            proximoChequeo = Time.time + 0.2f;
            personaCerca = false;
            Vector3 c = Centro;
            foreach (PersonaSimulacro p in PersonaSimulacro.Todas)
            {
                if (p == null) { continue; }
                Vector3 d = p.transform.position - c;
                if (Mathf.Abs(d.y) < 1.6f && d.x * d.x + d.z * d.z < 3.0f * 3.0f)
                {
                    personaCerca = true;
                    break;
                }
            }
        }

        float objetivo = Abierta ? anguloAbierta : 0f;
        angulo = Mathf.MoveTowards(angulo, objetivo, velocidad * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(0f, angulo, 0f);
        obstaculo.enabled = objetivo != 0f && Mathf.Approximately(angulo, objetivo);   // solo estorba cuando está del todo abierta
    }
}
