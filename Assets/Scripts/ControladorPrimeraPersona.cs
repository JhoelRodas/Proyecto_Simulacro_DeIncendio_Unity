using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float gravedad = -20f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    [Header("Agacharse (tecla C o Ctrl)")]
    [SerializeField] float alturaAgachado = 1.0f;
    [SerializeField] float factorVelocidadAgachado = 0.5f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;

    // Valores de pie, para volver a ellos al levantarse.
    float alturaDePie;
    Vector3 centroDePie;
    float camaraDePie;

    public bool Agachado { get; private set; }

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = controlador.height;
        centroDePie = controlador.center;
        camaraDePie = camara.localPosition.y;
    }

    // Agacharse: se encoge el CharacterController y baja la cámara. Solo se levanta si hay espacio arriba.
    void Agacharse()
    {
        Keyboard teclado = Keyboard.current;
        bool quiere = teclado != null && (teclado.cKey.isPressed || teclado.leftCtrlKey.isPressed);

        if (quiere)
        {
            Agachado = true;
        }
        else if (Agachado)
        {
            float hueco = alturaDePie - alturaAgachado + 0.1f;
            bool hayTecho = Physics.Raycast(transform.position + Vector3.up * alturaAgachado, Vector3.up, hueco, ~0, QueryTriggerInteraction.Ignore);
            Agachado = hayTecho;
        }

        float alturaObjetivo = Agachado ? alturaAgachado : alturaDePie;
        float nueva = Mathf.Lerp(controlador.height, alturaObjetivo, 10f * Time.deltaTime);
        float diferencia = alturaDePie - nueva;
        controlador.height = nueva;
        controlador.center = new Vector3(centroDePie.x, centroDePie.y - diferencia / 2f, centroDePie.z);

        Vector3 pos = camara.localPosition;
        pos.y = camaraDePie - diferencia;
        camara.localPosition = pos;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        Agacharse();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        float velocidad = accionCorrer.action.IsPressed() ? velocidadCorrer : velocidadCaminar;
        if (Agachado)
        {
            velocidad = velocidadCaminar * factorVelocidadAgachado;   // agachado no se corre
        }

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    // Para pruebas automáticas: fija hacia dónde mira el jugador (giro a los lados y arriba/abajo, en grados).
    public void Orientar(float giro, float inclinacion)
    {
        transform.rotation = Quaternion.Euler(0f, giro, 0f);
        giroVertical = Mathf.Clamp(inclinacion, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}