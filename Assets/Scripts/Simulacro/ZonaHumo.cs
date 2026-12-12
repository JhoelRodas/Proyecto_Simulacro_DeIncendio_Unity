using UnityEngine;

// Humo de UN foco de fuego (requerimiento 4b). Vive en el mismo objeto que el Fuego:
//  - al principio es una nube pequeña pegada al techo y, con los segundos, crece y BAJA hacia el suelo;
//  - solo afecta a lo que está dentro de su radio (y en el mismo piso); las paredes lo frenan mucho;
//  - cuando el fuego se apaga, la nube se disipa.
public class ZonaHumo : MonoBehaviour
{
    public float radioMaximo = 6.5f;
    public float segundosParaCrecer = 45f;

    Fuego fuego;
    ParticleSystem particulas;
    float tiempo;          // segundos que lleva encendido el fuego
    float vigor;           // 0 a 1: cuánto humo hay (sube con el fuego, baja al apagarlo)
    float alturaSuelo;

    public float Radio => radioMaximo * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / segundosParaCrecer)) * vigor;
    public bool Disipado => fuego != null && fuego.Apagado && vigor <= 0.01f;

    void Awake()
    {
        fuego = GetComponent<Fuego>();
        alturaSuelo = transform.position.y;
        CrearParticulas();
    }

    // Una nube de partículas grises, en el mundo (no sigue al fuego), con el material del humo del propio fuego.
    void CrearParticulas()
    {
        GameObject go = new GameObject("NubeHumo");
        go.transform.SetParent(transform, false);
        particulas = go.AddComponent<ParticleSystem>();
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particulas.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 8f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
        main.startColor = new Color(0.3f, 0.3f, 0.32f, 0.22f);
        main.maxParticles = 160;

        var forma = particulas.shape;
        forma.enabled = true;
        forma.shapeType = ParticleSystemShapeType.Box;

        var emision = particulas.emission;
        emision.rateOverTime = 0f;

        var color = particulas.colorOverLifetime;
        color.enabled = true;
        var degradado = new Gradient();
        degradado.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        color.color = degradado;

        // Material: el del humo que ya trae el prefab del fuego.
        var render = go.GetComponent<ParticleSystemRenderer>();
        foreach (ParticleSystemRenderer r in GetComponentsInChildren<ParticleSystemRenderer>())
        {
            if (r.gameObject.name.ToLower().Contains("humo") && r.sharedMaterial != null)
            {
                render.sharedMaterial = r.sharedMaterial;
                break;
            }
        }
        render.sortingFudge = 5f;
        particulas.Play();
    }

    void Update()
    {
        if (fuego == null) { return; }

        if (fuego.Encendido && !fuego.Apagado)
        {
            tiempo += Time.deltaTime;
            vigor = Mathf.MoveTowards(vigor, 1f, Time.deltaTime / 3f);
        }
        else
        {
            vigor = Mathf.MoveTowards(vigor, 0f, Time.deltaTime / 12f);   // sin fuego, el humo tarda en irse
        }

        float radio = Radio;
        float crecimiento = Mathf.Clamp01(tiempo / segundosParaCrecer);

        // La nube empieza fina en el techo y va bajando y espesándose.
        float alto = Mathf.Lerp(0.6f, 2.0f, crecimiento);
        float centroY = alturaSuelo + Mathf.Lerp(2.5f, 1.8f, crecimiento);
        var forma = particulas.shape;
        forma.scale = new Vector3(Mathf.Max(0.1f, radio * 1.6f), alto, Mathf.Max(0.1f, radio * 1.6f));
        forma.position = new Vector3(0f, centroY - transform.position.y, 0f);

        var emision = particulas.emission;
        emision.rateOverTime = radio * 5f;
    }

    // Cuánto humo hay en un punto (0 = aire limpio, 1 = humo denso). Solo cuenta dentro del radio y en el mismo piso.
    public float DensidadEn(Vector3 punto)
    {
        float radio = Radio;
        if (radio < 0.3f || Mathf.Abs(punto.y - alturaSuelo) > 2.5f) { return 0f; }

        Vector3 d = punto - transform.position;
        d.y = 0f;
        float distancia = d.magnitude;
        if (distancia >= radio) { return 0f; }

        float dentro = 1f - distancia / radio;
        dentro = Mathf.Clamp01(dentro * 1.4f);

        // Una pared entre el fuego y el punto frena casi todo el humo. Los personajes (jugador, personas) y los
        // fuegos no cuentan como pared: si no, la propia cápsula del jugador de pie "taparía" el humo.
        Vector3 desde = transform.position + Vector3.up * 1.5f;
        Vector3 hasta = new Vector3(punto.x, transform.position.y + 1.5f, punto.z);
        if (HayPared(desde, hasta))
        {
            dentro *= 0.2f;
        }
        return dentro * vigor;
    }

    static readonly RaycastHit[] golpes = new RaycastHit[16];

    static bool HayPared(Vector3 desde, Vector3 hasta)
    {
        Vector3 d = hasta - desde;
        int n = Physics.RaycastNonAlloc(desde, d.normalized, golpes, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = golpes[i].collider;
            if (c.GetComponentInParent<PersonaSimulacro>() != null || c.GetComponentInParent<CharacterController>() != null
                || c.GetComponentInParent<Fuego>() != null || c.GetComponentInParent<ControladorPrimeraPersona>() != null)
            {
                continue;
            }
            return true;
        }
        return false;
    }

    void OnDestroy()
    {
        if (particulas != null) { Destroy(particulas.gameObject); }
    }
}
