using UnityEngine;
using UnityEngine.InputSystem;

// El extintor del jugador. Se recoge con E, se dispara con el clic izquierdo y se suelta con F.
// Dos partes: un chorro de PARTÍCULAS (lo que se ve) y un RAYCAST (lo que realmente apaga el fuego).
public class Extintor : MonoBehaviour
{
    [Header("Chorro")]
    [SerializeField] ParticleSystem chorroPrefab;
    [SerializeField] float alcance = 7f;          // metros
    [SerializeField] float radioDelRayo = 0.35f;  // grosor del rayo: así no hace falta apuntar con precisión milimétrica
    [SerializeField] float potencia = 45f;        // unidades de "extintor" por segundo contra el fuego

    [Header("Carga")]
    [SerializeField] float cargaMaxima = 14f;     // segundos de disparo

    [Header("Soltar")]
    [SerializeField] ExtintorRecogible recogiblePrefab;   // el extintor que queda en el suelo al soltarlo

    public bool Tiene { get; private set; }
    float carga;
    ParticleSystem chorro;
    GUIStyle estilo;

    // fraccion: 1 = lleno. Un extintor soltado a medias se vuelve a recoger con lo que le quedaba.
    public void Recoger(float fraccion)
    {
        Tiene = true;
        carga = cargaMaxima * Mathf.Clamp01(fraccion);
    }

    void Soltar()
    {
        Tiene = false;
        if (chorro != null && chorro.isPlaying) { chorro.Stop(); }
        if (recogiblePrefab == null)
        {
            return;
        }

        // Cae al suelo, un poco por delante del jugador.
        Vector3 pos = transform.position + transform.forward * 0.9f;
        if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out RaycastHit suelo, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            pos = suelo.point;
        }
        ExtintorRecogible e = Instantiate(recogiblePrefab, pos, Quaternion.identity);
        e.carga = carga / cargaMaxima;

        GestorSimulacro gestor = GestorSimulacro.Instancia;
        if (gestor != null) { gestor.Avisar("Soltaste el extintor"); }
    }

    void Start()
    {
        Camera cam = Camera.main;
        if (chorroPrefab != null && cam != null)
        {
            chorro = Instantiate(chorroPrefab, cam.transform);
            chorro.transform.localPosition = new Vector3(0.22f, -0.25f, 0.6f);
            chorro.transform.localRotation = Quaternion.identity;
            chorro.Stop();
        }
    }

    void Update()
    {
        if (Tiene && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            Soltar();
            return;
        }

        bool disparando = Tiene && !ConstructorBloques.EnModoConstruccion && carga > 0f && Mouse.current != null && Mouse.current.leftButton.isPressed;

        if (chorro != null)
        {
            if (disparando && !chorro.isPlaying) { chorro.Play(); }
            if (!disparando && chorro.isPlaying) { chorro.Stop(); }
        }
        if (!disparando)
        {
            return;
        }

        carga -= Time.deltaTime;

        // El RAYCAST: un rayo desde la cámara hacia adelante. Si toca un fuego, se lo apaga poco a poco.
        Camera cam = Camera.main;
        if (cam != null && Physics.SphereCast(cam.transform.position, radioDelRayo, cam.transform.forward,
                out RaycastHit golpe, alcance, ~0, QueryTriggerInteraction.Collide))
        {
            Fuego fuego = golpe.collider.GetComponentInParent<Fuego>();
            if (fuego != null)
            {
                fuego.RecibirExtintor(potencia * Time.deltaTime);
            }
        }
    }

    void OnGUI()
    {
        if (!Tiene)
        {
            return;
        }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        }

        int apagados = 0;
        foreach (Fuego f in Fuego.Todos)
        {
            if (f.Apagado) { apagados++; }
        }

        float x = 20f, y = Screen.height - 120f;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x - 10, y - 10, 420, 110), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, 400, 28), "Extintor: " + Mathf.RoundToInt(100f * carga / cargaMaxima) + " %   (clic izq.)", estilo);
        GUI.Label(new Rect(x, y + 30, 400, 28), "Fuegos apagados: " + apagados + "/" + Fuego.Todos.Count, estilo);
        GUI.Label(new Rect(x, y + 60, 400, 28), "F: soltar el extintor", estilo);
    }
}
