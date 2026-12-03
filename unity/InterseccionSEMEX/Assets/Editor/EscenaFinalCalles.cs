// Calles de la escena final, generadas desde los mismos trazos que las rutas de los coches
// (GARCIA_ROEL y TRANSVERSALES en EscenaFinal.cs): asfalto con el ancho de los carriles de
// cada calle, camellón de García Roel, banquetas con guarnición, rayas de carril, doble raya
// amarilla y líneas de alto. Si se cambian los trazos, se vuelven a generar con el menú.
// Las piezas de calle de PolygonCity son rectas (cuadrícula) y aquí las calles son curvas y en
// diagonal, por eso el asfalto se genera; el resto del entorno sí usa los assets de Synty.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class EscenaFinal
{
    const string MALLAS_CALLES = "Assets/Modelos/Calles";
    const float BANQUETA = 3f;          // ancho de la banqueta
    const float ORILLA = 0.5f;          // del último carril a la guarnición
    const float ALTO_BANQUETA = 0.15f;  // altura de banquetas y camellón
    const float Y_GR = 0.03f;           // García Roel queda encima de las transversales en los cruces
    const float Y_TR = 0.02f;
    const float RAYA = 0.15f;           // ancho de las rayas pintadas

    // piezas por material; al final se junta cada lista en una sola malla
    static Dictionary<string, List<CombineInstance>> piezas;

    [MenuItem("SEMEX/Final/4. Generar calles")]
    public static void GenerarCalles()
    {
        if (!AbrirEscena()) return;
        var viejo = GameObject.Find("Calles");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        if (AssetDatabase.IsValidFolder(MALLAS_CALLES)) AssetDatabase.DeleteAsset(MALLAS_CALLES);
        Directory.CreateDirectory(MALLAS_CALLES);
        AssetDatabase.Refresh();
        piezas = new Dictionary<string, List<CombineInstance>>();
        cebras = new List<Vector3[]>();
        var esquinas = new List<Vector3[]>();

        float ancho = Corredor3D.ANCHO_CARRIL;
        var gr = Polilinea(GARCIA_ROEL);
        int n = GR_CRUCES.Length;
        var centros = Array.ConvertAll(GR_CRUCES, v => gr.s[v]);

        // ---------------------------------------------------------------- García Roel
        // carriles por tramo: hacia el este (lado derecho del trazo, que va de oeste a este)
        // y hacia el oeste. Antes de A: el acceso Oeste de A; después de C: Ricardo Covarrubias.
        int HaciaEste(float d) => d < centros[0] ? CARRILES_CALLE[0][3].x : d > centros[n - 1] ? CARRILES_CALLE[n - 1][2].y : 2;
        int HaciaOeste(float d) => d < centros[0] ? CARRILES_CALLE[0][3].y : d > centros[n - 1] ? CARRILES_CALLE[n - 1][2].x : 2;
        float Der(float d) => CAMELLON_GR + HaciaEste(d) * ancho + ORILLA;
        float Izq(float d) => CAMELLON_GR + HaciaOeste(d) * ancho + ORILLA;

        Franja("Asfalto", gr, 0, gr.Largo, d => -Izq(d), Der, Y_GR);

        // tramos sin cruce (para camellón, banquetas y rayas)
        var libres = new List<(float, float)>();
        float desde = 0;
        for (int c = 0; c < n; c++)
        {
            float hueco = c == 1 ? 16f : 20f;
            libres.Add((desde, centros[c] - hueco));
            desde = centros[c] + hueco;
        }
        libres.Add((desde, gr.Largo));

        float bordeCamellon = CAMELLON_GR - 0.4f;
        foreach (var (d0, d1) in libres)
        {
            Banqueta("Camellon", gr, d0 + 6, d1 - 6, _ => -bordeCamellon, _ => bordeCamellon);
            Seto(gr, d0 + 9, d1 - 9, 0.6f);   // arbustos del camellón
            // rayas entre carriles (punteadas) donde hay 2 carriles
            Punteada(gr, d0, d1, d => HaciaEste(d) > 1 ? CAMELLON_GR + ancho : float.NaN, Y_GR);
            Punteada(gr, d0, d1, d => HaciaOeste(d) > 1 ? -(CAMELLON_GR + ancho) : float.NaN, Y_GR);
        }

        // banquetas: se cortan solo del lado donde llega una calle
        for (int lado = -1; lado <= 1; lado += 2)
        {
            float d0 = 0;
            for (int c = 0; c < n; c++)
            {
                if (!LlegaCalle(gr, c, lado)) continue;
                Banquetas(gr, d0, centros[c] - 20, lado, Izq, Der);
                d0 = centros[c] + 20;
            }
            Banquetas(gr, d0, gr.Largo, lado, Izq, Der);
        }

        // líneas de alto de García Roel (11 m antes del centro, sobre los carriles que llegan)
        for (int c = 0; c < n; c++)
        {
            float alto = centros[c] - MEDIO_CRUCE_GR;
            Franja("Blanco", gr, alto - 0.5f, alto, _ => CAMELLON_GR, d => CAMELLON_GR + HaciaEste(d) * ancho, Y_GR + 0.012f);
            alto = centros[c] + MEDIO_CRUCE_GR;
            Franja("Blanco", gr, alto, alto + 0.5f, d => -(CAMELLON_GR + HaciaOeste(d) * ancho), _ => -CAMELLON_GR, Y_GR + 0.012f);
            // cebras entre la línea de alto y el cruce
            Cebra(gr, centros[c] - MEDIO_CRUCE_GR + 1f, centros[c] - MEDIO_CRUCE_GR + 4.5f, -Izq(centros[c] - MEDIO_CRUCE_GR), Der(centros[c] - MEDIO_CRUCE_GR), Y_GR + 0.014f);
            Cebra(gr, centros[c] + MEDIO_CRUCE_GR - 4.5f, centros[c] + MEDIO_CRUCE_GR - 1f, -Izq(centros[c] + MEDIO_CRUCE_GR), Der(centros[c] + MEDIO_CRUCE_GR), Y_GR + 0.014f);
        }

        // ---------------------------------------------------------------- transversales
        // En A la esquina entre García Roel Este y Junco (sur) es muy cerrada: la banqueta de la
        // transversal empieza donde ya no pisa el asfalto de García Roel y la punta se rellena.
        bool EnAsfaltoGR(Vector3 p) { var (d, o) = Proyeccion(gr, p); return o > -Izq(d) - 0.05f && o < Der(d) + 0.05f; }
        float InicioLibre(Poli calle, float s0, float o0, float o1)
        {
            for (float s = s0; s < s0 + 40; s += 0.25f)
                if (!EnAsfaltoGR(Lateral(calle, s, o0)) && !EnAsfaltoGR(Lateral(calle, s, o1))) return s;
            return s0;
        }
        void EsquinaGR(Poli calle, float oGuar, float oLote)
        {
            const float S_REF = 35f;
            var tT = (calle.En(S_REF + 1) - calle.En(S_REF - 1)).normalized;
            var pG = Lateral(calle, S_REF, oGuar);
            var (dG, oG) = Proyeccion(gr, pG);
            int lado = oG > 0 ? 1 : -1;
            float cA = centros[0];
            float da = dG > cA ? cA + 15 : cA - 45, db = dG > cA ? cA + 45 : cA - 15;
            float gGuar = lado > 0 ? Der(da) : -Izq(da), gLote = gGuar + lado * BANQUETA;
            var X = Cruce(pG, tT, Lateral(gr, da, gGuar), Lateral(gr, db, gGuar));
            var K = Cruce(Lateral(calle, S_REF, oLote), tT, Lateral(gr, da, gLote), Lateral(gr, db, gLote));
            var G = Lateral(gr, Proyeccion(gr, K).d, gGuar);
            var J = Lateral(calle, Proyeccion(calle, K).d, oGuar);
            esquinas.Add(new[] { X, G, K, J });
            foreach (var q in new[] { G, J })
            {
                var e = PoliDe(X, q);
                Pared(e, 0, e.Largo, _ => 0, 0, ALTO_BANQUETA);
            }
        }
        for (int c = 0; c < n; c++)
        {
            var tr = Polilinea(TRANSVERSALES[c]);
            for (int a = 0; a < 2; a++)
            {
                // del centro hacia afuera: a la derecha van los que salen, a la izquierda los que llegan
                var calle = Desde(tr, TR_CRUCE[c], a == 0 ? -1 : 1);
                var carr = CARRILES_CALLE[c][a];
                float der = CAMELLON_TR[c] + carr.y * ancho + ORILLA, izq = CAMELLON_TR[c] + carr.x * ancho + ORILLA;
                if (carr.y == 0) der = ORILLA;                 // un solo sentido (Ahuehuetes)
                float largo = Mathf.Min(Mathf.Max(calle.Largo, 180f), LargoAcceso(c, a));   // se extiende hasta salir del mapa (salvo Luis Elizondo)
                Franja("Asfalto", calle, 0, largo, _ => -izq, _ => der, Y_TR);

                float medio = MEDIO_CRUCE_TR[c];
                float inicio = medio + 1.5f;
                // banquetas
                float iniDer = inicio, iniIzq = inicio;
                if (c == 0)
                {
                    iniDer = InicioLibre(calle, inicio, der, der + BANQUETA);
                    iniIzq = InicioLibre(calle, inicio, -izq - BANQUETA, -izq);
                    if (iniDer > inicio + 0.3f) EsquinaGR(calle, der, der + BANQUETA);
                    if (iniIzq > inicio + 0.3f) EsquinaGR(calle, -izq, -izq - BANQUETA);
                }
                Banqueta("Banqueta", calle, iniDer, largo, _ => der, _ => der + BANQUETA);
                Banqueta("Banqueta", calle, iniIzq, largo, _ => -izq - BANQUETA, _ => -izq);
                // camellón (Junco de la Vega) o doble raya amarilla (si es de dos sentidos), y rayas entre carriles
                if (CAMELLON_TR[c] > 0.5f)
                    Banqueta("Camellon", calle, medio + 4, largo, _ => -(CAMELLON_TR[c] - 0.3f), _ => CAMELLON_TR[c] - 0.3f);
                else if (carr.y > 0)
                {
                    Franja("Amarillo", calle, medio, largo, _ => -0.25f, _ => -0.1f, Y_TR + 0.012f);
                    Franja("Amarillo", calle, medio, largo, _ => 0.1f, _ => 0.25f, Y_TR + 0.012f);
                }
                if (carr.x > 1) Punteada(calle, medio + 2, largo, _ => -(CAMELLON_TR[c] + ancho), Y_TR);
                if (carr.y > 1) Punteada(calle, medio + 2, largo, _ => CAMELLON_TR[c] + ancho, Y_TR);
                // línea de alto sobre los carriles que llegan y cebra entre la línea y el cruce
                Franja("Blanco", calle, medio, medio + 0.5f, _ => -(CAMELLON_TR[c] + carr.x * ancho), _ => -CAMELLON_TR[c], Y_TR + 0.012f);
                Cebra(calle, medio - 4.5f, medio - 1f, -izq, der, Y_TR + 0.014f);
            }
        }

        // ---------------------------------------------------------------- mallas
        var raiz = new GameObject("Calles");
        Undo.RegisterCreatedObjectUndo(raiz, "Calles");
        var colores = new Dictionary<string, Color>
        {
            ["Asfalto"] = new(0.22f, 0.22f, 0.24f),
            ["Banqueta"] = new(0.66f, 0.65f, 0.62f),
            ["Guarnicion"] = new(0.78f, 0.77f, 0.74f),
            ["Camellon"] = new(0.38f, 0.52f, 0.26f),
            ["Blanco"] = new(0.93f, 0.93f, 0.9f),
            ["Amarillo"] = new(0.95f, 0.78f, 0.15f),
            ["Seto"] = new(0.2f, 0.38f, 0.16f),
        };
        foreach (var par in piezas)
        {
            var malla = new Mesh { name = "Calles " + par.Key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            malla.CombineMeshes(par.Value.ToArray(), true, false);
            malla.RecalculateBounds();
            AssetDatabase.CreateAsset(malla, $"{MALLAS_CALLES}/{par.Key}.asset");
            var go = new GameObject(par.Key);
            go.transform.SetParent(raiz.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            go.AddComponent<MeshRenderer>().sharedMaterial = MatLit("Calle " + par.Key, colores[par.Key], par.Key == "Guarnicion" || par.Key == "Seto");
            go.isStatic = true;
        }
        foreach (var q in esquinas)
            Poligono(raiz.transform, "Banqueta esquina", q, ALTO_BANQUETA, colores["Banqueta"]);
        AssetDatabase.SaveAssets();
        piezas = null;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Calles generadas");
    }

    // ¿llega una calle transversal a la intersección c por ese lado de García Roel? (-1 izquierda/norte, 1 derecha/sur)
    static bool LlegaCalle(Poli gr, int c, int lado)
    {
        var tr = Polilinea(TRANSVERSALES[c]);
        var centro = gr.En(gr.s[GR_CRUCES[c]]);
        var t = (gr.En(gr.s[GR_CRUCES[c]] + 5) - gr.En(gr.s[GR_CRUCES[c]] - 5)).normalized;
        var derecha = new Vector3(t.z, 0, -t.x);
        for (int a = 0; a < 2; a++)
        {
            var calle = Desde(tr, TR_CRUCE[c], a == 0 ? -1 : 1);
            if (Vector3.Dot(calle.En(25) - centro, derecha) * lado > 3) return true;
        }
        return false;
    }

    static void Banquetas(Poli gr, float d0, float d1, int lado, Func<float, float> izq, Func<float, float> der)
    {
        if (d1 - d0 < 1) return;
        if (lado > 0) Banqueta("Banqueta", gr, d0, d1, der, d => der(d) + BANQUETA);
        else Banqueta("Banqueta", gr, d0, d1, d => -izq(d) - BANQUETA, d => -izq(d));
    }

    // franja elevada (banqueta o camellón) con su guarnición a los dos lados
    static void Banqueta(string material, Poli eje, float d0, float d1, Func<float, float> a, Func<float, float> b)
    {
        if (d1 - d0 < 1) return;
        Franja(material, eje, d0, d1, a, b, ALTO_BANQUETA);
        Pared(eje, d0, d1, a, 0, ALTO_BANQUETA);
        Pared(eje, d0, d1, b, 0, ALTO_BANQUETA);
    }

    // paso de cebra: franjas de 0.5 m a lo largo de la calle, cada metro a lo ancho; en las esquinas
    // cerradas las cebras de dos calles se tocan: no se pintan las franjas que caen sobre una anterior
    static List<Vector3[]> cebras;
    static void Cebra(Poli eje, float d0, float d1, float a, float b, float y)
    {
        bool Pisa(Vector3 p)
        {
            if (cebras == null) return false;
            foreach (var q in cebras) if (DentroPoligono(q, p)) return true;
            return false;
        }
        for (float o = a + 0.4f; o + 0.5f <= b - 0.3f; o += 1f)
        {
            float o0 = o;
            if (Pisa(Lateral(eje, d0, o0 + 0.25f)) || Pisa(Lateral(eje, (d0 + d1) / 2, o0 + 0.25f)) || Pisa(Lateral(eje, d1, o0 + 0.25f))) continue;
            Franja("Blanco", eje, d0, d1, _ => o0, _ => o0 + 0.5f, y, 1f);
        }
        cebras?.Add(new[] { Lateral(eje, d0 - 0.3f, a), Lateral(eje, d1 + 0.3f, a), Lateral(eje, d1 + 0.3f, b), Lateral(eje, d0 - 0.3f, b) });
    }

    // arbustos a lo largo del centro del camellón
    static void Seto(Poli eje, float d0, float d1, float medioAncho)
    {
        if (d1 - d0 < 2) return;
        Franja("Seto", eje, d0, d1, _ => -medioAncho, _ => medioAncho, 0.85f);
        Pared(eje, d0, d1, _ => -medioAncho, ALTO_BANQUETA, 0.85f, "Seto");
        Pared(eje, d0, d1, _ => medioAncho, ALTO_BANQUETA, 0.85f, "Seto");
    }

    // raya punteada (3 m pintados, 6 m sin pintar); offset NaN = sin raya en ese punto
    static void Punteada(Poli eje, float d0, float d1, Func<float, float> offset, float y)
    {
        for (float d = d0; d + 3 <= d1; d += 9)
        {
            float o = offset(d);
            if (float.IsNaN(o)) continue;
            Franja("Blanco", eje, d, d + 3, _ => o - RAYA / 2, _ => o + RAYA / 2, y + 0.012f, 1f);
        }
    }

    // franja horizontal a lo largo del eje, entre los desplazamientos a(d) < b(d) (positivo = a la derecha)
    static void Franja(string material, Poli eje, float d0, float d1, Func<float, float> a, Func<float, float> b, float y, float paso = 2f)
    {
        if (d1 <= d0) return;
        var v = new List<Vector3>();
        var t = new List<int>();
        int k = Mathf.Max(1, Mathf.CeilToInt((d1 - d0) / paso));
        for (int i = 0; i <= k; i++)
        {
            float d = Mathf.Lerp(d0, d1, i / (float)k);
            var p = eje.En(d);
            var tan = (eje.En(d + 3) - eje.En(d - 3)).normalized;
            var der = new Vector3(tan.z, 0, -tan.x);
            v.Add(p + der * a(d) + Vector3.up * y);
            v.Add(p + der * b(d) + Vector3.up * y);
            if (i > 0)
            {
                int j = 2 * i;
                t.AddRange(new[] { j - 2, j, j + 1, j - 2, j + 1, j - 1 });
            }
        }
        Agregar(material, v, t);
    }

    // pared vertical (cara de la guarnición) en el desplazamiento o(d)
    static void Pared(Poli eje, float d0, float d1, Func<float, float> o, float y0, float y1, string material = "Guarnicion")
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        int k = Mathf.Max(1, Mathf.CeilToInt((d1 - d0) / 2f));
        for (int i = 0; i <= k; i++)
        {
            float d = Mathf.Lerp(d0, d1, i / (float)k);
            var p = eje.En(d);
            var tan = (eje.En(d + 3) - eje.En(d - 3)).normalized;
            var q = p + new Vector3(tan.z, 0, -tan.x) * o(d);
            v.Add(q + Vector3.up * y0);
            v.Add(q + Vector3.up * y1);
            if (i > 0)
            {
                int j = 2 * i;
                t.AddRange(new[] { j - 2, j - 1, j + 1, j - 2, j + 1, j });
            }
        }
        Agregar(material, v, t);
    }

    static void Agregar(string material, List<Vector3> v, List<int> t)
    {
        var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        // que las caras horizontales vean hacia arriba
        if (Mathf.Abs(v[1].y - v[0].y) < 0.01f && m.normals.Length > 0 && m.normals[0].y < 0)
        {
            t.Reverse();
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
        }
        if (!piezas.TryGetValue(material, out var lista)) piezas[material] = lista = new List<CombineInstance>();
        lista.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
    }

    static Material MatLit(string nombre, Color color, bool dobleCara = false)
    {
        Directory.CreateDirectory(MATERIALES);
        string ruta = $"{MATERIALES}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.15f);
        if (dobleCara) m.SetFloat("_Cull", 0);
        EditorUtility.SetDirty(m);
        return m;
    }
}
