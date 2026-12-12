using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Arma el Animator de las personas y crea un prefab por cada personaje (Persona_Aj, Persona_Remy...).
// Menú: FICCT → 7 - Armar personajes animados. Ejecutarlo DESPUÉS de que Unity termine de importar los FBX.
public static class GeneradorAnimaciones
{
    const string Carpeta = "Assets/Personajes";
    const float AjusteAltura = 0.05f;   // metros que se baja el modelo para que los pies toquen el suelo
    static readonly string[] Personajes = { "Remy", "Ch03_nonPBR", "Ch46_nonPBR" };

    [MenuItem("FICCT/7 - Armar personajes animados")]
    static void Armar()
    {
        ImportadorPersonajes.ActivarBucles();
        // Reimporta los FBX para que se les aplique ImportadorPersonajes (Humanoid, bucle y materiales URP).
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Carpeta }))
        {
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        AnimationClip idle = Clip("Idle");
        AnimationClip correr = Clip("Running");
        AnimationClip asustada = Clip("Terrified");
        AnimationClip herida = Clip("InjuredWalking");
        AnimationClip caminar = Clip("Walking") ?? Clip("StartWalking") ?? herida;

        if (idle == null || correr == null || asustada == null || herida == null)
        {
            Debug.LogError("Faltan animaciones en " + Carpeta + "/Animaciones (Idle, Running, Terrified, InjuredWalking). ¿Terminó la importación?");
            return;
        }

        AnimatorController controlador = CrearControlador(idle, caminar, correr, asustada, herida);

        GameObject baseP = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Persona.prefab");
        if (baseP == null)
        {
            Debug.LogError("No encuentro Assets/Prefabs/Persona.prefab");
            return;
        }

        int creados = 0;
        // Todos los FBX de personajes que haya en Assets/Personajes (menos los de Animaciones).
        string[] personajes = AssetDatabase.FindAssets("t:Model", new[] { Carpeta })
            .Select(g => AssetDatabase.GUIDToAssetPath(g))
            .Where(p => !p.Contains("/Animaciones/"))
            .Select(p => System.IO.Path.GetFileNameWithoutExtension(p))
            .ToArray();
        Debug.Log("Personajes encontrados: " + string.Join(", ", personajes));

        foreach (string nombre in personajes)
        {
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Carpeta + "/" + nombre + ".fbx");
            if (modelo == null)
            {
                Debug.LogWarning("No encuentro el personaje " + nombre);
                continue;
            }
            PrepararMateriales(Carpeta + "/" + nombre + ".fbx", nombre.Replace("_nonPBR", ""));
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Carpeta + "/" + nombre + ".fbx");   // recarga tras reimportar
            CrearPrefab(baseP, modelo, controlador, nombre.Replace("_nonPBR", ""));
            creados++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Listo: " + creados + " prefabs de personas animadas (Assets/Prefabs/Persona_*). Ahora ejecuta FICCT → 6 para recolocarlas.");
    }

    // Saca las texturas que vienen DENTRO del FBX y arma materiales de URP con ellas (color, normal),
    // para que cada personaje conserve su traje y su estilo.
    static void PrepararMateriales(string rutaFbx, string nombre)
    {
        ModelImporter importador = AssetImporter.GetAtPath(rutaFbx) as ModelImporter;
        if (importador == null)
        {
            return;
        }

        CrearCarpeta(Carpeta, "Texturas");
        CrearCarpeta(Carpeta, "Materiales");
        string carpetaTex = Carpeta + "/Texturas/" + nombre;
        CrearCarpeta(Carpeta + "/Texturas", nombre);

        // 1) Extraer las texturas incrustadas a archivos .png.
        importador.ExtractTextures(carpetaTex);
        AssetDatabase.Refresh();

        Texture2D[] texturas = AssetDatabase.FindAssets("t:Texture2D", new[] { carpetaTex })
            .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(t => t != null)
            .ToArray();
        Debug.Log(nombre + ": " + texturas.Length + " texturas extraídas.");

        // Los mapas de normales se marcan como tales, y todas las texturas se reducen a 1024 px
        // (con muchas personas, las de 4K pesarían demasiado en la tarjeta gráfica).
        foreach (Texture2D t in texturas)
        {
            TextureImporter ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
            if (ti == null)
            {
                continue;
            }
            bool cambio = false;
            if (t.name.Contains("Normal") && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                cambio = true;
            }
            if (ti.maxTextureSize > 1024)
            {
                ti.maxTextureSize = 1024;
                cambio = true;
            }
            if (cambio)
            {
                ti.SaveAndReimport();
            }
        }

        // 2) Un material de URP por cada material del FBX, con su textura.
        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        Material[] originales = AssetDatabase.LoadAllAssetsAtPath(rutaFbx).OfType<Material>().ToArray();
        Debug.Log(nombre + ": " + originales.Length + " materiales en el FBX.");

        // Si el FBX ya tiene sus materiales reemplazados (de una pasada anterior), se completan las
        // texturas directamente en esos archivos .mat, que se llaman "<Personaje>_<materialOriginal>".
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Carpeta + "/Materiales" }))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null || !m.name.StartsWith(nombre + "_"))
            {
                continue;
            }
            string orig = m.name.Substring(nombre.Length + 1);
            Texture2D c = BuscarTextura(texturas, orig, "Diffuse");
            Texture2D n = BuscarTextura(texturas, orig, "Normal");
            m.SetColor("_BaseColor", Color.white);
            if (c != null) { m.SetTexture("_BaseMap", c); }
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            Debug.Log("  [archivo] " + m.name + " → diffuse: " + (c != null ? c.name : "NINGUNA"));
        }
        AssetDatabase.SaveAssets();

        foreach (Material original in originales)
        {
            Texture2D color = BuscarTextura(texturas, original.name, "Diffuse");
            Texture2D normal = BuscarTextura(texturas, original.name, "Normal");

            Material nuevo = new Material(urp);
            nuevo.name = nombre + "_" + original.name;
            nuevo.SetColor("_BaseColor", Color.white);
            if (color != null)
            {
                nuevo.SetTexture("_BaseMap", color);
            }
            if (normal != null)
            {
                nuevo.SetTexture("_BumpMap", normal);
                nuevo.EnableKeyword("_NORMALMAP");
            }
            nuevo.SetFloat("_Metallic", 0f);
            nuevo.SetFloat("_Smoothness", 0.25f);

            string ruta = Carpeta + "/Materiales/" + nuevo.name + ".mat";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(nuevo, ruta);

            // El FBX usará este material en lugar del suyo.
            importador.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), original.name), nuevo);
            Debug.Log("  " + original.name + " → diffuse: " + (color != null ? color.name : "NINGUNA"));
        }

        importador.SaveAndReimport();
    }

    // Busca la textura de un tipo ("Diffuse", "Normal") que pertenece a ese material.
    static Texture2D BuscarTextura(Texture2D[] texturas, string material, string tipo)
    {
        Texture2D[] delTipo = texturas.Where(t => t.name.Contains(tipo)).ToArray();
        Texture2D exacta = delTipo.FirstOrDefault(t => t.name.StartsWith(material));
        if (exacta != null)
        {
            return exacta;
        }
        // Materiales como "Bodymat" o "Hairmat" con texturas "Remy_Body_Diffuse": se compara la palabra clave.
        string clave = material.ToLower().Replace("_mat", "").Replace("mat", "");
        if (clave.Length >= 3)
        {
            Texture2D porClave = delTipo.FirstOrDefault(t => t.name.ToLower().Contains(clave));
            if (porClave != null)
            {
                return porClave;
            }
        }
        // Modelos tipo "Ch02": la textura _1001 es del cuerpo y la _1002 del pelo.
        string numero = material.ToLower().Contains("hair") ? "_1002_" : "_1001_";
        Texture2D porNumero = delTipo.FirstOrDefault(t => t.name.Contains(numero))
                              ?? delTipo.FirstOrDefault(t => t.name.Contains("_1001_"));
        if (porNumero != null)
        {
            return porNumero;
        }
        // Si los nombres no coinciden del todo, prueba con una textura cuyo prefijo esté contenido en el material.
        Texture2D parcial = delTipo.FirstOrDefault(t => material.Contains(t.name.Substring(0, Mathf.Max(1, t.name.LastIndexOf('_')))));
        if (parcial != null)
        {
            return parcial;
        }
        return delTipo.Length == 1 ? delTipo[0] : null;
    }

    static void CrearCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre))
        {
            AssetDatabase.CreateFolder(padre, nombre);
        }
    }

    // El clip de animación que viene dentro de un FBX (todos se llaman "mixamo.com").
    static AnimationClip Clip(string archivo)
    {
        string ruta = Carpeta + "/Animaciones/" + archivo + ".fbx";
        return AssetDatabase.LoadAllAssetsAtPath(ruta)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    static AnimatorController CrearControlador(AnimationClip idle, AnimationClip caminar, AnimationClip correr, AnimationClip asustada, AnimationClip herida)
    {
        string ruta = Carpeta + "/PersonaAnimator.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        c.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
        c.AddParameter("Asustada", AnimatorControllerParameterType.Bool);
        c.AddParameter("Herida", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine maquina = c.layers[0].stateMachine;

        // Estado normal: según la velocidad mezcla quieta, caminar y correr.
        AnimatorState loco = c.CreateBlendTreeInController("Locomocion", out BlendTree arbol);
        arbol.blendType = BlendTreeType.Simple1D;
        arbol.blendParameter = "Velocidad";
        arbol.useAutomaticThresholds = false;
        arbol.AddChild(idle, 0f);
        arbol.AddChild(caminar, 1.4f);
        arbol.AddChild(correr, 4.2f);

        // Estado herida: la persona que rescatas camina cojeando.
        AnimatorState heridaEstado = c.CreateBlendTreeInController("Herida", out BlendTree arbolH);
        arbolH.blendType = BlendTreeType.Simple1D;
        arbolH.blendParameter = "Velocidad";
        arbolH.useAutomaticThresholds = false;
        arbolH.AddChild(idle, 0f);
        arbolH.AddChild(herida, 1.2f);
        arbolH.AddChild(herida, 4f);

        // Estado asustada: atrapadas y desorientada.
        AnimatorState susto = maquina.AddState("Asustada");
        susto.motion = asustada;

        maquina.defaultState = loco;

        Conectar(loco, susto, "Asustada", true);
        Conectar(susto, loco, "Asustada", false);
        Conectar(loco, heridaEstado, "Herida", true);
        Conectar(heridaEstado, loco, "Herida", false);

        EditorUtility.SetDirty(c);
        return c;
    }

    static void Conectar(AnimatorState de, AnimatorState a, string parametro, bool valor)
    {
        AnimatorStateTransition t = de.AddTransition(a);
        t.hasExitTime = false;
        t.duration = 0.2f;
        t.AddCondition(valor ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parametro);
    }

    // La caja que envuelve todos los renderers del modelo (para medir su altura).
    static Bounds CajaDe(GameObject objeto)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(objeto.transform.position, Vector3.zero);
        }
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
        {
            b.Encapsulate(r.bounds);
        }
        return b;
    }

    static void CrearPrefab(GameObject baseP, GameObject modelo, AnimatorController controlador, string nombre)
    {
        GameObject raiz = (GameObject)PrefabUtility.InstantiatePrefab(baseP);
        PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        raiz.name = "Persona_" + nombre;

        // Se oculta la cápsula vieja y se quita el rebote (la animación ya mueve el cuerpo).
        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>())
        {
            r.enabled = false;
        }
        // La cápsula vieja también traía un collider que, aunque no se vea, empuja al jugador
        // (que usa CharacterController). Se quita: las personas no bloquean el paso.
        foreach (Collider c in raiz.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(c);
        }
        PersonaEvacuando rebote = raiz.GetComponent<PersonaEvacuando>();
        if (rebote != null)
        {
            Object.DestroyImmediate(rebote);
        }

        // El personaje de Mixamo, con el Animator.
        GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(modelo, raiz.transform);
        m.name = "Modelo";
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.identity;
        m.transform.localScale = Vector3.one;

        // Los FBX de Mixamo llegan con escalas distintas (algunos gigantes): se mide el modelo
        // y se escala para que todos midan 1.75 m, con los pies en el suelo.
        Bounds caja = CajaDe(m);
        if (caja.size.y > 0.01f)
        {
            m.transform.localScale = Vector3.one * (1.75f / caja.size.y);
            caja = CajaDe(m);
            m.transform.position += Vector3.up * (raiz.transform.position.y - caja.min.y);
            // Ajuste medido a ojo en la prueba de animaciones: con la altura calculada los pies quedaban
            // 5 cm en el aire (el modelo estaba en 0.12 y debía estar en 0.07).
            m.transform.localPosition += Vector3.down * AjusteAltura;
        }
        Debug.Log("Personaje " + nombre + ": mide " + caja.size.y.ToString("0.00") + " m de alto.");

        Animator animador = m.GetComponent<Animator>();
        if (animador == null)
        {
            animador = m.AddComponent<Animator>();
        }
        if (animador.avatar == null)
        {
            animador.avatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(modelo)).OfType<Avatar>().FirstOrDefault();
        }
        animador.runtimeAnimatorController = controlador;
        animador.applyRootMotion = false;   // el que mueve a la persona es el NavMeshAgent, no la animación

        string ruta = "Assets/Prefabs/Persona_" + nombre + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        Object.DestroyImmediate(raiz);
    }
}
