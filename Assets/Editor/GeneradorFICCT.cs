using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Genera la FICCT por partes desde el menú "FICCT" de Unity.
// Cada opción crea un grupo dentro del objeto "FICCT" y lo reemplaza si ya existía,
// así que se puede ejecutar varias veces sin duplicar nada.
//
// Sistema de coordenadas del edificio (vista desde arriba):
//   X = a lo largo del edificio (el frente está en X = 0, el fondo en X = LargoEdificio)
//   Z = a lo ancho (0 = lado sur, 16 = lado norte). El pasillo va en el centro, Z de 6 a 10.
//   Y = altura. Cada piso está 3.2 m sobre el anterior.
public static partial class GeneradorFICCT
{
    // ================= MEDIDAS (en metros) =================
    const float Grosor = 0.2f;          // grosor de paredes y losas
    const float AlturaPared = 3.0f;     // de la losa al techo de un piso
    const float AlturaPiso = 3.2f;      // de un piso al siguiente (pared + losa)
    const float AltoPuerta = 2.3f;
    const float AnchoPuerta = 1.6f;
    const float AltoAntepecho = 0.9f;   // la pared baja que hay debajo de una ventana
    const float AltoVentana = 2.4f;     // altura a la que termina el vidrio
    const int NumPisos = 4;

    // El terreno completo: patio y alrededores.
    const float TerrenoXMin = -60f;
    const float TerrenoXMax = 95f;
    const float TerrenoZMin = -45f;
    const float TerrenoZMax = 55f;

    // El edificio.
    const float LargoEdificio = 62f;        // en X
    const float ProfundidadEdificio = 16f;  // en Z
    const float PasilloSur = 6f;            // el pasillo ocupa de Z = 6
    const float PasilloNorte = 10f;         // a Z = 10

    // Las "bahías" son las franjas a lo largo del edificio. Cada bahía tiene una sala
    // al sur y otra al norte del pasillo. Las aulas miden 12 x 6 m (largas, como las reales).
    static readonly float[] LimitesBahias = { 0f, 6f, 12f, 20f, 32f, 44f, 56f, 62f };
    static readonly string[] BahiasSur =
        { "Administración", "Administración", "Núcleo", "Aula", "Aula", "Aula", "Baño mujeres" };
    static readonly string[] BahiasNorte =
        { "Administración", "Administración", "Escaleras", "Aula", "Aula", "Aula", "Baño hombres" };

    // La escalera ocupa la bahía de X = 12 a 20, al norte del pasillo.
    const float EscaleraX0 = 12f;
    const float EscaleraX1 = 20f;

    // El cuarto de limpieza está al final del pasillo, en su mitad norte.
    const float CuartoLimpiezaX = LargoEdificio - 4f;

    // ================= PARTE 1: TERRENO Y PATIO =================
    [MenuItem("FICCT/1 - Terreno y patio")]
    static void Parte1_Terreno()
    {
        CargarMateriales();
        Transform g = CrearGrupo("1_Terreno");

        // Césped: una losa que cubre todo el terreno. Su cara de arriba queda en y = 0.
        Bloque("Cesped", TerrenoXMin, -Grosor, TerrenoZMin, TerrenoXMax, 0f, TerrenoZMax, Cesped, g);

        // Patio de ladrillo delante del edificio (aquí estará el punto de encuentro)
        // y una plaza del mismo ladrillo a lo largo del lado sur, como en las fotos.
        Bloque("Patio", -24f, -0.1f, -2f, 0f, 0.02f, 18f, Ladrillo, g);
        Bloque("Plaza_sur", 0f, -0.1f, -8f, LargoEdificio, 0.02f, 0f, Ladrillo, g);

        // Cuatro muros altos alrededor para que nadie salga del escenario.
        float alto = 4f;
        Bloque("Muro_Sur", TerrenoXMin, -Grosor, TerrenoZMin - Grosor, TerrenoXMax, alto, TerrenoZMin, GrisOscuro, g);
        Bloque("Muro_Norte", TerrenoXMin, -Grosor, TerrenoZMax, TerrenoXMax, alto, TerrenoZMax + Grosor, GrisOscuro, g);
        Bloque("Muro_Oeste", TerrenoXMin - Grosor, -Grosor, TerrenoZMin, TerrenoXMin, alto, TerrenoZMax, GrisOscuro, g);
        Bloque("Muro_Este", TerrenoXMax, -Grosor, TerrenoZMin, TerrenoXMax + Grosor, alto, TerrenoZMax, GrisOscuro, g);

        Debug.Log("Parte 1 lista: terreno, patio y muros del perímetro.");
    }

    // ================= PARTE 5: MINICIUDAD =================
    // Calles, garaje con techo azul, cancha, árboles, postes y manzanas vecinas alrededor del edificio.
    [MenuItem("FICCT/5 - Miniciudad (calles y entorno)")]
    static void Parte5_Ciudad()
    {
        CargarMateriales();
        Transform g = CrearGrupo("5_Miniciudad");

        Material asfalto = Mat("FICCT_Asfalto", new Color(0.17f, 0.17f, 0.19f));
        Material linea = Mat("FICCT_LineaBlanca", new Color(0.93f, 0.93f, 0.9f));
        Material amarillo = Mat("FICCT_Amarillo", new Color(0.9f, 0.75f, 0.15f));
        Material cancha = Mat("FICCT_Cancha", new Color(0.2f, 0.4f, 0.24f));
        Material azulTecho = Mat("FICCT_AzulTecho", new Color(0.2f, 0.42f, 0.78f));
        Material rojoAuto = Mat("FICCT_AutoRojo", new Color(0.75f, 0.12f, 0.12f));
        Material plataAuto = Mat("FICCT_AutoPlata", new Color(0.72f, 0.74f, 0.76f));
        Material guindaAuto = Mat("FICCT_AutoGuinda", new Color(0.45f, 0.1f, 0.15f));
        Material blancoAuto = Mat("FICCT_AutoBlanco", new Color(0.92f, 0.92f, 0.92f));
        Material hoja = Mat("FICCT_Hoja", new Color(0.16f, 0.45f, 0.2f));
        Material tronco = Mat("FICCT_Tronco", new Color(0.4f, 0.28f, 0.18f));

        // ---- Calles (asfalto) ----
        Bloque("Calle_Oeste", -50f, -0.1f, TerrenoZMin, -36f, 0.03f, TerrenoZMax, asfalto, g);
        Bloque("Calle_Sur", TerrenoXMin, -0.1f, -34f, TerrenoXMax, 0.03f, -24f, asfalto, g);
        Bloque("Calle_Norte", TerrenoXMin, -0.1f, 36f, TerrenoXMax, 0.03f, 46f, asfalto, g);

        // Línea central amarilla (tramos) y cruce peatonal frente al edificio.
        for (float z = TerrenoZMin + 1f; z < TerrenoZMax - 2f; z += 4f)
        {
            if (z > 0f && z < 14f) { continue; }   // ahí va el cruce peatonal
            Bloque("Linea_Oeste", -43.15f, 0.03f, z, -42.85f, 0.04f, z + 2f, amarillo, g);
        }
        for (float x = TerrenoXMin + 1f; x < TerrenoXMax - 2f; x += 4f)
        {
            Bloque("Linea_Sur", x, 0.03f, -29.15f, x + 2f, 0.04f, -28.85f, amarillo, g);
            Bloque("Linea_Norte", x, 0.03f, 40.85f, x + 2f, 0.04f, 41.15f, amarillo, g);
        }
        for (float z = 2f; z < 14f; z += 1.2f)
        {
            Bloque("Cebra", -50f, 0.03f, z, -36f, 0.045f, z + 0.6f, linea, g);
        }

        // Aceras junto a las calles.
        Bloque("Acera_Oeste", -36f, -0.05f, TerrenoZMin, -33f, 0.08f, TerrenoZMax, Concreto, g);
        Bloque("Acera_Sur", TerrenoXMin, -0.05f, -24f, TerrenoXMax, 0.08f, -21f, Concreto, g);
        Bloque("Acera_Norte", TerrenoXMin, -0.05f, 33f, TerrenoXMax, 0.08f, 36f, Concreto, g);

        // ---- Garaje junto a la plaza: techo azul sobre postes, con autos debajo ----
        float gx0 = 20f, gx1 = 46f, gz0 = -16f, gz1 = -10f;
        Bloque("Garaje_suelo", gx0, -0.1f, gz0, gx1, 0.03f, gz1, asfalto, g);
        Bloque("Garaje_techo", gx0 - 0.5f, 3.2f, gz0 - 0.5f, gx1 + 0.5f, 3.35f, gz1 + 0.5f, azulTecho, g);
        for (float x = gx0; x <= gx1 + 0.1f; x += 6.5f)
        {
            Bloque("Garaje_posteS", x - 0.1f, 0f, gz0, x + 0.1f, 3.2f, gz0 + 0.2f, Metal, g);
            Bloque("Garaje_posteN", x - 0.1f, 0f, gz1 - 0.2f, x + 0.1f, 3.2f, gz1, Metal, g);
        }
        Auto(g, 24f, -13f, true, rojoAuto);
        Auto(g, 30.5f, -13f, true, plataAuto);
        Auto(g, 37f, -13f, true, guindaAuto);
        Auto(g, 43f, -13f, true, blancoAuto);

        // ---- Autos en la calle sur y en la calle oeste ----
        Auto(g, -10f, -27f, true, plataAuto);
        Auto(g, 50f, -31f, true, rojoAuto);
        Auto(g, -43f, 25f, false, blancoAuto);
        Auto(g, -47f, -10f, false, guindaAuto);

        // ---- Cancha al este del edificio ----
        Bloque("Cancha", 68f, -0.1f, 2f, 90f, 0.03f, 30f, cancha, g);
        Bloque("Cancha_lineaO", 68f, 0.03f, 2f, 68.2f, 0.04f, 30f, linea, g);
        Bloque("Cancha_lineaE", 89.8f, 0.03f, 2f, 90f, 0.04f, 30f, linea, g);
        Bloque("Cancha_lineaS", 68f, 0.03f, 2f, 90f, 0.04f, 2.2f, linea, g);
        Bloque("Cancha_lineaN", 68f, 0.03f, 29.8f, 90f, 0.04f, 30f, linea, g);
        Bloque("Cancha_centro", 78.9f, 0.03f, 2f, 79.1f, 0.04f, 30f, linea, g);
        Bloque("Arco_O", 67.8f, 0f, 14f, 68f, 2.4f, 18f, Metal, g);
        Bloque("Arco_E", 90f, 0f, 14f, 90.2f, 2.4f, 18f, Metal, g);

        // ---- Manzanas vecinas (cajas simples) para que se vea ciudad ----
        Bloque("Vecino_S1", -45f, 0f, -44f, -12f, 9f, -36f, Beige, g);
        Bloque("Vecino_S2", -8f, 0f, -44f, 30f, 7f, -36f, Rosado, g);
        Bloque("Vecino_S3", 34f, 0f, -44f, 90f, 10f, -36f, Blanco, g);
        Bloque("Vecino_N1", -45f, 0f, 47f, 5f, 8f, 54f, Blanco, g);
        Bloque("Vecino_N2", 10f, 0f, 47f, 60f, 11f, 54f, Beige, g);
        Bloque("Vecino_N3", 66f, 0f, 47f, 94f, 7f, 54f, Rosado, g);
        Bloque("Vecino_O", -59f, 0f, -30f, -52f, 8f, 40f, PanelGris, g);

        // ---- Árboles y postes de luz ----
        float[,] arboles =
        {
            { -30f, -4f }, { -30f, 8f }, { -30f, 20f }, { -18f, -8f }, { -18f, 24f }, { -8f, -10f }, { -6f, 28f },
            { 14f, -10f }, { 50f, -10f }, { 58f, -10f }, { 66f, -12f }, { 66f, 34f }, { 20f, 30f }, { 40f, 30f }, { 60f, 28f }
        };
        for (int i = 0; i < arboles.GetLength(0); i++)
        {
            Arbol(g, arboles[i, 0], arboles[i, 1], 3.5f + (i % 3) * 0.6f, tronco, hoja);
        }
        for (float x = -30f; x < 90f; x += 24f)
        {
            Bloque("Poste_S", x, 0f, -22.4f, x + 0.2f, 6f, -22.2f, Metal, g);
            Bloque("Poste_N", x, 0f, 34.4f, x + 0.2f, 6f, 34.6f, Metal, g);
        }

        Debug.Log("Parte 5 lista: miniciudad con calles, garaje, cancha y árboles.");
    }

    // Un auto sencillo: carrocería, cabina de vidrio. "alX" es true si apunta a lo largo de X.
    static void Auto(Transform g, float x, float z, bool alX, Material pintura)
    {
        float largo = 2.1f, ancho = 0.9f;
        float lx = alX ? largo : ancho;
        float lz = alX ? ancho : largo;
        Bloque("Auto_cuerpo", x - lx, 0.25f, z - lz, x + lx, 1.0f, z + lz, pintura, g);
        float cx = alX ? 1.0f : ancho - 0.1f;
        float cz = alX ? ancho - 0.1f : 1.0f;
        Bloque("Auto_cabina", x - cx, 1.0f, z - cz, x + cx, 1.55f, z + cz, Vidrio, g);
    }

    // Un árbol: tronco (cilindro) y copa (esfera sin colisión, para no atascar al jugador).
    static void Arbol(Transform g, float x, float z, float alto, Material tronco, Material hoja)
    {
        GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        t.name = "Arbol_tronco";
        t.transform.SetParent(g);
        t.transform.position = new Vector3(x, alto / 2f, z);
        t.transform.localScale = new Vector3(0.5f, alto / 2f, 0.5f);
        t.GetComponent<MeshRenderer>().sharedMaterial = tronco;

        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        c.name = "Arbol_copa";
        c.transform.SetParent(g);
        c.transform.position = new Vector3(x, alto + 0.8f, z);
        c.transform.localScale = new Vector3(3.4f, 3f, 3.4f);
        c.GetComponent<MeshRenderer>().sharedMaterial = hoja;
        Object.DestroyImmediate(c.GetComponent<Collider>());
    }

    // ================= PARTE 2: LOS PISOS =================
    [MenuItem("FICCT/2 - Todos los pisos")]
    static void Parte2_Todos()
    {
        for (int nivel = 0; nivel < NumPisos; nivel++)
        {
            GenerarPiso(nivel);
        }
    }

    [MenuItem("FICCT/2a - Piso 1 (planta baja)")]
    static void Piso1() { GenerarPiso(0); }

    [MenuItem("FICCT/2b - Piso 2")]
    static void Piso2() { GenerarPiso(1); }

    [MenuItem("FICCT/2c - Piso 3")]
    static void Piso3() { GenerarPiso(2); }

    [MenuItem("FICCT/2d - Piso 4")]
    static void Piso4() { GenerarPiso(3); }

    // Un piso completo. "nivel" es 0 para la planta baja, 1 para el piso 2, etc.
    static void GenerarPiso(int nivel)
    {
        CargarMateriales();
        Transform g = CrearGrupo("Piso_" + (nivel + 1));
        float y0 = nivel * AlturaPiso;   // altura del suelo de este piso

        Losa(g, nivel, y0);
        FachadaLarga(g, "S", 0f, y0, nivel);
        FachadaLarga(g, "N", ProfundidadEdificio, y0, nivel);
        Cabecera(g, 0f, y0, nivel, true);
        Cabecera(g, LargoEdificio, y0, nivel, false);
        Portico(g, nivel, y0);
        Interiores(g, y0, nivel);
        Escalera(g, nivel);
        EscaleraEste(g, nivel);
        Marcadores(g, nivel, y0);

        Debug.Log("Piso " + (nivel + 1) + " listo.");
    }

    // El suelo del piso. En la planta baja basta una baldosa sobre el terreno.
    // En los pisos de arriba es una losa con un hueco: el de la escalera.
    static void Losa(Transform g, int nivel, float y0)
    {
        if (nivel == 0)
        {
            Bloque("Baldosa", 0f, -0.1f, 0f, LargoEdificio, 0.02f, ProfundidadEdificio, Baldosa, g);
            return;
        }

        float yb = y0 - Grosor;
        // El hueco de la escalera es el rectángulo X de 12 a 20, Z de 10 a 16.
        // Se tapa todo lo demás con tres losas.
        Bloque("Losa_A", 0f, yb, 0f, EscaleraX0, y0, ProfundidadEdificio, Baldosa, g);
        Bloque("Losa_B", EscaleraX0, yb, 0f, LargoEdificio, y0, PasilloNorte, Baldosa, g);
        Bloque("Losa_C", EscaleraX1, yb, PasilloNorte, LargoEdificio, y0, ProfundidadEdificio, Baldosa, g);
    }

    // Las dos paredes largas (sur en Z = 0, norte en Z = 16).
    // Cada bahía se divide en módulos de unos 3.5 m: pilar, ventana, pilar.
    static void FachadaLarga(Transform g, string lado, float z, float y0, int nivel)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        string[] tipos = lado == "S" ? BahiasSur : BahiasNorte;
        float pilar = 0.5f;

        // Los pilares sobresalen 35 cm hacia afuera, como en las fotos.
        float zMin = lado == "S" ? z - 0.35f : z - Grosor / 2f;
        float zMax = lado == "S" ? z + Grosor / 2f : z + 0.35f;

        for (int i = 0; i < tipos.Length; i++)
        {
            float xa = LimitesBahias[i];
            float xb = LimitesBahias[i + 1];
            string n = "Fachada_" + lado + i;

            if (EsPortico(nivel, i))
            {
                continue;   // el pórtico es abierto: no tiene fachada a los lados
            }

            int modulos = Mathf.Max(1, Mathf.RoundToInt((xb - xa) / 3.5f));
            float ancho = (xb - xa) / modulos;
            for (int j = 0; j < modulos; j++)
            {
                float x0 = xa + j * ancho;
                float x1 = x0 + ancho;
                string nm = n + "_m" + j;

                // Los pilares de las esquinas del edificio son más anchos y van en rosado.
                bool esquinaIzq = (i == 0 && j == 0);
                bool esquinaDer = (i == tipos.Length - 1 && j == modulos - 1);
                float anchoIzq = esquinaIzq ? 1.2f : pilar;
                float anchoDer = esquinaDer ? 1.2f : pilar;

                Bloque(nm + "_pilarIzq", x0, yBase, zMin, x0 + anchoIzq, yTope, zMax, esquinaIzq ? Rosado : Blanco, g);
                Bloque(nm + "_pilarDer", x1 - anchoDer, yBase, zMin, x1, yTope, zMax, esquinaDer ? Rosado : Blanco, g);
                // Planta baja, lado sur: es una arcada. Solo hay columnas, sin pared entre ellas.
                // También en el lado norte, en el tramo libre junto al camino (X de 48 a 56).
                bool arcada = nivel == 0 && (lado == "S" || (x0 >= 48f && x1 <= 56f));
                if (!arcada)
                {
                    VentanaX(g, nm, x0 + anchoIzq, x1 - anchoDer, z, y0);
                }
            }
        }
    }

    // Las dos paredes cortas: el frente (X = 0) y el fondo (X = LargoEdificio).
    static void Cabecera(Transform g, float x, float y0, int nivel, bool esFrente)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        string n = esFrente ? "Frente" : "Fondo";

        // El frente de la planta baja y del piso 2 es el pórtico: se construye en Portico().
        if (esFrente && nivel <= 1)
        {
            return;
        }

        // El marco rosado a los costados.
        ParedZ(g, n + "_marcoS", x, 0f, 1.2f, yBase, yTope, Rosado);
        ParedZ(g, n + "_marcoN", x, ProfundidadEdificio - 1.2f, ProfundidadEdificio, yBase, yTope, Rosado);

        if (esFrente)
        {
            // Dos ventanas anchas y, entre las columnas del pórtico (Z de 5.4 a 10.6),
            // una franja de pared blanca con una ventana pequeña.
            VentanaZ(g, n + "_ventanaS", x, 1.2f, 5.4f, y0);
            VentanaZ(g, n + "_ventanaN", x, 10.6f, 14.8f, y0);
            ParedZ(g, n + "_centroS", x, 5.4f, 6.6f, yBase, yTope, Blanco);
            ParedZ(g, n + "_centroN", x, 9.4f, 10.6f, yBase, yTope, Blanco);
            VentanaZ(g, n + "_ventanaCentro", x, 6.6f, 9.4f, y0);
        }
        else
        {
            if (nivel == 0)
            {
                // SALIDA DE EMERGENCIA: puerta al final del pasillo sur (Z de 1.2 a 2.8).
                ParedZ(g, n + "_dintelPuerta", x, 1.2f, 2.8f, y0 + AltoPuerta, yTope, Blanco);
                ParedZ(g, n + "_costado", x, 2.8f, 4f, yBase, yTope, Blanco);
                VentanaZ(g, n + "_ventanaA", x, 4f, 9f, y0);
                ParedZ(g, n + "_centro", x, 9f, 9.6f, yBase, yTope, Blanco);
                VentanaZ(g, n + "_ventanaN", x, 9.6f, 14.8f, y0);
            }
            else
            {
                VentanaZ(g, n + "_ventanaS", x, 1.2f, 6.4f, y0);
                VentanaZ(g, n + "_ventanaN", x, 9.6f, 14.8f, y0);
                // Puerta a la escalera de emergencia este (Z de 6.4 a 8.0); el resto del tramo central queda cerrado.
                ParedZ(g, n + "_dintelPuerta", x, 6.4f, 8.0f, y0 + AltoPuerta, yTope, Blanco);
                ParedZ(g, n + "_centro", x, 8.0f, 9.6f, yBase, yTope, Blanco);
            }
        }
    }

    // Paredes interiores: las que separan las salas y las del pasillo con sus puertas.
    static void Interiores(Transform g, float y0, int nivel)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        int bahias = LimitesBahias.Length - 1;

        if (nivel == 0)
        {
            InterioresPlantaBaja(g, y0);
            return;
        }

        // Tabiques entre salas (perpendiculares al pasillo).
        for (int i = 1; i < bahias; i++)
        {
            if (nivel <= 1 && i == 1)
            {
                continue;   // en el pórtico no hay tabique entre las dos salas del frente
            }
            float x = LimitesBahias[i];

            // Planta baja: la biblioteca es una sola sala larga. Al sur solo se separa la caja
            // (X de 20 a 32) del resto; al norte no hay tabiques.
            bool sinTabiqueSur = nivel == 0 && i == 5;
            bool sinTabiqueNorte = nivel == 0 && (i == 4 || i == 5);
            if (!sinTabiqueSur)
            {
                ParedZ(g, "Tabique_S" + i, x, 0f, PasilloSur, yBase, yTope, Blanco);
            }
            if (!sinTabiqueNorte)
            {
                ParedZ(g, "Tabique_N" + i, x, PasilloNorte, ProfundidadEdificio, yBase, yTope, Blanco);
            }
        }

        // Las dos paredes del pasillo, con la puerta de cada sala.
        for (int i = 0; i < bahias; i++)
        {
            float xa = LimitesBahias[i];
            float xb = LimitesBahias[i + 1];
            if (EsPortico(nivel, i))
            {
                continue;   // en el pórtico no hay salas ni paredes de pasillo
            }

            ParedPasillo(g, "S", i, xa, xb, y0, nivel);
            ParedPasillo(g, "N", i, xa, xb, y0, nivel);
        }

        // Cuarto de limpieza: al final del pasillo, en su mitad norte (Z de 8 a 10).
        // Tiene su puerta hacia la parte angosta del pasillo, que llega hasta la salida de emergencia.
        ParedZ(g, "Limpieza_lado", CuartoLimpiezaX, 8f, PasilloNorte, yBase, yTope, Blanco);
        ParedXConPuerta(g, "Limpieza_puerta", CuartoLimpiezaX, LargoEdificio, 8f, CuartoLimpiezaX + 2f, y0, Blanco);

        Mobiliario(g, y0, nivel);

        if (nivel >= 2)
        {
            SalaEspera(g, y0, nivel);   // solo donde hay oficinas; abajo está el pórtico
        }
    }

    // ====== PLANTA BAJA ======
    // Lobby abierto con el ascensor como columna. Al sur, un pasillo caminable (Z de 0 a 3.6)
    // que llega a la salida de emergencia al fondo. Al norte, la caja (con 2 ventanillas hacia
    // el lobby) y la biblioteca, que va de punta a punta con puerta doble de vidrio.
    const float ZPasilloSurPB = 3.6f;
    const float XCaja0 = 20f;
    const float XCaja1 = 26f;
    const float ZCajaNorte = 8.2f;

    static void InterioresPlantaBaja(Transform g, float y0)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;

        NucleoSur(g, y0, true);

        // Pared norte del pasillo sur: puerta del personal de la caja, y puerta doble de la biblioteca.
        ParedXConPuerta(g, "Caja_puertaPersonal", XCaja0, XCaja1, ZPasilloSurPB, 23f, y0, Blanco);
        ParedX(g, "Biblioteca_paredS1", XCaja1, 36f, ZPasilloSurPB, yBase, yTope, Blanco);
        PuertaVidriera(g, "Biblioteca_puertaDoble", 36f, 43f, ZPasilloSurPB, y0, 2.4f);
        ParedZ(g, "Biblioteca_fondo", 43f, ZPasilloSurPB, ProfundidadEdificio, yBase, yTope, Blanco);
        FondoPlantaBaja(g, y0);
        SalaDocentes(g, y0);
        BancasPlantaBaja(g);

        // La caja: un cuarto de X 24 a 30 y Z de 3.6 a 10, con ventanillas hacia el lobby.
        ParedZ(g, "Caja_este", XCaja1, ZPasilloSurPB, ZCajaNorte, yBase, yTope, Blanco);
        ParedX(g, "Caja_norte", XCaja0, XCaja1, ZCajaNorte, yBase, yTope, Blanco);
        VentanillasCajaZ(g, XCaja0, ZPasilloSurPB, ZCajaNorte, y0);

        // El cuarto junto a la caja (X de 20 a 30, Z de 10 a 16), con su puerta hacia el lobby.
        ParedZ(g, "Cuarto_oeste1", XCaja0, ZCajaNorte, 8.4f, yBase, yTope, Blanco);
        ParedZ(g, "Cuarto_oeste2", XCaja0, 9.9f, ProfundidadEdificio, yBase, yTope, Blanco);
        ParedZ(g, "Cuarto_oesteDintel", XCaja0, 8.4f, 9.9f, y0 + AltoPuerta, yTope, Blanco);
        ParedZ(g, "Cuarto_este", XCaja1, ZCajaNorte, ProfundidadEdificio, yBase, yTope, Blanco);
    }

    // El fondo de la planta baja (X de 43 a 62): la tienda, un cuarto sobre ella,
    // un camino N-S y tres cuartos contra la pared del fondo.
    static void FondoPlantaBaja(Transform g, float y0)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        const float z0 = ZPasilloSurPB;   // 3.6
        const float zTienda = 9.8f;       // pared norte de la tienda
        const float xTienda = 54.4f;      // pared este de la tienda y del cuarto de arriba
        const float xCuartos = 57f;       // pared oeste de los tres cuartos del fondo
        float zN = ProfundidadEdificio;

        // Pared sur (la del pasillo sur): tienda con su puerta, después el camino abierto, después los cuartos.
        ParedXConPuerta(g, "Tienda_paredS", 43f, xTienda, z0, 53.2f, y0, Blanco);
        ParedX(g, "Cuartos_paredS", xCuartos, LargoEdificio, z0, yBase, yTope, Blanco);

        // Tienda: pared norte y pared este.
        ParedX(g, "Tienda_norte", 43f, xTienda, zTienda, yBase, yTope, Blanco);
        ParedZ(g, "Tienda_este", xTienda, z0, zTienda, yBase, yTope, Blanco);

        // Minipasillo (X de 52 a 54.4) y vitrina que lo separa del cuarto de productos.
        // La vitrina es un mostrador de vidrio con un paso libre al fondo para el vendedor.
        Bloque("Vitrina_base", 51.9f, y0, z0 + 0.1f, 52.1f, y0 + 1.0f, 8.6f, Madera, g);
        Bloque("Vitrina_vidrio", 51.95f, y0 + 1.0f, z0 + 0.1f, 52.05f, y0 + 1.6f, 8.6f, Vidrio, g);

        // Cuarto de productos: refri y estantes.
        Bloque("Tienda_refri", 43.2f, y0, 7.6f, 44.2f, y0 + 1.9f, 8.8f, Metal, g);
        Bloque("Tienda_estanteNorte", 45f, y0, zTienda - 0.6f, 51f, y0 + 1.8f, zTienda - 0.2f, Madera, g);
        Bloque("Tienda_estanteCentral", 46.5f, y0, 5.8f, 49.5f, y0 + 1.5f, 6.4f, Madera, g);

        // Cuarto sobre la tienda (la mitad de su tamaño): X de 43 a 54.4, Z de 9.8 a 16, con puerta hacia el camino.
        // Solo se cierra la parte oeste (X de 43 a 48); la puerta queda en la esquina norte.
        // Al este (X de 48 a 54.4) el espacio es libre, sin paredes.
        const float xCuarto = 48f;
        ParedZ(g, "CuartoTienda_este1", xCuarto, zTienda, 14.2f, yBase, yTope, Blanco);
        ParedZ(g, "CuartoTienda_esteDintel", xCuarto, 14.2f, 15.6f, y0 + AltoPuerta, yTope, Blanco);
        ParedZ(g, "CuartoTienda_este2", xCuarto, 15.6f, zN, yBase, yTope, Blanco);

        // Los tres cuartos del fondo: tabiques y pared oeste con una puerta cada uno.
        ParedX(g, "Cuartos_tabique1", xCuartos, LargoEdificio, 9.6f, yBase, yTope, Blanco);
        ParedX(g, "Cuartos_tabique2", xCuartos, LargoEdificio, 12.6f, yBase, yTope, Blanco);
        float[] zc = { 6.6f, 11.1f, 14.3f };
        float[] za = { z0, 9.6f, 12.6f };
        float[] zb = { 9.6f, 12.6f, zN };
        for (int k = 0; k < 3; k++)
        {
            float p0 = zc[k] - 0.6f;
            float p1 = zc[k] + 0.6f;
            ParedZ(g, "Cuarto" + k + "_oeste1", xCuartos, za[k], p0, yBase, yTope, Blanco);
            ParedZ(g, "Cuarto" + k + "_oeste2", xCuartos, p1, zb[k], yBase, yTope, Blanco);
            ParedZ(g, "Cuarto" + k + "_dintel", xCuartos, p0, p1, y0 + AltoPuerta, yTope, Blanco);
        }
    }

    // La caja con ventanillas sobre una pared que corre a lo largo de Z (en X = x).
    static void VentanillasCajaZ(Transform g, float x, float za, float zb, float y0)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        float ancho = 1.2f;
        float[] centros = { za + 1.4f, za + 3.3f };

        float cursor = za;
        for (int k = 0; k < centros.Length; k++)
        {
            float p0 = centros[k] - ancho / 2f;
            float p1 = centros[k] + ancho / 2f;
            ParedZ(g, "Ventanilla_pared" + k, x, cursor, p0, yBase, yTope, Blanco);
            ParedZ(g, "Ventanilla_antepecho" + k, x, p0, p1, yBase, y0 + 1.0f, Blanco);
            ParedZ(g, "Ventanilla_dintel" + k, x, p0, p1, y0 + 2.2f, yTope, Blanco);
            // El mostrador sobresale hacia el lobby (hacia -X).
            Bloque("Ventanilla_mostrador" + k, x - 0.45f, y0 + 1.0f, p0 - 0.1f, x - 0.1f, y0 + 1.05f, p1 + 0.1f, Madera, g);
            cursor = p1;
        }
        ParedZ(g, "Ventanilla_paredFinal", x, cursor, zb, yBase, yTope, Blanco);
    }

    // Qué hay en cada bahía de cada piso. Las bahías de "Aula" cambian según el piso:
    // en la planta baja son la caja y la biblioteca, y en el piso 4 son salas de cómputo.
    static string Tipo(int nivel, string lado, int i)
    {
        string tipo = lado == "S" ? BahiasSur[i] : BahiasNorte[i];
        if (tipo != "Aula")
        {
            return tipo;
        }
        if (nivel == 0)
        {
            if (lado == "S" && i == 3)
            {
                return "Caja";   // junto al ascensor
            }
            return "Biblioteca";
        }
        if (nivel == NumPisos - 1)
        {
            return "SalaComputo";
        }
        return "Aula";
    }

    // La pared del pasillo de una bahía: según lo que haya detrás, es puerta, vidriera,
    // ventanillas, pared sola o nada.
    static void ParedPasillo(Transform g, string lado, int i, float xa, float xb, float y0, int nivel)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        float z = lado == "S" ? PasilloSur : PasilloNorte;
        string tipo = Tipo(nivel, lado, i);
        string nombre = "Pasillo" + lado + "_" + i;

        if (tipo == "Núcleo")
        {
            NucleoSur(g, y0, false);
        }
        else if (tipo == "Escaleras")
        {
            // La escalera queda abierta al pasillo en toda su anchura: no hay pared.
        }
        else if (tipo == "Administración")
        {
            PuertaVidriera(g, nombre, xa, xb, z, y0, 2.0f);
        }
        else if (tipo == "Caja")
        {
            VentanillasCaja(g, xa, xb, z, y0);
        }
        else if (tipo == "Biblioteca")
        {
            // La biblioteca tiene una sola puerta por lado: al norte cerca de la escalera
            // y al sur en la primera bahía después de la caja. El resto es pared.
            bool conPuerta = (lado == "N" && i == 3) || (lado == "S" && i == 4);
            if (conPuerta)
            {
                ParedXConPuerta(g, nombre, xa, xb, z, xa + 1.2f, y0, Blanco);
            }
            else
            {
                ParedX(g, nombre, xa, xb, z, yBase, yTope, Blanco);
            }
        }
        else
        {
            ParedXConPuerta(g, nombre, xa, xb, z, XPuerta(tipo, xa, xb), y0, Blanco);
        }
    }

    // Dónde queda la puerta de una sala (la X de su centro).
    // Las aulas tienen la puerta en un extremo, a 1.2 m del tabique, como en las fotos.
    static float XPuerta(string tipo, float xa, float xb)
    {
        if (tipo == "Aula" || tipo == "SalaComputo")
        {
            return xa + 1.2f;
        }
        if (tipo.StartsWith("Baño"))
        {
            return LargoEdificio - 5f;   // antes del cuarto de limpieza
        }
        return (xa + xb) / 2f;
    }

    // La oficina de administración: puerta doble de vidrio con marco de aluminio,
    // y vidrio a los lados. Queda abierta para poder pasar.
    static void PuertaVidriera(Transform g, string nombre, float xa, float xb, float z, float y0, float anchoPuerta)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        float xc = (xa + xb) / 2f;
        float p0 = xc - anchoPuerta / 2f;
        float p1 = xc + anchoPuerta / 2f;
        float borde = 0.3f;     // pared sólida en cada extremo

        ParedX(g, nombre + "_postIzq", xa, xa + borde, z, yBase, yTope, Blanco);
        ParedX(g, nombre + "_postDer", xb - borde, xb, z, yBase, yTope, Blanco);
        ParedX(g, nombre + "_dintel", xa + borde, xb - borde, z, y0 + AltoPuerta, yTope, Blanco);

        // El vidrio es delgado (6 cm) y llega hasta el dintel.
        Bloque(nombre + "_vidrioIzq", xa + borde, y0, z - 0.03f, p0, y0 + AltoPuerta, z + 0.03f, Vidrio, g);
        Bloque(nombre + "_vidrioDer", p1, y0, z - 0.03f, xb - borde, y0 + AltoPuerta, z + 0.03f, Vidrio, g);

        // Marcos de aluminio a los lados de la puerta.
        Bloque(nombre + "_marcoIzq", p0 - 0.04f, y0, z - 0.05f, p0 + 0.04f, y0 + AltoPuerta, z + 0.05f, Metal, g);
        Bloque(nombre + "_marcoDer", p1 - 0.04f, y0, z - 0.05f, p1 + 0.04f, y0 + AltoPuerta, z + 0.05f, Metal, g);
    }

    // La sala de espera: un tramo del pasillo (X de 6 a 12) con una alfombra naranja y dos bancas.
    // Queda abierta al paso, porque es el camino hacia las escaleras.
    static void SalaEspera(Transform g, float y0, int nivel)
    {
        float suelo = nivel == 0 ? 0.02f : y0;   // la baldosa de la planta baja sobresale 2 cm

        Bloque("SalaEspera_alfombra", 6f, suelo, PasilloSur + Grosor / 2f, 12f, suelo + 0.02f, PasilloNorte - Grosor / 2f, Naranja, g);

        // Dos bancas contra la pared norte, a cada lado de la puerta de la oficina (que está en X = 9).
        Banca(g, "Banca1", 6.4f, 8.0f, suelo);
        Banca(g, "Banca2", 10.0f, 11.6f, suelo);
    }

    // Una banca contra la pared norte del pasillo (cuya cara mira a Z = 9.9).
    static void Banca(Transform g, string nombre, float xa, float xb, float suelo)
    {
        float zPared = PasilloNorte - Grosor / 2f;
        Bloque(nombre + "_pata1", xa + 0.1f, suelo, zPared - 0.45f, xa + 0.25f, suelo + 0.4f, zPared - 0.05f, GrisOscuro, g);
        Bloque(nombre + "_pata2", xb - 0.25f, suelo, zPared - 0.45f, xb - 0.1f, suelo + 0.4f, zPared - 0.05f, GrisOscuro, g);
        Bloque(nombre + "_asiento", xa, suelo + 0.4f, zPared - 0.5f, xb, suelo + 0.48f, zPared, Beige, g);
        Bloque(nombre + "_respaldo", xa, suelo + 0.48f, zPared - 0.1f, xb, suelo + 0.9f, zPared, Beige, g);
    }

    // ============ PLANTA BAJA: SALA DE DOCENTES Y BANCAS ============
    // La sala de docentes es un cuarto NUEVO, al oeste de la escalera (X de 6 a 12, Z de 10 a 16), bajo la terraza.
    // Tiene paredes propias, una puerta hacia el patio (en X = 7), una ventana al norte y está amueblada.
    const float ZDocentesSur = 8.6f;   // la pared de la puerta: el cuarto sobresale 2 m hacia el patio, lejos del inicio de la escalera

    static void SalaDocentes(Transform g, float y0)
    {
        float s = 0.02f;   // la baldosa de la planta baja sobresale 2 cm
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;

        // Paredes: oeste, este (junto a la escalera), norte con ventana y sur con puerta.
        ParedZ(g, "Docentes_paredO", 6f, ZDocentesSur, ProfundidadEdificio, yBase, yTope, Blanco);
        ParedZConPuerta(g, "Docentes_paredE", 12f, ZDocentesSur, ProfundidadEdificio, ZDocentesSur + 0.15f, ZDocentesSur + 1.15f, y0, Blanco);
        VentanaX(g, "Docentes_ventanaN", 5.9f, 12.1f, ProfundidadEdificio, y0);
        ParedX(g, "Docentes_paredS", 5.9f, 12.1f, ZDocentesSur, yBase, yTope, Blanco);

        // Mesa de reuniones con sus sillas.
        Bloque("Docentes_mesa", 8.2f, s + 0.72f, 12.0f, 11.0f, s + 0.77f, 13.6f, Madera, g);
        Bloque("Docentes_mesaPata1", 8.4f, s, 12.2f, 8.55f, s + 0.72f, 12.35f, Metal, g);
        Bloque("Docentes_mesaPata2", 10.65f, s, 12.2f, 10.8f, s + 0.72f, 12.35f, Metal, g);
        Bloque("Docentes_mesaPata3", 8.4f, s, 13.25f, 8.55f, s + 0.72f, 13.4f, Metal, g);
        Bloque("Docentes_mesaPata4", 10.65f, s, 13.25f, 10.8f, s + 0.72f, 13.4f, Metal, g);
        Silla(g, "Docentes_silla1", 9.0f, 11.55f, s, 1);
        Silla(g, "Docentes_silla2", 10.2f, 11.55f, s, 1);
        Silla(g, "Docentes_silla3", 9.0f, 14.05f, s, 0);
        Silla(g, "Docentes_silla4", 10.2f, 14.05f, s, 0);
        Silla(g, "Docentes_silla5", 7.7f, 12.8f, s, 3);

        // Dos escritorios contra la pared oeste, con su silla.
        for (int i = 0; i < 2; i++)
        {
            float z0 = 12.3f + i * 1.9f;
            Bloque("Docentes_escritorio" + i, 6.1f, s + 0.72f, z0, 6.75f, s + 0.77f, z0 + 1.5f, Madera, g);
            Bloque("Docentes_escritorioCajon" + i, 6.15f, s, z0 + 0.05f, 6.7f, s + 0.72f, z0 + 0.5f, Beige, g);
            Bloque("Docentes_escritorioPata" + i, 6.15f, s, z0 + 1.35f, 6.7f, s + 0.72f, z0 + 1.45f, Metal, g);
            Silla(g, "Docentes_sillaEscritorio" + i, 7.25f, z0 + 0.75f, s, 3);
        }

        // Casilleros y un estante contra la pared este.
        Bloque("Docentes_casilleros", 11.35f, s, 10.4f, 11.9f, s + 2.0f, 11.8f, PanelGris, g);
        Bloque("Docentes_estante", 11.45f, s, 14.2f, 11.9f, s + 1.8f, 15.8f, Madera, g);

        // Una pizarra blanca en la pared norte.
        Bloque("Docentes_pizarra", 8.0f, s + 1.1f, 15.88f, 10.2f, s + 2.1f, 15.92f, Blanco, g);

        // Cartel sobre la puerta, hacia el patio.
        Bloque("Docentes_placa", 12.1f, 2.45f, ZDocentesSur + 0.0f, 12.22f, 2.95f, ZDocentesSur + 1.3f, GrisOscuro, g);
        GameObject t = new GameObject("Docentes_cartel");
        t.transform.SetParent(g);
        t.transform.position = new Vector3(12.24f, 2.7f, ZDocentesSur + 0.65f);
        t.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // la cara legible mira al este, hacia la escalera
        TMPro.TextMeshPro tm = t.AddComponent<TMPro.TextMeshPro>();
        tm.rectTransform.sizeDelta = new Vector2(1.2f, 0.45f);
        tm.text = "SALA DE DOCENTES";
        tm.enableAutoSizing = true;
        tm.fontSizeMin = 0.5f;
        tm.fontSizeMax = 3f;
        tm.fontStyle = TMPro.FontStyles.Bold;
        tm.alignment = TMPro.TextAlignmentOptions.Center;
        tm.color = Color.white;
    }

    // Una silla: asiento, respaldo y una pata central. "respaldo" indica de qué lado está: 0 = +Z, 1 = -Z, 2 = +X, 3 = -X.
    static void Silla(Transform g, string nombre, float cx, float cz, float suelo, int respaldo)
    {
        const float m = 0.22f;
        Bloque(nombre + "_pata", cx - 0.04f, suelo, cz - 0.04f, cx + 0.04f, suelo + 0.45f, cz + 0.04f, GrisOscuro, g);
        Bloque(nombre + "_asiento", cx - m, suelo + 0.45f, cz - m, cx + m, suelo + 0.5f, cz + m, Naranja, g);
        switch (respaldo)
        {
            case 0: Bloque(nombre + "_respaldo", cx - m, suelo + 0.5f, cz + m - 0.04f, cx + m, suelo + 0.95f, cz + m, Naranja, g); break;
            case 1: Bloque(nombre + "_respaldo", cx - m, suelo + 0.5f, cz - m, cx + m, suelo + 0.95f, cz - m + 0.04f, Naranja, g); break;
            case 2: Bloque(nombre + "_respaldo", cx + m - 0.04f, suelo + 0.5f, cz - m, cx + m, suelo + 0.95f, cz + m, Naranja, g); break;
            default: Bloque(nombre + "_respaldo", cx - m, suelo + 0.5f, cz - m, cx - m + 0.04f, suelo + 0.95f, cz + m, Naranja, g); break;
        }
    }

    // Bancas de la planta baja: en el patio cubierto del frente (a lo largo de Z, mirando al patio, como las de la terraza)
    // y dos en la plaza, bajo la arcada sur. Todas un 30 % más grandes que el prefab.
    const float EscalaBancas = 1.3f;

    static void BancasPlantaBaja(Transform g)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Banca_Tablones.prefab");
        if (prefab == null)
        {
            Debug.LogWarning("Falta el prefab de la banca. Ejecuta primero 'FICCT/Componente - Banca de tablones'.");
            return;
        }
        // x, z, giro (90 = a lo largo de Z; 0 = a lo largo de X)
        float[,] lugares =
        {
            { 3.2f, 2.7f, 90f }, { 3.2f, 13.3f, 90f }, { 10.4f, 2.7f, 90f },
            { 24f, -1.6f, 0f }, { 42f, -1.6f, 0f }
        };
        for (int i = 0; i < lugares.GetLength(0); i++)
        {
            PonerBanca(prefab, g, "Banca_PB" + (i + 1), new Vector3(lugares[i, 0], 0.02f, lugares[i, 1]), lugares[i, 2]);
        }
    }

    static void PonerBanca(GameObject prefab, Transform g, string nombre, Vector3 posicion, float giro)
    {
        GameObject banca = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
        banca.name = nombre;
        banca.transform.position = posicion;
        banca.transform.rotation = Quaternion.Euler(0f, giro, 0f);
        banca.transform.localScale = Vector3.one * EscalaBancas;
    }

    // ============ PÓRTICO: el frente de la planta baja y del piso 2 ============
    // En esos dos niveles, el frente (X de 0 a 12) no tiene salas. La planta baja es un patio
    // cubierto con columnas grandes, y el piso 2 es una terraza con baranda y bancas.
    static bool EsPortico(int nivel, int bahia)
    {
        return nivel <= 1 && bahia <= 1;
    }

    static void Portico(Transform g, int nivel, float y0)
    {
        if (nivel == 0)
        {
            // Cuatro columnas que atraviesan los dos niveles (hasta la losa del piso 3):
            // dos en las esquinas (rosadas) y dos en el centro, que enmarcan la entrada.
            float yAlto = AlturaPiso * 2f - Grosor;
            Bloque("Columna_esquinaS", -0.1f, 0f, 0f, 1.1f, yAlto, 1.2f, Rosado, g);
            Bloque("Columna_esquinaN", -0.1f, 0f, ProfundidadEdificio - 1.2f, 1.1f, yAlto, ProfundidadEdificio, Rosado, g);
            Bloque("Columna_centroS", -0.1f, 0f, 4.2f, 1.1f, yAlto, 5.4f, Concreto, g);
            Bloque("Columna_centroN", -0.1f, 0f, 10.6f, 1.1f, yAlto, 11.8f, Concreto, g);
        }
        else if (nivel == 1)
        {
            // Una viga de concreto bajo la losa del piso 3, a lo largo del frente.
            float yLosa = y0 + AlturaPared;
            Bloque("Viga_frontal", -0.1f, yLosa - 0.7f, 0f, 0.9f, yLosa, ProfundidadEdificio, Concreto, g);

            // Baranda alrededor de la terraza: al frente y a los dos lados.
            Baranda(g, "Baranda_frente", 0.1f, 1.2f, 0.1f, ProfundidadEdificio - 1.2f, y0);
            Baranda(g, "Baranda_sur", 1.1f, 0.1f, 12f, 0.1f, y0);
            Baranda(g, "Baranda_norte", 1.1f, ProfundidadEdificio - 0.1f, 12f, ProfundidadEdificio - 0.1f, y0);

            // Bancas (el prefab que ya hicimos) a lo largo de Z, mirando hacia el frente: tres junto al borde y dos más atrás.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Banca_Tablones.prefab");
            if (prefab == null)
            {
                Debug.LogWarning("Falta el prefab de la banca. Ejecuta primero 'FICCT/Componente - Banca de tablones'.");
                return;
            }
            float[,] lugares = { { 1.7f, 2.7f }, { 1.7f, 8f }, { 1.7f, 13.3f }, { 6.5f, 2.7f }, { 6.5f, 13.3f } };
            for (int i = 0; i < lugares.GetLength(0); i++)
            {
                PonerBanca(prefab, g, "Banca_P2_" + (i + 1), new Vector3(lugares[i, 0], y0, lugares[i, 1]), 90f);
            }
        }
    }

    // Baranda de 1 m: pasamanos de madera arriba, riel bajo y barrotes de metal.
    // Va de (xa, za) a (xb, zb), en línea recta a lo largo de X o de Z. "y0" es el piso donde se apoya.
    static void Baranda(Transform g, string nombre, float xa, float za, float xb, float zb, float y0)
    {
        GameObject contenedor = new GameObject(nombre);
        contenedor.transform.SetParent(g);
        Transform c = contenedor.transform;

        bool alZ = Mathf.Approximately(xa, xb);   // ¿va a lo largo de Z?
        float inicio = alZ ? Mathf.Min(za, zb) : Mathf.Min(xa, xb);
        float fin = alZ ? Mathf.Max(za, zb) : Mathf.Max(xa, xb);

        // Una pieza a lo largo de la baranda, de "desde" a "hasta", con "semi" de grosor a cada lado.
        void Pieza(string nom, float desde, float hasta, float ya, float yb, float semi, Material mat)
        {
            if (alZ)
            {
                Bloque(nom, xa - semi, ya, desde, xa + semi, yb, hasta, mat, c);
            }
            else
            {
                Bloque(nom, desde, ya, za - semi, hasta, yb, za + semi, mat, c);
            }
        }

        Pieza("Pasamanos", inicio, fin, y0 + 1.0f, y0 + 1.07f, 0.05f, Madera);
        Pieza("Riel_bajo", inicio, fin, y0 + 0.1f, y0 + 0.14f, 0.02f, Metal);
        for (float p = inicio + 0.1f; p < fin; p += 0.25f)
        {
            Pieza("Barrote", p, p + 0.025f, y0, y0 + 1.0f, 0.0125f, Metal);
        }

        // Igual que la banca: un solo collider para toda la baranda.
        foreach (Collider col in contenedor.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(col);
        }
        BoxCollider caja = contenedor.AddComponent<BoxCollider>();
        float medio = (inicio + fin) / 2f;
        caja.center = alZ ? new Vector3(xa, y0 + 0.55f, medio) : new Vector3(medio, y0 + 0.55f, za);
        caja.size = alZ ? new Vector3(0.1f, 1.1f, fin - inicio) : new Vector3(fin - inicio, 1.1f, 0.1f);
    }

    // El núcleo sur, frente a la escalera: un ascensor compacto (2.8 x 2.8 m) con una oficina
    // de administración a cada lado y un cuarto de máquinas detrás. Así se aprovecha el espacio.
    const float ZOficinasNucleo = 4.2f;   // hasta dónde llegan las oficinas junto al ascensor

    // Con soloColumna (planta baja) no se construyen las oficinas: queda solo la columna del ascensor.
    static void NucleoSur(Transform g, float y0, bool soloColumna)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        const float xe0 = 15f;       // el ascensor ocupa de X = 15 a 17.8
        const float xe1 = 17.8f;
        const float zFondo = 3.2f;   // y de Z = 3.2 a 6

        // La columna del ascensor es un cuadrado (X 15 a 17.8, Z 3.2 a 6): solo tiene paredes
        // en sus lados. Detrás de ella queda espacio libre, y un tabique central (X = 16.4)
        // separa las dos oficinas, así que cada una tiene forma de L alrededor de la columna.
        ParedZ(g, "Nucleo_ladoO", xe0, zFondo, PasilloSur, yBase, yTope, Blanco);
        ParedZ(g, "Nucleo_ladoE", xe1, zFondo, PasilloSur, yBase, yTope, Blanco);
        ParedX(g, "Nucleo_fondoAscensor", xe0, xe1, zFondo, yBase, yTope, Blanco);
        if (!soloColumna)
        {
            ParedZ(g, "Nucleo_divisor", (xe0 + xe1) / 2f, 0f, zFondo, yBase, yTope, Blanco);
            PuertaVidriera(g, "Nucleo_oficinaO", EscaleraX0, xe0, ZOficinasNucleo, y0, 1.4f);
            PuertaVidriera(g, "Nucleo_oficinaE", xe1, EscaleraX1, ZOficinasNucleo, y0, 1.4f);
        }

        // La cara del ascensor que mira al pasillo.
        ParedX(g, "Ascensor_frente", xe0, xe1, PasilloSur, yBase, yTope, GrisOscuro);

        float zCara = PasilloSur + Grosor / 2f;   // la cara de la pared que mira al pasillo
        Bloque("Ascensor_puerta1", xe0 + 0.3f, y0, zCara, xe0 + 1.3f, y0 + AltoPuerta, zCara + 0.05f, Beige, g);
        Bloque("Ascensor_puerta2", xe1 - 1.3f, y0, zCara, xe1 - 0.3f, y0 + AltoPuerta, zCara + 0.05f, Beige, g);
    }

    // La caja (cobros, matrícula, boletas): una pared con dos ventanillas. Cada ventanilla es una
    // abertura de 1.6 m, con repisa de mostrador hacia el pasillo. No se puede pasar por ellas.
    static void VentanillasCaja(Transform g, float xa, float xb, float z, float y0)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        float ancho = 1.6f;
        float[] centros = { xa + 4f, xa + 8f };

        float cursor = xa;
        for (int k = 0; k < centros.Length; k++)
        {
            float p0 = centros[k] - ancho / 2f;
            float p1 = centros[k] + ancho / 2f;
            ParedX(g, "Caja_pared" + k, cursor, p0, z, yBase, yTope, Blanco);
            ParedX(g, "Caja_antepecho" + k, p0, p1, z, yBase, y0 + 1.0f, Blanco);
            ParedX(g, "Caja_dintel" + k, p0, p1, z, y0 + 2.2f, yTope, Blanco);
            // El mostrador: una repisa que sobresale hacia el pasillo.
            Bloque("Caja_mostrador" + k, p0 - 0.1f, y0 + 1.0f, z + Grosor / 2f, p1 + 0.1f, y0 + 1.05f, z + 0.4f, Madera, g);
            cursor = p1;
        }
        ParedX(g, "Caja_paredFinal", cursor, xb, z, yBase, yTope, Blanco);
    }

    // La escalera: dos tramos anchos de 10 peldaños de granito, con un descanso al norte.
    // El primer tramo (oeste) sube alejándose del pasillo; el segundo (este) vuelve hacia el pasillo
    // y llega al piso de arriba, de frente a los ascensores.
    static void Escalera(Transform g, int nivel)
    {
        float y0 = nivel * AlturaPiso;
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;

        const float xA0 = 12.1f;   // tramo 1 (oeste): de X = 12.1 a 15.9
        const float xA1 = 15.9f;
        const float xB0 = 16.1f;   // tramo 2 (este): de X = 16.1 a 19.9
        const float xB1 = 19.9f;
        const float zPie = 10f;    // el borde del pasillo: de aquí arranca la escalera
        const float huella = 0.3f;        // lo que mide un peldaño hacia adelante
        const int peldanos = 10;
        const float grosorTramo = 0.5f;   // cada peldaño es un bloque de 0.5 m: juntos forman una losa inclinada
        float alzada = (AlturaPiso / 2f) / peldanos;       // 0.16 m: lo que sube cada peldaño
        float zDescanso = zPie + peldanos * huella;        // 13

        // Pared baja que separa los dos tramos.
        ParedZ(g, "Escalera_divisor", 16f, zPie, zDescanso, yBase, yTope, Blanco);

        if (nivel < NumPisos - 1)
        {
            // Tramo 1: sube de y0 a y0 + 1.6, alejándose del pasillo (hacia +Z).
            for (int i = 1; i <= peldanos; i++)
            {
                float za = zPie + (i - 1) * huella;
                float cima = y0 + i * alzada;
                Bloque("Peldano_A" + i, xA0, cima - grosorTramo, za, xA1, cima, za + huella, Granito, g);
            }

            // Descanso: una losa delgada que cubre los dos tramos, para dejar altura libre debajo.
            Bloque("Descanso", xA0, y0 + 1.3f, zDescanso, xB1, y0 + 1.6f, 15.9f, Granito, g);

            // Tramo 2: sube de y0 + 1.6 a y0 + 3.2 (el piso de arriba), acercándose al pasillo (hacia -Z).
            for (int i = 1; i <= peldanos; i++)
            {
                float zb = zDescanso - i * huella;
                float cima = y0 + 1.6f + i * alzada;
                Bloque("Peldano_B" + i, xB0, cima - grosorTramo, zb, xB1, cima, zb + huella, Granito, g);
            }
        }
        else
        {
            // Último piso: no hay más arriba. Se cierra con una baranda el hueco del tramo 1.
            Baranda(g, "Escalera_baranda", xA0, zPie + 0.1f, xA1, zPie + 0.1f, y0);
        }

        if (nivel == 0)
        {
            // En la planta baja se rellena lo que queda debajo del descanso y se cierra el hueco
            // bajo el tramo 2, para que nadie se meta debajo de la escalera.
            Bloque("Base_descanso", xA0, yBase, zDescanso, xB1, y0 + 1.3f, 15.9f, Concreto, g);
            ParedX(g, "Escalera_cierre", xB0, xB1, zPie + 0.1f, y0, y0 + 2.6f, Blanco);
        }
    }


    // ================= ESCALERA DE EMERGENCIA EXTERIOR (este) =================
    // Una segunda escalera, pegada a la pared del fondo (X = 62), a la que se sale por una puerta
    // al final del pasillo de cada piso. Así los pisos de arriba tienen dos rutas de evacuación reales.
    // Es una escalera de dos tramos con descanso, repetida en cada piso (como la central, pero al aire libre).
    public const float EscEsteX0 = 62.1f;     // columna del tramo que sube (oeste)
    public const float EscEsteX1 = 63.9f;
    public const float EscEsteX2 = 64.1f;     // columna del tramo que llega al piso de arriba (este)
    public const float EscEsteX3 = 65.9f;
    public const float EscEsteZPlataforma0 = 6.3f;   // la plataforma frente a la puerta: Z de 6.3 a 8.7
    public const float EscEsteZPie = 8.7f;           // de aquí arrancan los dos tramos (hacia +Z)

    static void EscaleraEste(Transform g, int nivel)
    {
        float y0 = nivel * AlturaPiso;
        const int peldanos = 10;
        const float huella = 0.3f;
        const float grosorTramo = 0.5f;
        float alzada = (AlturaPiso / 2f) / peldanos;
        float zDescanso = EscEsteZPie + peldanos * huella;   // 11.7
        float zFin = zDescanso + 1.8f;                       // 13.5

        // Plataforma frente a la puerta de este piso (la planta baja ya está a ras de suelo).
        if (nivel >= 1)
        {
            Bloque("Este_plataforma", LargoEdificio - 0.1f, y0 - Grosor, EscEsteZPlataforma0, EscEsteX3 + 0.1f, y0, EscEsteZPie, Concreto, g);
            Baranda(g, "Este_barandaE", EscEsteX3 + 0.1f, EscEsteZPlataforma0, EscEsteX3 + 0.1f, EscEsteZPie, y0);
            Baranda(g, "Este_barandaS", LargoEdificio, EscEsteZPlataforma0, EscEsteX3 + 0.1f, EscEsteZPlataforma0, y0);
            if (nivel == NumPisos - 1)
            {
                // Último piso: no hay tramo que suba, se cierra el borde norte de la columna oeste.
                Baranda(g, "Este_barandaN", LargoEdificio, EscEsteZPie, EscEsteX1, EscEsteZPie, y0);
            }
        }
        if (nivel >= NumPisos - 1)
        {
            return;
        }

        // Tramo 1: sube de y0 a y0 + 1.6 alejándose de la plataforma (hacia +Z).
        for (int i = 1; i <= peldanos; i++)
        {
            float za = EscEsteZPie + (i - 1) * huella;
            float cima = y0 + i * alzada;
            Bloque("Este_peldanoA" + i, EscEsteX0, cima - grosorTramo, za, EscEsteX1, cima, za + huella, Granito, g);
            // Muro lateral escalonado, para no caer por el borde.
            Bloque("Este_lateralA" + i, EscEsteX1 - 0.1f, cima, za, EscEsteX1, cima + 0.9f, za + huella, Metal, g);
        }

        // Descanso: gira 180 grados.
        Bloque("Este_descanso", EscEsteX0, y0 + 1.3f, zDescanso, EscEsteX3, y0 + 1.6f, zFin, Concreto, g);
        Baranda(g, "Este_descansoN", EscEsteX0, zFin, EscEsteX3, zFin, y0 + 1.6f);
        Baranda(g, "Este_descansoE", EscEsteX3, zDescanso, EscEsteX3, zFin, y0 + 1.6f);

        // Tramo 2: sube de y0 + 1.6 a y0 + 3.2 (el piso de arriba), acercándose a la plataforma (hacia -Z).
        for (int i = 1; i <= peldanos; i++)
        {
            float zb = zDescanso - i * huella;
            float cima = y0 + 1.6f + i * alzada;
            Bloque("Este_peldanoB" + i, EscEsteX2, cima - grosorTramo, zb, EscEsteX3, cima, zb + huella, Granito, g);
            Bloque("Este_lateralB" + i, EscEsteX3, cima, zb, EscEsteX3 + 0.1f, cima + 0.9f, zb + huella, Metal, g);
        }
        // Muro entre los dos tramos, para no caer por el hueco de 20 cm.
        Bloque("Este_divisor", EscEsteX1, y0, EscEsteZPie, EscEsteX2, y0 + 1.7f, zDescanso, Metal, g);
    }
    // Puntos vacíos con el nombre de cada sala y cada tramo del pasillo.
    // No se ven en el juego. Los usaremos para colocar personas y misiones.
    static void Marcadores(Transform g, int nivel, float y0)
    {
        int bahias = LimitesBahias.Length - 1;
        string prefijo = "P" + (nivel + 1) + "_";

        if (nivel == 0)
        {
            float s = y0 + 0.05f;
            CrearMarcador(g, prefijo + "Lobby_1", new Vector3(18.9f, s, 8f));
            CrearMarcador(g, prefijo + "Lobby_2", new Vector3(14f, s, 6f));
            CrearMarcador(g, prefijo + "Caja", new Vector3(23f, s, 5.9f));
            CrearMarcador(g, prefijo + "Tienda", new Vector3(47f, s, 6.5f));
            CrearMarcador(g, prefijo + "CuartoTienda", new Vector3(45.5f, s, 13f));
            CrearMarcador(g, prefijo + "CuartoFondo_1", new Vector3(59.5f, s, 6.6f));
            CrearMarcador(g, prefijo + "CuartoFondo_2", new Vector3(59.5f, s, 11.1f));
            CrearMarcador(g, prefijo + "CuartoFondo_3", new Vector3(59.5f, s, 14.3f));
            CrearMarcador(g, prefijo + "Cuarto", new Vector3(23f, s, 12f));
            CrearMarcador(g, prefijo + "Docentes", new Vector3(9.3f, s, 10.9f));
            CrearMarcador(g, prefijo + "Biblioteca_1", new Vector3(31f, s, 13f));
            CrearMarcador(g, prefijo + "Biblioteca_2", new Vector3(36f, s, 9f));
            CrearMarcador(g, prefijo + "Biblioteca_3", new Vector3(38f, s, 13f));
            CrearMarcador(g, prefijo + "CaminoFondo", new Vector3(55.7f, s, 9f));
            CrearMarcador(g, prefijo + "Pasillo_1", new Vector3(28f, s, 1.8f));
            CrearMarcador(g, prefijo + "Pasillo_2", new Vector3(40.5f, s, 1.8f));
            CrearMarcador(g, prefijo + "Pasillo_3", new Vector3(54f, s, 1.8f));
            CrearMarcador(g, prefijo + "Escalera", new Vector3(14f, s, 11f));
            CrearMarcador(g, "SalidaPrincipal", new Vector3(-1.5f, 0.05f, ProfundidadEdificio / 2f));
            CrearMarcador(g, "SalidaEmergencia", new Vector3(LargoEdificio + 1.5f, 0.05f, 2f));
            CrearMarcador(g, "PuntoEncuentro", new Vector3(-14f, 0.05f, ProfundidadEdificio / 2f));
            return;
        }

        for (int i = 0; i < bahias; i++)
        {
            float xc = (LimitesBahias[i] + LimitesBahias[i + 1]) / 2f;
            bool portico = EsPortico(nivel, i);

            if (!portico && BahiasSur[i] == "Núcleo")
            {
                // Las dos oficinas que flanquean el ascensor.
                CrearMarcador(g, prefijo + "Administración_O", new Vector3(13.5f, y0 + 0.05f, 3f));
                CrearMarcador(g, prefijo + "Administración_E", new Vector3(18.9f, y0 + 0.05f, 3f));
            }
            else if (!portico)
            {
                CrearMarcador(g, prefijo + NombreSala(nivel, "S", i) + "_S" + i, new Vector3(xc, y0 + 0.05f, 3f));
            }
            if (!portico && BahiasNorte[i] != "Escaleras")
            {
                CrearMarcador(g, prefijo + NombreSala(nivel, "N", i) + "_N" + i, new Vector3(xc, y0 + 0.05f, 13f));
            }
            // En la última bahía el pasillo termina antes, por el cuarto de limpieza.
            float xPasillo = i == bahias - 1 ? LargoEdificio - 5f : xc;
            CrearMarcador(g, prefijo + "Pasillo_" + i, new Vector3(xPasillo, y0 + 0.05f, ProfundidadEdificio / 2f));
        }

        if (nivel >= 2)
        {
            CrearMarcador(g, prefijo + "SalaEspera", new Vector3(9f, y0 + 0.05f, ProfundidadEdificio / 2f));
        }
        CrearMarcador(g, prefijo + "Limpieza", new Vector3(CuartoLimpiezaX + 2f, y0 + 0.05f, 9f));
        CrearMarcador(g, prefijo + "Escalera", new Vector3(14f, y0 + 0.05f, 11f));

        if (nivel == 0)
        {
            // Destinos para la evacuación: las dos salidas y el punto de encuentro en el patio.
            CrearMarcador(g, "SalidaPrincipal", new Vector3(-1.5f, 0.05f, ProfundidadEdificio / 2f));
            CrearMarcador(g, "SalidaEmergencia", new Vector3(LargoEdificio + 1.5f, 0.05f, 7f));
            CrearMarcador(g, "PuntoEncuentro", new Vector3(-14f, 0.05f, ProfundidadEdificio / 2f));
        }
    }

    // El nombre de una sala, según el piso (aula, sala de cómputo, biblioteca, caja...).
    static string NombreSala(int nivel, string lado, int i)
    {
        return Tipo(nivel, lado, i);
    }

    // ================= PARTE 3: TECHO =================
    [MenuItem("FICCT/3 - Techo")]
    static void Parte3_Techo()
    {
        CargarMateriales();
        Transform g = CrearGrupo("Techo");

        float yLosa = (NumPisos - 1) * AlturaPiso + AlturaPared;   // 12.6: arriba del último piso
        Bloque("Losa_techo", 0f, yLosa, 0f, LargoEdificio, yLosa + Grosor, ProfundidadEdificio, Concreto, g);

        // La cornisa rosada que rodea el techo.
        float yAlto = yLosa + 0.9f;
        Bloque("Cornisa_S", -0.2f, yLosa, -0.2f, LargoEdificio + 0.2f, yAlto, 0.2f, Rosado, g);
        Bloque("Cornisa_N", -0.2f, yLosa, ProfundidadEdificio - 0.2f, LargoEdificio + 0.2f, yAlto, ProfundidadEdificio + 0.2f, Rosado, g);
        Bloque("Cornisa_O", -0.2f, yLosa, -0.2f, 0.2f, yAlto, ProfundidadEdificio + 0.2f, Rosado, g);
        Bloque("Cornisa_E", LargoEdificio - 0.2f, yLosa, -0.2f, LargoEdificio + 0.2f, yAlto, ProfundidadEdificio + 0.2f, Rosado, g);

        Debug.Log("Parte 3 lista: techo y cornisa.");
    }

    // ================= PARTE 4: JUGADOR =================
    [MenuItem("FICCT/4 - Colocar jugador en el pasillo")]
    static void Parte4_Jugador()
    {
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador == null)
        {
            Debug.LogWarning("No se encontró el objeto 'Jugador' en la escena.");
            return;
        }

        Undo.RecordObject(jugador.transform, "Mover jugador");
        jugador.transform.position = new Vector3(4f, 0.1f, ProfundidadEdificio / 2f);
        jugador.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // mira hacia +X, por el pasillo

        // Los límites de clase eran chicos: se agrandan para que cubran todo el terreno.
        LimiteEscenario limite = Object.FindFirstObjectByType<LimiteEscenario>();
        if (limite != null)
        {
            SerializedObject so = new SerializedObject(limite);
            float centroX = (TerrenoXMin + TerrenoXMax) / 2f;
            float centroZ = (TerrenoZMin + TerrenoZMax) / 2f;
            so.FindProperty("limites").boundsValue = new Bounds(
                new Vector3(centroX, 10f, centroZ),
                new Vector3(TerrenoXMax - TerrenoXMin + 10f, 40f, TerrenoZMax - TerrenoZMin + 10f));
            so.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(jugador.scene);
        Debug.Log("Jugador colocado en el pasillo del piso 1.");
    }

    // ================= COMPONENTE: BANCA DE TABLONES =================
    // Banca plana, sin respaldo: tablones de madera de extremo a extremo sobre marcos de metal.
    // Se guarda como prefab (Assets/Prefabs/Banca_Tablones.prefab) para reutilizarla en toda la facultad.
    const float BancaLargo = 3.0f;    // largo de la banca (a lo largo de X)
    const float BancaAncho = 0.5f;    // fondo del asiento
    const float BancaAlto = 0.45f;    // altura del asiento

    [MenuItem("FICCT/Componente - Banca de tablones")]
    static void Componente_Banca()
    {
        CargarMateriales();

        // Se construye la banca y se guarda como prefab.
        GameObject banca = CrearBanca(BancaLargo);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(banca, "Assets/Prefabs/Banca_Tablones.prefab");
        Object.DestroyImmediate(banca);   // el objeto temporal ya no hace falta: queda el prefab

        // Se coloca una copia en el patio, delante de la entrada, para verla.
        Transform g = CrearGrupo("Prueba_Banca");
        GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
        copia.transform.position = new Vector3(-8f, 0.02f, 4f);

        Selection.activeGameObject = copia;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.FrameSelected();   // acerca la vista Scene a la banca
        }
        Debug.Log("Banca creada: Assets/Prefabs/Banca_Tablones.prefab");
    }

    // Construye la banca en el origen, con el suelo en y = 0 y centrada en X y Z.
    static GameObject CrearBanca(float largo)
    {
        GameObject raiz = new GameObject("Banca_Tablones");
        Transform t = raiz.transform;   // está en el origen: así posición del mundo y local coinciden

        float x0 = -largo / 2f;
        float x1 = largo / 2f;
        float z0 = -BancaAncho / 2f;
        float z1 = BancaAncho / 2f;
        float espesor = 0.04f;                    // grosor de un tablón
        float yAsiento = BancaAlto - espesor;     // la cara de abajo de los tablones

        // Los tablones: tiras largas con una rendija entre cada una.
        int tablones = 4;
        float rendija = 0.012f;
        float anchoTablon = (BancaAncho - rendija * (tablones - 1)) / tablones;
        for (int i = 0; i < tablones; i++)
        {
            float za = z0 + i * (anchoTablon + rendija);
            Bloque("Tablon" + (i + 1), x0, yAsiento, za, x1, BancaAlto, za + anchoTablon, Madera, t);
        }

        // Los marcos de metal: uno cerca de cada extremo y los demás repartidos (más o menos cada 1.2 m).
        int marcos = Mathf.CeilToInt(largo / 1.2f) + 1;
        float margen = 0.12f;     // distancia del primer marco al extremo
        float pata = 0.05f;       // sección cuadrada de las patas
        float zIzq = z0 + 0.05f;
        float zDer = z1 - 0.05f - pata;
        for (int i = 0; i < marcos; i++)
        {
            float xc = Mathf.Lerp(x0 + margen, x1 - margen, i / (float)(marcos - 1));
            float xa = xc - pata / 2f;
            float xb = xc + pata / 2f;

            Bloque("Pata_izq", xa, 0f, zIzq, xb, yAsiento, zIzq + pata, Metal, t);
            Bloque("Pata_der", xa, 0f, zDer, xb, yAsiento, zDer + pata, Metal, t);
            Bloque("Travesano_bajo", xa, 0.12f, zIzq, xb, 0.16f, zDer + pata, Metal, t);
            Bloque("Travesano_alto", xa, yAsiento - 0.04f, zIzq, xb, yAsiento, zDer + pata, Metal, t);
        }

        // Cada cubo trae su propio collider, y son decenas. Se quitan todos y se pone uno solo
        // que cubre la banca entera: es más simple para la física y para el NavMesh.
        foreach (Collider c in raiz.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(c);
        }
        BoxCollider caja = raiz.AddComponent<BoxCollider>();
        caja.center = new Vector3(0f, BancaAlto / 2f, 0f);
        caja.size = new Vector3(largo, BancaAlto, BancaAncho);

        return raiz;
    }

    // ================= HERRAMIENTAS (las usan todas las partes) =================

    // Pared a lo largo del eje X, en la posición z.
    static void ParedX(Transform g, string nombre, float xa, float xb, float z, float ya, float yb, Material mat)
    {
        Bloque(nombre, xa, ya, z - Grosor / 2f, xb, yb, z + Grosor / 2f, mat, g);
    }

    // Pared a lo largo del eje Z, en la posición x.
    static void ParedZ(Transform g, string nombre, float x, float za, float zb, float ya, float yb, Material mat)
    {
        Bloque(nombre, x - Grosor / 2f, ya, za, x + Grosor / 2f, yb, zb, mat, g);
    }

    // Pared a lo largo de X con una puerta centrada en xPuerta: dos tramos y un dintel encima.
    static void ParedXConPuerta(Transform g, string nombre, float xa, float xb, float z, float xPuerta, float y0, Material mat)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        float p0 = xPuerta - AnchoPuerta / 2f;
        float p1 = xPuerta + AnchoPuerta / 2f;
        ParedX(g, nombre + "_izq", xa, p0, z, yBase, yTope, mat);
        ParedX(g, nombre + "_der", p1, xb, z, yBase, yTope, mat);
        ParedX(g, nombre + "_dintel", p0, p1, z, y0 + AltoPuerta, yTope, mat);
        PuertaHoja(g, nombre, p0, p1, z, y0);
    }

    // Una ventana en una pared a lo largo de X: antepecho gris abajo, vidrio en medio y dintel arriba.
    static void VentanaX(Transform g, string nombre, float xa, float xb, float z, float y0)
    {
        ParedX(g, nombre + "_antepecho", xa, xb, z, y0 - Grosor, y0 + AltoAntepecho, PanelGris);
        ParedX(g, nombre + "_vidrio", xa, xb, z, y0 + AltoAntepecho, y0 + AltoVentana, Vidrio);
        ParedX(g, nombre + "_dintel", xa, xb, z, y0 + AltoVentana, y0 + AlturaPared, Blanco);
    }

    // Lo mismo, para una pared a lo largo de Z.
    static void VentanaZ(Transform g, string nombre, float x, float za, float zb, float y0)
    {
        ParedZ(g, nombre + "_antepecho", x, za, zb, y0 - Grosor, y0 + AltoAntepecho, PanelGris);
        ParedZ(g, nombre + "_vidrio", x, za, zb, y0 + AltoAntepecho, y0 + AltoVentana, Vidrio);
        ParedZ(g, nombre + "_dintel", x, za, zb, y0 + AltoVentana, y0 + AlturaPared, Blanco);
    }

    // Un bloque dado por dos esquinas opuestas: (xa, ya, za) y (xb, yb, zb).
    // Es más fácil pensar en esquinas que en centro y tamaño.
    static GameObject Bloque(string nombre, float xa, float ya, float za, float xb, float yb, float zb, Material mat, Transform padre)
    {
        Vector3 tamano = new Vector3(xb - xa, yb - ya, zb - za);
        if (tamano.x < 0.001f || tamano.y < 0.001f || tamano.z < 0.001f)
        {
            return null;   // medida cero o negativa: no hay nada que dibujar
        }
        Vector3 centro = new Vector3((xa + xb) / 2f, (ya + yb) / 2f, (za + zb) / 2f);
        return Caja(nombre, centro, tamano, mat, padre);
    }

    // Crea un cubo con la posición del CENTRO y el tamaño (ancho, alto, largo) dados.
    // Un cubo de Unity ya trae su Box Collider, así que bloquea al jugador sin más pasos.
    static GameObject Caja(string nombre, Vector3 centro, Vector3 tamano, Material mat, Transform padre)
    {
        GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = nombre;
        caja.transform.SetParent(padre);
        caja.transform.position = centro;
        caja.transform.localScale = tamano;
        if (mat != null)
        {
            caja.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        return caja;
    }

    // Un objeto vacío con nombre, para marcar un lugar.
    static void CrearMarcador(Transform padre, string nombre, Vector3 posicion)
    {
        GameObject m = new GameObject(nombre);
        m.transform.SetParent(padre);
        m.transform.position = posicion;
    }

    // Devuelve un grupo vacío con ese nombre dentro del objeto "FICCT".
    // Si el grupo ya existía lo borra, para poder regenerarlo.
    static Transform CrearGrupo(string nombre)
    {
        GameObject raiz = GameObject.Find("FICCT");
        if (raiz == null)
        {
            raiz = new GameObject("FICCT");
            Undo.RegisterCreatedObjectUndo(raiz, "Crear FICCT");
        }

        Transform viejo = raiz.transform.Find(nombre);
        if (viejo != null)
        {
            Undo.DestroyObjectImmediate(viejo.gameObject);
        }

        GameObject grupo = new GameObject(nombre);
        grupo.transform.SetParent(raiz.transform);
        Undo.RegisterCreatedObjectUndo(grupo, "Crear " + nombre);
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        return grupo.transform;
    }

    // ================= MATERIALES =================
    static Material Blanco, Rosado, Vidrio, GrisOscuro, Baldosa, Beige, Cesped, Concreto, Naranja, Madera, Metal, Ladrillo, PanelGris, Granito, Puerta, Pantalla;

    static void CargarMateriales()
    {
        Blanco = Mat("FICCT_Blanco", new Color(0.93f, 0.92f, 0.88f));
        Rosado = Mat("FICCT_Rosado", new Color(0.92f, 0.5f, 0.45f));
        Vidrio = Mat("FICCT_Vidrio", new Color(0.35f, 0.55f, 0.68f));
        GrisOscuro = Mat("FICCT_GrisOscuro", new Color(0.22f, 0.24f, 0.27f));
        Baldosa = Mat("FICCT_Baldosa", new Color(0.72f, 0.72f, 0.7f));
        Beige = Mat("FICCT_Beige", new Color(0.82f, 0.78f, 0.62f));
        Cesped = Mat("FICCT_Cesped", new Color(0.3f, 0.52f, 0.25f));
        Concreto = Mat("FICCT_Concreto", new Color(0.6f, 0.6f, 0.62f));
        Naranja = Mat("FICCT_Naranja", new Color(0.9f, 0.55f, 0.2f));
        Madera = Mat("FICCT_Madera", new Color(0.72f, 0.56f, 0.38f));
        Metal = Mat("FICCT_Metal", new Color(0.55f, 0.57f, 0.58f));
        Ladrillo = Mat("FICCT_Ladrillo", new Color(0.62f, 0.28f, 0.2f));
        PanelGris = Mat("FICCT_PanelGris", new Color(0.6f, 0.63f, 0.66f));
        Granito = Mat("FICCT_Granito", new Color(0.5f, 0.46f, 0.42f));
        Puerta = Mat("FICCT_Puerta", new Color(0.45f, 0.3f, 0.18f));
        Pantalla = Mat("FICCT_Pantalla", new Color(0.12f, 0.3f, 0.45f));
    }

    // Busca el material en Assets/Materiales/FICCT. Si no existe, lo crea con ese color.
    static Material Mat(string nombre, Color color)
    {
        string ruta = "Assets/Materiales/FICCT/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null)
        {
            return m;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materiales/FICCT"))
        {
            AssetDatabase.CreateFolder("Assets/Materiales", "FICCT");
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        m = new Material(shader);
        m.SetColor("_BaseColor", color);   // URP usa _BaseColor
        m.SetColor("_Color", color);       // el shader Standard usa _Color
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }
}
