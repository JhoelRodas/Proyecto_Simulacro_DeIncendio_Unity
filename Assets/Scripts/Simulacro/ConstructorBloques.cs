using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Bloqueos que coloca el jugador, estilo Minecraft, para mostrar cómo las personas cambian de ruta.
//   Q:            entra/sale del modo construcción (solo ahí aparece el recuadro de vista previa).
//   Clic izquierdo: coloca un bloque donde miras (recuadro verde = se puede, rojo = no).
//   Clic derecho: quita el bloque que miras (el izquierdo coloca).
// Cada bloque lleva un NavMeshObstacle con "Carve": recorta el NavMesh y las personas recalculan su ruta.
public class ConstructorBloques : MonoBehaviour
{
    [SerializeField] Material materialBloque;
    [SerializeField] Material materialVista;
    [SerializeField] int maximoBloques = 60;
    [SerializeField] float alcance = 7f;

    readonly List<GameObject> bloques = new List<GameObject>();
    GameObject vista;
    Renderer vistaRender;
    Camera camara;
    bool avisoDado;
    static readonly Color verde = new Color(0.2f, 1f, 0.3f, 0.45f);
    static readonly Color rojo = new Color(1f, 0.15f, 0.1f, 0.45f);

    void Start()
    {
        camara = Camera.main;
        vista = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vista.name = "Vista_bloque";
        Destroy(vista.GetComponent<Collider>());
        vista.transform.localScale = Vector3.one * 1.02f;
        vistaRender = vista.GetComponent<Renderer>();
        if (materialVista != null) { vistaRender.sharedMaterial = materialVista; }
        vista.SetActive(false);
    }

    void OnDestroy()
    {
        if (vista != null) { Destroy(vista); }
    }

    public static bool EnModoConstruccion;   // lo lee el extintor: en este modo el clic izquierdo coloca bloques
    bool modoConstruccion;   // se activa/desactiva con la tecla Q

    void Update()
    {
        if (camara == null) { camara = Camera.main; }
        if (camara == null || Keyboard.current == null || Mouse.current == null) { return; }
        if (GestorSimulacro.Instancia != null && GestorSimulacro.Instancia.Terminado) { vista.SetActive(false); return; }

        // Q: entra o sale del modo construcción (el recuadro solo aparece dentro de este modo).
        if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            modoConstruccion = !modoConstruccion;
        }
        EnModoConstruccion = modoConstruccion;
        if (!modoConstruccion)
        {
            vista.SetActive(false);
            return;
        }

        bool hayBloque = Apuntar(out RaycastHit golpe);
        GameObject bloqueMirado = null;

        if (hayBloque)
        {
            BloqueJugador propio = golpe.collider.GetComponent<BloqueJugador>();
            if (propio != null) { bloqueMirado = propio.gameObject; }
        }

        // Quitar con el clic derecho.
        if (Mouse.current.rightButton.wasPressedThisFrame && bloqueMirado != null)
        {
            bloques.Remove(bloqueMirado);
            Destroy(bloqueMirado);
            vista.SetActive(false);
            return;
        }

        // Vista previa donde caería el nuevo bloque (si miras uno tuyo, se apoya en la cara que miras: apilar).
        if (!hayBloque)
        {
            vista.SetActive(false);
            return;
        }

        Vector3 centro = CentroNuevo(golpe);
        bool valido = bloques.Count < maximoBloques && !Ocupado(centro);
        vista.SetActive(true);
        vista.transform.position = centro;
        if (vistaRender != null)
        {
            vistaRender.material.SetColor("_BaseColor", valido ? verde : rojo);
        }

        if (Mouse.current.leftButton.wasPressedThisFrame && valido)
        {
            Colocar(centro);
        }
    }

    bool Apuntar(out RaycastHit golpe)
    {
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        return Physics.Raycast(rayo, out golpe, alcance, ~0, QueryTriggerInteraction.Ignore);
    }

    // El centro del bloque nuevo: pegado a la superficie que miras y alineado a una cuadrícula de 1 m.
    static Vector3 CentroNuevo(RaycastHit golpe)
    {
        Vector3 p = golpe.point;
        Vector3 n = golpe.normal;

        // Contra un bloque ya puesto: se pega a la cara que miras (apilar o alargar la fila).
        if (golpe.collider.GetComponent<BloqueJugador>() != null)
        {
            Vector3 eje = Mathf.Abs(n.x) > Mathf.Abs(n.y) && Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector3(Mathf.Sign(n.x), 0f, 0f)
                        : Mathf.Abs(n.y) > Mathf.Abs(n.z) ? new Vector3(0f, Mathf.Sign(n.y), 0f)
                        : new Vector3(0f, 0f, Mathf.Sign(n.z));
            return golpe.collider.transform.position + eje;
        }

        // Sobre un suelo o un escalón.
        if (n.y > 0.5f)
        {
            return new Vector3(Mathf.Floor(p.x) + 0.5f, p.y + 0.5f, Mathf.Floor(p.z) + 0.5f);
        }

        // Contra una pared: el bloque se apoya en el suelo junto a ella.
        Vector3 c = p + n * 0.5f;
        float x = Mathf.Floor(c.x) + 0.5f;
        float z = Mathf.Floor(c.z) + 0.5f;
        float y = p.y;
        if (Physics.Raycast(new Vector3(x, p.y + 0.3f, z), Vector3.down, out RaycastHit suelo, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            y = suelo.point.y;
        }
        return new Vector3(x, y + 0.5f, z);
    }

    // No se puede poner un bloque encima del jugador ni de una persona.
    static bool Ocupado(Vector3 centro)
    {
        Collider[] dentro = Physics.OverlapBox(centro, Vector3.one * 0.45f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider c in dentro)
        {
            if (c.GetComponentInParent<PersonaSimulacro>() != null || c.GetComponentInParent<ControladorPrimeraPersona>() != null
                || c.GetComponent<BloqueJugador>() != null)
            {
                return true;
            }
        }
        return false;
    }

    // Para pruebas automáticas (puente de comandos): coloca un bloque en una posición dada.
    public void ColocarEn(Vector3 centro) { Colocar(centro); }

    void Colocar(Vector3 centro)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = "Bloque_jugador";
        b.transform.position = centro;
        if (materialBloque != null) { b.GetComponent<Renderer>().sharedMaterial = materialBloque; }
        b.AddComponent<BloqueJugador>();

        NavMeshObstacle obstaculo = b.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = Vector3.one;
        obstaculo.carving = true;
        obstaculo.carvingMoveThreshold = 0.05f;

        bloques.Add(b);
        if (!avisoDado && GestorSimulacro.Instancia != null)
        {
            avisoDado = true;
            GestorSimulacro.Instancia.Avisar("Bloqueo colocado: las personas buscarán otra ruta");
        }
    }

    void OnGUI()
    {
        if (GestorSimulacro.Instancia != null && GestorSimulacro.Instancia.Terminado) { return; }
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.LowerRight };
        estilo.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
        string texto = modoConstruccion
            ? "MODO CONSTRUCCIÓN   Clic izq.: colocar   Clic der.: quitar   Q: salir   (" + bloques.Count + "/" + maximoBloques + ")"
            : "Q: modo construcción (bloquear rutas)";
        GUI.Label(new Rect(Screen.width - 620, Screen.height - 70, 600, 28), texto, estilo);
    }
}

// Marca a los cubos que puso el jugador (para poder quitarlos).
public class BloqueJugador : MonoBehaviour { }
