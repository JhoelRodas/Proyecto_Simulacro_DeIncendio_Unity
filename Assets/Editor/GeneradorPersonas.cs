using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Coloca en la escena las personas del simulacro y conecta el sistema de misiones.
// Se ejecuta desde el menú FICCT (no se arrastra a ningún objeto). Se puede repetir sin duplicar nada.
public static class GeneradorPersonas
{
    const int NormalesPorPiso = 5;

    // Qué modelos usar: null = todos los personajes; "" = solo la cápsula básica; "Persona_Aj" = solo ese.
    static string filtroModelo;

    [MenuItem("FICCT/6 - Crear personas y misiones")]
    static void CrearTodos() { filtroModelo = null; Crear(); }

    [MenuItem("FICCT/6b - Crear personas (solo capsulas, sin modelos 3D)")]
    static void CrearCapsulas() { filtroModelo = ""; Crear(); }

    static void Crear()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Persona.prefab");
        GameObject ficct = GameObject.Find("FICCT");
        if (prefab == null || ficct == null)
        {
            Debug.LogError("Falta el prefab Persona o el objeto FICCT en la escena.");
            return;
        }

        variantes = null;   // vuelve a buscar los modelos animados

        // 1) Borrar lo anterior para poder repetir el menú.
        Borrar("Personas");
        Borrar("GestorSimulacro");
        Borrar("Mision_AulaVacia");

        GameObject raiz = new GameObject("Personas");
        Undo.RegisterCreatedObjectUndo(raiz, "Crear personas");
        System.Random azar = new System.Random(7);

        // Marcadores ocupados por casos especiales (para que no caigan personas normales ahí).
        Vector3? marcadorMision = PosicionMarcador(ficct, 2, "P2_Aula_N5");

        int contador = 0;

        // 2) Personas normales: repartidas por los 4 pisos, en las salas y el pasillo.
        for (int piso = 1; piso <= 4; piso++)
        {
            List<Vector3> sitios = MarcadoresDelPiso(ficct, piso, marcadorMision);
            Barajar(sitios, azar);
            if (sitios.Count == 0)
            {
                Debug.LogWarning("El piso " + piso + " no tiene marcadores. ¿Generaste los pisos (menú 2)?");
                continue;
            }

            for (int i = 0; i < NormalesPorPiso; i++)
            {
                Vector3 p = sitios[i % sitios.Count];
                p += new Vector3((float)(azar.NextDouble() - 0.5) * 1.0f, 0f, (float)(azar.NextDouble() - 0.5) * 1.0f);
                Persona(prefab, raiz.transform, p, piso, TipoPersona.Normal, ++contador);
            }
        }

        // 3) Una persona desorientada en un pasillo y cuatro atrapadas en salas de distintos pisos.
        EspecialEn(ficct, prefab, raiz.transform, 3, "P3_Pasillo_4", TipoPersona.Desorientada, ++contador);
        EspecialEn(ficct, prefab, raiz.transform, 1, "P1_Tienda", TipoPersona.Atrapada, ++contador);
        EspecialEn(ficct, prefab, raiz.transform, 2, "P2_Aula_S4", TipoPersona.Atrapada, ++contador);
        EspecialEn(ficct, prefab, raiz.transform, 3, "P3_Aula_N3", TipoPersona.Atrapada, ++contador);
        EspecialEn(ficct, prefab, raiz.transform, 4, "P4_SalaComputo_S5", TipoPersona.Atrapada, ++contador);

        // 4) Misión extra: revisar un aula vacía del piso 2.
        if (marcadorMision.HasValue)
        {
            GameObject mision = new GameObject("Mision_AulaVacia");
            mision.transform.position = marcadorMision.Value;
            Undo.RegisterCreatedObjectUndo(mision, "Crear misión");
            PuntoMision punto = mision.AddComponent<PuntoMision>();
            punto.descripcion = "revisar el aula vacía";

            // Un cubito amarillo flotando para que se vea dónde es.
            GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubo.name = "Marcador_visual";
            cubo.transform.SetParent(mision.transform);
            cubo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            cubo.transform.localScale = Vector3.one * 0.4f;
            Object.DestroyImmediate(cubo.GetComponent<Collider>());
            Material amarillo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_Amarillo.mat");
            if (amarillo != null)
            {
                cubo.GetComponent<MeshRenderer>().sharedMaterial = amarillo;
            }
        }
        else
        {
            Debug.LogWarning("No encontré el marcador P2_Aula_N5 para la misión. Genera el piso 2 (menú 2b).");
        }

        // 5) El gestor del simulacro, con el sonido de la alarma.
        GameObject gestor = new GameObject("GestorSimulacro");
        Undo.RegisterCreatedObjectUndo(gestor, "Crear gestor");
        GestorSimulacro gs = gestor.AddComponent<GestorSimulacro>();
        AudioSource audio = gestor.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = true;
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
        gs.sonidoAlarma = audio;

        // 6) La tecla E en el jugador.
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador != null && jugador.GetComponent<InteraccionJugador>() == null)
        {
            Undo.AddComponent<InteraccionJugador>(jugador);
        }

        // 7) La emergencia empieza a los 25 s (antes eran 5): así las personas hacen su rutina primero.
        GestorEmergencia emergencia = Object.FindFirstObjectByType<GestorEmergencia>();
        if (emergencia != null)
        {
            SerializedObject so = new SerializedObject(emergencia);
            so.FindProperty("segundosAntesDeEmpezar").floatValue = 25f;
            so.ApplyModifiedProperties();
        }

        // 8) Los dos fuegos de clase estaban en otras coordenadas: se mueven dentro del edificio.
        MoverFuego("Fuego_1", PosicionMarcador(ficct, 1, "P1_Biblioteca_3"));
        MoverFuego("Fuego_2", PosicionMarcador(ficct, 2, "P2_Pasillo_5"));

        EditorSceneManager.MarkSceneDirty(ficct.scene);
        Debug.Log("Listo: " + contador + " personas, misión del aula vacía y gestor del simulacro. Guarda la escena con Ctrl+S.");
    }

    static void Borrar(string nombre)
    {
        GameObject viejo = GameObject.Find(nombre);
        if (viejo != null)
        {
            Undo.DestroyObjectImmediate(viejo);
        }
    }

    static Vector3? PosicionMarcador(GameObject ficct, int piso, string nombre)
    {
        Transform grupo = ficct.transform.Find("Piso_" + piso);
        Transform m = grupo != null ? grupo.Find(nombre) : null;
        if (m == null)
        {
            Debug.LogWarning("No encontré el marcador " + nombre);
            return null;
        }
        return m.position;
    }

    // Marcadores de salas y pasillo de un piso (sin escalera, limpieza ni el aula de la misión).
    static List<Vector3> MarcadoresDelPiso(GameObject ficct, int piso, Vector3? mision)
    {
        List<Vector3> lista = new List<Vector3>();
        Transform grupo = ficct.transform.Find("Piso_" + piso);
        if (grupo == null)
        {
            return lista;
        }
        string prefijo = "P" + piso + "_";
        foreach (Transform m in grupo)
        {
            bool esMarcador = m.childCount == 0 && m.GetComponent<MeshRenderer>() == null;
            if (!esMarcador || !m.name.StartsWith(prefijo) || m.name.Contains("Escalera") || m.name.Contains("Limpieza"))
            {
                continue;
            }
            if (mision.HasValue && Vector3.Distance(m.position, mision.Value) < 5f)
            {
                continue;
            }
            lista.Add(m.position);
        }
        return lista;
    }

    static void Barajar(List<Vector3> lista, System.Random azar)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            Vector3 t = lista[i];
            lista[i] = lista[j];
            lista[j] = t;
        }
    }

    static void EspecialEn(GameObject ficct, GameObject prefab, Transform padre, int piso, string marcador, TipoPersona tipo, int numero)
    {
        Vector3? pos = PosicionMarcador(ficct, piso, marcador);
        if (pos.HasValue)
        {
            Persona(prefab, padre, pos.Value, piso, tipo, numero);
        }
    }

    // Los personajes animados (Persona_Aj, Persona_Remy...) si ya se armaron con el menú 7.
    static List<GameObject> variantes;
    static int siguiente;

    static void CargarVariantes()
    {
        variantes = new List<GameObject>();
        siguiente = 0;
        foreach (string guid in AssetDatabase.FindAssets("Persona_ t:Prefab", new[] { "Assets/Prefabs" }))
        {
            GameObject v = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            bool pasaFiltro = filtroModelo == null || v != null && v.name == filtroModelo;
            if (v != null && v.name.StartsWith("Persona_") && pasaFiltro)
            {
                variantes.Add(v);
            }
        }
        Debug.Log("Modelos de persona disponibles: " + variantes.Count + (variantes.Count == 0 ? " (se usa la cápsula básica)" : ""));
    }

    static void Persona(GameObject prefab, Transform padre, Vector3 posicion, int piso, TipoPersona tipo, int numero)
    {
        if (variantes == null)
        {
            CargarVariantes();
        }
        GameObject elegido = variantes.Count > 0 ? variantes[siguiente++ % variantes.Count] : prefab;
        GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(elegido, padre);
        p.name = "Persona_" + numero + (tipo == TipoPersona.Normal ? "" : "_" + tipo);
        p.transform.position = posicion;
        Undo.RegisterCreatedObjectUndo(p, "Crear persona");

        PersonaSimulacro ps = p.AddComponent<PersonaSimulacro>();
        ps.piso = piso;
        ps.tipo = tipo;
        ps.controlador = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Personajes/PersonaAnimator.controller");
    }

    static void MoverFuego(string nombre, Vector3? posicion)
    {
        GameObject emergencia = GameObject.Find("Emergencia");
        Transform fuego = emergencia != null ? emergencia.transform.Find(nombre) : null;
        if (fuego != null && posicion.HasValue)
        {
            Undo.RecordObject(fuego, "Mover fuego");
            fuego.position = posicion.Value;
        }
    }
}
