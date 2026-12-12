using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Autoridades del piso 3: las coloca alrededor de la escalera, les pone cargo y puntos, y crea un fuego en esa zona.
public static class ColocarAutoridades
{
    // Cada autoridad: parte del nombre, cargo y centro de su sección (marcadores P3_ junto a la escalera).
    static readonly (string clave, Cargo cargo, Vector3 pos)[] Autoridades =
    {
        ("decano",     Cargo.Decano,     new Vector3(9f,    6.5f, 13f)),   // Administración N1 (noroeste de la escalera)
        ("vicedecan",  Cargo.Vicedecano, new Vector3(13.5f, 6.5f, 3f)),    // Administración O  (suroeste)
        ("secretaria", Cargo.Secretaria, new Vector3(18.9f, 6.5f, 3f)),    // Administración E  (sureste)
        ("director",   Cargo.Director,   new Vector3(26f,   6.5f, 13f)),   // Aula N3 (noreste)
        ("docente",    Cargo.Docente,    new Vector3(14f,   6.5f, 8f)),    // centro, al pie de la escalera
    };

    [MenuItem("FICCT/24 - Autoridades del piso 3: colocar, cargos y fuego en la escalera")]
    static void Colocar()
    {
        // Si faltan autoridades (Director, Docente...), se crean copiando a una que ya exista.
        PersonaSimulacro molde = null;
        foreach (PersonaSimulacro p in Object.FindObjectsByType<PersonaSimulacro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (p.name.ToLowerInvariant().StartsWith("autoridad")) { molde = p; break; }
        }
        if (molde != null)
        {
            foreach (var a in Autoridades)
            {
                bool existe = false;
                foreach (PersonaSimulacro p in Object.FindObjectsByType<PersonaSimulacro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (p.name.ToLowerInvariant().StartsWith("autoridad") && p.name.ToLowerInvariant().Contains(a.clave)) { existe = true; break; }
                }
                if (existe) { continue; }
                GameObject copia = Object.Instantiate(molde.gameObject, molde.transform.parent);
                copia.name = "Autoridad_" + a.cargo;
                Undo.RegisterCreatedObjectUndo(copia, "Crear autoridad");
                Debug.Log("Creada " + copia.name);
            }
        }

        int n = 0;
        foreach (PersonaSimulacro p in Object.FindObjectsByType<PersonaSimulacro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string nombre = p.name.ToLowerInvariant();
            if (!nombre.StartsWith("autoridad")) { continue; }
            foreach (var a in Autoridades)
            {
                if (!nombre.Contains(a.clave)) { continue; }
                Undo.RecordObject(p.transform, "Colocar autoridad");
                Undo.RecordObject(p, "Colocar autoridad");
                p.transform.position = a.pos;
                p.piso = 3;
                EditorUtility.SetDirty(p);

                CargoPersona c = p.GetComponent<CargoPersona>();
                if (c == null) { c = Undo.AddComponent<CargoPersona>(p.gameObject); }
                c.cargo = a.cargo;
                c.puntos = CargoPersona.PuntosDe(a.cargo);
                EditorUtility.SetDirty(c);
                n++;
                Debug.Log(p.name + " -> " + a.pos + "  cargo=" + a.cargo + " puntos=" + c.puntos);
                break;
            }
        }

        // Fuego nuevo en el pasillo, junto a la escalera del piso 3 (se enciende con la alarma).
        GameObject emergencia = GameObject.Find("Emergencia");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
        Transform fuego = emergencia != null ? emergencia.transform.Find("Fuego_3") : null;
        if (fuego == null && prefab != null)
        {
            GameObject f = (GameObject)PrefabUtility.InstantiatePrefab(prefab, emergencia != null ? emergencia.transform : null);
            f.name = "Fuego_3";
            Undo.RegisterCreatedObjectUndo(f, "Crear fuego");
            fuego = f.transform;
        }
        if (fuego != null)
        {
            fuego.position = new Vector3(16f, 6.5f, 8.5f);
            if (fuego.GetComponent<EncenderConAlarma>() == null) { Undo.AddComponent<EncenderConAlarma>(fuego.gameObject); }
            Debug.Log("Fuego_3 en " + fuego.position);
        }
        else { Debug.LogWarning("No se pudo crear Fuego_3 (falta el prefab o el objeto Emergencia)."); }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Autoridades preparadas: " + n);
    }

    [MenuItem("FICCT/23 - Listar autoridades y salas del piso 3")]
    static void Listar()
    {
        var sb = new StringBuilder();
        foreach (PersonaSimulacro p in Object.FindObjectsByType<PersonaSimulacro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!p.name.ToLowerInvariant().StartsWith("autoridad")) { continue; }
            CargoPersona c = p.GetComponent<CargoPersona>();
            sb.AppendLine(p.name + " " + p.transform.position.ToString("0.0") + " piso=" + p.piso + (c != null ? " cargo=" + c.cargo + " puntos=" + c.puntos : " (sin cargo)"));
        }
        Debug.Log(sb.ToString());
    }
}
