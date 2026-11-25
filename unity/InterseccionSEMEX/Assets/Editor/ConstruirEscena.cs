// Arma la escena, exporta el .unitypackage y compila la app, sin clics:
//   Unity -batchmode -quit -projectPath . -executeMethod ConstruirEscena.Todo
// También aparece en el menú SEMEX del Editor.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstruirEscena
{
    const string ESCENA = "Assets/Scenes/Interseccion.unity";

    [MenuItem("SEMEX/1. Construir escena")]
    public static void Escena()
    {
        Directory.CreateDirectory("Assets/Materiales");
        Directory.CreateDirectory("Assets/Scenes");
        var lit = CrearMaterial("Assets/Materiales/BaseLit.mat", "Standard");
        var unlit = CrearMaterial("Assets/Materiales/BaseUnlit.mat", "Unlit/Color");

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional;
        sol.intensity = 1.1f;
        sol.shadows = LightShadows.Soft;
        sol.transform.rotation = Quaternion.Euler(50, -30, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

        var demo = new GameObject("Demo").AddComponent<DemoSEMEX>();
        demo.baseLit = lit;
        demo.baseUnlit = unlit;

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
        Debug.Log("Escena lista: " + ESCENA);
    }

    static Material CrearMaterial(string ruta, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, ruta);
        }
        return m;
    }

    [MenuItem("SEMEX/2. Exportar Unity Package")]
    public static void Paquete()
    {
        var salida = Path.GetFullPath("../InterseccionSEMEX.unitypackage");
        AssetDatabase.ExportPackage(new[] { "Assets/Scripts", "Assets/Editor", "Assets/Materiales", "Assets/Scenes", "Assets/StreamingAssets" },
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
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    public static void Todo()
    {
        Escena();
        Paquete();
        CompilarMac();
    }
}
