using System.Linq;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Entradas simuladas para las pruebas automáticas (las usa el puente de comandos):
//   tecla <Tecla> [segundos]        mantiene una tecla pulsada (por ejemplo: tecla E 0.3   o   tecla C 5)
//   raton <izq|der> [segundos]      mantiene un botón del ratón
//   juego                           informa del estado del simulacro (salvadas, rescates, misión, vida, fuegos...)
// Son entradas reales del Input System: el juego las ve igual que si las hiciera una persona.
[InitializeOnLoad]
public static class PuenteEntradas
{
    static readonly Dictionary<Key, double> teclas = new Dictionary<Key, double>();
    static readonly Dictionary<int, double> botones = new Dictionary<int, double>();   // 0 izq, 1 der
    static bool habiaEntradas;

    static PuenteEntradas()
    {
        EditorApplication.update += Enviar;
    }

    public static string Tecla(string argumento)
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        string[] p = argumento.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length < 1 || !Enum.TryParse(p[0], true, out Key tecla)) { return "NO: tecla desconocida (ejemplos: E, C, G, B, R, X, W, LeftShift)"; }
        float seg = p.Length >= 2 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 0.25f;
        PermitirEntradas();
        teclas[tecla] = EditorApplication.timeSinceStartup + seg;
        return "OK tecla " + tecla + " pulsada " + seg + " s";
    }

    public static string Raton(string argumento)
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        string[] p = argumento.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length < 1) { return "NO: uso: raton izq|der [segundos]"; }
        int b = p[0].StartsWith("d") ? 1 : 0;
        float seg = p.Length >= 2 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 0.25f;
        PermitirEntradas();
        botones[b] = EditorApplication.timeSinceStartup + seg;
        return "OK botón " + (b == 0 ? "izquierdo" : "derecho") + " pulsado " + seg + " s";
    }

    // Que el juego reciba las entradas aunque la ventana Game no tenga el foco.
    static void PermitirEntradas()
    {
        try
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }
        catch (Exception) { }
    }

    static void Enviar()
    {
        if (!EditorApplication.isPlaying)
        {
            teclas.Clear();
            botones.Clear();
            habiaEntradas = false;
            return;
        }
        double ahora = EditorApplication.timeSinceStartup;
        var vencidas = new List<Key>();
        foreach (var kv in teclas) { if (kv.Value < ahora) { vencidas.Add(kv.Key); } }
        foreach (Key k in vencidas) { teclas.Remove(k); }
        var botonesVencidos = new List<int>();
        foreach (var kv in botones) { if (kv.Value < ahora) { botonesVencidos.Add(kv.Key); } }
        foreach (int b in botonesVencidos) { botones.Remove(b); }

        bool hay = teclas.Count > 0 || botones.Count > 0;
        if (!hay && !habiaEntradas) { return; }   // nada que enviar
        habiaEntradas = hay;

        if (Keyboard.current != null)
        {
            var pulsadas = new List<Key>(teclas.Keys);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(pulsadas.ToArray()));
        }
        if (Mouse.current != null)
        {
            var estado = new MouseState();
            if (botones.ContainsKey(0)) { estado = estado.WithButton(MouseButton.Left); }
            if (botones.ContainsKey(1)) { estado = estado.WithButton(MouseButton.Right); }
            InputSystem.QueueStateEvent(Mouse.current, estado);
        }
    }

    public static string Juego()
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        var sb = new StringBuilder();
        GestorSimulacro g = UnityEngine.Object.FindFirstObjectByType<GestorSimulacro>();
        if (g != null)
        {
            sb.AppendLine("Simulacro: alarma=" + g.EmergenciaActiva + " tiempo=" + g.Tiempo.ToString("0.0") + "s salvadas=" + g.Salvadas + "/" + g.Total +
                          " rescatadas=" + g.Rescatadas + " misionExtra=" + g.MisionExtraHecha + " terminado=" + g.Terminado +
                          (g.Terminado ? " exito=" + g.Exito + " motivo='" + g.Motivo + "'" : ""));
        }
        SaludJugador s = UnityEngine.Object.FindFirstObjectByType<SaludJugador>();
        ControladorPrimeraPersona c = UnityEngine.Object.FindFirstObjectByType<ControladorPrimeraPersona>();
        Extintor e = UnityEngine.Object.FindFirstObjectByType<Extintor>();
        if (s != null) { sb.AppendLine("Jugador: vida=" + s.Vida.ToString("0.0") + " derrotado=" + s.Derrotado + (c != null ? " pos=" + c.transform.position.ToString("0.0") + " agachado=" + c.Agachado : "") + (e != null ? " extintor=" + e.Tiene : "")); }
        HumoJugador hj = UnityEngine.Object.FindFirstObjectByType<HumoJugador>();
        if (hj != null) { sb.AppendLine("Humo: dano/s=" + hj.DanoPorSegundo.ToString("0.00") + " velo=" + hj.Velo.ToString("0.00") + (SistemaFuego.Instancia != null && c != null ? " densidadAqui=" + SistemaFuego.Instancia.HumoEn(c.transform.position).ToString("0.00") : "")); }
        int encendidos = 0, apagados = 0;
        foreach (Fuego f in Fuego.Todos) { if (f.Apagado) { apagados++; } else if (f.Encendido) { encendidos++; } }
        sb.AppendLine("Bloques del jugador colocados: " + UnityEngine.Object.FindObjectsByType<BloqueJugador>(FindObjectsSortMode.None).Length);
        sb.AppendLine("Voces: sonando=" + UnityEngine.Object.FindObjectsByType<VocesPersona>(FindObjectsSortMode.None).Count(v => v.GetComponent<AudioSource>().isPlaying) + " de " + UnityEngine.Object.FindObjectsByType<VocesPersona>(FindObjectsSortMode.None).Length + " personas con voz");
        {
            var alt = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(a => a.name.StartsWith("Altavoz_alarma")).ToArray();
            var lis = UnityEngine.Object.FindFirstObjectByType<AudioListener>();
            float suma = 0f;
            if (lis != null) { foreach (var a in alt) { float d = Vector3.Distance(lis.transform.position, a.transform.position); suma += a.volume * Mathf.Clamp01(a.minDistance / Mathf.Max(d, a.minDistance)) * (d > a.maxDistance ? 0f : 1f); } }
            sb.AppendLine("Sirena: altavoces sonando=" + alt.Count(a => a.isPlaying) + " de " + alt.Length + " vol_que_oye_el_jugador=" + suma.ToString("0.00"));
        }
        sb.AppendLine("Fuegos: encendidos=" + encendidos + " apagados=" + apagados + " total=" + Fuego.Todos.Count);
        var fu = new List<string>();
        foreach (Fuego f in Fuego.Todos) { fu.Add(f.name + (f.Apagado ? "[apagado]" : f.Encendido ? "[arde]" : "[inactivo]") + f.transform.position.ToString("0.0")); }
        sb.AppendLine("Fuegos en: " + string.Join(" | ", fu));
        var ex = new List<string>();
        foreach (ExtintorRecogible x in ExtintorRecogible.Todos) { ex.Add(x.transform.position.ToString("0.0")); }
        sb.AppendLine("Extintores en el suelo/pared: " + string.Join(" | ", ex));
        var mision = new List<string>();
        foreach (PuntoMision m in PuntoMision.Todos) { mision.Add(m.descripcion + (m.Completado ? " [HECHA]" : " [pendiente]") + " en " + m.transform.position.ToString("0.0")); }
        sb.AppendLine("Misiones: " + string.Join(" | ", mision));
        return sb.ToString();
    }
}
