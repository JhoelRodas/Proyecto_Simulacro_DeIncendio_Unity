using System.Collections.Generic;
using UnityEngine;

// Un extintor en la pared o en el suelo. El jugador lo recoge con E (lo gestiona InteraccionJugador).
public class ExtintorRecogible : MonoBehaviour
{
    public static readonly List<ExtintorRecogible> Todos = new List<ExtintorRecogible>();

    // Fracción de carga que tiene (1 = lleno). Un extintor soltado conserva lo que le quedaba.
    public float carga = 1f;

    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }
}
