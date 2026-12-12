using System.Collections;
using UnityEngine;

// Ruta bloqueada (requerimiento 4c). Tras la alarma, un derrumbe cierra una salida:
// el obstáculo tiene NavMeshObstacle con "Carve" activado, que RECORTA el NavMesh; las personas recalculan
// y las que iban a esa salida cambian a la otra (lo hace PersonaSimulacro).
public class RutaBloqueada : MonoBehaviour
{
    public static bool Activa { get; private set; }
    public static Transform SalidaAfectada { get; private set; }

    [SerializeField] GameObject barrera;                 // empieza desactivada
    [SerializeField] float segundosDespuesDeLaAlarma = 18f;
    [SerializeField] string nombreSalidaAfectada = "SalidaEmergencia";

    void OnEnable()
    {
        Activa = false;
        SalidaAfectada = null;
        if (barrera != null) { barrera.SetActive(false); }
        GestorEmergencia.EmergenciaIniciada += Empezar;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= Empezar;
        Activa = false;
        SalidaAfectada = null;
    }

    void Empezar()
    {
        StartCoroutine(Bloquear());
    }

    IEnumerator Bloquear()
    {
        yield return new WaitForSeconds(segundosDespuesDeLaAlarma);
        if (barrera != null) { barrera.SetActive(true); }
        GameObject salida = GameObject.Find(nombreSalidaAfectada);
        SalidaAfectada = salida != null ? salida.transform : null;
        Activa = true;
        if (GestorSimulacro.Instancia != null)
        {
            GestorSimulacro.Instancia.Avisar("¡Salida de emergencia BLOQUEADA! Usa la salida principal");
        }
    }
}
