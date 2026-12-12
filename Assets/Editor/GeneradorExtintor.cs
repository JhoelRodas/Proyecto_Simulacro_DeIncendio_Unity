using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú FICCT → 10: crea el chorro del extintor, coloca extintores EN LAS PAREDES del edificio y se lo da al jugador.
public static class GeneradorExtintor
{
    // Un extintor por piso, en el flanco del ascensor junto a su puerta (columna X 15 a 17.8, Z 3.2 a 6; la puerta mira al pasillo en Z = 6).
    const float XAscensor = 14.2f;   // se mira desde el oeste hacia el ascensor
    const float ZPasillo = 5.4f;     // cerca del extremo de la entrada (la puerta está en Z = 6)
    const float AlturaPiso = 3.2f;
    const int Pisos = 4;

    [MenuItem("FICCT/10 - Extintores (chorro, pared y soltar)")]
    static void Crear()
    {
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador == null)
        {
            Debug.LogError("No se encontró el objeto Jugador en la escena.");
            return;
        }

        Material rojo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_AutoRojo.mat");
        Material gris = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_GrisOscuro.mat");

        ParticleSystem chorro = CrearChorro();
        ExtintorRecogible recogible = CrearPrefabRecogible(rojo);

        // El jugador recibe el componente Extintor.
        Extintor ext = jugador.GetComponent<Extintor>();
        if (ext == null) { ext = Undo.AddComponent<Extintor>(jugador); }
        SerializedObject so = new SerializedObject(ext);
        so.FindProperty("chorroPrefab").objectReferenceValue = chorro;
        so.FindProperty("recogiblePrefab").objectReferenceValue = recogible;
        so.ApplyModifiedProperties();

        // Extintores colgados en las paredes.
        GameObject viejo = GameObject.Find("Extintores");
        if (viejo != null) { Object.DestroyImmediate(viejo); }
        GameObject raiz = new GameObject("Extintores");
        Physics.SyncTransforms();

        int n = 0;
        for (int piso = 1; piso <= Pisos; piso++)
        {
            Vector3 desde = new Vector3(XAscensor, AlturaPiso * (piso - 1) + 0.1f, ZPasillo);
            if (ColgarEnPared(desde, recogible, gris, raiz.transform, piso))
            {
                n++;
            }
            else
            {
                Debug.LogWarning("Piso " + piso + ": no se encontró la pared del ascensor.");
            }
        }

        EditorSceneManager.MarkSceneDirty(jugador.scene);
        Debug.Log("Extintores colgados en pared: " + n + ". Se recogen con E y se sueltan con G.");
    }

    // Busca la pared más cercana (en las 4 direcciones horizontales) y cuelga ahí un extintor con soporte.
    static bool ColgarEnPared(Vector3 desde, ExtintorRecogible prefab, Material materialSoporte, Transform padre, int numero)
    {
        Vector3 origen = desde + Vector3.up * 1.2f;
        // Solo hacia +X: se golpea el flanco oeste de la columna del ascensor (cara X = 15), a un costado de su puerta.
        Vector3[] direcciones = { Vector3.right };
        RaycastHit mejor = default;
        bool hay = false;
        foreach (Vector3 d in direcciones)
        {
            if (Physics.Raycast(origen, d, out RaycastHit h, 9f, ~0, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(h.normal.y) < 0.3f && (!hay || h.distance < mejor.distance))
            {
                mejor = h;
                hay = true;
            }
        }
        if (!hay)
        {
            return false;
        }

        float suelo = desde.y;
        if (Physics.Raycast(desde + Vector3.up * 1f, Vector3.down, out RaycastHit hs, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            suelo = hs.point.y;
        }

        Vector3 normal = mejor.normal;
        Quaternion giro = Quaternion.LookRotation(normal);

        // Soporte: una placa gris en la pared.
        GameObject placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        placa.name = "Soporte_" + numero;
        placa.transform.SetParent(padre);
        placa.transform.position = new Vector3(mejor.point.x, suelo + 1.15f, mejor.point.z) + normal * 0.02f;
        placa.transform.rotation = giro;
        placa.transform.localScale = new Vector3(0.4f, 0.8f, 0.04f);
        Object.DestroyImmediate(placa.GetComponent<Collider>());
        if (materialSoporte != null) { placa.GetComponent<Renderer>().sharedMaterial = materialSoporte; }

        // El extintor, apoyado en el soporte (su base queda a 0.75 m del suelo).
        ExtintorRecogible e = (ExtintorRecogible)PrefabUtility.InstantiatePrefab(prefab, padre);
        e.name = "Extintor_" + numero;
        e.transform.position = new Vector3(mejor.point.x, suelo + 0.75f, mejor.point.z) + normal * 0.16f;
        e.transform.rotation = Quaternion.identity;
        return true;
    }

    // El extintor como objeto 3D: cuerpo rojo, válvula y una luz suave para encontrarlo fácil.
    static ExtintorRecogible CrearPrefabRecogible(Material rojo)
    {
        GameObject e = new GameObject("Extintor_Recogible");
        e.AddComponent<ExtintorRecogible>();

        GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuerpo.name = "Cuerpo";
        cuerpo.transform.SetParent(e.transform, false);
        cuerpo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        cuerpo.transform.localScale = new Vector3(0.2f, 0.3f, 0.2f);
        Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
        if (rojo != null) { cuerpo.GetComponent<Renderer>().sharedMaterial = rojo; }

        GameObject valvula = GameObject.CreatePrimitive(PrimitiveType.Cube);
        valvula.name = "Valvula";
        valvula.transform.SetParent(e.transform, false);
        valvula.transform.localPosition = new Vector3(0.05f, 0.64f, 0f);
        valvula.transform.localScale = new Vector3(0.16f, 0.07f, 0.05f);
        Object.DestroyImmediate(valvula.GetComponent<Collider>());

        GameObject luz = new GameObject("Luz");
        luz.transform.SetParent(e.transform, false);
        luz.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        Light l = luz.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.3f, 0.2f);
        l.range = 3f;
        l.intensity = 1.2f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(e, "Assets/Prefabs/Extintor_Recogible.prefab");
        Object.DestroyImmediate(e);
        return prefab.GetComponent<ExtintorRecogible>();
    }

    // El chorro: partículas blancas que salen en cono.
    static ParticleSystem CrearChorro()
    {
        GameObject fuegoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
        Material material = null;
        if (fuegoPrefab != null)
        {
            foreach (ParticleSystemRenderer r in fuegoPrefab.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                if (r.sharedMaterial != null) { material = r.sharedMaterial; }
            }
        }

        GameObject go = new GameObject("Extintor_Chorro");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 0.7f;
        main.startSpeed = 9f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startColor = new Color(0.92f, 0.95f, 1f, 0.7f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emision = ps.emission;
        emision.rateOverTime = 90f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 5f;
        forma.radius = 0.03f;
        var tamano = ps.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 2.2f)));
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.85f, 0.9f), 1f) },
            new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
        if (material != null) { rend.sharedMaterial = material; }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/Extintor_Chorro.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<ParticleSystem>();
    }
}
