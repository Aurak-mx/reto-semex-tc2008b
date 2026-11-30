// Arma la escena, exporta el .unitypackage y compila la app, sin clics:
//   Unity -batchmode -quit -projectPath . -executeMethod ConstruirEscena.Todo
// También aparece en el menú SEMEX del Editor.
// La escena queda con las calles, semáforos, detectores y edificios ya puestos
// (con sus materiales .mat en Assets/Materiales); los coches salen del JSON en Play.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ConstruirEscena
{
    const string ESCENA = "Assets/Scenes/Interseccion.unity";
    const string MATERIALES = "Assets/Materiales/Escena";
    const string PREFABS = "Assets/Prefabs";
    static readonly string[] COCHES = { "Coche Sedan", "Coche Camioneta", "Coche Pickup" };
    const string URP = "Assets/Settings/URP_Corredor.asset";
    const string URP_RENDERER = "Assets/Settings/URP_Corredor_Renderer.asset";

    // Universal Render Pipeline, igual que en los proyectos de clase
    [MenuItem("SEMEX/0. Usar URP")]
    public static void UsarURP()
    {
        Directory.CreateDirectory("Assets/Settings");
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP);
        if (urp == null)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, URP_RENDERER);
            urp = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(urp, URP);
        }
        urp.shadowDistance = 450;      // el corredor mide más de 600 m
        urp.shadowCascadeCount = 4;
        urp.msaaSampleCount = 4;
        urp.supportsHDR = true;
        EditorUtility.SetDirty(urp);

        GraphicsSettings.defaultRenderPipeline = urp;
        int actual = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }
        QualitySettings.SetQualityLevel(actual, false);
        AssetDatabase.SaveAssets();
        Debug.Log("URP activo: " + GraphicsSettings.defaultRenderPipeline.name);
    }

    // ------------------------------------------------------------------ prefabs
    // Arma los prefabs de los coches (sedán, camioneta y pickup) y el Semaforo con primitivas y los guarda en Assets/Prefabs.
    // Si ya existen no los toca (para no pisar lo que se haya editado a mano en el prefab).
    [MenuItem("SEMEX/Rehacer prefabs (Coches y Semaforo)")]
    public static void RehacerPrefabs() => Prefabs(true);

    static void Prefabs(bool rehacer)
    {
        Directory.CreateDirectory(PREFABS);
        Directory.CreateDirectory(PREFABS + "/Materiales");
        AssetDatabase.DeleteAsset(PREFABS + "/Coche.prefab");   // el coche único de antes
        for (int k = 0; k < COCHES.Length; k++)
            if (rehacer || !File.Exists($"{PREFABS}/{COCHES[k]}.prefab")) PrefabCoche(COCHES[k], k);
        if (rehacer || !File.Exists(PREFABS + "/Semaforo.prefab")) PrefabSemaforo();
        AssetDatabase.SaveAssets();
    }

    static Material Mat(string nombre, Color color, bool lit = true)
    {
        string ruta = $"{PREFABS}/Materiales/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find(lit ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.color = color;
        if (lit) m.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(m);
        return m;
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
        return r;
    }

    // Los tres tipos de coche se arman con las mismas piezas y cambian las medidas.
    // Todos miden 4.4 m de largo, que es el largo del agente Vehiculo en Python.
    //   tipo 0 = sedán, 1 = camioneta (SUV), 2 = pickup
    static void PrefabCoche(string nombre, int tipo)
    {
        var raiz = new GameObject(nombre);
        var coche = raiz.AddComponent<Coche>();
        var t = raiz.transform;
        var pintura = Mat("Carroceria", Color.white);
        var oscuro = Mat("Defensa", new Color(0.12f, 0.12f, 0.13f));
        var vidrio = Mat("Vidrio", new Color(0.13f, 0.17f, 0.22f));

        float ancho = tipo == 0 ? 1.8f : 1.9f;
        float altoBase = tipo == 0 ? 0.62f : 0.74f;      // alto de la carrocería
        float piso = tipo == 0 ? 0.35f : 0.42f;          // de dónde empieza la carrocería
        float yBase = piso + altoBase / 2;
        float yCabina = piso + altoBase;                 // donde empiezan las ventanas
        float largoCabina = tipo == 0 ? 2.3f : tipo == 1 ? 3.1f : 1.5f;
        float zCabina = tipo == 0 ? -0.3f : tipo == 1 ? -0.5f : 0.3f;
        float altoCabina = tipo == 0 ? 0.52f : 0.6f;
        float radio = tipo == 0 ? 0.38f : 0.44f;

        var pintadas = new System.Collections.Generic.List<Renderer>
        {
            Pieza(t, "Carrocería", PrimitiveType.Cube, new Vector3(0, yBase, 0), new Vector3(ancho, altoBase, 4.4f), pintura),
            Pieza(t, "Techo", PrimitiveType.Cube, new Vector3(0, yCabina + altoCabina + 0.04f, zCabina), new Vector3(ancho - 0.2f, 0.08f, largoCabina - 0.3f), pintura),
            Pieza(t, "Espejo derecho", PrimitiveType.Cube, new Vector3(ancho / 2 + 0.08f, yCabina + 0.12f, zCabina + largoCabina / 2 - 0.2f), new Vector3(0.2f, 0.14f, 0.12f), pintura),
            Pieza(t, "Espejo izquierdo", PrimitiveType.Cube, new Vector3(-ancho / 2 - 0.08f, yCabina + 0.12f, zCabina + largoCabina / 2 - 0.2f), new Vector3(0.2f, 0.14f, 0.12f), pintura),
        };
        Pieza(t, "Ventanas", PrimitiveType.Cube, new Vector3(0, yCabina + altoCabina / 2, zCabina), new Vector3(ancho - 0.14f, altoCabina, largoCabina), vidrio);
        if (tipo == 1)
        {
            // camioneta: barras en el techo
            Pieza(t, "Barra derecha", PrimitiveType.Cube, new Vector3(0.7f, yCabina + altoCabina + 0.14f, zCabina), new Vector3(0.06f, 0.06f, 2.2f), oscuro);
            Pieza(t, "Barra izquierda", PrimitiveType.Cube, new Vector3(-0.7f, yCabina + altoCabina + 0.14f, zCabina), new Vector3(0.06f, 0.06f, 2.2f), oscuro);
        }
        if (tipo == 2)
        {
            // pickup: caja abierta atrás
            pintadas.Add(Pieza(t, "Caja derecha", PrimitiveType.Cube, new Vector3(ancho / 2 - 0.05f, yCabina + 0.17f, -1.3f), new Vector3(0.1f, 0.34f, 1.75f), pintura));
            pintadas.Add(Pieza(t, "Caja izquierda", PrimitiveType.Cube, new Vector3(-ancho / 2 + 0.05f, yCabina + 0.17f, -1.3f), new Vector3(0.1f, 0.34f, 1.75f), pintura));
            pintadas.Add(Pieza(t, "Tapa de la caja", PrimitiveType.Cube, new Vector3(0, yCabina + 0.17f, -2.15f), new Vector3(ancho, 0.34f, 0.1f), pintura));
            Pieza(t, "Piso de la caja", PrimitiveType.Cube, new Vector3(0, yCabina + 0.01f, -1.3f), new Vector3(ancho - 0.2f, 0.03f, 1.7f), oscuro);
        }
        coche.carroceria = pintadas.ToArray();

        Pieza(t, "Defensa delantera", PrimitiveType.Cube, new Vector3(0, piso + 0.08f, 2.2f), new Vector3(ancho + 0.06f, 0.22f, 0.16f), oscuro);
        Pieza(t, "Defensa trasera", PrimitiveType.Cube, new Vector3(0, piso + 0.08f, -2.2f), new Vector3(ancho + 0.06f, 0.22f, 0.16f), oscuro);
        Pieza(t, "Parrilla", PrimitiveType.Cube, new Vector3(0, yBase + 0.02f, 2.21f), new Vector3(0.9f, tipo == 0 ? 0.2f : 0.3f, 0.04f), oscuro);
        coche.techo = Pieza(t, "Luz de estado", PrimitiveType.Sphere, new Vector3(0, yCabina + altoCabina + 0.2f, zCabina), new Vector3(0.5f, 0.3f, 0.5f), Mat("Luz de estado", Coche.ColorEstado[0], false));
        var faro = Mat("Faro", new Color(1f, 0.97f, 0.8f), false);
        float yLuz = yBase + altoBase * 0.22f, xLuz = ancho / 2 - 0.25f;
        Pieza(t, "Faro izquierdo", PrimitiveType.Cube, new Vector3(-xLuz, yLuz, 2.21f), new Vector3(0.36f, 0.16f, 0.05f), faro);
        Pieza(t, "Faro derecho", PrimitiveType.Cube, new Vector3(xLuz, yLuz, 2.21f), new Vector3(0.36f, 0.16f, 0.05f), faro);

        // llantas con rin: giran según lo que avanza el coche
        var llanta = Mat("Llanta", new Color(0.06f, 0.06f, 0.06f));
        var rin = Mat("Rin", new Color(0.75f, 0.76f, 0.78f));
        string[] nombres = { "Llanta delantera derecha", "Llanta delantera izquierda", "Llanta trasera derecha", "Llanta trasera izquierda" };
        float xLl = ancho / 2 - 0.06f;
        Vector3[] pos = { new(xLl, radio, 1.4f), new(-xLl, radio, 1.4f), new(xLl, radio, -1.4f), new(-xLl, radio, -1.4f) };
        coche.llantas = new Transform[4];
        for (int k = 0; k < 4; k++)
        {
            var r = Pieza(t, nombres[k], PrimitiveType.Cylinder, pos[k], new Vector3(radio * 2, 0.14f, radio * 2), llanta);
            r.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Pieza(r.transform, "Rin", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.55f, 1.08f, 0.55f), rin);
            Pieza(r.transform, "Birlo", PrimitiveType.Cube, Vector3.zero, new Vector3(0.42f, 2.2f, 0.1f), oscuro);
            coche.llantas[k] = r.transform;
        }
        var freno = Mat("Luz de freno", new Color(0.35f, 0.05f, 0.05f), false);
        coche.frenos = new[]
        {
            Pieza(t, "Freno derecho", PrimitiveType.Cube, new Vector3(xLuz, yLuz, -2.21f - (tipo == 2 ? 0.05f : 0)), new Vector3(0.36f, 0.16f, 0.05f), freno),
            Pieza(t, "Freno izquierdo", PrimitiveType.Cube, new Vector3(-xLuz, yLuz, -2.21f - (tipo == 2 ? 0.05f : 0)), new Vector3(0.36f, 0.16f, 0.05f), freno),
        };
        PrefabUtility.SaveAsPrefabAsset(raiz, $"{PREFABS}/{nombre}.prefab");
        Object.DestroyImmediate(raiz);
    }

    // el semáforo ve hacia +z (hacia los coches que llegan); su origen es la base del poste
    static void PrefabSemaforo()
    {
        var raiz = new GameObject("Semaforo");
        var sem = raiz.AddComponent<Semaforo>();
        var t = raiz.transform;
        Pieza(t, "Poste", PrimitiveType.Cylinder, new Vector3(0, 2.5f, 0), new Vector3(0.25f, 2.5f, 0.25f), Mat("Poste", new Color(0.15f, 0.15f, 0.15f)));
        Pieza(t, "Caja", PrimitiveType.Cube, new Vector3(0, 5.6f, 0), new Vector3(0.9f, 2.6f, 0.6f), Mat("Caja semaforo", new Color(0.1f, 0.1f, 0.1f)));
        Pieza(t, "Visera", PrimitiveType.Cube, new Vector3(0, 6.95f, 0.2f), new Vector3(1.0f, 0.08f, 0.9f), Mat("Caja semaforo", new Color(0.1f, 0.1f, 0.1f)));
        sem.rojo = Pieza(t, "Foco rojo", PrimitiveType.Sphere, new Vector3(0, 6.4f, 0.35f), Vector3.one * 0.6f, Mat("Foco rojo", new Color(0.25f, 0.05f, 0.05f), false));
        sem.amarillo = Pieza(t, "Foco amarillo", PrimitiveType.Sphere, new Vector3(0, 5.6f, 0.35f), Vector3.one * 0.6f, Mat("Foco amarillo", new Color(0.25f, 0.2f, 0.03f), false));
        sem.verde = Pieza(t, "Foco verde", PrimitiveType.Sphere, new Vector3(0, 4.8f, 0.35f), Vector3.one * 0.6f, Mat("Foco verde", new Color(0.03f, 0.22f, 0.08f), false));
        PrefabUtility.SaveAsPrefabAsset(raiz, PREFABS + "/Semaforo.prefab");
        Object.DestroyImmediate(raiz);
    }

    [MenuItem("SEMEX/1. Construir escena")]
    public static void Escena()
    {
        UsarURP();
        Directory.CreateDirectory("Assets/Materiales");
        Directory.CreateDirectory("Assets/Scenes");
        var lit = CrearMaterial("Assets/Materiales/BaseLit.mat", "Universal Render Pipeline/Lit");
        var unlit = CrearMaterial("Assets/Materiales/BaseUnlit.mat", "Universal Render Pipeline/Unlit");
        lit.SetFloat("_Smoothness", 0.15f);   // calles y edificios mate
        EditorUtility.SetDirty(lit);

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional;
        sol.intensity = 1.1f;
        sol.shadows = LightShadows.Soft;
        sol.transform.rotation = Quaternion.Euler(50, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

        // los dos corredores (arriba la fija, abajo la adaptativa), armados con la geometría del replay
        var replay = JsonUtility.FromJson<Replay>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "alta_fija.json")));
        var paleta = new Paleta(lit, unlit);
        Prefabs(false);
        var coche = System.Array.ConvertAll(COCHES, c => AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS}/{c}.prefab"));
        var semaforo = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "/Semaforo.prefab");
        var arriba = NuevoCorredor("Corredor (fija)", Vector3.zero, replay, paleta, coche, semaforo);
        var abajo = NuevoCorredor("Corredor (adaptativa)", new Vector3(0, 0, 2000), replay, paleta, coche, semaforo);
        GuardarMateriales(arriba, abajo);

        // cámaras en la vista del corredor; en Play la cámara libre las mueve
        float f = (900 - 66) / 2f / 900;
        var camArriba = DemoSEMEX.CrearCamara("Cámara fija");
        var camAbajo = DemoSEMEX.CrearCamara("Cámara adaptativa");
        camArriba.rect = new Rect(0, f, 1, f);
        camAbajo.rect = new Rect(0, 0, 1, f);
        foreach (var (cam, c) in new[] { (camArriba, arriba), (camAbajo, abajo) })
        {
            var centro = c.CentroCorredor;
            cam.transform.position = centro + new Vector3(0, 150, -175);
            cam.transform.LookAt(centro + new Vector3(0, 0, -10));
            cam.fieldOfView = 36;
        }

        var demo = new GameObject("Demo").AddComponent<DemoSEMEX>();
        demo.baseLit = lit;
        demo.baseUnlit = unlit;
        demo.arriba = arriba;
        demo.abajo = abajo;
        demo.camArriba = camArriba;
        demo.camAbajo = camAbajo;
        demo.cochePrefabs = coche;
        demo.semaforoPrefab = semaforo;
        // conexión con Python (agent.py), como el AgentController de clase
        var agentes = demo.gameObject.AddComponent<AgentController>();
        agentes.arriba = arriba;
        agentes.abajo = abajo;
        demo.agentes = agentes;

        EditorSceneManager.SaveScene(escena, ESCENA);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ESCENA, true) };
        PlayerSettings.productName = "Interseccion SEMEX";
        PlayerSettings.companyName = "TC2008B";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        AssetDatabase.SaveAssets();

        // en el Editor: encuadrar el corredor de arriba en la Scene view
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.Frame(new Bounds(arriba.CentroCorredor, new Vector3(arriba.Largo, 40, 260)), false);
            SceneView.lastActiveSceneView.Repaint();
        }
        Debug.Log("Escena lista: " + ESCENA);
    }

    static Corredor3D NuevoCorredor(string nombre, Vector3 origen, Replay replay, Paleta paleta, GameObject[] coche, GameObject semaforo)
    {
        var go = new GameObject(nombre);
        go.transform.position = origen;
        var c = go.AddComponent<Corredor3D>();
        c.cochePrefabs = coche;
        c.semaforoPrefab = semaforo;
        c.Construir(replay, paleta);
        return c;
    }

    // cada color de la escena queda como un archivo .mat (Asfalto, Banqueta, Poste...)
    static void GuardarMateriales(params Corredor3D[] corredores)
    {
        AssetDatabase.DeleteAsset(MATERIALES);
        Directory.CreateDirectory(MATERIALES);
        AssetDatabase.Refresh();
        foreach (var c in corredores)
            foreach (var r in c.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m != null && !EditorUtility.IsPersistent(m))
                    AssetDatabase.CreateAsset(m, $"{MATERIALES}/{m.name}.mat");
            }
        AssetDatabase.SaveAssets();
    }

    static Material CrearMaterial(string ruta, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, ruta);
        }
        else if (m.shader.name != shader)
        {
            m.shader = Shader.Find(shader);   // venía de Built-in (Standard / Unlit/Color)
            m.color = Color.white;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("SEMEX/2. Exportar Unity Package")]
    public static void Paquete()
    {
        var salida = Path.GetFullPath("../InterseccionSEMEX.unitypackage");
        AssetDatabase.ExportPackage(new[] { "Assets/Scripts", "Assets/Editor", "Assets/Materiales", "Assets/Scenes", "Assets/Prefabs", "Assets/Settings", "Assets/StreamingAssets" },
            salida, ExportPackageOptions.Recurse);
        Debug.Log("Paquete: " + salida);
    }

    [MenuItem("SEMEX/3. Compilar app de macOS")]
    public static void CompilarMac()
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ESCENA },
            locationPathName = Path.GetFullPath("../Build/InterseccionSEMEX.app"),
            target = BuildTarget.StandaloneOSX,
        });
        Debug.Log("Compilación: " + r.summary.result);
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }

    public static void Todo()
    {
        Escena();
        Paquete();
        CompilarMac();
    }
}
