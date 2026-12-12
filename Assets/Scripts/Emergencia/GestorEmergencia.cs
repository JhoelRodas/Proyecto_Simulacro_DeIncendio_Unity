using System;
using UnityEngine;
using UnityEngine.Events;

public class GestorEmergencia : MonoBehaviour
{

    [SerializeField] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    // Aviso para otros scripts (como el GestorSimulacro) sin tener que conectarlos en el Inspector.
    public static event Action EmergenciaIniciada;

    void Start()
    {
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);        
    }

    public void IniciarEmergencia()
    {
        Debug.Log("!Empezo la emergencia!");
        alIniciarEmergencia.Invoke();
        EmergenciaIniciada?.Invoke();
    }
}
