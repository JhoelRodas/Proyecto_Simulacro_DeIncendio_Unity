using UnityEngine;

public enum Cargo { Decano, Vicedecano, Director, Secretaria, Docente }

// Una autoridad de la facultad: tiene un cargo, vale cierta cantidad de puntos al salvarla
// y lleva un cartel flotante con su cargo (siempre mirando a la cámara).
[RequireComponent(typeof(PersonaSimulacro))]
public class CargoPersona : MonoBehaviour
{
    public Cargo cargo = Cargo.Docente;
    public int puntos = 10;

    TextMesh cartel;
    MeshRenderer cartelRenderer;

    // Puntos de cada cargo (la jerarquía): el decano vale más que la secretaria.
    public static int PuntosDe(Cargo c)
    {
        switch (c)
        {
            case Cargo.Decano: return 100;
            case Cargo.Vicedecano: return 60;
            case Cargo.Director: return 40;
            case Cargo.Secretaria: return 20;
            default: return 10;
        }
    }

    static Color ColorDe(Cargo c)
    {
        switch (c)
        {
            case Cargo.Decano: return new Color(1f, 0.85f, 0.2f);       // dorado
            case Cargo.Vicedecano: return new Color(0.95f, 0.6f, 0.2f);  // naranja
            case Cargo.Director: return new Color(0.6f, 0.8f, 1f);       // celeste
            case Cargo.Secretaria: return new Color(0.9f, 0.6f, 1f);     // lila
            default: return Color.white;
        }
    }

    void Start()
    {
        // Asustada y quieta dentro de su sala, esperando que el jugador la rescate (animación "Asustada").
        GetComponent<PersonaSimulacro>().EsperarAyuda();

        // El cartel se crea al empezar el juego: un TextMesh (texto 3D) sobre la cabeza.
        GameObject o = new GameObject("Cartel_" + cargo);
        o.transform.SetParent(transform, false);
        o.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        cartel = o.AddComponent<TextMesh>();
        cartel.text = cargo.ToString().ToUpperInvariant() + "\n+" + puntos + " pts";
        cartel.anchor = TextAnchor.LowerCenter;
        cartel.alignment = TextAlignment.Center;
        cartel.fontSize = 48;
        cartel.characterSize = 0.06f;
        cartel.fontStyle = FontStyle.Bold;
        cartel.color = ColorDe(cargo);
        cartelRenderer = o.GetComponent<MeshRenderer>();
    }

    // Billboard: el cartel gira para mirar siempre al jugador.
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cartel == null || cartelRenderer == null || cam == null) { return; }
        cartel.transform.rotation = Quaternion.LookRotation(cartel.transform.position - cam.transform.position);

        // El texto 3D se dibuja encima de todo, incluso de las paredes. Para que no delate dónde está la autoridad,
        // se oculta cuando hay algo sólido entre la cámara y el cartel (se ignora a la propia persona y los triggers).
        Vector3 desde = cam.transform.position;
        Vector3 hacia = cartel.transform.position - desde;
        bool visible = true;
        foreach (RaycastHit h in Physics.RaycastAll(desde, hacia.normalized, hacia.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!h.collider.transform.IsChildOf(transform)) { visible = false; break; }
        }
        cartelRenderer.enabled = visible;
    }
}
