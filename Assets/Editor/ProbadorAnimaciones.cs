using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

// Menú FICCT → 9: arma un personaje de prueba que reproduce todas las animaciones disponibles.
public static class ProbadorAnimaciones
{
    // nombre del estado → velocidad de desplazamiento (m/s)
    static readonly (string archivo, float velocidad)[] Lista =
    {
        ("Idle", 0f), ("StartWalking", 1.3f), ("Walking", 1.4f), ("WalkingTurn180", 0f),
        ("InjuredWalking", 1.0f), ("Running", 4f), ("Terrified", 0f), ("Sitting", 0f), ("Sitting2", 0f)
    };

    [MenuItem("FICCT/9 - Probar animaciones (un personaje)")]
    static void Crear()
    {
        ImportadorPersonajes.ActivarBucles();

        foreach (string n in new[] { "Desfile", "PruebaAnimaciones" })
        {
            GameObject viejo = GameObject.Find(n);
            if (viejo != null) { Object.DestroyImmediate(viejo); }
        }

        // Controlador de prueba: un estado por animación, sin transiciones (se cambia por código).
        string rutaCtrl = "Assets/Personajes/PruebaAnimaciones.controller";
        AssetDatabase.DeleteAsset(rutaCtrl);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(rutaCtrl);
        var estados = new System.Collections.Generic.List<string>();
        var vels = new System.Collections.Generic.List<float>();
        foreach (var (archivo, vel) in Lista)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Personajes/Animaciones/" + archivo + ".fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip == null)
            {
                Debug.LogWarning("Animación no encontrada: " + archivo);
                continue;
            }
            AnimatorState e = ctrl.layers[0].stateMachine.AddState(archivo);
            e.motion = clip;
            estados.Add(archivo);
            vels.Add(vel);
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Persona_Ch03.prefab");
        GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        p.name = "PruebaAnimaciones";
        foreach (PersonaSimulacro s in p.GetComponentsInChildren<PersonaSimulacro>()) { Object.DestroyImmediate(s); }
        foreach (NavMeshAgent a in p.GetComponentsInChildren<NavMeshAgent>()) { Object.DestroyImmediate(a); }

        Animator anim = p.GetComponentInChildren<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;

        // Recorrido: parte del lobby y avanza en sentido -Z (de izquierda a derecha para el jugador que mira a +X).
        // Se apoya en el suelo real: se lanza un rayo hacia abajo para saber a qué altura está.
        float suelo = 0.1f;
        if (Physics.Raycast(new Vector3(9f, 2f, 14f), Vector3.down, out RaycastHit golpe, 5f))
        {
            suelo = golpe.point.y;
        }
        p.transform.position = new Vector3(9f, suelo, 14f);
        p.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        GameObject cartel = new GameObject("Cartel");
        cartel.transform.SetParent(p.transform);
        cartel.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        TextMesh tm = cartel.AddComponent<TextMesh>();
        tm.fontSize = 48;
        tm.characterSize = 0.07f;
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.yellow;

        PruebaAnimaciones pa = p.AddComponent<PruebaAnimaciones>();
        pa.animador = anim;
        pa.modelo = anim.transform;   // el Animator está en el modelo 3D
        pa.cartel = tm;
        pa.estados = estados.ToArray();
        pa.velocidades = vels.ToArray();

        Debug.Log("Prueba de animaciones lista: " + string.Join(" → ", estados));
    }
}
