using Unity.AI.Navigation;
using UnityEngine;

// Parte de GeneradorFICCT: las puertas con bisagra y el mobiliario de las aulas (pupitres)
// y de las salas de cómputo (computadoras). Se genera junto con cada piso (menú FICCT 2a-2d).
public static partial class GeneradorFICCT
{
    // ====== PUERTAS ======
    // La hoja de una puerta, con su bisagra en el lado p0. Se abre hacia el lado contrario al pasillo.
    static void PuertaHoja(Transform g, string nombre, float p0, float p1, float z, float y0)
    {
        float haciaZ = Mathf.Abs(z - PasilloSur) < 0.01f ? -1f : 1f;   // la pared sur del pasillo da a las salas del sur
        float ancho = p1 - p0;

        GameObject bisagra = new GameObject(nombre + "_puerta");
        bisagra.transform.SetParent(g);
        bisagra.transform.position = new Vector3(p0, y0, z);

        GameObject hoja = Bloque(nombre + "_hoja", p0 + 0.02f, y0, z - 0.03f, p1 - 0.02f, y0 + AltoPuerta - 0.02f, z + 0.03f, Puerta, g);
        hoja.transform.SetParent(bisagra.transform, true);
        GameObject manija = Caja(nombre + "_manija", new Vector3(p1 - 0.15f, y0 + 1.0f, z), new Vector3(0.12f, 0.04f, 0.1f), Metal, bisagra.transform);

        // La hoja no debe "tapar" el NavMesh: las personas pasan y la puerta se abre sola.
        NavMeshModifier mod = hoja.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        NavMeshModifier mod2 = manija.AddComponent<NavMeshModifier>();
        mod2.ignoreFromBuild = true;

        PuertaFuncional pf = bisagra.AddComponent<PuertaFuncional>();
        pf.anguloAbierta = -90f * haciaZ;
        pf.ancho = ancho;
    }

    // ====== AULAS Y SALAS DE CÓMPUTO ======
    const float SepColumnas = 1.35f;

    static void Mobiliario(Transform g, float y0, int nivel)
    {
        for (int i = 3; i <= 5; i++)
        {
            foreach (string lado in new[] { "S", "N" })
            {
                string tipo = Tipo(nivel, lado, i);
                if (tipo != "Aula" && tipo != "SalaComputo")
                {
                    continue;
                }
                float xa = LimitesBahias[i];
                float xb = LimitesBahias[i + 1];
                float zi0 = (lado == "S" ? 0f : PasilloNorte) + 0.1f;   // cara interior de las paredes
                float zi1 = (lado == "S" ? PasilloSur : ProfundidadEdificio) - 0.1f;

                GameObject sala = new GameObject("Mobiliario_" + tipo + "_" + lado + i);
                sala.transform.SetParent(g);
                Transform t = sala.transform;
                float zMedio = (zi0 + zi1) / 2f;

                Pizarra(t, xb - 0.1f, y0, zMedio);
                MesaDocente(t, xb - 1.7f, y0, zMedio);

                for (int k = 0; k < 6; k++)
                {
                    float x0 = xa + 2.6f + SepColumnas * k;
                    float[] zs = { zi0 + 0.5f, zi0 + 1.3f, zi1 - 1.3f, zi1 - 0.5f };
                    if (tipo == "Aula")
                    {
                        foreach (float cz in zs)
                        {
                            Pupitre(t, x0, cz, y0);
                        }
                    }
                    else
                    {
                        EstacionPC(t, x0, zs[0], zs[1], y0);
                        EstacionPC(t, x0, zs[2], zs[3], y0);
                    }
                }
            }
        }
    }

    // Pizarra blanca con marco, pegada a la pared del este de la sala.
    static void Pizarra(Transform t, float xPared, float y0, float zc)
    {
        Bloque("Pizarra_marco", xPared - 0.03f, y0 + 0.93f, zc - 2.05f, xPared, y0 + 2.27f, zc + 2.05f, GrisOscuro, t);
        Bloque("Pizarra", xPared - 0.06f, y0 + 0.98f, zc - 1.95f, xPared - 0.03f, y0 + 2.22f, zc + 1.95f, Blanco, t);
        Bloque("Pizarra_repisa", xPared - 0.12f, y0 + 0.9f, zc - 1.95f, xPared, y0 + 0.93f, zc + 1.95f, GrisOscuro, t);
    }

    // El escritorio del docente, con su silla (de espaldas a la pizarra).
    static void MesaDocente(Transform t, float x0, float y0, float zc)
    {
        Bloque("Docente_tapa", x0, y0 + 0.72f, zc - 0.85f, x0 + 0.7f, y0 + 0.77f, zc + 0.85f, Madera, t);
        Bloque("Docente_costadoA", x0 + 0.05f, y0, zc - 0.82f, x0 + 0.65f, y0 + 0.72f, zc - 0.77f, Metal, t);
        Bloque("Docente_costadoB", x0 + 0.05f, y0, zc + 0.77f, x0 + 0.65f, y0 + 0.72f, zc + 0.82f, Metal, t);
        Silla(t, "Docente_silla", x0 + 1.05f, zc, y0, 2);
    }

    // Un pupitre: mesa con patas laterales y silla detrás (mira hacia la pizarra, al este).
    static void Pupitre(Transform t, float x0, float cz, float s)
    {
        Bloque("Pup_tapa", x0 - 0.28f, s + 0.72f, cz - 0.33f, x0 + 0.28f, s + 0.76f, cz + 0.33f, Madera, t);
        Bloque("Pup_patasA", x0 - 0.24f, s, cz - 0.31f, x0 + 0.24f, s + 0.72f, cz - 0.27f, Metal, t);
        Bloque("Pup_patasB", x0 - 0.24f, s, cz + 0.27f, x0 + 0.24f, s + 0.72f, cz + 0.31f, Metal, t);
        Bloque("Pup_asiento", x0 - 0.80f, s + 0.42f, cz - 0.22f, x0 - 0.35f, s + 0.46f, cz + 0.22f, Naranja, t);
        Bloque("Pup_poste", x0 - 0.60f, s, cz - 0.03f, x0 - 0.55f, s + 0.42f, cz + 0.03f, Metal, t);
        Bloque("Pup_respaldo", x0 - 0.82f, s + 0.46f, cz - 0.22f, x0 - 0.78f, s + 0.85f, cz + 0.22f, Naranja, t);
    }

    // Una mesa larga de computación con dos puestos (zA y zB): monitor, teclado y silla en cada uno.
    static void EstacionPC(Transform t, float x0, float zA, float zB, float s)
    {
        float z0 = zA - 0.4f;
        float z1 = zB + 0.4f;
        Bloque("PC_mesa", x0 - 0.33f, s + 0.72f, z0, x0 + 0.33f, s + 0.76f, z1, PanelGris, t);
        Bloque("PC_costadoA", x0 - 0.3f, s, z0 + 0.03f, x0 + 0.3f, s + 0.72f, z0 + 0.07f, Metal, t);
        Bloque("PC_costadoB", x0 - 0.3f, s, z1 - 0.07f, x0 + 0.3f, s + 0.72f, z1 - 0.03f, Metal, t);
        foreach (float cz in new[] { zA, zB })
        {
            Bloque("PC_pie", x0 + 0.12f, s + 0.76f, cz - 0.04f, x0 + 0.17f, s + 0.86f, cz + 0.04f, GrisOscuro, t);
            Bloque("PC_marco", x0 + 0.1f, s + 0.86f, cz - 0.29f, x0 + 0.18f, s + 1.2f, cz + 0.29f, GrisOscuro, t);
            Bloque("PC_pantalla", x0 + 0.08f, s + 0.89f, cz - 0.26f, x0 + 0.1f, s + 1.17f, cz + 0.26f, Pantalla, t);
            Bloque("PC_teclado", x0 - 0.2f, s + 0.76f, cz - 0.18f, x0 - 0.02f, s + 0.785f, cz + 0.18f, GrisOscuro, t);
            Silla(t, "PC_silla", x0 - 0.75f, cz, s, 3);
        }
    }
}

public static partial class GeneradorFICCT
{
    // Pared a lo largo de Z (en X = x) con una puerta entre z0 y z1, que se abre hacia +X (hacia adentro del cuarto).
    static void ParedZConPuerta(Transform g, string nombre, float x, float za, float zb, float p0, float p1, float y0, Material mat)
    {
        float yBase = y0 - Grosor;
        float yTope = y0 + AlturaPared;
        ParedZ(g, nombre + "_a", x, za, p0, yBase, yTope, mat);
        ParedZ(g, nombre + "_b", x, p1, zb, yBase, yTope, mat);
        ParedZ(g, nombre + "_dintel", x, p0, p1, y0 + AltoPuerta, yTope, mat);

        GameObject bisagra = new GameObject(nombre + "_puerta");
        bisagra.transform.SetParent(g);
        bisagra.transform.position = new Vector3(x, y0, p0);

        GameObject hoja = Bloque(nombre + "_hoja", x - 0.03f, y0, p0 + 0.02f, x + 0.03f, y0 + AltoPuerta - 0.02f, p1 - 0.02f, Puerta, g);
        hoja.transform.SetParent(bisagra.transform, true);
        GameObject manija = Caja(nombre + "_manija", new Vector3(x, y0 + 1.0f, p1 - 0.15f), new Vector3(0.1f, 0.04f, 0.12f), Metal, bisagra.transform);
        hoja.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        manija.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

        PuertaFuncional pf = bisagra.AddComponent<PuertaFuncional>();
        pf.ejeHoja = Vector3.forward;
        pf.anguloAbierta = 90f;   // +90° lleva la hoja de +Z a +X: se abre hacia adentro del cuarto
        pf.ancho = p1 - p0;
    }
}
