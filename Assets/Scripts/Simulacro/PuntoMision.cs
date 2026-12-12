using System.Collections.Generic;
using UnityEngine;

// Un lugar donde el jugador cumple una misión pulsando E (por ejemplo, revisar un aula vacía).
public class PuntoMision : MonoBehaviour
{
    public string descripcion = "Revisar el aula vacía";
    public float radio = 2.5f;
    public bool Completado { get; private set; }

    public static readonly List<PuntoMision> Todos = new List<PuntoMision>();

    void OnEnable()
    {
        Todos.Add(this);
    }

    void OnDisable()
    {
        Todos.Remove(this);
    }

    public void Completar()
    {
        if (Completado)
        {
            return;
        }
        Completado = true;
        if (GestorSimulacro.Instancia != null)
        {
            GestorSimulacro.Instancia.MisionCumplida(descripcion);
        }
        // El marcador se pone verde.
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.material.color = new Color(0.2f, 0.9f, 0.3f);
        }
    }
}
