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
        var arriba = NuevoCorredor("Corredor (fija)", Vector3.zero, replay, paleta);
        var abajo = NuevoCorredor("Corredor (adaptativa)", new Vector3(0, 0, 2000), replay, paleta);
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

    static Corredor3D NuevoCorredor(string nombre, Vector3 origen, Replay replay, Paleta paleta)
    {
        var go = new GameObject(nombre);
        go.transform.position = origen;
        var c = go.AddComponent<Corredor3D>();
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
        AssetDatabase.ExportPackage(new[] { "Assets/Scripts", "Assets/Editor", "Assets/Materiales", "Assets/Scenes", "Assets/Settings", "Assets/StreamingAssets" },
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
