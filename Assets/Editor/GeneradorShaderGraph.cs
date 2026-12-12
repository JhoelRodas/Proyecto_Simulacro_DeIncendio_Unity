using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Menú FICCT → 13: escribe el Shader Graph "SG_Emergencia" (archivo .shadergraph) con todos sus nodos y conexiones.
//
// El Shader Graph recibe un número "Estado" (0 = normal, 1 = emergencia, 2 = salida bloqueada) y calcula el color:
//   A = saturate(Estado)            →  0 en normal, 1 desde la emergencia
//   B = saturate(Estado − Umbral)   →  1 solo cuando está bloqueada (Umbral = 1)
//   color  = lerp( lerp(ColorNormal, ColorEmergencia, A), ColorBloqueada, B )
//   pulso  = sin(Tiempo × Velocidad) × Amplitud + Base        (oscila entre 0.3 y 1)
//   pulso2 = lerp(1, pulso, A)      →  en normal no pulsa; en emergencia sí
//   Base Color = color × pulso2 × Intensidad
public static class GeneradorShaderGraph
{
    const string Ruta = "Assets/Shaders/SG_Emergencia.shadergraph";

    class Nodo { public string clave, tipo, id; public float x, y; public string propiedad; }
    class Propiedad { public string clave, nombre, referencia, id, tipo; public float valor; public Color color; }

    static readonly List<string> objetos = new List<string>();
    static readonly Dictionary<string, Nodo> nodos = new Dictionary<string, Nodo>();
    static readonly Dictionary<string, Propiedad> props = new Dictionary<string, Propiedad>();
    static readonly List<string> aristas = new List<string>();
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    static string Id() { return Guid.NewGuid().ToString("N"); }
    static string F(float v) { return v.ToString("0.0###", C); }

    [MenuItem("FICCT/13 - Crear Shader Graph SG_Emergencia")]
    static void Crear()
    {
        objetos.Clear(); nodos.Clear(); props.Clear(); aristas.Clear();

        // ---- Propiedades (se ven en el Inspector del material) ----
        Prop("estado", "Estado", "_Estado", 0f);
        Prop("umbral", "UmbralBloqueada", "_UmbralBloqueada", 1f);
        PropColor("cNormal", "ColorNormal", "_ColorNormal", new Color(0.12f, 0.8f, 0.25f, 1f));
        PropColor("cEmerg", "ColorEmergencia", "_ColorEmergencia", new Color(0.1f, 1f, 0.3f, 1f));
        PropColor("cBloq", "ColorBloqueada", "_ColorBloqueada", new Color(1f, 0.08f, 0.04f, 1f));
        Prop("vel", "VelocidadPulso", "_VelocidadPulso", 6f);
        Prop("amp", "AmplitudPulso", "_AmplitudPulso", 0.35f);
        Prop("baseP", "BasePulso", "_BasePulso", 0.65f);
        Prop("inten", "Intensidad", "_Intensidad", 1.6f);

        // ---- Nodos ----
        N("pEstado", "Property", -1500, 0, "estado");
        N("pUmbral", "Property", -1500, 160, "umbral");
        N("pNormal", "Property", -1100, 330, "cNormal");
        N("pEmerg", "Property", -1100, 420, "cEmerg");
        N("pBloq", "Property", -700, 520, "cBloq");
        N("pVel", "Property", -1500, 640, "vel");
        N("pAmp", "Property", -1100, 760, "amp");
        N("pBase", "Property", -900, 860, "baseP");
        N("pInten", "Property", -300, 700, "inten");

        N("satA", "Saturate", -1250, 0);                 // A
        N("resta", "Subtract", -1250, 160);              // Estado - Umbral
        N("satB", "Saturate", -1050, 160);               // B
        N("lerp1", "Lerp", -900, 330);                   // normal → emergencia
        N("lerp2", "Lerp", -500, 420);                   // → bloqueada
        N("tiempo", "Time", -1500, 540);
        N("mulT", "Multiply", -1250, 600);               // Tiempo × Velocidad
        N("seno", "Sine", -1100, 600);
        N("mulA", "Multiply", -900, 700);                // × Amplitud
        N("suma", "Add", -700, 740);                     // + Base = pulso
        N("lerp3", "Lerp", -500, 640);                   // 1 → pulso según A
        N("mulC", "Multiply", -300, 480);                // color × pulso2
        N("mulI", "Multiply", -120, 560);                // × Intensidad

        // ---- Conexiones (nodo salida, ranura salida → nodo entrada, ranura entrada) ----
        E("pEstado", 0, "satA", 0);
        E("pEstado", 0, "resta", 0);
        E("pUmbral", 0, "resta", 1);
        E("resta", 2, "satB", 0);
        E("pNormal", 0, "lerp1", 0);
        E("pEmerg", 0, "lerp1", 1);
        E("satA", 1, "lerp1", 2);
        E("lerp1", 3, "lerp2", 0);
        E("pBloq", 0, "lerp2", 1);
        E("satB", 1, "lerp2", 2);
        E("tiempo", 0, "mulT", 0);
        E("pVel", 0, "mulT", 1);
        E("mulT", 2, "seno", 0);
        E("seno", 1, "mulA", 0);
        E("pAmp", 0, "mulA", 1);
        E("mulA", 2, "suma", 0);
        E("pBase", 0, "suma", 1);
        E("pUmbral", 0, "lerp3", 0);    // el "1" (Umbral vale 1) sirve como punto de partida del pulso
        E("suma", 2, "lerp3", 1);
        E("satA", 1, "lerp3", 2);
        E("lerp2", 3, "mulC", 0);
        E("lerp3", 3, "mulC", 1);
        E("mulC", 2, "mulI", 0);
        E("pInten", 0, "mulI", 1);

        // ---- Salida: Base Color ----
        string bloqueBase = Id(), ranuraBase = Id();
        string[] bloquesVertice = { "VertexDescription.Position", "VertexDescription.Normal", "VertexDescription.Tangent" };
        var idsVertice = new List<string>();
        foreach (string nombre in bloquesVertice)
        {
            string idB = Id(), idS = Id();
            idsVertice.Add(idB);
            string corto = nombre.Substring(nombre.IndexOf('.') + 1);
            string tipoSlot = corto == "Position" ? "PositionMaterialSlot" : corto == "Normal" ? "NormalMaterialSlot" : "TangentMaterialSlot";
            objetos.Add(BloqueJson(idB, nombre, idS));
            objetos.Add(SlotVec3(tipoSlot, idS, corto, corto, 1, corto == "Position" ? 0 : 0));
        }
        objetos.Add(BloqueJson(bloqueBase, "SurfaceDescription.BaseColor", ranuraBase));
        objetos.Add(SlotColor(ranuraBase));

        // Destino de la última conexión: el bloque Base Color
        aristas.Add(Arista(nodos["mulI"].id, 2, bloqueBase, 0));

        // ---- Destino (URP Unlit) ----
        string idSub = Id(), idTarget = Id(), idCat = Id();
        objetos.Add("{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget\",\n    \"m_ObjectId\": \"" + idSub + "\"\n}");
        objetos.Add("{\n    \"m_SGVersion\": 1,\n    \"m_Type\": \"UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget\",\n    \"m_ObjectId\": \"" + idTarget + "\",\n" +
                    "    \"m_Datas\": [],\n    \"m_ActiveSubTarget\": {\n        \"m_Id\": \"" + idSub + "\"\n    },\n    \"m_AllowMaterialOverride\": false,\n" +
                    "    \"m_SurfaceType\": 0,\n    \"m_ZTestMode\": 4,\n    \"m_ZWriteControl\": 0,\n    \"m_AlphaMode\": 0,\n    \"m_RenderFace\": 2,\n" +
                    "    \"m_AlphaClip\": false,\n    \"m_CastShadows\": true,\n    \"m_ReceiveShadows\": true,\n    \"m_DisableTint\": false,\n" +
                    "    \"m_AdditionalMotionVectorMode\": 0,\n    \"m_AlembicMotionVectors\": false,\n    \"m_SupportsLODCrossFade\": false,\n" +
                    "    \"m_CustomEditorGUI\": \"\",\n    \"m_SupportVFX\": false\n}");

        // Objetos de propiedades y nodos
        var idsProps = new List<string>();
        foreach (Propiedad p in props.Values)
        {
            idsProps.Add(p.id);
            objetos.Add(PropiedadJson(p));
        }
        var idsNodos = new List<string>();
        foreach (Nodo n in nodos.Values)
        {
            idsNodos.Add(n.id);
            objetos.Add(NodoJson(n));
        }
        objetos.Add("{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.ShaderGraph.CategoryData\",\n    \"m_ObjectId\": \"" + idCat + "\",\n    \"m_Name\": \"\",\n    \"m_ChildObjectList\": [\n" + Lista(idsProps, 8) + "\n    ]\n}");

        // ---- Objeto principal del grafo (va primero en el archivo) ----
        var todosNodos = new List<string>(idsNodos);
        todosNodos.AddRange(idsVertice);
        todosNodos.Add(bloqueBase);

        var g = new StringBuilder();
        g.Append("{\n    \"m_SGVersion\": 3,\n    \"m_Type\": \"UnityEditor.ShaderGraph.GraphData\",\n    \"m_ObjectId\": \"" + Id() + "\",\n");
        g.Append("    \"m_Properties\": [\n" + Lista(idsProps, 8) + "\n    ],\n    \"m_Keywords\": [],\n    \"m_Dropdowns\": [],\n");
        g.Append("    \"m_CategoryData\": [\n        {\n            \"m_Id\": \"" + idCat + "\"\n        }\n    ],\n");
        g.Append("    \"m_Nodes\": [\n" + Lista(todosNodos, 8) + "\n    ],\n    \"m_GroupDatas\": [],\n    \"m_StickyNoteDatas\": [],\n");
        g.Append("    \"m_Edges\": [\n" + string.Join(",\n", aristas) + "\n    ],\n");
        g.Append("    \"m_VertexContext\": {\n        \"m_Position\": {\n            \"x\": 0.0,\n            \"y\": 0.0\n        },\n        \"m_Blocks\": [\n" + Lista(idsVertice, 12) + "\n        ]\n    },\n");
        g.Append("    \"m_FragmentContext\": {\n        \"m_Position\": {\n            \"x\": 0.0,\n            \"y\": 200.0\n        },\n        \"m_Blocks\": [\n            {\n                \"m_Id\": \"" + bloqueBase + "\"\n            }\n        ]\n    },\n");
        g.Append("    \"m_PreviewData\": {\n        \"serializedMesh\": {\n            \"m_SerializedMesh\": \"{\\\"mesh\\\":{\\\"instanceID\\\":0}}\",\n            \"m_Guid\": \"\"\n        },\n        \"preventRotation\": false\n    },\n");
        g.Append("    \"m_Path\": \"Shader Graphs\",\n    \"m_GraphPrecision\": 1,\n    \"m_PreviewMode\": 2,\n    \"m_OutputNode\": {\n        \"m_Id\": \"\"\n    },\n    \"m_SubDatas\": [],\n");
        g.Append("    \"m_ActiveTargets\": [\n        {\n            \"m_Id\": \"" + idTarget + "\"\n        }\n    ]\n}");

        var todo = new StringBuilder();
        todo.Append(g.ToString());
        foreach (string o in objetos) { todo.Append("\n\n").Append(o); }
        todo.Append("\n");

        Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
        File.WriteAllText(Ruta, todo.ToString(), new UTF8Encoding(false));
        AssetDatabase.ImportAsset(Ruta, ImportAssetOptions.ForceUpdate);
        Debug.Log("Shader Graph escrito en " + Ruta + " (" + nodos.Count + " nodos, " + props.Count + " propiedades, " + aristas.Count + " conexiones).");
    }

    // ---------------- ayudantes ----------------
    static void Prop(string clave, string nombre, string referencia, float valor)
    {
        props[clave] = new Propiedad { clave = clave, nombre = nombre, referencia = referencia, id = Id(), tipo = "float", valor = valor };
    }

    static void PropColor(string clave, string nombre, string referencia, Color c)
    {
        props[clave] = new Propiedad { clave = clave, nombre = nombre, referencia = referencia, id = Id(), tipo = "color", color = c };
    }

    static void N(string clave, string tipo, float x, float y, string propiedad = null)
    {
        nodos[clave] = new Nodo { clave = clave, tipo = tipo, id = Id(), x = x, y = y, propiedad = propiedad };
    }

    static void E(string desde, int ranuraSalida, string hacia, int ranuraEntrada)
    {
        aristas.Add(Arista(nodos[desde].id, ranuraSalida, nodos[hacia].id, ranuraEntrada));
    }

    static string Arista(string idSalida, int ranuraSalida, string idEntrada, int ranuraEntrada)
    {
        return "        {\n            \"m_OutputSlot\": {\n                \"m_Node\": {\n                    \"m_Id\": \"" + idSalida + "\"\n                },\n                \"m_SlotId\": " + ranuraSalida +
               "\n            },\n            \"m_InputSlot\": {\n                \"m_Node\": {\n                    \"m_Id\": \"" + idEntrada + "\"\n                },\n                \"m_SlotId\": " + ranuraEntrada + "\n            }\n        }";
    }

    static string Lista(List<string> ids, int sangria)
    {
        string esp = new string(' ', sangria);
        var partes = new List<string>();
        foreach (string id in ids) { partes.Add(esp + "{\n" + esp + "    \"m_Id\": \"" + id + "\"\n" + esp + "}"); }
        return string.Join(",\n", partes);
    }

    static string PropiedadJson(Propiedad p)
    {
        string comun = "    \"m_Guid\": {\n        \"m_GuidSerialized\": \"" + Guid.NewGuid().ToString() + "\"\n    },\n    \"m_Name\": \"" + p.nombre + "\",\n" +
                       "    \"m_DefaultRefNameVersion\": 1,\n    \"m_RefNameGeneratedByDisplayName\": \"" + p.nombre + "\",\n    \"m_DefaultReferenceName\": \"" + p.referencia + "\",\n" +
                       "    \"m_OverrideReferenceName\": \"\",\n    \"m_GeneratePropertyBlock\": true,\n    \"m_UseCustomSlotLabel\": false,\n    \"m_CustomSlotLabel\": \"\",\n" +
                       "    \"m_DismissedVersion\": 0,\n    \"m_Precision\": 0,\n    \"overrideHLSLDeclaration\": false,\n    \"hlslDeclarationOverride\": 0,\n    \"m_Hidden\": false,\n";
        if (p.tipo == "float")
        {
            return "{\n    \"m_SGVersion\": 1,\n    \"m_Type\": \"UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty\",\n    \"m_ObjectId\": \"" + p.id + "\",\n" + comun +
                   "    \"m_Value\": " + F(p.valor) + ",\n    \"m_FloatType\": 0,\n    \"m_RangeValues\": {\n        \"x\": 0.0,\n        \"y\": 1.0\n    }\n}";
        }
        return "{\n    \"m_SGVersion\": 3,\n    \"m_Type\": \"UnityEditor.ShaderGraph.Internal.ColorShaderProperty\",\n    \"m_ObjectId\": \"" + p.id + "\",\n" + comun +
               "    \"m_PerRendererData\": false,\n    \"m_customAttributes\": [],\n    \"m_Value\": {\n        \"r\": " + F(p.color.r) + ",\n        \"g\": " + F(p.color.g) + ",\n        \"b\": " + F(p.color.b) +
               ",\n        \"a\": 1.0\n    },\n    \"isMainColor\": false,\n    \"m_ColorMode\": 1\n}";   // 1 = HDR
    }

    static string NodoJson(Nodo n)
    {
        string tipoCompleto = "UnityEditor.ShaderGraph." + n.tipo + "Node";
        string cabecera = "{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"" + tipoCompleto + "\",\n    \"m_ObjectId\": \"" + n.id + "\",\n    \"m_Group\": {\n        \"m_Id\": \"\"\n    },\n" +
                          "    \"m_Name\": \"" + n.tipo + "\",\n    \"m_DrawState\": {\n        \"m_Expanded\": true,\n        \"m_Position\": {\n            \"serializedVersion\": \"2\",\n            \"x\": " + F(n.x) +
                          ",\n            \"y\": " + F(n.y) + ",\n            \"width\": 140.0,\n            \"height\": 120.0\n        }\n    },\n";
        string cola = "    \"synonyms\": [],\n    \"m_Precision\": 0,\n    \"m_PreviewExpanded\": false,\n    \"m_DismissedVersion\": 0,\n    \"m_PreviewMode\": 0,\n    \"m_CustomColors\": {\n        \"m_SerializableColors\": []\n    }";

        if (n.propiedad != null)
        {
            Propiedad p = props[n.propiedad];
            string idSlot = Id();
            // La ranura de salida del nodo de propiedad (float → Vector1, color → Vector4).
            if (p.tipo == "float")
            {
                objetos.Add("{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\",\n    \"m_ObjectId\": \"" + idSlot + "\",\n    \"m_Id\": 0,\n    \"m_DisplayName\": \"" + p.nombre +
                            "\",\n    \"m_SlotType\": 1,\n    \"m_Hidden\": false,\n    \"m_ShaderOutputName\": \"Out\",\n    \"m_StageCapability\": 3,\n    \"m_Value\": 0.0,\n    \"m_DefaultValue\": 0.0,\n    \"m_Labels\": []\n}");
            }
            else
            {
                objetos.Add("{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.ShaderGraph.Vector4MaterialSlot\",\n    \"m_ObjectId\": \"" + idSlot + "\",\n    \"m_Id\": 0,\n    \"m_DisplayName\": \"" + p.nombre +
                            "\",\n    \"m_SlotType\": 1,\n    \"m_Hidden\": false,\n    \"m_ShaderOutputName\": \"Out\",\n    \"m_StageCapability\": 3,\n    \"m_Value\": {\n        \"x\": 0.0,\n        \"y\": 0.0,\n        \"z\": 0.0,\n        \"w\": 0.0\n    },\n" +
                            "    \"m_DefaultValue\": {\n        \"x\": 0.0,\n        \"y\": 0.0,\n        \"z\": 0.0,\n        \"w\": 0.0\n    },\n    \"m_Labels\": []\n}");
            }
            return cabecera.Replace("\"m_Name\": \"Property\"", "\"m_Name\": \"Property\"") +
                   "    \"m_Slots\": [\n        {\n            \"m_Id\": \"" + idSlot + "\"\n        }\n    ],\n" + cola +
                   ",\n    \"m_Property\": {\n        \"m_Id\": \"" + p.id + "\"\n    }\n}";
        }
        // Resto de nodos: sin ranuras escritas (Unity las crea al cargar, con sus valores por defecto).
        return cabecera + "    \"m_Slots\": [],\n" + cola + "\n}";
    }

    static string BloqueJson(string id, string descriptor, string idSlot)
    {
        return "{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.ShaderGraph.BlockNode\",\n    \"m_ObjectId\": \"" + id + "\",\n    \"m_Group\": {\n        \"m_Id\": \"\"\n    },\n" +
               "    \"m_Name\": \"" + descriptor + "\",\n    \"m_DrawState\": {\n        \"m_Expanded\": true,\n        \"m_Position\": {\n            \"serializedVersion\": \"2\",\n            \"x\": 0.0,\n            \"y\": 0.0,\n            \"width\": 0.0,\n            \"height\": 0.0\n        }\n    },\n" +
               "    \"m_Slots\": [\n        {\n            \"m_Id\": \"" + idSlot + "\"\n        }\n    ],\n    \"synonyms\": [],\n    \"m_Precision\": 0,\n    \"m_PreviewExpanded\": true,\n    \"m_DismissedVersion\": 0,\n    \"m_PreviewMode\": 0,\n    \"m_CustomColors\": {\n        \"m_SerializableColors\": []\n    },\n" +
               "    \"m_SerializedDescriptor\": \"" + descriptor + "\"\n}";
    }

    static string SlotVec3(string tipo, string id, string nombre, string salida, int capacidad, int espacio)
    {
        return "{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.ShaderGraph." + tipo + "\",\n    \"m_ObjectId\": \"" + id + "\",\n    \"m_Id\": 0,\n    \"m_DisplayName\": \"" + nombre +
               "\",\n    \"m_SlotType\": 0,\n    \"m_Hidden\": false,\n    \"m_ShaderOutputName\": \"" + salida + "\",\n    \"m_StageCapability\": " + capacidad +
               ",\n    \"m_Value\": {\n        \"x\": 0.0,\n        \"y\": 0.0,\n        \"z\": 0.0\n    },\n    \"m_DefaultValue\": {\n        \"x\": 0.0,\n        \"y\": 0.0,\n        \"z\": 0.0\n    },\n    \"m_Labels\": [],\n    \"m_Space\": " + espacio + "\n}";
    }

    static string SlotColor(string id)
    {
        return "{\n    \"m_SGVersion\": 0,\n    \"m_Type\": \"UnityEditor.ShaderGraph.ColorRGBMaterialSlot\",\n    \"m_ObjectId\": \"" + id + "\",\n    \"m_Id\": 0,\n    \"m_DisplayName\": \"Base Color\",\n    \"m_SlotType\": 0,\n    \"m_Hidden\": false,\n" +
               "    \"m_ShaderOutputName\": \"BaseColor\",\n    \"m_StageCapability\": 2,\n    \"m_Value\": {\n        \"x\": 0.5,\n        \"y\": 0.5,\n        \"z\": 0.5\n    },\n    \"m_DefaultValue\": {\n        \"x\": 0.5,\n        \"y\": 0.5,\n        \"z\": 0.5\n    },\n    \"m_Labels\": [],\n" +
               "    \"m_ColorMode\": 0,\n    \"m_DefaultColor\": {\n        \"r\": 0.5,\n        \"g\": 0.5,\n        \"b\": 0.5,\n        \"a\": 1.0\n    }\n}";
    }
}
