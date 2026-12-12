using UnityEngine;

// Un cartel de salida. LucesEdificio cambia su estado: normal, emergencia, o salida bloqueada.
public class SenalSalida : MonoBehaviour
{
    public Renderer panel;
    public TMPro.TMP_Text[] textos;
    public Light luz;          // luz suave del cartel (verde; roja si la salida está bloqueada)
    public bool bloqueable;    // true si es el cartel de la salida que se bloquea
}
