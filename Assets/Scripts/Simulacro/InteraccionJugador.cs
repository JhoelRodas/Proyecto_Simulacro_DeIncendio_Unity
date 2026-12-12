using UnityEngine;
using UnityEngine.InputSystem;

// La tecla E del jugador: guía a una persona que necesita ayuda o cumple una misión.
public class InteraccionJugador : MonoBehaviour
{
    [SerializeField] float alcance = 3.5f;

    // El extintor del suelo más cercano (si el jugador aún no lleva uno).
    ExtintorRecogible ExtintorCercano()
    {
        Extintor mio = GetComponent<Extintor>();
        if (mio == null || mio.Tiene)
        {
            return null;
        }
        foreach (ExtintorRecogible e in ExtintorRecogible.Todos)
        {
            if (Vector3.Distance(transform.position, e.transform.position) < 2.5f)
            {
                return e;
            }
        }
        return null;
    }

    void Update()
    {
        GestorSimulacro gestor = GestorSimulacro.Instancia;
        if (gestor == null)
        {
            return;
        }

        string mensaje = "";
        bool pulsoE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        // 1) ¿Hay una persona cerca que necesita ayuda?
        PersonaSimulacro cercana = null;
        float mejor = alcance;
        foreach (PersonaSimulacro p in PersonaSimulacro.Todas)
        {
            if (!p.NecesitaAyuda)
            {
                continue;
            }
            float d = Vector3.Distance(transform.position, p.transform.position);
            if (d < mejor)
            {
                mejor = d;
                cercana = p;
            }
        }

        if (cercana != null)
        {
            mensaje = "Presiona E para guiar a la persona hasta la salida";
            if (pulsoE)
            {
                cercana.Rescatar(transform);
            }
        }
        else if (ExtintorCercano() != null)
        {
            mensaje = "Presiona E para tomar el extintor";
            if (pulsoE)
            {
                ExtintorRecogible e = ExtintorCercano();
                GetComponent<Extintor>().Recoger(e.carga);
                Destroy(e.gameObject);
                gestor.Avisar("Extintor listo: mantén el clic izquierdo para apagar el fuego");
            }
        }
        else if (gestor.EmergenciaActiva)
        {
            // 2) ¿Hay un punto de misión cerca?
            foreach (PuntoMision m in PuntoMision.Todos)
            {
                if (m.Completado || Vector3.Distance(transform.position, m.transform.position) > m.radio)
                {
                    continue;
                }
                mensaje = "Presiona E: " + m.descripcion;
                if (pulsoE)
                {
                    m.Completar();
                }
                break;
            }
        }

        gestor.MensajeInteraccion = mensaje;
    }
}
