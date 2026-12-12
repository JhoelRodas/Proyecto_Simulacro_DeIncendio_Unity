using UnityEngine;

// Enciende este fuego cuando suena la alarma, sin tener que conectarlo en el evento del GestorEmergencia.
[RequireComponent(typeof(Fuego))]
public class EncenderConAlarma : MonoBehaviour
{
    void OnEnable() { GestorEmergencia.EmergenciaIniciada += Encender; }
    void OnDisable() { GestorEmergencia.EmergenciaIniciada -= Encender; }

    void Encender() { GetComponent<Fuego>().Encender(); }
}
