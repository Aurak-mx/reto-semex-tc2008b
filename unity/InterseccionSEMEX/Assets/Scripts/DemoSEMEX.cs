// Demostración comparativa del corredor García Roel (3 intersecciones en línea):
// la misma demanda y las mismas llegadas (misma semilla) con dos políticas al
// mismo tiempo, en pantalla dividida en dos bandas.
//   Arriba: A. Tiempos fijos (baseline, con el mismo desfase entre intersecciones)
//   Abajo:  la política adaptativa elegida (B actuada, C split coordinado o D Q-Learning)
// Los datos vienen de los JSON que deja Python en StreamingAssets (integración fuera de línea).
//
// Controles: 1-5 escenario (5 = guion SEMEX) | Q/W/E política de abajo | Tab intersección en foco
//            V vista | Espacio pausa | + / - velocidad | flechas ±60 s | rueda zoom | R reiniciar
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class DemoSEMEX : MonoBehaviour
{
    public Material baseLit;
    public Material baseUnlit;

    static readonly string[] ESCENARIOS = { "baja", "media", "alta", "alta_balanceada", "guion_semex" };
    static readonly string[] NOMBRE_ESC = { "Baja", "Media", "Alta (pico)", "Alta balanc.", "Guion SEMEX" };
    static readonly string[] POLITICAS = { "actuada", "split", "qlearning" };
    static readonly string[] NOMBRE_POL = { "B. Actuada", "C. Split coord.", "D. Q-Learning" };
    static readonly string[] ESTADOS = { "circulando", "desacelerando", "detenido", "esperando", "cruzando" };
    static readonly string[] VISTAS = { "corredor", "cenital", "intersección", "nivel de calle" };
    static readonly float[] VELOCIDADES = { 1, 2, 5, 10, 20 };
    static readonly Color[] COLOR_CRUCE = { new(1f, 0.62f, 0.2f), new(0.25f, 0.85f, 0.8f), new(0.95f, 0.45f, 0.75f), Color.white };
    const float BARRA = 66;

    int escenario = 2, politica = 1, vel = 2, vista = 0, foco = 0;
    float t = 1;
    bool pausa;
    Paleta paleta;
    Corredor3D arriba, abajo;
    Camera camArriba, camAbajo;
    Texture2D pixel;
    GUIStyle chico, normal, titulo, grande;
    readonly Dictionary<string, Replay> cache = new();
    Vector2 pantalla;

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
        camArriba = CrearCamara("Cámara fija");
        camAbajo = CrearCamara("Cámara adaptativa");
        LeerArgumentos();
        Cargar();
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
        }
        if (rutaCaptura != null) pausa = true;
        if (carpetaVideo != null)
        {
            Directory.CreateDirectory(carpetaVideo);
            Time.captureFramerate = 30;   // tiempo fijo por cuadro, aunque la captura sea lenta
        }
    }

    Camera CrearCamara(string nombre)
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
        if (cache.TryGetValue(nombre, out var r)) return r;
        var ruta = Path.Combine(Application.streamingAssetsPath, nombre + ".json");
        r = JsonUtility.FromJson<Replay>(File.ReadAllText(ruta));
        cache[nombre] = r;
        return r;
    }

    void Cargar()
    {
        if (arriba != null) Destroy(arriba.gameObject);
        if (abajo != null) Destroy(abajo.gameObject);
        var e = ESCENARIOS[escenario];
        arriba = Corredor3D.Crear("Corredor (fija)", Leer(e + "_fija"), Vector3.zero, paleta, camArriba);
        abajo = Corredor3D.Crear("Corredor (adaptativa)", Leer(e + "_" + POLITICAS[politica]), new Vector3(0, 0, 2000), paleta, camAbajo);
        foco = Mathf.Clamp(foco, 0, arriba.N - 1);
        PonerCamaras();
    }

    // las dos bandas: arriba la fija, abajo la adaptativa
    float AltoBanda => (Screen.height - BARRA) / 2f;

    void PonerCamaras()
    {
        float h = Screen.height, bh = AltoBanda;
        camArriba.rect = new Rect(0, bh / h, 1, bh / h);
        camAbajo.rect = new Rect(0, 0, 1, bh / h);
        pantalla = new Vector2(Screen.width, Screen.height);
        foreach (var (cam, c) in new[] { (camArriba, arriba), (camAbajo, abajo) })
        {
            Vector3 centro = vista < 2 ? c.CentroCorredor : c.Centro(foco);
            Vector3 pos, mira;
            switch (vista)
            {
                case 0: pos = new(0, 210, -250); mira = new(0, 0, -15); cam.fieldOfView = 32; break;
                case 1: pos = new(0, 430, -1); mira = new(0, 0, 0); cam.fieldOfView = 30; break;
                case 2: pos = new(-10, 62, -92); mira = new(-5, 0, -12); cam.fieldOfView = 42; break;
                default: pos = new(-75, 9, -7); mira = new(10, 0, 0); cam.fieldOfView = 50; break;   // sobre García Roel, viendo hacia el cruce
            }
            cam.transform.position = centro + pos;
            cam.transform.LookAt(centro + mira);
        }
    }

    void Update()
    {
        for (int k = 0; k < 5; k++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + k)) { escenario = k; Cargar(); }
        if (Input.GetKeyDown(KeyCode.Q)) { politica = 0; Cargar(); }
        if (Input.GetKeyDown(KeyCode.W)) { politica = 1; Cargar(); }
        if (Input.GetKeyDown(KeyCode.E)) { politica = 2; Cargar(); }
        if (Input.GetKeyDown(KeyCode.Tab)) { foco = (foco + 1) % arriba.N; PonerCamaras(); }
        if (Input.GetKeyDown(KeyCode.Space)) pausa = !pausa;
        if (Input.GetKeyDown(KeyCode.R)) t = 1;
        if (Input.GetKeyDown(KeyCode.V)) { vista = (vista + 1) % VISTAS.Length; PonerCamaras(); }
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) vel = Mathf.Min(vel + 1, VELOCIDADES.Length - 1);
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) vel = Mathf.Max(vel - 1, 0);
        if (Input.GetKeyDown(KeyCode.RightArrow)) t += 60;
        if (Input.GetKeyDown(KeyCode.LeftArrow)) t = Mathf.Max(1, t - 60);
        float zoom = Input.mouseScrollDelta.y;
        if (zoom != 0)
            foreach (var cam in new[] { camArriba, camAbajo }) cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - zoom * 2, 10, 80);
        if (pantalla.x != Screen.width || pantalla.y != Screen.height) PonerCamaras();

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
        float w = Screen.width, h = Screen.height, bh = AltoBanda;

        // barra superior: dos renglones
        Caja(new Rect(0, 0, w, BARRA), new Color(0, 0, 0, 0.8f));
        int min = (int)t / 60, seg = (int)t % 60;
        GUI.Label(new Rect(12, 6, 760, 24), $"<b>Reto SEMEX · Corredor García Roel (Int. 02 → 03 → 04)</b>   t = {min:00}:{seg:00}   ×{VELOCIDADES[vel]}{(pausa ? "  ⏸" : "")}", normal);
        Comparacion(new Rect(w - 640, 4, 630, 28));
        float bx = 12;
        for (int k = 0; k < ESCENARIOS.Length; k++)
            if (GUI.Toggle(new Rect(bx + k * 112, 36, 108, 24), escenario == k, $"{k + 1} {NOMBRE_ESC[k]}", "Button") && escenario != k) { escenario = k; Cargar(); }
        bx += ESCENARIOS.Length * 112 + 16;
        for (int k = 0; k < 3; k++)
            if (GUI.Toggle(new Rect(bx + k * 122, 36, 118, 24), politica == k, $"{"QWE"[k]} {NOMBRE_POL[k]}", "Button") && politica != k) { politica = k; Cargar(); }
        bx += 3 * 122 + 16;
        if (GUI.Button(new Rect(bx, 36, 150, 24), $"Tab foco: {Corredor3D.LETRAS[foco]}")) { foco = (foco + 1) % arriba.N; PonerCamaras(); }
        if (GUI.Button(new Rect(bx + 156, 36, 150, 24), $"V vista: {VISTAS[vista]}")) { vista = (vista + 1) % VISTAS.Length; PonerCamaras(); }
        if (GUI.Button(new Rect(w - 60, 36, 50, 24), pausa ? "▶" : "⏸")) pausa = !pausa;

        Banda(arriba, new Rect(0, BARRA, w, bh));
        Banda(abajo, new Rect(0, BARRA + bh, w, bh));
        Caja(new Rect(0, BARRA + bh - 1, w, 3), new Color(0, 0, 0, 0.9f));

        // leyenda de estados (arriba a la derecha)
        float lx = w - 132, ly = BARRA + 8;
        Caja(new Rect(lx - 6, ly - 4, 128, 5 * 18 + 8), new Color(0, 0, 0, 0.55f));
        for (int k = 0; k < 5; k++)
        {
            Caja(new Rect(lx, ly + k * 18 + 3, 10, 10), Coche3D.ColorEstado[k]);
            GUI.Label(new Rect(lx + 16, ly + k * 18 - 1, 110, 18), ESTADOS[k], chico);
        }
    }

    void Comparacion(Rect r)
    {
        var a = arriba.CuadroEn(t);
        var b = abajo.CuadroEn(t);
        string mejora = a.wprom > 0 ? $"{(a.wprom - b.wprom) / a.wprom * 100:+0;-0}%" : "–";
        GUI.Label(r, $"Espera promedio: fija {a.wprom:0.0} s → {abajo.datos.nombre_politica} {b.wprom:0.0} s  ({mejora})", grande);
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
            $"<color=#aaaaaa>Hora completa: {d.W_final:0.0} s · VFC {c.visibles}/{c.totales} coches dibujados</color>", chico);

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
            string plan = e.verdes[0] > 0 ? $"{e.verdes[0]} / {e.verdes[1]} s" : "variable";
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
