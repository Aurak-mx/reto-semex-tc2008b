// Escena final (Assets/Scenes/InterseccionFinal.unity): el corredor sobre la calle real, con
// los coches de PolygonCity y los carriles como rutas de checkpoints (ver Ruta.cs).
// Menú SEMEX/Final:
//   1. Coches de PolygonCity              -> Assets/Prefabs/PolygonCity/Coche *.prefab (con el componente Coche)
//   2. Preparar escena final               -> trazado (si no existe), corredores, cámaras, Demo y semáforos
//   3. Recolocar semáforos y detectores    -> después de mover checkpoints
//   Rehacer trazado desde el mapa          -> borra el trazado y lo vuelve a crear con las medidas del mapa
// No toca nada más de la escena (calles, edificios, etc. que se pongan a mano).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class EscenaFinal
{
    const string ESCENA = "Assets/Scenes/InterseccionFinal.unity";
    const string CARPETA_COCHES = "Assets/Prefabs/PolygonCity";
    const string SYNTY = "Assets/SyntyStudios/PolygonCity/Prefabs/Vehicles/";
    const string MAPA = "Assets/Referencia/MapaGarciaRoel.png";
    const string MATERIALES = "Assets/Materiales/Final";

    // coche de PolygonCity y qué tan seguido sale (la patrulla y la ambulancia no se usan)
    static readonly (string synty, string nombre, float peso)[] COCHES =
    {
        ("SM_Veh_Car_Sedan_01", "Sedan", 3f),
        ("SM_Veh_Car_Small_01", "Compacto", 2f),
        ("SM_Veh_Car_Medium_01", "Camioneta", 2f),
        ("SM_Veh_Car_Van_01", "Van", 1f),
        ("SM_Veh_Car_Taxi_01", "Taxi", 1f),
        ("SM_Veh_Car_Muscle_01", "Deportivo", 0.5f),
    };
    const float LARGO_COCHE = 4.4f;   // como el agente Vehiculo de Python (4.5 m), un poco menos para que no se encimen en la fila

    // ------------------------------------------------------------------ 1. coches
    [MenuItem("SEMEX/Final/1. Coches de PolygonCity")]
    public static void CochesPolygonCity()
    {
        Directory.CreateDirectory(CARPETA_COCHES);
        var luz = Mat("Luz de estado", Coche.ColorEstado[0]);
        var freno = Mat("Luz de freno", new Color(0.35f, 0.05f, 0.05f));
        foreach (var (synty, nombre, _) in COCHES)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(SYNTY + synty + ".prefab");
            if (modelo == null) { Debug.LogWarning("No está " + synty); continue; }

            var raiz = new GameObject("Coche " + nombre);
            var coche = raiz.AddComponent<Coche>();
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo, raiz.transform);
            var b = Limites(inst);
            // escala para que mida LARGO_COCHE, centrado en el origen y con las llantas en el piso
            float s = LARGO_COCHE / b.size.z;
            inst.transform.localScale = Vector3.one * s;
            inst.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
            b = Limites(inst);

            coche.carroceria = new Renderer[0];   // no se pinta: se queda con la textura de PolygonCity
            var llantas = new List<Transform>();
            float radio = 0.35f;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("_Wheel_") && !t.name.Contains("Steering"))   // las 4 llantas, no el volante
                {
                    llantas.Add(t);
                    var r = t.GetComponent<Renderer>();
                    if (r != null) radio = r.bounds.size.y / 2;
                }
            coche.llantas = llantas.ToArray();
            coche.ejeLlanta = Vector3.right;
            coche.radioLlanta = radio;

            // colores: las 12 variantes de la textura de PolygonCity
            var colores = new List<Material>();
            foreach (var n in new[] { "01", "02", "03", "04" })
                foreach (var v in new[] { "A", "B", "C" })
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/SyntyStudios/PolygonCity/Materials/PolygonCity_Mat_{n}_{v}.mat");
                    if (m != null) colores.Add(m);
                }
            coche.colores = colores.ToArray();
            var conColor = new List<Renderer>();
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (colores.Contains(m)) { conColor.Add(r); break; }
            coche.conColor = conColor.ToArray();

            // luces de freno atrás y luz de estado del agente sobre el techo
            float yFreno = b.min.y + b.size.y * 0.42f, xFreno = b.size.x / 2 - 0.35f;
            coche.frenos = new[]
            {
                Pieza(raiz.transform, "Freno derecho", PrimitiveType.Cube, new Vector3(xFreno, yFreno, b.min.z - 0.01f), new Vector3(0.3f, 0.12f, 0.04f), freno),
                Pieza(raiz.transform, "Freno izquierdo", PrimitiveType.Cube, new Vector3(-xFreno, yFreno, b.min.z - 0.01f), new Vector3(0.3f, 0.12f, 0.04f), freno),
            };
            coche.techo = Pieza(raiz.transform, "Luz de estado", PrimitiveType.Sphere, new Vector3(0, b.max.y + 0.12f, 0), new Vector3(0.35f, 0.18f, 0.35f), luz);

            PrefabUtility.SaveAsPrefabAsset(raiz, $"{CARPETA_COCHES}/Coche {nombre}.prefab");
            Object.DestroyImmediate(raiz);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Coches de PolygonCity en " + CARPETA_COCHES);
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Renderer Pieza(Transform padre, string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    static Material Mat(string nombre, Color color, Texture textura = null)
    {
        Directory.CreateDirectory(MATERIALES);
        string ruta = $"{MATERIALES}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.color = color;
        if (textura != null) m.SetTexture("_BaseMap", textura);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ 2. escena
    [MenuItem("SEMEX/Final/2. Preparar escena final")]
    public static void Preparar()
    {
        if (!AbrirEscena()) return;
        if (!File.Exists($"{CARPETA_COCHES}/Coche Sedan.prefab")) CochesPolygonCity();

        int capaFija = Capa("Fija"), capaAdaptativa = Capa("Adaptativa");
        var replay = Replay();
        var lit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/BaseLit.mat");
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/BaseUnlit.mat");
        var paleta = new Paleta(lit, unlit);

        if (GameObject.Find("Mapa (referencia)") == null) Mapa();
        var trazado = GameObject.Find("Trazado");
        if (trazado == null) trazado = CrearTrazado();

        var coches = new List<GameObject>();
        var pesos = new List<float>();
        foreach (var (_, nombre, peso) in COCHES)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{CARPETA_COCHES}/Coche {nombre}.prefab");
            if (p != null) { coches.Add(p); pesos.Add(peso); }
        }
        var semaforo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Semaforo.prefab");

        // los dos corredores en el mismo lugar: cada uno con su capa
        var arriba = Corredor("Corredor (fija)", capaFija, trazado.transform, coches, pesos, semaforo);
        var abajo = Corredor("Corredor (adaptativa)", capaAdaptativa, trazado.transform, coches, pesos, semaforo);
        arriba.ConstruirEnRutas(replay, paleta);
        abajo.ConstruirEnRutas(replay, paleta);
        GuardarMateriales(arriba, abajo);

        // cámaras: la de arriba no ve los coches de la adaptativa y al revés
        var camArriba = Camara("Cámara fija", capaAdaptativa);
        var camAbajo = Camara("Cámara adaptativa", capaFija);
        float f = (900 - 66) / 2f / 900;
        camArriba.rect = new Rect(0, f, 1, f);
        camAbajo.rect = new Rect(0, 0, 1, f);
        var centro = arriba.CentroCorredor;
        foreach (var cam in new[] { camArriba, camAbajo })
        {
            cam.transform.position = centro + new Vector3(0, 150, -175);
            cam.transform.LookAt(centro + new Vector3(0, 0, -10));
            cam.fieldOfView = 36;
        }
        var main = GameObject.Find("Main Camera");
        if (main != null && main.GetComponent<Camera>() != camArriba && main.GetComponent<Camera>() != camAbajo) main.SetActive(false);

        var demoGo = GameObject.Find("Demo") ?? new GameObject("Demo");
        var demo = Componente<DemoSEMEX>(demoGo);
        var agentes = Componente<AgentController>(demoGo);
        demo.baseLit = lit;
        demo.baseUnlit = unlit;
        demo.arriba = arriba;
        demo.abajo = abajo;
        demo.camArriba = camArriba;
        demo.camAbajo = camAbajo;
        demo.cochePrefabs = coches.ToArray();
        demo.semaforoPrefab = semaforo;
        demo.agentes = agentes;
        agentes.arriba = arriba;
        agentes.abajo = abajo;
        EditorUtility.SetDirty(demo);
        EditorUtility.SetDirty(agentes);

        var escena = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("Escena final lista: " + ESCENA);
    }

    [MenuItem("SEMEX/Final/3. Recolocar semáforos y detectores")]
    public static void Recolocar()
    {
        var replay = Replay();
        var paleta = new Paleta(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/BaseLit.mat"),
                                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/BaseUnlit.mat"));
        var corredores = Object.FindObjectsByType<Corredor3D>();
        foreach (var c in corredores)
            if (c.ConRutas) c.ConstruirEnRutas(replay, paleta);
        GuardarMateriales(corredores);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("SEMEX/Final/Rehacer trazado desde el mapa")]
    public static void RehacerTrazado() => RehacerTrazado(true);

    public static void RehacerTrazado(bool preguntar)
    {
        var viejo = GameObject.Find("Trazado");
        if (viejo != null)
        {
            if (preguntar && !EditorUtility.DisplayDialog("Rehacer trazado", "Se borran las rutas y los checkpoints que hayas movido. ¿Seguir?", "Sí", "No")) return;
            Undo.DestroyObjectImmediate(viejo);
        }
        var nuevo = CrearTrazado();
        foreach (var c in Object.FindObjectsByType<Corredor3D>())
            if (c.ConRutas || c.capa >= 0) { c.trazado = nuevo.transform; EditorUtility.SetDirty(c); }
        Recolocar();
    }

    static bool AbrirEscena()
    {
        var actual = EditorSceneManager.GetActiveScene();
        if (actual.path == ESCENA) return true;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        EditorSceneManager.OpenScene(ESCENA);
        return true;
    }

    static Replay Replay()
    {
        var d = JsonUtility.FromJson<Replay>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "alta_fija.json")));
        // replays de antes de los carriles: se toman de la tabla de la calle
        if (d.carriles == null || d.carriles.Length < d.n_cruces * 4)
        {
            d.carriles = new int[d.n_cruces * 4];
            for (int c = 0; c < d.n_cruces; c++)
                for (int a = 0; a < 4; a++)
                    d.carriles[c * 4 + a] = CARRILES_CALLE[Mathf.Min(c, CARRILES_CALLE.Length - 1)][a].x;
        }
        return d;
    }

    static Corredor3D Corredor(string nombre, int capa, Transform trazado, List<GameObject> coches, List<float> pesos, GameObject semaforo)
    {
        var go = GameObject.Find(nombre) ?? new GameObject(nombre);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var c = Componente<Corredor3D>(go);
        c.trazado = trazado;
        c.capa = capa;
        c.cochePrefabs = coches.ToArray();
        c.pesos = pesos.ToArray();
        c.semaforoPrefab = semaforo;
        EditorUtility.SetDirty(c);
        return c;
    }

    // GetComponent en el Editor regresa un "null falso", por eso no se usa ??
    static T Componente<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

    static Camera Camara(string nombre, int capaOculta)
    {
        var go = GameObject.Find(nombre);
        var cam = go != null ? Componente<Camera>(go) : DemoSEMEX.CrearCamara(nombre);
        cam.cullingMask = ~(1 << capaOculta);
        return cam;
    }

    // capa con ese nombre (la crea en Project Settings > Tags and Layers si no existe)
    static int Capa(string nombre)
    {
        int i = LayerMask.NameToLayer(nombre);
        if (i >= 0) return i;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var capas = tm.FindProperty("layers");
        for (int k = 8; k < 32; k++)
        {
            var p = capas.GetArrayElementAtIndex(k);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = nombre;
                tm.ApplyModifiedProperties();
                return k;
            }
        }
        Debug.LogError("No hay capas libres para " + nombre);
        return -1;
    }

    // los materiales que se crean al armar (detectores) se guardan como .mat para que no se pierdan
    static void GuardarMateriales(params Corredor3D[] corredores)
    {
        Directory.CreateDirectory(MATERIALES);
        var guardados = new Dictionary<string, Material>();
        foreach (var c in corredores)
            foreach (var r in c.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null || EditorUtility.IsPersistent(m)) continue;
                if (!guardados.TryGetValue(m.name, out var g))
                {
                    string ruta = $"{MATERIALES}/{m.name}.mat";
                    g = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                    if (g == null) { AssetDatabase.CreateAsset(m, ruta); g = m; }
                    guardados[m.name] = g;
                }
                r.sharedMaterial = g;
            }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ mapa de referencia
    // Captura de Google Maps en el piso, a escala, para colocar encima las calles de PolygonCity.
    // Escala: 0.45 m por pixel (la cancha del Estadio Borregos, 105 x 68 m, mide 232 x 150 px).
    // El origen (0, 0, 0) es el centro del cruce A; x = este, z = norte.
    const float M_POR_PX = 0.45f;
    static readonly Vector2 PX_A = new(272, 195);
    static Vector3 Px(float px, float py) => new((px - PX_A.x) * M_POR_PX, 0, -(py - PX_A.y) * M_POR_PX);

    static void Mapa()
    {
        var imp = AssetImporter.GetAtPath(MAPA) as TextureImporter;
        if (imp == null) { Debug.LogWarning("No está " + MAPA); return; }
        // sin reescalar a potencia de 2 ni comprimir: se usa su tamaño real en pixeles
        if (imp.npotScale != TextureImporterNPOTScale.None || imp.textureCompression != TextureImporterCompression.Uncompressed)
        {
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        imp.GetSourceTextureWidthAndHeight(out int w, out int h);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MAPA);
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Mapa (referencia)";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = Px(w / 2f, h / 2f) + Vector3.down * 0.05f;
        go.transform.rotation = Quaternion.Euler(90, 0, 0);
        go.transform.localScale = new Vector3(w * M_POR_PX, h * M_POR_PX, 1);
        go.GetComponent<Renderer>().sharedMaterial = Mat("Mapa referencia", Color.white, tex);
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.tag = "EditorOnly";   // no sale en la app compilada
    }

    // ------------------------------------------------------------------ trazado
    // Ejes de las calles tomados del mapa (pixeles de la captura), en el sentido de avance.
    // índice del vértice que es el centro de cada cruce
    static readonly Vector2[] GARCIA_ROEL =
    {
        new(-60, 481), new(20, 415), new(150, 308), new(285, 197),     // A
        new(420, 178), new(560, 154), new(708, 140),                    // B
        new(850, 125), new(960, 124), new(1080, 150), new(1200, 190), new(1320, 240), new(1430, 296), new(1537, 337),   // C
        new(1745, 385), new(1900, 428),
    };
    static readonly int[] GR_CRUCES = { 3, 6, 13 };
    // calles transversales en el sentido del acceso Norte; el Sur va al revés
    static readonly Vector2[][] TRANSVERSALES =
    {
        new Vector2[] { new(-4, -80), new(285, 197), new(574, 474) },                                      // A: García Roel (NO) -> Junco de la Vega (SE)
        // B es una "Y": las dos calles llegan por el lado norte y se juntan antes de García Roel
        // (no hay calle hacia el sur). Norte = la del NO (Ahuehuetes), Sur = Nogales (NE);
        // cada una entra por su calle y sale por la otra.
        new Vector2[] { new(412, -147), new(707, 123), new(978, -171) },
        new Vector2[] { new(1542, -80), new(1540, 100), new(1537, 337), new(1510, 410), new(1476, 495), new(1442, 580), new(1400, 625), new(1330, 690) },   // C: Jesús Cantú Leal (N) -> Luis Elizondo (SO)
    };
    static readonly int[] TR_CRUCE = { 1, 1, 2 };
    // Luis Elizondo (acceso Sur de C) se corta aquí, medido desde el centro de C: más allá ya no hay casas
    const float LARGO_LUIS_ELIZONDO = 125f;
    static float LargoAcceso(int c, int a) => c == 2 && a == 1 ? LARGO_LUIS_ELIZONDO : float.MaxValue;
    static readonly float[] MEDIO_CRUCE_TR = { 15f, 9f, 15f };   // de la línea de alto de la transversal al centro (en B, a donde se juntan las dos calles)

    // carriles de cada calle (x: hacia la intersección, y: saliendo), los mismos de CARRILES en simulacion.py
    static readonly Vector2Int[][] CARRILES_CALLE =
    {
        new Vector2Int[] { new(2, 2), new(2, 1), new(2, 2), new(2, 2) },   // A: García Roel NO, Junco de la Vega, García Roel E, García Roel SO
        new Vector2Int[] { new(1, 0), new(1, 1), new(2, 2), new(2, 2) },   // B: Ahuehuetes (un sentido, solo hacia García Roel), Nogales, García Roel
        new Vector2Int[] { new(2, 2), new(2, 2), new(2, 1), new(2, 2) },   // C: Jesús Cantú Leal, Luis Elizondo, Ricardo Covarrubias, García Roel
    };
    const float CAMELLON_GR = 2.2f;    // del eje de García Roel a la orilla del camellón
    // en las transversales, por intersección: Junco de la Vega (A) tiene camellón con árboles; en B y C solo la raya
    static readonly float[] CAMELLON_TR = { 1.2f, 0.3f, 0.3f };
    const float MEDIO_CRUCE_GR = 11f;  // de la línea de alto de García Roel al centro del cruce
    const float PASO = 20f;            // separación de los checkpoints de curva

    static readonly string[] NOMBRE_ACCESO = { "Norte", "Sur", "Este", "Oeste" };
    static readonly Color[] COLOR_RUTA = { new(0.9f, 0.9f, 0.9f), new(0.7f, 0.4f, 0.9f), new(1f, 0.6f, 0.2f), new(0.2f, 0.6f, 1f) };

    // Una ruta por movimiento de cada intersección: entra por un acceso y sale por
    // cualquiera de las otras 3 calles (Python manda por cuál sale cada vehículo).
    // Cubre el carril completo de Python en esa intersección (x de 0 a separacion).
    static GameObject CrearTrazado()
    {
        var raiz = new GameObject("Trazado");
        Undo.RegisterCreatedObjectUndo(raiz, "Trazado");
        var d = Replay();
        float L = d.largo_entrada, salida = d.separacion - d.largo_entrada - d.ancho_cruce;
        var gr = Polilinea(GARCIA_ROEL);
        int n = GR_CRUCES.Length;
        for (int c = 0; c < n; c++)
        {
            var tr = Polilinea(TRANSVERSALES[c]);
            // calles que salen del centro, por acceso (0 Norte, 1 Sur, 2 Este, 3 Oeste)
            var calles = new[] { Desde(tr, TR_CRUCE[c], -1), Desde(tr, TR_CRUCE[c], +1), Desde(gr, GR_CRUCES[c], +1), Desde(gr, GR_CRUCES[c], -1) };
            float[] medio = { MEDIO_CRUCE_TR[c], MEDIO_CRUCE_TR[c], MEDIO_CRUCE_GR, MEDIO_CRUCE_GR };
            // del eje de la calle al centro de los carriles de cada lado (entrando y saliendo)
            var carrilEntra = new float[4];
            var carrilSale = new float[4];
            for (int a = 0; a < 4; a++)
            {
                float camellon = a >= 2 ? CAMELLON_GR : CAMELLON_TR[c];
                carrilEntra[a] = camellon + CARRILES_CALLE[c][a].x * Corredor3D.ANCHO_CARRIL / 2;
                carrilSale[a] = camellon + Mathf.Max(1, CARRILES_CALLE[c][a].y) * Corredor3D.ANCHO_CARRIL / 2;
            }
            // hasta dónde llega el carril de Python sobre cada calle (del centro hacia afuera).
            // En las cuadras entre dos intersecciones, la salida de una (100 m en Python) y la
            // entrada de la otra (150 m) se reparten la cuadra real en esa proporción.
            var entra = new float[4];
            var sale = new float[4];
            for (int a = 0; a < 4; a++)
            {
                int vecino = a == 2 ? c + 1 : a == 3 ? c - 1 : -1;
                if (vecino >= 0 && vecino < n)
                {
                    float cuadra = Mathf.Abs(gr.s[GR_CRUCES[vecino]] - gr.s[GR_CRUCES[c]]) - 2 * MEDIO_CRUCE_GR;
                    entra[a] = medio[a] + cuadra * L / (L + salida);
                    sale[a] = medio[a] + cuadra * salida / (L + salida);
                }
                else
                {
                    entra[a] = Mathf.Min(medio[a] + L, LargoAcceso(c, a));
                    sale[a] = Mathf.Min(medio[a] + salida, LargoAcceso(c, a));
                }
            }
            var grupo = new GameObject($"Intersección {Corredor3D.LETRAS[c]}");
            grupo.transform.SetParent(raiz.transform, false);
            for (int a = 0; a < 4; a++)
                for (int s = 0; s < 4; s++)
                    if (s != a && CARRILES_CALLE[c][s].y > 0) RutaMovimiento(grupo.transform, c, a, s, calles, medio, carrilEntra[a], carrilSale[s], entra[a], sale[s]);
        }
        return raiz;
    }

    // polilínea que sale del vértice `i` hacia adelante (+1) o hacia atrás (-1)
    static Poli Desde(Poli l, int i, int sentido)
    {
        var r = new Poli();
        for (int k = i; k >= 0 && k < l.p.Count; k += sentido)
        {
            r.s.Add(Mathf.Abs(l.s[k] - l.s[i]));
            r.p.Add(l.p[k]);
        }
        return r;
    }

    // polilínea en metros con su distancia acumulada
    class Poli
    {
        public List<Vector3> p = new();
        public List<float> s = new();
        public float Largo => s[s.Count - 1];

        public Vector3 En(float d)
        {
            if (d <= 0) return p[0] + (p[1] - p[0]).normalized * d;
            int n = p.Count;
            if (d >= Largo) return p[n - 1] + (p[n - 1] - p[n - 2]).normalized * (d - Largo);
            int i = 0;
            while (s[i + 1] < d) i++;
            return Vector3.Lerp(p[i], p[i + 1], (d - s[i]) / (s[i + 1] - s[i]));
        }

        // punto desplazado a la derecha del sentido de avance (tangente suavizada en ±6 m)
        public Vector3 Carril(float d, float desplazamiento)
        {
            var t = (En(d + 6) - En(d - 6)).normalized;
            return En(d) + new Vector3(t.z, 0, -t.x) * desplazamiento;
        }
    }

    static Poli Polilinea(Vector2[] px)
    {
        var l = new Poli();
        foreach (var v in px)
        {
            var q = Px(v.x, v.y);
            l.s.Add(l.p.Count == 0 ? 0 : l.s[l.s.Count - 1] + Vector3.Distance(l.p[l.p.Count - 1], q));
            l.p.Add(q);
        }
        return l;
    }

    static Poli Invertir(Poli a)
    {
        var l = new Poli();
        for (int i = a.p.Count - 1; i >= 0; i--)
        {
            l.p.Add(a.p[i]);
            l.s.Add(a.Largo - a.s[i]);
        }
        return l;
    }

    // punto donde se cruzan las rectas a + t·da y b - u·db (con t, u > 0); false si casi son paralelas
    static bool Esquina(Vector3 a, Vector3 da, Vector3 b, Vector3 db, out Vector3 p)
    {
        p = (a + b) / 2;
        // t·da + u·db = b - a
        float det = da.x * db.z - da.z * db.x;
        if (Mathf.Abs(det) < 0.15f) return false;
        var w = b - a;
        float t = (w.x * db.z - w.z * db.x) / det;
        float u = (da.x * w.z - da.z * w.x) / det;
        if (t <= 0 || u <= 0 || t > 60 || u > 60) return false;
        p = a + da * t;
        return true;
    }

    // checkpoints de un movimiento: inicio del carril, curvas cada PASO, Alto, (la vuelta
    // la hace la curva suave entre Alto y FinCruce), FinCruce, curvas y fin del carril
    static void RutaMovimiento(Transform padre, int c, int a, int s, Poli[] calles, float[] medio, float carrilEntra, float carrilSale, float entra, float sale)
    {
        var go = new GameObject($"{Corredor3D.LETRAS[c]} {NOMBRE_ACCESO[a]} -> {NOMBRE_ACCESO[s]}{(s == (a ^ 1) ? " (derecho)" : "")}");
        go.transform.SetParent(padre, false);
        var ruta = go.AddComponent<Ruta>();
        ruta.acceso = a;
        ruta.salida = s;
        ruta.cruces = new[] { c };
        ruta.color = s == (a ^ 1) ? COLOR_RUTA[a] : Color.Lerp(COLOR_RUTA[a], Color.black, 0.35f);

        var puntos = new List<(Vector3 pos, Checkpoint.Tipo tipo)>();
        var entrada = Invertir(calles[a]);   // de afuera hacia el centro
        float d0 = entrada.Largo - entra, d1 = entrada.Largo - medio[a];
        puntos.Add((entrada.Carril(d0, carrilEntra), Checkpoint.Tipo.Curva));
        for (float d = d0 + PASO; d < d1 - PASO * 0.4f; d += PASO) puntos.Add((entrada.Carril(d, carrilEntra), Checkpoint.Tipo.Curva));
        var alto = entrada.Carril(d1, carrilEntra);
        puntos.Add((alto, Checkpoint.Tipo.Alto));
        var fuera = calles[s];                // del centro hacia afuera
        var fin = fuera.Carril(medio[s], carrilSale);
        if (s != (a ^ 1))
        {
            // vuelta: curva de Bézier entre la línea de alto y la salida, con la esquina
            // donde se cruzan las dos direcciones como punto de control (evita que la
            // curva suave se abra fuera de la calle)
            var dirEntra = (entrada.En(d1) - entrada.En(d1 - 6)).normalized;
            var dirSale = (fuera.En(medio[s] + 6) - fuera.En(medio[s])).normalized;
            // (en vueltas muy cerradas, como las de la "Y" de B, la esquina queda detrás: se usa el centro)
            if (!Esquina(alto, dirEntra, fin, dirSale, out var esquina)) esquina = calles[a].p[0];
            foreach (float u in new[] { 0.25f, 0.5f, 0.75f })
                puntos.Add(((1 - u) * (1 - u) * alto + 2 * u * (1 - u) * esquina + u * u * fin, Checkpoint.Tipo.Curva));
        }
        puntos.Add((fin, Checkpoint.Tipo.FinCruce));
        for (float d = medio[s] + PASO; d < sale - PASO * 0.4f; d += PASO) puntos.Add((fuera.Carril(d, carrilSale), Checkpoint.Tipo.Curva));
        puntos.Add((fuera.Carril(sale, carrilSale), Checkpoint.Tipo.Curva));

        for (int k = 0; k < puntos.Count; k++)
        {
            var (pos, tipo) = puntos[k];
            var cp = new GameObject(tipo == Checkpoint.Tipo.Alto ? "Alto" : tipo == Checkpoint.Tipo.FinCruce ? "Fin cruce" : $"Checkpoint {k}");
            cp.transform.SetParent(go.transform, false);
            cp.transform.position = pos;
            cp.AddComponent<Checkpoint>().tipo = tipo;
        }
    }
}
