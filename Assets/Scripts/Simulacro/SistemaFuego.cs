using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Propagación del fuego y del humo (requerimiento 4b). Todo con CORRUTINAS y temporizadores:
//  - cada cierto tiempo brota un fuego nuevo cerca de uno que sigue encendido (hasta un máximo);
//  - cada fuego genera su propia nube de humo (ZonaHumo) que crece por zonas y se disipa al apagarlo.
public class SistemaFuego : MonoBehaviour
{
    public static SistemaFuego Instancia { get; private set; }

    [Header("Propagación")]
    [SerializeField] Fuego fuegoPrefab;
    [SerializeField] float segundosEntreBrotes = 14f;
    [SerializeField] int maximoFuegos = 8;
    [SerializeField] float distanciaMin = 2.5f;
    [SerializeField] float distanciaMax = 4.5f;

    bool activo;



    void OnEnable()
    {
        Instancia = this;
        GestorEmergencia.EmergenciaIniciada += Empezar;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= Empezar;
        if (Instancia == this) { Instancia = null; }
    }

    void Empezar()
    {
        if (activo) { return; }
        activo = true;

        // El humo de la clase (HumoAmbiente) se apaga: ahora lo controla este script.
        foreach (HumoAmbiente h in FindObjectsByType<HumoAmbiente>(FindObjectsSortMode.None))
        {
            h.enabled = false;
        }
        RenderSettings.fog = false;

        StartCoroutine(Propagar());
    }

    IEnumerator Propagar()
    {
        while (true)
        {
            yield return new WaitForSeconds(segundosEntreBrotes);
            Brotar();
        }
    }

    // Crea un fuego nuevo a pocos metros de uno encendido, en el mismo piso y sin atravesar paredes.
    void Brotar()
    {
        var encendidos = new System.Collections.Generic.List<Fuego>();
        foreach (Fuego f in Fuego.Todos)
        {
            if (f.Encendido && !f.Apagado) { encendidos.Add(f); }
        }
        if (encendidos.Count == 0 || encendidos.Count >= maximoFuegos || fuegoPrefab == null)
        {
            return;   // si se apagaron todos, el fuego ya no se propaga
        }

        Fuego origen = encendidos[Random.Range(0, encendidos.Count)];
        for (int intento = 0; intento < 15; intento++)
        {
            Vector2 giro = Random.insideUnitCircle.normalized * Random.Range(distanciaMin, distanciaMax);
            Vector3 punto = origen.transform.position + new Vector3(giro.x, 0f, giro.y);

            if (!Physics.Raycast(punto + Vector3.up * 1.5f, Vector3.down, out RaycastHit suelo, 3f, ~0, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(suelo.point.y - origen.transform.position.y) > 0.6f)
            {
                continue;
            }
            // Que haya NavMesh (si no, es una pared o un hueco) y ninguna pared entre los dos fuegos.
            if (!NavMesh.SamplePosition(suelo.point, out NavMeshHit nav, 0.6f, NavMesh.AllAreas))
            {
                continue;
            }
            if (Physics.Linecast(origen.transform.position + Vector3.up * 0.8f, nav.position + Vector3.up * 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            Fuego nuevo = Instantiate(fuegoPrefab, nav.position, Quaternion.identity, transform);
            nuevo.name = "Fuego_propagado";
            nuevo.Encender();
            if (GestorSimulacro.Instancia != null)
            {
                GestorSimulacro.Instancia.Avisar("¡El fuego se está propagando!");
            }
            return;
        }
    }

    void Update()
    {
        if (!activo)
        {
            return;
        }

        // Cada fuego encendido tiene su propia nube de humo (zona).
        foreach (Fuego f in Fuego.Todos)
        {
            if (f.Encendido && !f.Apagado && f.GetComponent<ZonaHumo>() == null)
            {
                f.gameObject.AddComponent<ZonaHumo>();
            }
        }
        // Sin niebla global: el humo es local (así no se oscurece el cielo ni lo que está lejos del fuego).
        if (RenderSettings.fog) { RenderSettings.fog = false; }
    }

    // Cuánto humo hay en un punto: el mayor de las nubes de humo que lo cubren.
    public float HumoEn(Vector3 posicion)
    {
        float mejor = 0f;
        foreach (Fuego f in Fuego.Todos)
        {
            ZonaHumo z = f.GetComponent<ZonaHumo>();
            if (z != null)
            {
                mejor = Mathf.Max(mejor, z.DensidadEn(posicion));
            }
        }
        return mejor;
    }
}
