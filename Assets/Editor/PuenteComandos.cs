using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// PUENTE DE COMANDOS: permite controlar el editor desde fuera (por ejemplo, un agente de línea de comandos)
// sin hacer clic. Cada medio segundo revisa si existe  Temp/ficct_comando.txt ; si existe, ejecuta sus
// líneas, lo borra y escribe  Temp/ficct_resultado.txt  con lo que pasó (incluidos los mensajes de la consola).
//
// Órdenes (una por línea):
//   refresh                      recarga archivos y compila scripts
//   menu <ruta>                  ejecuta una opción de menú, por ejemplo: menu FICCT/12 - Luces ...
//   guardar                      guarda la escena abierta
//   play / stop                  entra o sale del modo Play
//   estado                       informa si está en Play, compilando, y la escena abierta
//   captura <ruta.png>           foto de la cámara principal (en Play) o de la vista Scene (si no)
//   pantalla <ruta.png>          foto de la ventana Game completa (con el HUD); solo en Play
//   teletransportar x y z [giro [inclinacion]] mueve al jugador (solo en Play); giro = grados hacia dónde mira
//   emergencia                   dispara la alarma ya (solo en Play)
// No actúa si hay errores de compilación (Unity no carga el script en ese caso).
[InitializeOnLoad]
public static class PuenteComandos
{
    static readonly string Raiz = Directory.GetParent(Application.dataPath).FullName;
    static readonly string ArchivoComando = Path.Combine(Raiz, "Temp", "ficct_comando.txt");
    static readonly string ArchivoResultado = Path.Combine(Raiz, "Temp", "ficct_resultado.txt");

    static double proximaRevision;
    static readonly List<string> mensajes = new List<string>();

    static PuenteComandos()
    {
        EditorApplication.update += Revisar;
    }

    static void Revisar()
    {
        if (EditorApplication.timeSinceStartup < proximaRevision)
        {
            return;
        }
        proximaRevision = EditorApplication.timeSinceStartup + 0.5;

        if (!File.Exists(ArchivoComando) || EditorApplication.isCompiling)
        {
            return;
        }

        string[] lineas;
        try
        {
            lineas = File.ReadAllLines(ArchivoComando);
            File.Delete(ArchivoComando);   // se borra ANTES de ejecutar, para no repetirlo tras recargar scripts
        }
        catch (IOException)
        {
            return;   // el archivo aún se está escribiendo; se reintenta
        }

        var resultado = new StringBuilder();
        mensajes.Clear();
        Application.logMessageReceived += GuardarMensaje;
        try
        {
            foreach (string cruda in lineas)
            {
                string linea = cruda.Trim();
                if (linea.Length == 0) { continue; }
                resultado.AppendLine("> " + linea);
                try
                {
                    resultado.AppendLine(Ejecutar(linea));
                }
                catch (Exception e)
                {
                    resultado.AppendLine("ERROR: " + e.Message);
                }
            }
        }
        finally
        {
            Application.logMessageReceived -= GuardarMensaje;
        }

        if (mensajes.Count > 0)
        {
            resultado.AppendLine("--- Console ---");
            foreach (string m in mensajes) { resultado.AppendLine(m); }
        }
        File.WriteAllText(ArchivoResultado, resultado.ToString());
    }

    static void GuardarMensaje(string texto, string traza, LogType tipo)
    {
        string prefijo = tipo == LogType.Error || tipo == LogType.Exception ? "[ERROR] " : tipo == LogType.Warning ? "[AVISO] " : "";
        mensajes.Add(prefijo + texto);
    }

    static string Ejecutar(string linea)
    {
        int espacio = linea.IndexOf(' ');
        string orden = (espacio < 0 ? linea : linea.Substring(0, espacio)).ToLowerInvariant();
        string argumento = espacio < 0 ? "" : linea.Substring(espacio + 1).Trim();

        switch (orden)
        {
            case "refresh":
                AssetDatabase.Refresh();
                return "OK refresh (si hay scripts nuevos, Unity compila ahora)";

            case "menu":
                if (EditorApplication.isPlaying) { return "NO: sal del modo Play primero (los cambios se perderían)"; }
                return EditorApplication.ExecuteMenuItem(argumento) ? "OK menú ejecutado" : "NO: no existe el menú '" + argumento + "'";

            case "guardar":
                if (EditorApplication.isPlaying) { return "NO: sal del modo Play primero"; }
                AssetDatabase.SaveAssets();   // también los datos del NavMesh y los materiales
                return EditorSceneManager.SaveOpenScenes() ? "OK escena guardada" : "NO se pudo guardar";

            case "play":
                EditorApplication.isPlaying = true;
                return "OK entrando en Play";

            case "stop":
                EditorApplication.isPlaying = false;
                return "OK saliendo de Play";

            case "estado":
                return "Play=" + EditorApplication.isPlaying + " Compilando=" + EditorApplication.isCompiling +
                       " Escena=" + EditorSceneManager.GetActiveScene().name +
                       (EditorApplication.isPlaying ? " Tiempo=" + Time.timeSinceLevelLoad.ToString("0.0") + "s" : "");

            case "captura":
                return Capturar(argumento);

            case "personas":
                return Personas();

            case "bloque":
                return Bloque(argumento);

            case "vista":
                return Vista(argumento);

            case "tecla":
                return PuenteEntradas.Tecla(argumento);

            case "raton":
                return PuenteEntradas.Raton(argumento);

            case "festejo":
                PersonaSimulacro.ForzarFestejo = true;
                return "OK las personas salvadas festejan";

            case "velocidad":
                if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
                Time.timeScale = float.Parse(argumento.Trim(), System.Globalization.CultureInfo.InvariantCulture);
                return "OK velocidad del juego x" + Time.timeScale;

            case "grabar":
                return GrabadorVideo.Iniciar(argumento.Trim().Length > 0 ? argumento.Trim() : "simulacro");

            case "detener":
                return GrabadorVideo.Detener();

            case "juego":
                return PuenteEntradas.Juego();

            case "pantalla":
                if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
                Directory.CreateDirectory(Path.GetDirectoryName(argumento));
                ScreenCapture.CaptureScreenshot(argumento);
                return "OK pantalla solicitada (el archivo aparece en un instante): " + argumento;

            case "teletransportar":
                return Teletransportar(argumento);

            case "emergencia":
                if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
                GestorEmergencia g = UnityEngine.Object.FindFirstObjectByType<GestorEmergencia>();
                if (g == null) { return "NO: no hay GestorEmergencia"; }
                g.IniciarEmergencia();
                return "OK alarma disparada";

            default:
                return "NO: orden desconocida '" + orden + "'";
        }
    }

    // Foto de la cámara principal (en Play) o de la vista Scene. No depende de qué ventana esté al frente.
    static string Capturar(string ruta)
    {
        Camera cam = EditorApplication.isPlaying ? Camera.main : null;
        if (cam == null && SceneView.lastActiveSceneView != null)
        {
            cam = SceneView.lastActiveSceneView.camera;
        }
        if (cam == null) { return "NO: no hay cámara"; }

        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        var rt = new RenderTexture(1280, 720, 24);
        RenderTexture anterior = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = anterior;

        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        return "OK captura de '" + cam.name + "' en " + ruta;
    }

    // bloque x y z [x2 z2]: coloca un bloque del jugador (o una fila de bloques en X, de x a x2, y/z fijos).
    static string Bloque(string argumento)
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        var cb = UnityEngine.Object.FindFirstObjectByType<ConstructorBloques>();
        if (cb == null) { return "NO: el Jugador no tiene ConstructorBloques (menú 15)"; }
        string[] p = argumento.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length < 3) { return "NO: uso: bloque x y z [xFinal]"; }
        var c = System.Globalization.CultureInfo.InvariantCulture;
        float x = float.Parse(p[0], c), y = float.Parse(p[1], c), z = float.Parse(p[2], c);
        float xf = p.Length >= 4 ? float.Parse(p[3], c) : x;
        int n = 0;
        for (float xi = x; xi <= xf + 0.01f; xi += 1f) { cb.ColocarEn(new Vector3(xi, y, z)); n++; }
        return "OK " + n + " bloque(s) colocado(s)";
    }

    // personas: una línea por persona (estado, tipo, posición, velocidad, ruta) y un resumen por estado.
    static string Personas()
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        var sb = new StringBuilder();
        var conteo = new Dictionary<string, int>();
        int quietas = 0;
        foreach (PersonaSimulacro p in PersonaSimulacro.Todas)
        {
            var agente = p.GetComponent<UnityEngine.AI.NavMeshAgent>();
            string estado = p.Estado.ToString();
            conteo[estado] = (conteo.ContainsKey(estado) ? conteo[estado] : 0) + 1;
            float v = agente != null ? agente.velocity.magnitude : 0f;
            string ruta = agente == null ? "-" : agente.pathStatus + (agente.hasPath ? " resta=" + agente.remainingDistance.ToString("0.0") : " sinRuta");
            if (p.Estado == EstadoPersona.Evacuando && v < 0.1f) { quietas++; }
            Vector3 pos = p.transform.position;
            sb.AppendLine(p.name + " (P" + p.piso + ") | " + estado + " | " + p.tipo + " | pos=(" + pos.x.ToString("0.0") + "," + pos.y.ToString("0.0") + "," + pos.z.ToString("0.0") + ") vel=" + v.ToString("0.0") + " | " + ruta + (agente != null ? " desired=" + agente.desiredVelocity.magnitude.ToString("0.0") + " stopped=" + agente.isStopped + " pending=" + agente.pathPending + " speed=" + agente.speed.ToString("0.0") + " destino=" + agente.destination.ToString("0.0") + " enNavMesh=" + agente.isOnNavMesh : ""));
        }
        sb.AppendLine("RESUMEN: " + string.Join(", ", conteo) + " | evacuando sin moverse=" + quietas + " | cambiosDeRuta=" + PersonaSimulacro.CambiosDeRuta + " | derrumbe=" + RutaBloqueada.Activa);
        return sb.ToString();
    }

    // vista <ruta.png> x y z rotX rotY [fov]: foto desde un punto cualquiera (por ejemplo, aérea: rotX = 90 mira hacia abajo).
    static string Vista(string argumento)
    {
        string[] p = argumento.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length < 6) { return "NO: uso: vista <ruta.png> x y z rotX rotY [fov]"; }
        var c = System.Globalization.CultureInfo.InvariantCulture;
        float N(int i) { return float.Parse(p[i], c); }

        var go = new GameObject("VistaTemporal");
        try
        {
            Camera cam = go.AddComponent<Camera>();
            cam.transform.position = new Vector3(N(1), N(2), N(3));
            cam.transform.rotation = Quaternion.Euler(N(4), N(5), 0f);
            cam.fieldOfView = p.Length >= 7 ? N(6) : 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;

            Directory.CreateDirectory(Path.GetDirectoryName(p[0]));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(p[0], tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
        return "OK vista guardada en " + p[0];
    }

    static string Teletransportar(string argumento)
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        string[] p = argumento.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length < 3) { return "NO: uso: teletransportar x y z [giro]"; }
        var c = System.Globalization.CultureInfo.InvariantCulture;
        Vector3 pos = new Vector3(float.Parse(p[0], c), float.Parse(p[1], c), float.Parse(p[2], c));

        ControladorPrimeraPersona jugador = UnityEngine.Object.FindFirstObjectByType<ControladorPrimeraPersona>();
        if (jugador == null) { return "NO: no hay jugador"; }
        jugador.Teletransportar(pos);
        if (p.Length >= 4)
        {
            jugador.Orientar(float.Parse(p[3], c), p.Length >= 5 ? float.Parse(p[4], c) : 0f);   // giro y, si se da, inclinación (+ = hacia abajo)
        }
        return "OK jugador en " + pos;
    }
}
