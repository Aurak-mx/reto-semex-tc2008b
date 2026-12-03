// Demostración comparativa del corredor García Roel (3 intersecciones en línea):
// la misma demanda y las mismas llegadas (misma semilla) con dos políticas al
// mismo tiempo, en pantalla dividida en dos bandas.
//   Arriba: A. Tiempos fijos (baseline, con el mismo desfase entre intersecciones)
//   Abajo:  la política adaptativa elegida (B actuada, C split coordinado o la mixta, la propuesta)
// Los datos vienen de los JSON que deja Python en StreamingAssets (integración fuera de línea).
//
// Dos modelos de simulación: 2 fases (NS / EO, el que usa el equipo: simulacion.py) y 4 fases (un
// verde por acceso con vueltas y carriles: simulacion_4fases.py). En vivo, agent.py corre el que se
// pida; los replays guardados están en StreamingAssets (2 fases) y StreamingAssets/4fases.
// F cambia de modelo y la simulación vuelve a empezar desde el segundo 1.
//
// Controles: 1-5 escenario (5 = guion SEMEX) | Q/W/E política de abajo | Tab intersección en foco
//            V vista fija | F 2 / 4 fases | H más datos | Espacio pausa | + / - velocidad | flechas ±60 s | R reiniciar
// Cámara libre (las dos bandas se mueven igual):
//   arrastrar = girar alrededor de lo que se ve al centro | Shift o botón de en medio + arrastrar = mover
//   rueda = acercar / alejar | clic derecho (u Option) + arrastrar = voltear a ver, y con WASD / Q E = volar
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class DemoSEMEX : MonoBehaviour
{
    public Material baseLit;
    public Material baseUnlit;
    // los arma el script del Editor y quedan en la escena
    public Corredor3D arriba, abajo;
    public Camera camArriba, camAbajo;
    // prefabs de los agentes (Assets/Prefabs)
    public GameObject[] cochePrefabs;
    public GameObject semaforoPrefab;
    // en vivo: los agentes vienen de Python (agent.py). Si no hay conexión, se usa el replay guardado.
    public bool enVivo = true;
    public AgentController agentes;

    static readonly string[] ESCENARIOS = { "baja", "media", "alta", "alta_balanceada", "guion_semex" };
    static readonly string[] NOMBRE_ESC = { "Baja", "Media", "Alta (pico)", "Alta balanc.", "Guion SEMEX" };
    static readonly string[] POLITICAS = { "actuada", "split", "mixta" };
    static readonly string[] NOMBRE_POL = { "B. Actuada", "C. Split coord.", "Mixta" };
    static readonly string[] ESTADOS = { "circulando", "desacelerando", "detenido", "esperando", "cruzando" };
    static readonly string[] VISTAS = { "corredor", "cenital", "intersección", "nivel de calle" };
    static readonly float[] VELOCIDADES = { 1, 2, 5, 10, 20 };
    static readonly Color[] COLOR_CRUCE = { new(1f, 0.62f, 0.2f), new(0.25f, 0.85f, 0.8f), new(0.95f, 0.45f, 0.75f), Color.white };
    static readonly string[] NOMBRE_MODELO = { "2 fases", "4 fases" };
    static readonly string[] CARPETA_MODELO = { "", "4fases" };   // subcarpeta de StreamingAssets con los replays
    const float BARRA = 66;

    int escenario = 2, politica = 2, vel = 2, vista = 0, foco = 0;
    int modelo = 0;          // 0 = 2 fases, 1 = 4 fases
    float t = 1;
    bool pausa;
    bool detalle;   // H: tabla del controlador, detectores, gráfica, leyenda y ayuda de la cámara (apagado = vista para presentar)
    Paleta paleta;
    Texture2D pixel;
    GUIStyle chico, normal, titulo, grande;
    readonly Dictionary<string, Replay> cache = new();
    Vector2 pantalla;

    // pose de la cámara, relativa al origen de cada corredor (así las dos bandas ven lo mismo)
    Vector3 camPos;
    float yaw, pitch, fov = 40;
    Vector2 mouseAntes;
    int arrastre = -1;   // -1 nada, 0 girar alrededor, 1 voltear/volar, 2 mover

    // modo captura (para evidencias): -captura ruta.png -escenario 2 -politica 1 -t 600 -vista 0 -foco 0
    string rutaCaptura;
    int esperaCaptura = 30;
    // modo grabación (para el video): -grabar carpeta -cuadros 600 -velocidad 3
    string carpetaVideo;
    int cuadrosVideo, cuadroVideo;

    void Start()
    {
        Application.targetFrameRate = 60;
        paleta = new Paleta(baseLit, baseUnlit);
        pixel = new Texture2D(1, 1);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
        if (camArriba == null) camArriba = CrearCamara("Cámara fija");
        if (camAbajo == null) camAbajo = CrearCamara("Cámara adaptativa");
        // escena final: los dos corredores comparten el entorno y cada cámara solo ve sus coches
        if (arriba != null && abajo != null && arriba.capa >= 0 && abajo.capa >= 0)
        {
            camArriba.cullingMask &= ~(1 << abajo.capa);
            camAbajo.cullingMask &= ~(1 << arriba.capa);
        }
        LeerArgumentos();
        Cargar();
        PonerVista();
    }

    void LeerArgumentos()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
        {
            if (a[i] == "-captura") rutaCaptura = a[i + 1];
            if (a[i] == "-escenario") escenario = int.Parse(a[i + 1]);
            if (a[i] == "-politica") politica = int.Parse(a[i + 1]);
            if (a[i] == "-t") t = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture);
            if (a[i] == "-vista") vista = int.Parse(a[i + 1]);
            if (a[i] == "-foco") foco = int.Parse(a[i + 1]);
            if (a[i] == "-grabar") carpetaVideo = a[i + 1];
            if (a[i] == "-cuadros") cuadrosVideo = int.Parse(a[i + 1]);
            if (a[i] == "-velocidad") vel = int.Parse(a[i + 1]);
            if (a[i] == "-fases") modelo = a[i + 1] == "4" ? 1 : 0;
        }
        // las capturas y el video usan el replay guardado, para que siempre salgan igual
        if (rutaCaptura != null || carpetaVideo != null || System.Array.IndexOf(a, "-replay") >= 0 || agentes == null) enVivo = false;
        if (rutaCaptura != null) pausa = true;
        if (carpetaVideo != null)
        {
            Directory.CreateDirectory(carpetaVideo);
            Time.captureFramerate = 30;   // tiempo fijo por cuadro, aunque la captura sea lenta
        }
    }

    public static Camera CrearCamara(string nombre)
    {
        var go = new GameObject(nombre);
        var cam = go.AddComponent<Camera>();
        cam.farClipPlane = 2500;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.62f, 0.76f, 0.9f);
        return cam;
    }

    Replay Leer(string nombre)
    {
        string clave = CARPETA_MODELO[modelo] + "/" + nombre;
        if (cache.TryGetValue(clave, out var r)) return r;
        var ruta = Path.Combine(Application.streamingAssetsPath, CARPETA_MODELO[modelo], nombre + ".json");
        r = JsonUtility.FromJson<Replay>(File.ReadAllText(ruta));
        cache[clave] = r;
        return r;
    }

    // cambia entre el modelo de 2 y 4 fases: se detiene lo que iba y empieza otra vez desde el segundo 1
    void CambiarModelo()
    {
        modelo = 1 - modelo;
        Cargar();
        t = 1;
    }

    // cambia de escenario o de política sin mover la cámara: los corredores de la escena
    // solo cambian de datos y de coches
    void Cargar()
    {
        var e = ESCENARIOS[escenario];
        if (enVivo)
        {
            // Python crea los modelos y manda los agentes paso a paso
            agentes.Iniciar(e, POLITICAS[politica], modelo == 1 ? 4 : 2, paleta, camArriba, camAbajo);
            t = 1;
            return;
        }
        var fija = Leer(e + "_fija");
        var adaptativa = Leer(e + "_" + POLITICAS[politica]);
        if (arriba == null) arriba = Corredor3D.Crear("Corredor (fija)", fija, Vector3.zero, paleta, cochePrefabs, semaforoPrefab);
        if (abajo == null) abajo = Corredor3D.Crear("Corredor (adaptativa)", adaptativa, new Vector3(0, 0, 2000), paleta, cochePrefabs, semaforoPrefab);
        arriba.Usar(fija, paleta, camArriba);
        abajo.Usar(adaptativa, paleta, camAbajo);
        foco = Mathf.Clamp(foco, 0, arriba.N - 1);
    }

    // la interfaz se dibuja en una pantalla "virtual" de 1600 x 900 que se escala a la ventana
    static float Escala => Mathf.Max(0.3f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
    static float AnchoV => Screen.width / Escala;
    static float AltoV => Screen.height / Escala;
    // las dos bandas: arriba la fija, abajo la adaptativa
    static float AltoBanda => (AltoV - BARRA) / 2f;

    void PonerBandas()
    {
        float f = AltoBanda / AltoV;
        camArriba.rect = new Rect(0, f, 1, f);
        camAbajo.rect = new Rect(0, 0, 1, f);
        pantalla = new Vector2(Screen.width, Screen.height);
    }

    // vistas fijas (tecla V y Tab); la cámara libre parte de aquí
    void PonerVista()
    {
        Vector3 centro = (vista < 2 ? arriba.CentroCorredor : arriba.Centro(foco)) - arriba.transform.position;
        Vector3 pos, mira;
        switch (vista)
        {
            case 0: pos = new(0, 150, -175); mira = new(0, 0, -10); fov = 36; break;
            case 1: pos = new(0, 430, -1); mira = new(0, 0, 0); fov = 30; break;
            case 2: pos = new(-10, 62, -92); mira = new(-5, 0, -12); fov = 42; break;
            default: pos = new(-75, 9, -7); mira = new(10, 0, 0); fov = 50; break;   // sobre García Roel, viendo hacia el cruce
        }
        camPos = centro + pos;
        var ang = Quaternion.LookRotation(centro + mira - camPos).eulerAngles;
        yaw = ang.y;
        pitch = ang.x > 180 ? ang.x - 360 : ang.x;
        PonerBandas();
        AplicarCamara();
    }

    void AplicarCamara()
    {
        var rot = Quaternion.Euler(pitch, yaw, 0);
        foreach (var (cam, c) in new[] { (camArriba, arriba), (camAbajo, abajo) })
        {
            cam.transform.SetPositionAndRotation(c.transform.position + camPos, rot);
            cam.fieldOfView = fov;
        }
    }

    // punto del piso que se ve al centro de la pantalla (alrededor de él se gira)
    Vector3 Pivote()
    {
        var f = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
        if (f.y < -0.05f) return camPos + f * (camPos.y / -f.y);
        return camPos + f * 120;
    }

    void CamaraLibre()
    {
        Vector2 m = Input.mousePosition;
        Vector2 d = m - mouseAntes;
        mouseAntes = m;
        bool enBarra = Screen.height - m.y < BARRA * Escala;
        bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool cmd = Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);

        if (!enBarra)
        {
            if (Input.GetMouseButtonDown(0)) arrastre = alt ? 1 : shift || cmd ? 2 : 0;
            if (Input.GetMouseButtonDown(1)) arrastre = 1;
            if (Input.GetMouseButtonDown(2)) arrastre = 2;
        }
        if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2)) arrastre = -1;

        var rot = Quaternion.Euler(pitch, yaw, 0);
        d /= Escala;   // mismo movimiento en pantallas retina y normales
        if (arrastre == 0)
        {
            // girar alrededor del punto que se ve al centro
            var piv = Pivote();
            float dist = Vector3.Distance(camPos, piv);
            yaw += d.x * 0.25f;
            pitch = Mathf.Clamp(pitch - d.y * 0.25f, 3, 89);
            camPos = piv - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * dist;
        }
        else if (arrastre == 1)
        {
            // voltear a ver (primera persona) y volar con WASD / Q E
            yaw += d.x * 0.2f;
            pitch = Mathf.Clamp(pitch - d.y * 0.2f, -89, 89);
            rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 mov = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) mov += rot * Vector3.forward;
            if (Input.GetKey(KeyCode.S)) mov -= rot * Vector3.forward;
            if (Input.GetKey(KeyCode.D)) mov += rot * Vector3.right;
            if (Input.GetKey(KeyCode.A)) mov -= rot * Vector3.right;
            if (Input.GetKey(KeyCode.E)) mov += Vector3.up;
            if (Input.GetKey(KeyCode.Q)) mov -= Vector3.up;
            camPos += mov * (shift ? 120 : 35) * Time.unscaledDeltaTime;
        }
        else if (arrastre == 2)
        {
            // mover la cámara de lado y hacia arriba/abajo (más rápido entre más lejos)
            float k = Mathf.Max(8f, Vector3.Distance(camPos, Pivote())) * 0.0025f;
            camPos -= (rot * Vector3.right * d.x + rot * Vector3.up * d.y) * k;
        }

        float rueda = Mathf.Clamp(Input.mouseScrollDelta.y, -5, 5);
        if (rueda != 0 && !enBarra)
        {
            // acercarse hacia lo que se ve al centro (sin atravesar el piso)
            float dist = Vector3.Distance(camPos, Pivote());
            camPos += rot * Vector3.forward * rueda * Mathf.Clamp(dist * 0.1f, 1f, 60f);
        }
        camPos.y = Mathf.Max(camPos.y, 1.2f);
        AplicarCamara();
    }

    void Update()
    {
        for (int k = 0; k < 5; k++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + k)) { escenario = k; Cargar(); }
        bool volando = arrastre == 1;   // con clic derecho, Q/W/E mueven la cámara en vez de cambiar política
        if (!volando && Input.GetKeyDown(KeyCode.Q)) { politica = 0; Cargar(); }
        if (!volando && Input.GetKeyDown(KeyCode.W)) { politica = 1; Cargar(); }
        if (!volando && Input.GetKeyDown(KeyCode.E)) { politica = 2; Cargar(); }
        if (Input.GetKeyDown(KeyCode.Tab)) { foco = (foco + 1) % arriba.N; PonerVista(); }
        if (Input.GetKeyDown(KeyCode.Space)) pausa = !pausa;
        if (Input.GetKeyDown(KeyCode.H)) detalle = !detalle;
        if (Input.GetKeyDown(KeyCode.F)) CambiarModelo();
        if (Input.GetKeyDown(KeyCode.R)) t = 1;
        if (Input.GetKeyDown(KeyCode.V)) { vista = (vista + 1) % VISTAS.Length; PonerVista(); }
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) vel = Mathf.Min(vel + 1, VELOCIDADES.Length - 1);
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) vel = Mathf.Max(vel - 1, 0);
        if (Input.GetKeyDown(KeyCode.RightArrow)) t += 60;
        if (Input.GetKeyDown(KeyCode.LeftArrow)) t = Mathf.Max(1, t - 60);
        if (rutaCaptura == null && carpetaVideo == null) CamaraLibre();
        if (pantalla.x != Screen.width || pantalla.y != Screen.height) PonerBandas();

        if (enVivo && agentes.fallo)
        {
            // agent.py no está corriendo: seguir con el replay guardado
            enVivo = false;
            Cargar();
        }
        if (enVivo)
        {
            agentes.hasta = t + 2 + VELOCIDADES[vel];
            if (!agentes.listo) return;   // todavía no llega el primer paso
        }

        if (!pausa) t += Time.deltaTime * VELOCIDADES[vel];
        t = Mathf.Clamp(t, 1, Mathf.Min(arriba.NumCuadros, abajo.NumCuadros));
        arriba.Actualizar(t);
        abajo.Actualizar(t);

        if (rutaCaptura != null && --esperaCaptura == 0)
        {
            ScreenCapture.CaptureScreenshot(rutaCaptura);
            Invoke(nameof(Salir), 1f);
        }
        if (carpetaVideo != null && Time.frameCount > 10)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(carpetaVideo, $"f{cuadroVideo:00000}.png"));
            if (++cuadroVideo >= cuadrosVideo) Application.Quit();
        }
    }

    void Salir() => Application.Quit();

    // ---------------------------------------------------------------- interfaz
    void Estilos()
    {
        if (normal != null) return;
        chico = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = false, clipping = TextClipping.Clip };
        normal = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
        titulo = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, richText = true };
        grande = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
    }

    void Caja(Rect r, Color c)
    {
        var antes = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, pixel);
        GUI.color = antes;
    }

    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    void OnGUI()
    {
        Estilos();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));
        float w = AnchoV, bh = AltoBanda;
        if (enVivo && !agentes.listo)
        {
            Caja(new Rect(0, 0, w, BARRA), new Color(0, 0, 0, 0.8f));
            GUI.Label(new Rect(0, 18, w, 28), "Conectando con Python (agent.py) en " + agentes.url + " …", grande);
            return;
        }
        string modo = enVivo ? "<color=#7CFC7C>● en vivo: agent.py</color>" : "<color=#aaaaaa>○ replay guardado</color>";

        // barra superior: dos renglones
        Caja(new Rect(0, 0, w, BARRA), new Color(0, 0, 0, 0.8f));
        int min = (int)t / 60, seg = (int)t % 60;
        GUI.Label(new Rect(12, 6, 760, 24), $"<b>Reto SEMEX · Corredor García Roel · {NOMBRE_MODELO[modelo]}</b>   t = {min:00}:{seg:00}   ×{VELOCIDADES[vel]}{(pausa ? "  ⏸" : "")}   {modo}", normal);
        Comparacion(new Rect(w - 800, 4, 790, 28));
        float bx = 12;
        for (int k = 0; k < ESCENARIOS.Length; k++)
            if (GUI.Toggle(new Rect(bx + k * 112, 36, 108, 24), escenario == k, $"{k + 1} {NOMBRE_ESC[k]}", "Button") && escenario != k) { escenario = k; Cargar(); }
        bx += ESCENARIOS.Length * 112 + 16;
        for (int k = 0; k < 3; k++)
            if (GUI.Toggle(new Rect(bx + k * 122, 36, 118, 24), politica == k, $"{"QWE"[k]} {NOMBRE_POL[k]}", "Button") && politica != k) { politica = k; Cargar(); }
        bx += 3 * 122 + 16;
        if (GUI.Button(new Rect(bx, 36, 150, 24), $"Tab foco: {Corredor3D.LETRAS[foco]}")) { foco = (foco + 1) % arriba.N; PonerVista(); }
        if (GUI.Button(new Rect(bx + 156, 36, 150, 24), $"V vista: {VISTAS[vista]}")) { vista = (vista + 1) % VISTAS.Length; PonerVista(); }
        if (GUI.Button(new Rect(bx + 312, 36, 130, 24), detalle ? "H menos datos" : "H más datos")) detalle = !detalle;
        if (GUI.Button(new Rect(bx + 448, 36, 116, 24), $"F {NOMBRE_MODELO[modelo]}")) CambiarModelo();
        if (GUI.Button(new Rect(w - 60, 36, 50, 24), pausa ? "▶" : "⏸")) pausa = !pausa;

        Banda(arriba, new Rect(0, BARRA, w, bh));
        Banda(abajo, new Rect(0, BARRA + bh, w, bh));
        Caja(new Rect(0, BARRA + bh - 1, w, 3), new Color(0, 0, 0, 0.9f));
        if (!detalle) return;

        // leyenda de estados (arriba a la derecha, debajo de las cajas de modo de cada cruce)
        float lx = w - 132, ly = BARRA + 64;
        Caja(new Rect(lx - 6, ly - 4, 128, 5 * 18 + 8), new Color(0, 0, 0, 0.55f));
        for (int k = 0; k < 5; k++)
        {
            Caja(new Rect(lx, ly + k * 18 + 3, 10, 10), Coche.ColorEstado[k]);
            GUI.Label(new Rect(lx + 16, ly + k * 18 - 1, 110, 18), ESTADOS[k], chico);
        }

        // ayuda de la cámara libre (a la izquierda de la leyenda)
        if (rutaCaptura == null && carpetaVideo == null)
        {
            var ayuda = new Rect(lx - 6 - 296, ly - 4, 290, 5 * 18 + 8);
            Caja(ayuda, new Color(0, 0, 0, 0.55f));
            GUI.Label(new Rect(ayuda.x + 8, ayuda.y + 3, 280, 92),
                "<b>Cámara libre</b>\n" +
                "Arrastrar: girar alrededor\n" +
                "Shift + arrastrar: mover   ·   Rueda: acercar\n" +
                "Clic der. (u Option) + arrastrar: voltear\n" +
                "   … y WASD / Q E para volar   ·   V: vista fija", chico);
        }
    }

    void Comparacion(Rect r)
    {
        var a = arriba.CuadroEn(t);
        var b = abajo.CuadroEn(t);
        // negativo = la propuesta espera menos que la fija
        string mejora = a.wprom > 0 ? $"{(b.wprom - a.wprom) / a.wprom * 100:+0;−0;0} %" : "–";
        int fa = 0, fb = 0;
        foreach (var e in a.cr) foreach (var q in e.Q) fa += q;
        foreach (var e in b.cr) foreach (var q in e.Q) fb += q;
        GUI.Label(r, $"Espera: fija {a.wprom:0.0} s → {NOMBRE_POL[politica]} {b.wprom:0.0} s ({mejora})   ·   Fila: {fa} → {fb}", grande);
    }

    void Banda(Corredor3D c, Rect r)
    {
        var cu = c.CuadroEn(t);
        var d = c.datos;
        int filaTotal = 0;
        foreach (var e in cu.cr) foreach (var q in e.Q) filaTotal += q;

        // título y totales
        Caja(new Rect(r.x + 8, r.y + 6, 760, 46), new Color(0.03f, 0.05f, 0.08f, 0.8f));
        string extra = d.politica == "split" ? $" · permanencia {d.permanencia:0} s" : "";
        GUI.Label(new Rect(r.x + 16, r.y + 7, 750, 24), $"{d.nombre_politica}   <size=12><color=#aaaaaa>escenario {d.escenario} · desfase {d.desfase:0} s{extra}</color></size>", titulo);
        GUI.Label(new Rect(r.x + 16, r.y + 29, 750, 22),
            $"Espera prom.: <b>{cu.wprom:0.0} s</b>   Salieron: <b>{cu.proc}</b>   Fila total: <b>{filaTotal}</b>   " +
            $"<color=#aaaaaa>{(d.W_final > 0 ? $"Hora completa: {d.W_final:0.0} s" : "")}{(detalle ? $" · VFC {c.visibles}/{c.totales} coches dibujados" : "")}</color>", chico);

        // modo de cada cruce: gris = plan fijo, azul = modo pico de la mixta (pegadas a la derecha)
        if (d.politica == "fija" || d.politica == "mixta")
        {
            for (int k = 0; k < c.N; k++)
            {
                bool pico = cu.cr[k].modo == "pico";
                var caja = new Rect(r.xMax - 8 - (c.N - k) * 168 + 8, r.y + 6, 160, 46);
                Caja(caja, pico ? new Color(0.16f, 0.47f, 0.84f, 0.95f) : new Color(0.30f, 0.32f, 0.36f, 0.9f));
                GUI.Label(caja, $"<color=#ffffff>{Corredor3D.LETRAS[k]} · {(pico ? "MODO PICO" : "FIJO")}</color>", grande);
            }
        }

        if (!detalle) return;

        // tabla del corredor: un renglón por intersección
        float th = 20 * (c.N + 1) + 10;
        var tabla = new Rect(r.x + 8, r.yMax - th - 6, 760, th);
        Caja(tabla, new Color(0.03f, 0.05f, 0.08f, 0.82f));
        string[] cab = { "Intersección", "Fase", "Plan NS/EO", "Fila", "Aviso", "Decisión del controlador" };
        float[] xs = { 0, 160, 330, 420, 465, 520 };
        for (int k = 0; k < cab.Length; k++) GUI.Label(new Rect(tabla.x + 8 + xs[k], tabla.y + 4, 240, 18), $"<color=#9fb3c8>{cab[k]}</color>", chico);
        for (int k = 0; k < c.N; k++)
        {
            var e = cu.cr[k];
            float y = tabla.y + 24 + k * 20;
            if (k == foco) Caja(new Rect(tabla.x + 2, y - 1, tabla.width - 4, 19), new Color(1, 1, 1, 0.08f));
            string nombre = d.cruces[k].Contains("×") ? d.cruces[k].Substring(d.cruces[k].IndexOf('×') + 2) : d.cruces[k];
            if (nombre.Contains(" /")) nombre = nombre.Substring(0, nombre.IndexOf(" /"));   // solo la primera calle, para que quepa
            GUI.Label(new Rect(tabla.x + 8, y, 160, 18), $"<color={Hex(COLOR_CRUCE[k % 4])}><b>{Corredor3D.LETRAS[k]}</b></color> {d.cruces[k].Substring(5, 2)} {nombre}", chico);
            string col = e.intervalo == "verde" ? "#3dff6e" : e.intervalo == "intermitente" ? "#a8ff9e" : e.intervalo == "amarillo" ? "#ffd21a" : "#ff5555";
            string fase = e.intervalo == "todo_rojo" ? "todo rojo" : $"{e.fase} {e.intervalo}";
            GUI.Label(new Rect(tabla.x + 8 + xs[1], y, 170, 18), $"<color={col}><b>{fase}</b></color> {e.tf:0} s", chico);
            string plan = e.verdes != null && e.verdes.Length > 0 && e.verdes[0] > 0 ? string.Join("/", e.verdes) + " s" : "variable";
            GUI.Label(new Rect(tabla.x + 8 + xs[2], y, 90, 18), plan, chico);
            int fila = 0;
            foreach (var q in e.Q) fila += q;
            GUI.Label(new Rect(tabla.x + 8 + xs[3], y, 45, 18), $"{fila}", chico);
            GUI.Label(new Rect(tabla.x + 8 + xs[4], y, 55, 18), d.politica == "split" ? $"{e.aviso:0.00}" : "–", chico);
            string perm = e.perm > 0 ? $" <color=#ffcc66>[faltan {e.perm} s]</color>" : "";
            GUI.Label(new Rect(tabla.x + 8 + xs[5], y, 235, 18), $"<b>{e.dec}</b>{perm} <color=#aaaaaa>{e.motivo}</color>", chico);
        }

        // detectores de la intersección en foco
        var det = new Rect(tabla.xMax + 8, r.yMax - 116 - 6, 360, 116);
        Caja(det, new Color(0.03f, 0.05f, 0.08f, 0.82f));
        var ef = cu.cr[foco];
        GUI.Label(new Rect(det.x + 8, det.y + 3, 350, 18), $"<color=#9fb3c8>Detectores de {Corredor3D.LETRAS[foco]}:    V veh/h    O %     Q     D</color>", chico);
        for (int a = 0; a < 4; a++)
        {
            float y = det.y + 23 + a * 22;
            Caja(new Rect(det.x + 8, y + 4, 10, 10), Corredor3D.ColorAcceso[a]);
            Color luz = ef.luz[a] == 0 ? Color.red : ef.luz[a] == 3 ? Color.yellow : Color.green;
            Caja(new Rect(det.x + 22, y + 4, 10, 10), luz);
            GUI.Label(new Rect(det.x + 38, y, 120, 20), d.calles[foco * 4 + a], chico);
            GUI.Label(new Rect(det.x + 160, y, 50, 20), $"{ef.V[a]:0}", chico);
            GUI.Label(new Rect(det.x + 218, y, 50, 20), $"{ef.O[a]:0}", chico);
            GUI.Label(new Rect(det.x + 262, y, 40, 20), $"{ef.Q[a]}", chico);
            GUI.Label(new Rect(det.x + 300, y, 50, 20), $"{ef.D[a]:0.00}", chico);
        }

        // gráfica de fila de los últimos 5 min, apilada por intersección
        var g = new Rect(det.xMax + 8, r.yMax - 116 - 6, r.xMax - det.xMax - 16, 116);
        if (g.width < 120) return;
        Caja(g, new Color(0.03f, 0.05f, 0.08f, 0.82f));
        int fin = Mathf.Clamp(Mathf.FloorToInt(t) - 1, 0, d.cuadros.Length - 1);
        int ini = Mathf.Max(0, fin - 300);
        int maxQ = 10;
        for (int k = ini; k <= fin; k++) { int s = 0; foreach (var e in d.cuadros[k].cr) foreach (var q in e.Q) s += q; maxQ = Mathf.Max(maxQ, s); }
        float area = g.height - 24, ancho = (g.width - 8) / 300f;
        for (int k = ini; k <= fin; k++)
        {
            float base0 = g.yMax - 3;
            for (int cr = 0; cr < c.N; cr++)
            {
                int s = 0;
                foreach (var q in d.cuadros[k].cr[cr].Q) s += q;
                float alto = s / (float)maxQ * area;
                Caja(new Rect(g.x + 4 + (k - ini) * ancho, base0 - alto, Mathf.Max(1, ancho), alto), COLOR_CRUCE[cr % 4] * new Color(1, 1, 1, 0.9f));
                base0 -= alto;
            }
        }
        string ley = "";
        for (int cr = 0; cr < c.N; cr++) ley += $"<color={Hex(COLOR_CRUCE[cr % 4])}>■ {Corredor3D.LETRAS[cr]}</color> ";
        GUI.Label(new Rect(g.x + 6, g.y + 3, g.width - 12, 18), $"<color=#cccccc>Fila, últimos 5 min (máx {maxQ})</color>  {ley}", chico);
    }
}
