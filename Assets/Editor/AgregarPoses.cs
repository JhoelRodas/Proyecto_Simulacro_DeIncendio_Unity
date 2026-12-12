using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Agrega al Animator de las personas las poses nuevas (animaciones gratuitas de Quaternius, CC0):
//   Pose 1 = brazos cruzados (preocupada), 2 = llamando por teléfono, 3 = hablando, 4 = festejo (baile).
// Se controla con el parámetro entero "Pose" (0 = ninguna). Se puede ejecutar varias veces.
// Menú: FICCT → 17 - Agregar poses (preocupación y festejo) al Animator. Antes hay que ejecutar el 16.
public static class AgregarPoses
{
    const string RutaControlador = "Assets/Personajes/PersonaAnimator.controller";

    //[MenuItem("FICCT/17 - Agregar poses (preocupación y festejo) al Animator")]
    static void Agregar()
    {
        AnimatorController c = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaControlador);
        if (c == null) { Debug.LogError("No encuentro " + RutaControlador + ". Ejecuta antes el menú FICCT → 7."); return; }

        if (!c.parameters.Any(p => p.name == "Pose")) { c.AddParameter("Pose", AnimatorControllerParameterType.Int); }
        AnimatorStateMachine maquina = c.layers[0].stateMachine;
        AnimatorState loco = maquina.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomocion");
        if (loco == null) { Debug.LogError("El controlador no tiene el estado Locomocion."); return; }

        string[] clips = { "Terrified", "Idle_TalkingPhone_Loop", "Idle_Talking_Loop", "Dance_Loop", "Idle_No_Loop" };
        string[] estados = { "Pose_Preocupada", "Pose_Telefono", "Pose_Hablando", "Pose_Festejo", "Pose_Negando" };
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = Buscar(clips[i]);
            if (clip == null) { Debug.LogWarning("No encuentro la animación " + clips[i]); continue; }

            AnimatorState viejo = maquina.states.Select(s => s.state).FirstOrDefault(s => s.name == estados[i]);
            if (viejo != null) { maquina.RemoveState(viejo); }

            AnimatorState e = maquina.AddState(estados[i]);
            e.motion = clip;

            AnimatorStateTransition ida = loco.AddTransition(e);
            ida.hasExitTime = false;
            ida.duration = 0.35f;
            ida.AddCondition(AnimatorConditionMode.Equals, i + 1, "Pose");

            AnimatorStateTransition vuelta = e.AddTransition(loco);
            vuelta.hasExitTime = false;
            vuelta.duration = 0.3f;
            vuelta.AddCondition(AnimatorConditionMode.NotEqual, i + 1, "Pose");
        }

        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        Debug.Log("Poses agregadas al Animator de las personas.");
    }

    static AnimationClip Buscar(string nombre)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Personajes/Quaternius", "Assets/Personajes/Animaciones" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            bool porArchivo = System.IO.Path.GetFileNameWithoutExtension(ruta) == nombre;   // los FBX de Mixamo: el clip se llama como el archivo
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__preview__") && (porArchivo || a.name.EndsWith("|" + nombre)));
            if (clip != null) { return clip; }
        }
        return null;
    }
}
