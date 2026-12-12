using System.Collections;
using UnityEngine;

// Iluminación del edificio (requerimiento 4d):
//  - NORMAL: lámparas de techo encendidas, carteles de salida con brillo tenue.
//  - EMERGENCIA: al sonar la alarma las lámparas parpadean y se CORTAN; se encienden las luces rojas
//    de emergencia y los carteles de salida brillan en verde.
//  - SALIDA BLOQUEADA: el cartel de la salida que se bloquea pasa a rojo pulsante.
// Los carteles y lámparas de emergencia usan el material del Shader Graph SG_Emergencia (propiedad _Estado:
// 0 normal, 1 emergencia, 2 bloqueada). Si ese shader no existe, usan un material de URP con emisión.
public class LucesEdificio : MonoBehaviour
{
    [Header("Luces normales (se cortan al empezar la emergencia)")]
    public Light[] normales;
    public Renderer[] panelesNormales;

    [Header("Luces de emergencia")]
    public Light[] emergencia;
    public Renderer[] lamparasEmergencia;
    public SenalSalida[] senales;

    [SerializeField] float ambienteEnEmergencia = 0.7f;   // luz ambiente al cortarse la luz (no debe quedar todo negro)

    static readonly int Estado = Shader.PropertyToID("_Estado");
    static readonly int Emision = Shader.PropertyToID("_EmissionColor");

    static readonly Color VerdeTenue = new Color(0.12f, 0.8f, 0.25f) * 1.3f;   // cartel encendido en condiciones normales
    static readonly Color VerdeFuerte = new Color(0.1f, 1f, 0.3f);
    static readonly Color RojoFuerte = new Color(1f, 0.08f, 0.04f);
    static readonly Color RojoTenue = new Color(0.25f, 0.02f, 0.01f);

    MaterialPropertyBlock bloque;
    bool emergenciaActiva;
    int bloqueados;   // cuántas señales ya se mostraron como bloqueadas (para cambiar el texto una vez)

    void OnEnable()
    {
        GestorEmergencia.EmergenciaIniciada += Empezar;
        bloque = new MaterialPropertyBlock();
        emergenciaActiva = false;
        foreach (Light l in emergencia) { if (l != null) { l.enabled = false; } }
        Pintar(senales, 0, VerdeTenue);
        PintarRenderers(lamparasEmergencia, 0, RojoTenue);
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= Empezar;
    }

    void Empezar()
    {
        if (!emergenciaActiva)
        {
            StartCoroutine(CortarLuz());
        }
    }

    IEnumerator CortarLuz()
    {
        emergenciaActiva = true;

        // Las lámparas normales parpadean un instante y se apagan.
        float fin = Time.time + 1.4f;
        while (Time.time < fin)
        {
            bool encendido = Random.value > 0.5f;
            PonerNormales(encendido);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.15f));
        }
        PonerNormales(false);
        RenderSettings.ambientIntensity = ambienteEnEmergencia;

        foreach (Light l in emergencia) { if (l != null) { l.enabled = true; } }
    }

    void PonerNormales(bool encendido)
    {
        foreach (Light l in normales) { if (l != null) { l.enabled = encendido; } }
        foreach (Renderer r in panelesNormales)
        {
            if (r == null) { continue; }
            r.GetPropertyBlock(bloque);
            bloque.SetColor(Emision, encendido ? new Color(2.2f, 2.1f, 1.9f) : Color.black);
            r.SetPropertyBlock(bloque);
        }
    }

    void Update()
    {
        if (!emergenciaActiva)
        {
            return;
        }
        float pulso = 0.65f + 0.35f * Mathf.Sin(Time.time * 6f);

        // Lámparas rojas de emergencia: titilan; sus luces siguen el mismo pulso.
        PintarRenderers(lamparasEmergencia, 1, RojoFuerte * (1.2f + 1.8f * pulso));
        foreach (Light l in emergencia)
        {
            if (l != null && l.enabled) { l.intensity = 0.8f + 1.4f * pulso; }
        }

        // Carteles: verdes en emergencia; el de la salida bloqueada, rojo pulsante.
        foreach (SenalSalida s in senales)
        {
            if (s == null || s.panel == null) { continue; }
            bool bloqueada = s.bloqueable && RutaBloqueada.Activa;
            int estado = bloqueada ? 2 : 1;
            Color c = bloqueada ? RojoFuerte * (1.2f + 1.8f * pulso) : VerdeFuerte * (1.4f + 0.8f * pulso);
            s.panel.GetPropertyBlock(bloque);
            bloque.SetFloat(Estado, estado);
            bloque.SetColor(Emision, c);
            s.panel.SetPropertyBlock(bloque);
            if (s.luz != null) { s.luz.color = bloqueada ? new Color(1f, 0.15f, 0.08f) : new Color(0.3f, 1f, 0.45f); s.luz.intensity = 0.9f + 0.8f * pulso; }
            if (bloqueada)
            {
                foreach (TMPro.TMP_Text t in s.textos)
                {
                    if (t != null && t.text != "BLOQUEADA") { t.text = "BLOQUEADA"; t.color = new Color(1f, 0.85f, 0.85f); }
                }
            }
        }
    }

    void Pintar(SenalSalida[] lista, int estado, Color color)
    {
        foreach (SenalSalida s in lista)
        {
            if (s == null || s.panel == null) { continue; }
            s.panel.GetPropertyBlock(bloque);
            bloque.SetFloat(Estado, estado);
            bloque.SetColor(Emision, color);
            s.panel.SetPropertyBlock(bloque);
        }
    }

    void PintarRenderers(Renderer[] lista, int estado, Color color)
    {
        foreach (Renderer r in lista)
        {
            if (r == null) { continue; }
            r.GetPropertyBlock(bloque);
            bloque.SetFloat(Estado, estado);
            bloque.SetColor(Emision, color);
            r.SetPropertyBlock(bloque);
        }
    }
}
