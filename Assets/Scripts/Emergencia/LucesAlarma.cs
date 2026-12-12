using System;
using UnityEngine;

public class LucesAlarma : MonoBehaviour
{
    [SerializeField] Light[] luces;
    [SerializeField] Light sol;
    [SerializeField] float intensidadMaxima = 4f;
    [SerializeField] float velocidad = 2f;
    [SerializeField] float intendidadSolEmergencia = 0.4f;
    [SerializeField] float intensidadCieloEmergencia = 0.3f;

    bool activas;

    void Awake()
    {
        foreach (Light luz in luces)
        {
            luz.enabled = false;
        }
    }

    public void Activar()
    {
        activas = true;
        sol.intensity = Mathf.Max(intendidadSolEmergencia, sol.intensity * 0.8f);   // afuera sigue siendo de día

        RenderSettings.ambientIntensity = Mathf.Max(intensidadCieloEmergencia, 0.7f);
        DynamicGI.UpdateEnvironment();

        foreach (Light luz in luces)
        {
            luz.enabled = true;
            luz.range = Mathf.Min(luz.range, 10f);   // la luz roja de alarma no debe teñir todo el escenario
        }
    }

    void Update()
    {
        if (!activas)
        {
            return;
        }

        float latido = Mathf.PingPong(Time.time * velocidad, 1f);
        foreach (Light luz in luces)
        {
            luz.intensity = latido * Mathf.Min(intensidadMaxima, 1.8f);
        }
    }
}
