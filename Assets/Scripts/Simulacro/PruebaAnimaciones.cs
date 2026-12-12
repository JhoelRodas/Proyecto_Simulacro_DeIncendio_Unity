using UnityEngine;

// Herramienta de prueba: un personaje reproduce una a una todas las animaciones, con un cartel que dice cuál es.
// Las de caminar/correr además se desplazan por un recorrido corto para ver si se ven bien.
public class PruebaAnimaciones : MonoBehaviour
{
    public Animator animador;
    public TextMesh cartel;
    public string[] estados;
    public float[] velocidades;   // m/s con que se desplaza en cada animación (0 = en el sitio)
    public float segundosPorAnimacion = 5f;

    Vector3 inicio;
    Quaternion giroInicio;
    int actual = -1;
    float desde;

    void Start()
    {
        inicio = transform.position;
        giroInicio = transform.rotation;
        if (estados != null && estados.Length > 0)
        {
            Siguiente();
        }
    }

    void Siguiente()
    {
        actual = (actual + 1) % estados.Length;
        desde = Time.time;
        transform.SetPositionAndRotation(inicio, giroInicio);
        animador.Play(estados[actual], 0, 0f);
        ActualizarCartel();
    }

    void ActualizarCartel()
    {
        string altura = modelo != null ? "\nAltura: " + modelo.localPosition.y.ToString("0.00") : "";
        cartel.text = (actual + 1) + "/" + estados.Length + "\n" + estados[actual] + altura;
    }

    public Transform modelo;   // el hijo con el cuerpo 3D, para bajarlo o subirlo

    void Update()
    {
        if (estados == null || estados.Length == 0 || actual < 0)
        {
            return;   // la prueba se armó sin animaciones: se evita llenar la consola de errores
        }
        // Ajuste de altura en vivo: flecha abajo baja el modelo, flecha arriba lo sube (1 cm por pulsación).
        if (modelo != null && UnityEngine.InputSystem.Keyboard.current != null)
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            float paso = 0f;
            if (k.downArrowKey.wasPressedThisFrame) { paso = -0.01f; }
            if (k.upArrowKey.wasPressedThisFrame) { paso = 0.01f; }
            if (paso != 0f)
            {
                modelo.localPosition += new Vector3(0f, paso, 0f);
                Debug.Log("Altura del modelo (localPosition.y) = " + modelo.localPosition.y.ToString("0.000"));
                ActualizarCartel();
            }
        }

        // El recorrido: se mueve hacia donde mira. Si la animación es corta o larga, da igual.
        transform.position += transform.forward * velocidades[actual] * Time.deltaTime;

        if (Time.time - desde > segundosPorAnimacion)
        {
            Siguiente();
        }
        if (Camera.main != null)
        {
            cartel.transform.rotation = Camera.main.transform.rotation;
        }
    }
}
