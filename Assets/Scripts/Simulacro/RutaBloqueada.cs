using System.Collections;
using UnityEngine;

// Ruta bloqueada (requerimiento 4c). Unos segundos después de la alarma, un derrumbe cierra la escalera central:
// el obstáculo lleva un NavMeshObstacle con "Carve" activado, que RECORTA el NavMesh. Las personas (PersonaSimulacro)
// revisan su ruta cada cierto tiempo, ven que ya no pueden pasar y cambian a la otra salida (escalera de emergencia).
public class RutaBloqueada : MonoBehaviour
{
    public static bool Activa { get; private set; }

    [SerializeField] GameObject barrera;                 // empieza desactivada
    [SerializeField] float segundosDespuesDeLaAlarma = 18f;

    void OnEnable()
    {
        Activa = false;
        if (barrera != null) { barrera.SetActive(false); }
        GestorEmergencia.EmergenciaIniciada += Empezar;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= Empezar;
        Activa = false;
    }

    void Empezar()
    {
        StartCoroutine(Bloquear());
    }

    IEnumerator Bloquear()
    {
        yield return new WaitForSeconds(segundosDespuesDeLaAlarma);
        if (barrera != null) { barrera.SetActive(true); }
        Activa = true;
        if (GestorSimulacro.Instancia != null)
        {
            GestorSimulacro.Instancia.Avisar("¡Escalera central BLOQUEADA por un derrumbe! Usa la escalera de emergencia (este)");
        }
    }
}
