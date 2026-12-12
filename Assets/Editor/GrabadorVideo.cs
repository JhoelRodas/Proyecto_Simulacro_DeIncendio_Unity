using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

// Graba la vista del juego (Game view) en un MP4 usando Unity Recorder. Se maneja desde el puente: "grabar" y "detener".
public static class GrabadorVideo
{
    static RecorderController controlador;

    public static string Iniciar(string nombre)
    {
        if (!EditorApplication.isPlaying) { return "NO: solo en Play"; }
        if (controlador != null && controlador.IsRecording()) { return "NO: ya se está grabando"; }

        RecorderControllerSettings ajustes = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        MovieRecorderSettings video = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        video.name = "Simulacro";
        video.Enabled = true;
        video.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
        };
        video.CaptureAudio = true;
        video.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        video.OutputFile = "Grabaciones/" + nombre;
        ajustes.AddRecorderSettings(video);
        ajustes.SetRecordModeToManual();
        ajustes.FrameRate = 30f;

        controlador = new RecorderController(ajustes);
        controlador.PrepareRecording();
        controlador.StartRecording();
        return "OK grabando en Grabaciones/" + nombre + ".mp4";
    }

    public static string Detener()
    {
        if (controlador == null || !controlador.IsRecording()) { return "NO: no se está grabando"; }
        controlador.StopRecording();
        return "OK grabación detenida";
    }
}
