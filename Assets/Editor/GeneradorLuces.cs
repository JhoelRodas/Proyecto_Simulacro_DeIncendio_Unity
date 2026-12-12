using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú FICCT → 12: lámparas de techo en el edificio, luces rojas de emergencia y carteles de salida.
// Usa el Shader Graph "SG_Emergencia" para los carteles y las lámparas de emergencia (si no existe, usa URP con emisión).
public static class GeneradorLuces
{
    const float AlturaTecho = 3.0f;
    const int MaximoLamparas = 110;

    [MenuItem("FICCT/12 - Luces del edificio y señalización de emergencia")]
    static void Crear()
    {
        GameObject ficct = GameObject.Find("FICCT");
        if (ficct == null)
        {
            Debug.LogError("No se encontró el objeto FICCT.");
            return;
        }
        GameObject viejo = GameObject.Find("LucesEdificio");
        if (viejo != null) { Object.DestroyImmediate(viejo); }

        Material matPanel = CrearMaterial("FICCT_PanelLuz", false, new Color(0.9f, 0.9f, 0.85f), new Color(2.2f, 2.1f, 1.9f));
        Material matSenal = CrearMaterial("FICCT_Senal", true, new Color(0.02f, 0.08f, 0.03f), new Color(0.12f, 0.8f, 0.25f) * 1.3f);
        Material matLampara = CrearMaterial("FICCT_LamparaEmergencia", true, new Color(0.1f, 0.02f, 0.02f), new Color(0.25f, 0.02f, 0.01f));

        GameObject raiz = new GameObject("LucesEdificio");
        LucesEdificio control = raiz.AddComponent<LucesEdificio>();

        // Marcadores de cada piso: ahí hay una sala o tramo de pasillo, y sobre ellos va una lámpara.
        var regex = new Regex(@"^P(\d)_");
        var marcadores = new List<Transform>();
        foreach (Transform t in ficct.GetComponentsInChildren<Transform>(true))
        {
            if (regex.IsMatch(t.name) && !t.name.Contains("Escalera") && !t.name.Contains("Limpieza"))
            {
                marcadores.Add(t);
            }
        }

        var luces = new List<Light>();
        var paneles = new List<Renderer>();
        var posiciones = new List<Vector3>();
        foreach (Transform m in marcadores)
        {
            if (posiciones.Count >= MaximoLamparas) { break; }
            Vector3 p = m.position;
            bool repetida = false;
            foreach (Vector3 q in posiciones)
            {
                if (Mathf.Abs(q.y - p.y) < 1f && Vector2.Distance(new Vector2(q.x, q.z), new Vector2(p.x, p.z)) < 3f)
                {
                    repetida = true;
                    break;
                }
            }
            if (repetida) { continue; }
            posiciones.Add(p);

            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Lampara_" + posiciones.Count;
            panel.transform.SetParent(raiz.transform);
            panel.transform.position = new Vector3(p.x, p.y + AlturaTecho - 0.06f, p.z);
            panel.transform.localScale = new Vector3(1.1f, 0.06f, 0.4f);
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            Renderer r = panel.GetComponent<Renderer>();
            r.sharedMaterial = matPanel;
            paneles.Add(r);

            GameObject luz = new GameObject("Luz");
            luz.transform.SetParent(panel.transform);
            luz.transform.position = new Vector3(p.x, p.y + AlturaTecho - 0.3f, p.z);
            Light l = luz.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.96f, 0.88f);
            l.range = 7f;
            l.intensity = 1.5f;
            l.shadows = LightShadows.None;
            luces.Add(l);
        }

        // Luces rojas de emergencia: en los pasillos, cada ~7 m.
        var rojas = new List<Light>();
        var lamparas = new List<Renderer>();
        var rojasPos = new List<Vector3>();
        foreach (Transform m in marcadores)
        {
            if (!m.name.Contains("Pasillo")) { continue; }
            Vector3 p = m.position;
            bool cerca = false;
            foreach (Vector3 q in rojasPos)
            {
                if (Mathf.Abs(q.y - p.y) < 1f && Vector2.Distance(new Vector2(q.x, q.z), new Vector2(p.x, p.z)) < 7f) { cerca = true; break; }
            }
            if (cerca) { continue; }
            rojasPos.Add(p);

            GameObject lampara = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lampara.name = "LamparaEmergencia_" + rojasPos.Count;
            lampara.transform.SetParent(raiz.transform);
            lampara.transform.position = new Vector3(p.x + 1.4f, p.y + AlturaTecho - 0.12f, p.z);
            lampara.transform.localScale = new Vector3(0.35f, 0.16f, 0.2f);
            Object.DestroyImmediate(lampara.GetComponent<Collider>());
            Renderer r = lampara.GetComponent<Renderer>();
            r.sharedMaterial = matLampara;
            lamparas.Add(r);

            GameObject luz = new GameObject("LuzRoja");
            luz.transform.SetParent(lampara.transform);
            luz.transform.position = lampara.transform.position + Vector3.down * 0.3f;
            Light l = luz.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.12f, 0.06f);
            l.range = 6f;
            l.intensity = 1.5f;
            l.shadows = LightShadows.None;
            l.enabled = false;
            rojas.Add(l);
        }

        // Carteles de salida: en los pisos 2 a 4 hay uno junto a la escalera central (se pone en rojo "BLOQUEADA"
        // cuando se derrumba) y otro al final del pasillo, junto a la puerta de la escalera de emergencia (este).
        // En la planta baja no hay cartel en la entrada: ahí la salida es evidente.
        var senales = new List<SenalSalida>();
        for (int piso = 2; piso <= 4; piso++)
        {
            float y = 3.2f * (piso - 1) + 0.05f;
            senales.Add(CrearCartel(raiz.transform, matSenal, "SALIDA", new Vector3(10.8f, y + 2.5f, 8f), true, "Cartel_Escalera_P" + piso));
            senales.Add(CrearCartel(raiz.transform, matSenal, "SALIDA\nEMERGENCIA", new Vector3(60f, y + 2.5f, 7f), false, "Cartel_EscaleraEste_P" + piso));
        }
        GameObject se = GameObject.Find("SalidaEmergencia");
        if (se != null)
        {
            senales.Add(CrearCartel(raiz.transform, matSenal, "SALIDA\nEMERGENCIA", new Vector3(57.5f, se.transform.position.y + 2.45f, se.transform.position.z), false, "Cartel_SalidaEmergencia"));
        }

        control.normales = luces.ToArray();
        control.panelesNormales = paneles.ToArray();
        control.emergencia = rojas.ToArray();
        control.lamparasEmergencia = lamparas.ToArray();
        control.senales = senales.ToArray();

        EditorSceneManager.MarkSceneDirty(raiz.scene);
        bool graficoSombras = Shader.Find("Shader Graphs/SG_Emergencia") != null;
        Debug.Log("Luces: " + luces.Count + " lámparas normales, " + rojas.Count + " luces de emergencia, " + senales.Count + " carteles. " +
                  (graficoSombras ? "Usando el Shader Graph SG_Emergencia." : "OJO: no existe el Shader Graph SG_Emergencia; se usa URP con emisión (ver documentación para crearlo)."));
    }

    // Cartel con texto por las dos caras, perpendicular al eje X (se ve desde los pasillos largos).
    static SenalSalida CrearCartel(Transform padre, Material material, string texto, Vector3 pos, bool bloqueable, string nombre)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = pos;
        SenalSalida s = go.AddComponent<SenalSalida>();
        s.bloqueable = bloqueable;

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "Panel";
        panel.transform.SetParent(go.transform, false);
        panel.transform.localScale = new Vector3(0.1f, 0.5f, 1.7f);
        Object.DestroyImmediate(panel.GetComponent<Collider>());
        panel.GetComponent<Renderer>().sharedMaterial = material;
        s.panel = panel.GetComponent<Renderer>();

        // Texto con TextMeshPro: respeta la profundidad (cada cara muestra solo su texto, sin cruzarse).
        var textos = new List<TMPro.TMP_Text>();
        foreach (float giro in new[] { -90f, 90f })
        {
            GameObject t = new GameObject("Texto");
            t.transform.SetParent(go.transform, false);
            t.transform.localPosition = new Vector3(giro < 0 ? 0.06f : -0.06f, 0f, 0f);
            t.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
            TMPro.TextMeshPro tm = t.AddComponent<TMPro.TextMeshPro>();
            tm.rectTransform.sizeDelta = new Vector2(1.6f, 0.45f);
            tm.text = texto;
            tm.enableAutoSizing = true;
            tm.fontSizeMin = 0.5f;
            tm.fontSizeMax = 3f;
            tm.fontStyle = TMPro.FontStyles.Bold;
            tm.alignment = TMPro.TextAlignmentOptions.Center;
            tm.color = Color.white;
            textos.Add(tm);
        }
        s.textos = textos.ToArray();

        // Una luz suave del color del cartel: lo hace "iluminar" su alrededor.
        GameObject luz = new GameObject("Luz");
        luz.transform.SetParent(go.transform, false);
        luz.transform.localPosition = new Vector3(0f, -0.4f, 0f);
        Light l = luz.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.3f, 1f, 0.45f);
        l.range = 4f;
        l.intensity = 1.2f;
        l.shadows = LightShadows.None;
        s.luz = l;
        return s;
    }

    // Crea (o actualiza) un material. Si "conGrafico" y existe el Shader Graph, lo usa; si no, URP Lit con emisión.
    static Material CrearMaterial(string nombre, bool conGrafico, Color baseColor, Color emision)
    {
        string ruta = "Assets/Materiales/FICCT/" + nombre + ".mat";
        Shader grafico = conGrafico ? Shader.Find("Shader Graphs/SG_Emergencia") : null;
        Shader shader = grafico != null ? grafico : Shader.Find("Universal Render Pipeline/Lit");

        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.shader = shader;
        if (m.HasProperty("_BaseColor")) { m.SetColor("_BaseColor", baseColor); }
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) { m.SetColor("_EmissionColor", emision); }
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }
}
