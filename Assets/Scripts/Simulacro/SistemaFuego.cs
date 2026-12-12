using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Propagación del fuego y del humo (requerimiento 4b). Todo con CORRUTINAS y temporizadores:
//  - cada cierto tiempo brota un fuego nuevo cerca de uno que sigue encendido (hasta un máximo);
//  - el humo (la niebla) se espesa según cuántos fuegos haya encendidos, y se aclara cuando se apagan.
public class SistemaFuego : MonoBehaviour
{
    public static SistemaFuego Instancia { get; private set; }

    [Header("Propagación")]
    [SerializeField] Fuego fuegoPrefab;
    [SerializeField] float segundosEntreBrotes = 14f;
    [SerializeField] int maximoFuegos = 8;
    [SerializeField] float distanciaMin = 2.5f;
    [SerializeField] float distanciaMax = 4.5f;

    [Header("Humo")]
    [SerializeField] Color colorHumo = new Color(0.32f, 0.32f, 0.34f);
    [SerializeField] float densidadMaxima = 0.07f;
    [SerializeField] float densidadPorFuego = 0.012f;
    [SerializeField] float velocidadCambio = 0.004f;   // cuánto cambia la densidad por segundo

    bool activo;
    float densidad;

    // 0 = aire limpio, 1 = humo máximo.
    public float IntensidadGlobal => densidadMaxima > 0f ? Mathf.Clamp01(densidad / densidadMaxima) : 0f;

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
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colorHumo;
        densidad = 0f;
        RenderSettings.fogDensity = 0f;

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
        int encendidos = 0;
        foreach (Fuego f in Fuego.Todos)
        {
            if (f.Encendido && !f.Apagado) { encendidos++; }
        }
        float objetivo = Mathf.Min(densidadMaxima, encendidos * densidadPorFuego);
        densidad = Mathf.MoveTowards(densidad, objetivo, velocidadCambio * Time.deltaTime);
        RenderSettings.fogDensity = densidad;
    }

    // Cuánto humo hay en un punto: depende del humo global y de la cercanía a un fuego encendido del mismo piso.
    public float HumoEn(Vector3 posicion)
    {
        float mejor = 0f;
        foreach (Fuego f in Fuego.Todos)
        {
            if (!f.Encendido || f.Apagado || Mathf.Abs(f.transform.position.y - posicion.y) > 2.5f)
            {
                continue;
            }
            Vector3 d = f.transform.position - posicion;
            d.y = 0f;
            mejor = Mathf.Max(mejor, Mathf.Clamp01(1f - d.magnitude / 16f));
        }
        return mejor * IntensidadGlobal;
    }
}
