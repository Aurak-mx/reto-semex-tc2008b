// Dibuja el corredor García Roel (N intersecciones en línea de oeste a este) y
// dibuja lo que manda Python (en vivo con AgentController, o un replay guardado).
// Las calles, semáforos, detectores y edificios los arma el script del Editor
// (menú SEMEX) y quedan guardados en la escena: se ven y se pueden mover en Edit mode.
// En Play solo se crean los coches (prefab Coche), uno por cada agente Vehiculo de Python.
// Relación datos -> objetos visuales:
//   cru + acc + x de cada vehículo -> posición y rotación de un Coche (prefab) (interpolado entre segundos;
//                                     cuando pasa de una intersección a la siguiente se convierte la x)
//   est de cada vehículo           -> color de la luz del techo y luces de freno
//   cr[c].luz[acceso]              -> foco encendido del semáforo de ese acceso en esa intersección
//   cr[c].det[acceso]              -> el rectángulo del detector se ilumina cuando está ocupado
using System.Collections.Generic;
using UnityEngine;

public class Corredor3D : MonoBehaviour
{
    // dirección de avance de cada acceso (Unity: x = este, z = norte)
    static readonly Vector3[] DIR =
    {
        new(0, 0, -1),  // Norte: viene del norte y va al sur
        new(0, 0, 1),   // Sur: viene del sur y va al norte
        new(-1, 0, 0),  // Este: viene del este y va al oeste
        new(1, 0, 0),   // Oeste: viene del oeste y va al este
    };
    public static readonly Color[] ColorAcceso =
    {
        new(0.85f, 0.85f, 0.88f), new(0.55f, 0.35f, 0.75f), new(0.95f, 0.6f, 0.2f), new(0.2f, 0.45f, 0.85f),
    };
    public static readonly string LETRAS = "ABCDEFGH";
    const float CARRIL = 3.5f;

    [System.NonSerialized] public Replay datos;   // no se guarda en la escena (es muy grande)
    [System.NonSerialized] public Camera camara;
    [System.NonSerialized] public int visibles, totales;   // para mostrar el View Frustum Culling

    // geometría guardada en la escena (la misma en todos los escenarios)
    [SerializeField] int n;
    [SerializeField] float L, W, sep;
    [SerializeField] Semaforo[] semaforos;      // [cruce * 4 + acceso]
    [SerializeField] Renderer[] detectores;     // [cruce * 4 + acceso]
    [SerializeField] TextMesh[] nombres;        // nombre de la calle y su demanda [cruce * 4 + acceso]

    public int N => n;
    float Mitad => W / 2 + L;

    // prefabs (Assets/Prefabs)
    public GameObject[] cochePrefabs;   // sedán, camioneta y pickup
    [Tooltip("Qué tan seguido sale cada prefab de coche (mismo orden que Coche Prefabs). Vacío = 5 sedán, 3 camioneta, 2 pickup")]
    public float[] pesos;
    public GameObject semaforoPrefab;

    // escena final: los carriles siguen las rutas de checkpoints (Ruta) en lugar de ir en línea recta
    [Tooltip("Objeto con las Ruta (checkpoints) de la calle real. Vacío = corredor recto de antes")]
    public Transform trazado;
    [Tooltip("Capa de sus coches, semáforos y detectores (-1 = no cambiar). Así las dos cámaras ven el mismo entorno y cada una solo sus coches")]
    public int capa = -1;
    readonly Dictionary<int, Ruta> rutaDe = new();      // cruce * 4 + acceso -> ruta del que sigue derecho
    readonly Dictionary<int, Ruta> rutaMov = new();     // cruce * 16 + acceso * 4 + salida -> ruta de ese movimiento
    public bool ConRutas => trazado != null;

    Paleta paleta;
    readonly List<Cuadro> cuadros = new();              // un cuadro por segundo de simulación
    readonly Dictionary<int, Coche> activos = new();    // coches en la escena, por id del agente
    int cuadroIdx = -1;
    readonly Dictionary<int, int> siguiente = new();

    // por si la escena no trae el corredor: lo arma en Play
    public static Corredor3D Crear(string nombre, Replay datos, Vector3 origen, Paleta paleta, GameObject[] cochePrefabs, GameObject semaforoPrefab)
    {
        var go = new GameObject(nombre);
        go.transform.position = origen;
        var i = go.AddComponent<Corredor3D>();
        i.cochePrefabs = cochePrefabs;
        i.semaforoPrefab = semaforoPrefab;
        i.Construir(datos, paleta);
        return i;
    }

    // en Play: usar estos datos (cambia letreros y quita los coches del escenario anterior)
    public void Usar(Replay d, Paleta p, Camera cam)
    {
        if (d.n_cruces != n || (!ConRutas && d.separacion != sep))
            Debug.LogWarning($"{name}: la escena se armó con otra geometría; vuelve a correr SEMEX/1. Construir escena");
        datos = d;
        if (ConRutas)
        {
            // con rutas la geometría de Python solo se usa para el mapeo por tramos
            sep = d.separacion;
            L = d.largo_entrada;
            W = d.ancho_cruce;
            BuscarRutas();
        }
        paleta = p;
        camara = cam;
        cuadroIdx = -1;
        cuadros.Clear();
        if (d.cuadros != null) cuadros.AddRange(d.cuadros);
        foreach (var coche in activos.Values) Destroy(coche.gameObject);
        activos.Clear();
        Letreros();
    }

    // qué prefab le toca a cada agente: 5 de cada 10 son sedán, 3 camioneta y 2 pickup
    // (o según los pesos, si se pusieron). Depende solo del id, así el mismo agente es
    // el mismo coche arriba y abajo.
    int TipoDe(int id)
    {
        if (pesos == null || pesos.Length != cochePrefabs.Length)
        {
            int r = id % 10;
            int tipo = r < 5 ? 0 : r < 8 ? 1 : 2;
            return Mathf.Min(tipo, cochePrefabs.Length - 1);
        }
        float total = 0;
        foreach (var p in pesos) total += Mathf.Max(0, p);
        // número "al azar" pero fijo para cada id
        uint h = (uint)id * 2654435761u;
        float u = ((h >> 8) & 0xFFFF) / 65536f * total;
        for (int k = 0; k < pesos.Length; k++)
        {
            u -= Mathf.Max(0, pesos[k]);
            if (u < 0) return k;
        }
        return pesos.Length - 1;
    }

    // rutas del trazado por cruce y acceso
    void BuscarRutas()
    {
        rutaDe.Clear();
        rutaMov.Clear();
        foreach (var r in trazado.GetComponentsInChildren<Ruta>())
            foreach (int c in r.cruces)
            {
                int s = r.salida >= 0 ? r.salida : r.acceso ^ 1;   // ^ 1: Norte<->Sur, Este<->Oeste
                rutaMov[c * 16 + r.acceso * 4 + s] = r;
                if (s == (r.acceso ^ 1)) rutaDe[c * 4 + r.acceso] = r;
            }
        // accesos sin ruta derecho (Nogales: derecho sería Ahuehuetes, de un sentido): cualquier
        // ruta del acceso sirve para el semáforo y el detector, porque todas comparten la entrada
        foreach (var par in rutaMov)
        {
            int c = par.Key / 16, a = par.Key / 4 % 4;
            if (!rutaDe.ContainsKey(c * 4 + a)) rutaDe[c * 4 + a] = par.Value;
        }
        for (int c = 0; c < n; c++)
            for (int a = 0; a < 4; a++)
                if (!rutaDe.ContainsKey(c * 4 + a)) Debug.LogWarning($"{name}: falta la ruta del cruce {LETRAS[c]}, acceso {a}");
    }

    void PrepararRutas()
    {
        var hechas = new HashSet<Ruta>();
        foreach (var r in rutaMov.Values) if (hechas.Add(r)) r.Preparar(L, W, sep);
    }

    static void PonerCapa(GameObject go, int capa)
    {
        if (capa < 0) return;
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa;
    }

    // en vivo: llegaron más segundos de Python
    public void Agregar(Cuadro[] nuevos)
    {
        cuadros.AddRange(nuevos);
    }

    // en el Editor el prefab queda ligado (azul en la Hierarchy); en Play es un Instantiate normal
    GameObject Instanciar(GameObject prefab)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying) return (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, transform);
#endif
        return Instantiate(prefab, transform);
    }

    static Vector3 Derecha(Vector3 d) => new(d.z, 0, -d.x);
    public const float ANCHO_CARRIL = 3.2f;   // m entre carriles cuando un acceso tiene varios

    public Vector3 Centro(int c)
    {
        if (ConRutas)
        {
            if (rutaDe.Count == 0) BuscarRutas();
            // centro del cruce: entre las líneas de alto de García Roel en los dos sentidos
            if (rutaDe.TryGetValue(c * 4 + 3, out var o) && rutaDe.TryGetValue(c * 4 + 2, out var e))
            {
                o.Preparar(L, W, sep);
                e.Preparar(L, W, sep);
                return (o.CentroCruce(c) + e.CentroCruce(c)) / 2;
            }
        }
        return transform.position + new Vector3(c * sep, 0, 0);
    }
    public Vector3 CentroCorredor => ConRutas ? (Centro(0) + Centro(N - 1)) / 2 : transform.position + new Vector3((N - 1) * sep / 2, 0, 0);
    public float Largo => ConRutas ? Vector3.Distance(Centro(0), Centro(N - 1)) + 2 * Mitad : (N - 1) * sep + 2 * Mitad;

    // posición en el mundo de un punto a s metros del inicio del carril (intersección c, acceso a)
    Vector3 Punto(int c, int a, float s, float altura = 0)
    {
        return Centro(c) + DIR[a] * (s - L - W / 2) + Derecha(DIR[a]) * (CARRIL / 2) + Vector3.up * altura;
    }

    GameObject Bloque(string nombre, Vector3 centro, Vector3 escala, Material mat, PrimitiveType tipo = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        var col = go.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
        go.transform.SetParent(transform, true);
        go.transform.position = centro;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    TextMesh Texto(string nombre, Vector3 pos, Quaternion rot, string texto, float tam, Color color)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        var tm = go.AddComponent<TextMesh>();
        tm.text = texto;
        tm.fontSize = 60;
        tm.characterSize = tam;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = color;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        return tm;
    }

    // nombre de la calle al inicio del carril (las de García Roel entre dos cruces dicen de dónde vienen)
    void Letreros()
    {
        if (nombres == null || nombres.Length < N * 4) return;   // la escena final no trae letreros
        for (int c = 0; c < N; c++)
            for (int a = 0; a < 4; a++)
            {
                int k = c * 4 + a;
                string origen = datos.demanda[k] < 0 ? $"llega de {LETRAS[a == 3 ? c - 1 : c + 1]}" : $"{datos.demanda[k]:0} veh/h";
                nombres[k].text = $"{datos.calles[k]}  ({origen})";
            }
    }

    // arma calles, semáforos, detectores y edificios (lo llama el script del Editor)
    public void Construir(Replay d, Paleta p)
    {
        for (int k = transform.childCount - 1; k >= 0; k--)
        {
            var hijo = transform.GetChild(k).gameObject;
            if (Application.isPlaying) Destroy(hijo); else DestroyImmediate(hijo);
        }
        datos = d;
        paleta = p;
        n = d.n_cruces;
        L = d.largo_entrada;
        W = d.ancho_cruce;
        sep = d.separacion;
        semaforos = new Semaforo[n * 4];
        detectores = new Renderer[n * 4];
        nombres = new TextMesh[n * 4];

        var asfalto = paleta.Lit(new Color(0.22f, 0.22f, 0.24f), "Asfalto");
        var banqueta = paleta.Lit(new Color(0.62f, 0.62f, 0.6f), "Banqueta");
        var blanco = paleta.Unlit(new Color(0.92f, 0.92f, 0.92f), "Pintura blanca");
        var amarillo = paleta.Unlit(new Color(0.95f, 0.78f, 0.1f), "Pintura amarilla");
        var detector = paleta.Unlit(new Color(0.1f, 0.25f, 0.45f), "Detector libre");
        float largoNS = 2 * Mitad + 40;
        float largoEO = Largo + 40;
        var mid = CentroCorredor;

        Bloque("Pasto", mid + new Vector3(0, -0.06f, 0), new Vector3(largoEO + 120, 0.1f, largoNS + 200), paleta.Lit(new Color(0.42f, 0.55f, 0.36f), "Pasto"));
        // García Roel: una sola calle a lo largo de todo el corredor
        Bloque("Banqueta García Roel", mid + new Vector3(0, -0.02f, 0), new Vector3(largoEO, 0.12f, 2 * CARRIL + 6), banqueta);
        Bloque("García Roel", mid + new Vector3(0, 0.02f, 0), new Vector3(largoEO, 0.1f, 2 * CARRIL), asfalto);
        for (float x = -largoEO / 2 + 2; x < largoEO / 2; x += 6)
        {
            bool enCruce = false;
            for (int c = 0; c < N; c++) if (Mathf.Abs(mid.x + x - Centro(c).x) < W / 2 + 2) enCruce = true;
            if (!enCruce) Bloque("Línea", mid + new Vector3(x, 0.08f, 0), new Vector3(3f, 0.02f, 0.15f), amarillo);
        }

        for (int c = 0; c < N; c++)
        {
            var pc = Centro(c);
            var raiz = new GameObject($"Intersección {LETRAS[c]}").transform;
            raiz.SetParent(transform, false);
            raiz.position = pc;
            Bloque("Banqueta NS", pc + new Vector3(0, -0.02f, 0), new Vector3(2 * CARRIL + 6, 0.12f, largoNS), banqueta);
            Bloque("Calle NS", pc + new Vector3(0, 0.02f, 0), new Vector3(2 * CARRIL, 0.1f, largoNS), asfalto);
            Bloque("Cruce", pc + new Vector3(0, 0.025f, 0), new Vector3(W, 0.1f, W), paleta.Lit(new Color(0.19f, 0.19f, 0.21f), "Cruce"));
            for (float dd = W / 2 + 2; dd < Mitad + 18; dd += 6)
                foreach (var s in new[] { 1f, -1f })
                    Bloque("Línea NS", pc + new Vector3(0, 0.08f, s * dd), new Vector3(0.15f, 0.02f, 3f), amarillo);

            // letra grande de la intersección, flotando sobre el cruce
            Texto("Letra " + LETRAS[c], pc + new Vector3(-16, 22, 16), Quaternion.Euler(20, 0, 0), LETRAS[c].ToString(), 2.2f, new Color(1f, 0.95f, 0.6f));
            Texto("Nombre cruce " + LETRAS[c], pc + new Vector3(0, 0.3f, -22), Quaternion.Euler(90, 0, 0), d.cruces[c], 0.32f, new Color(1f, 0.95f, 0.6f));

            for (int a = 0; a < 4; a++)
            {
                var dir = DIR[a];
                var der = Derecha(dir);
                int k = c * 4 + a;
                // línea de alto
                var alto = Bloque("Alto " + d.accesos[a], Punto(c, a, L - 0.3f, 0.08f), Vector3.one, blanco);
                alto.transform.rotation = Quaternion.LookRotation(dir);
                alto.transform.localScale = new Vector3(CARRIL, 0.02f, 0.5f);
                // paso peatonal (cebra) entre la banqueta y el cruce
                for (int z = -3; z <= 3; z++)
                {
                    var cebra = Bloque("Cebra", pc - dir * (W / 2 - 1.6f) + der * (z * 1.0f) + Vector3.up * 0.08f, Vector3.one, blanco);
                    cebra.transform.rotation = Quaternion.LookRotation(dir);
                    cebra.transform.localScale = new Vector3(0.5f, 0.02f, 2.6f);
                }
                // detector de lazo
                float s0 = L - d.pos_detector - d.largo_detector;
                var det = Bloque("Detector " + d.accesos[a], Punto(c, a, s0 + d.largo_detector / 2, 0.09f), Vector3.one, detector);
                det.transform.rotation = Quaternion.LookRotation(dir);
                det.transform.localScale = new Vector3(CARRIL - 0.6f, 0.02f, d.largo_detector);
                detectores[k] = det.GetComponent<Renderer>();

                // semáforo: poste a la derecha de la línea de alto, viendo hacia los coches que llegan
                var basePoste = Punto(c, a, L - 1f) + der * (CARRIL / 2 + 1.5f);
                var sem = Instanciar(semaforoPrefab);
                sem.name = "Semáforo " + d.accesos[a];
                sem.transform.SetPositionAndRotation(basePoste, Quaternion.LookRotation(-dir));
                semaforos[k] = sem.GetComponent<Semaforo>();

                nombres[k] = Texto("Nombre " + d.accesos[a], Punto(c, a, L - 45, 0.2f) + der * 6.5f,
                    Quaternion.Euler(90, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90, 0), "", 0.3f, Color.white);
            }

            // ordenar la jerarquía: todo lo de esta intersección dentro de su carpeta
            for (int k = transform.childCount - 1; k >= 0; k--)
            {
                var hijo = transform.GetChild(k);
                if (hijo != raiz && hijo.name != "Pasto" && hijo.name != "Banqueta García Roel" && hijo.name != "García Roel" && hijo.name != "Línea"
                    && !hijo.name.StartsWith("Intersección")) hijo.SetParent(raiz, true);
            }
        }
        // lo que rodea al corredor: CIAP, E1, Estadio Borregos, Parque Central...
        new EntornoTec(transform, paleta, n, sep).Construir();
        Letreros();
    }

    // escena final: solo semáforos y detectores, colocados sobre las rutas del trazado.
    // Las calles y edificios los pone uno a mano (PolygonCity); los coches salen en Play.
    public void ConstruirEnRutas(Replay d, Paleta p)
    {
        for (int k = transform.childCount - 1; k >= 0; k--)
        {
            var hijo = transform.GetChild(k).gameObject;
            if (Application.isPlaying) Destroy(hijo); else DestroyImmediate(hijo);
        }
        datos = d;
        paleta = p;
        n = d.n_cruces;
        L = d.largo_entrada;
        W = d.ancho_cruce;
        sep = d.separacion;
        semaforos = new Semaforo[n * 4];
        detectores = new Renderer[n * 4];
        nombres = new TextMesh[0];
        BuscarRutas();
        PrepararRutas();

        var matDetector = paleta.Unlit(new Color(0.1f, 0.25f, 0.45f), "Detector libre");
        for (int c = 0; c < n; c++)
        {
            var raiz = new GameObject($"Intersección {LETRAS[c]}").transform;
            raiz.SetParent(transform, false);
            raiz.position = Centro(c);
            for (int a = 0; a < 4; a++)
            {
                if (!rutaDe.TryGetValue(c * 4 + a, out var ruta)) continue;
                int k = c * 4 + a;
                int nCarriles = d.carriles != null && k < d.carriles.Length ? Mathf.Max(1, d.carriles[k]) : 1;

                // detector de lazo: de pos_detector + largo_detector a pos_detector antes del alto
                ruta.EnAlto(c, d.pos_detector + d.largo_detector, out var p1, out _);
                ruta.EnAlto(c, d.pos_detector, out var p2, out var dirDet);
                var det = GameObject.CreatePrimitive(PrimitiveType.Cube);
                det.name = "Detector " + d.accesos[a];
                if (Application.isPlaying) Destroy(det.GetComponent<Collider>()); else DestroyImmediate(det.GetComponent<Collider>());
                det.transform.SetParent(raiz, true);
                det.transform.SetPositionAndRotation((p1 + p2) / 2 + Vector3.up * 0.06f, Quaternion.LookRotation(dirDet));
                det.transform.localScale = new Vector3(nCarriles * ANCHO_CARRIL - 0.6f, 0.02f, Mathf.Max(1f, Vector3.Distance(p1, p2)));
                det.GetComponent<Renderer>().sharedMaterial = matDetector;
                PonerCapa(det, capa);
                detectores[k] = det.GetComponent<Renderer>();

                // semáforo: a la derecha de la línea de alto, viendo hacia los coches que llegan
                ruta.EnAlto(c, 1f, out var alto, out var dir);
                var sem = Instanciar(semaforoPrefab);
                sem.transform.SetParent(raiz, true);
                sem.name = "Semáforo " + d.accesos[a];
                sem.transform.SetPositionAndRotation(alto + Derecha(dir.normalized) * (nCarriles * ANCHO_CARRIL / 2 + 1.5f), Quaternion.LookRotation(-dir));
                PonerCapa(sem, capa);
                semaforos[k] = sem.GetComponent<Semaforo>();
            }
        }
    }

    public int NumCuadros => cuadros.Count;

    public Cuadro CuadroEn(float t)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(t) - 1, 0, cuadros.Count - 1);
        return cuadros[i];
    }

    // t en segundos de simulación (con decimales: se interpola entre cuadros)
    public void Actualizar(float t)
    {
        if (cuadros.Count == 0) return;
        int i = Mathf.Clamp(Mathf.FloorToInt(t) - 1, 0, cuadros.Count - 1);
        var c = cuadros[i];
        var n = cuadros[Mathf.Min(i + 1, cuadros.Count - 1)];
        float f = Mathf.Clamp01(t - c.t);

        if (i != cuadroIdx)
        {
            cuadroIdx = i;
            siguiente.Clear();
            for (int k = 0; k < n.ids.Length; k++) siguiente[n.ids[k]] = k;
            // quitar los coches de los agentes que ya salieron del corredor
            var vivos = new HashSet<int>(c.ids);
            var quitar = new List<int>();
            foreach (var par in activos) if (!vivos.Contains(par.Key)) quitar.Add(par.Key);
            foreach (var id in quitar)
            {
                Destroy(activos[id].gameObject);
                activos.Remove(id);
            }
        }

        if (ConRutas) PrepararRutas();   // por si se movió algún checkpoint
        var planos = camara != null ? GeometryUtility.CalculateFrustumPlanes(camara) : null;
        visibles = 0;
        totales = c.ids.Length;
        for (int k = 0; k < c.ids.Length; k++)
        {
            int id = c.ids[k], a = c.acc[k], cr = c.cru[k];
            int s = c.sal != null && k < c.sal.Length ? c.sal[k] : a ^ 1;
            float x = c.x[k];
            float lat = c.lat != null && k < c.lat.Length ? c.lat[k] : 0f;
            if (siguiente.TryGetValue(id, out int j))
            {
                // si en el siguiente segundo ya pasó a la otra intersección, su x se cuenta desde allá
                float xn = n.cru[j] == cr ? n.x[j] : n.x[j] + sep;
                x = Mathf.Lerp(c.x[k], xn, f);
                if (n.lat != null && j < n.lat.Length) lat = Mathf.Lerp(lat, n.lat[j], f);   // cambio de carril
            }
            if (!activos.TryGetValue(id, out var coche))
            {
                // agente nuevo en Python: se crea su coche a partir del prefab
                coche = Instantiate(cochePrefabs[TipoDe(id)], transform).GetComponent<Coche>();
                coche.name = "Coche " + id;
                coche.id = id;
                coche.Pintar(paleta.Lit(ColorAcceso[a]));
                coche.ElegirColor(id);
                PonerCapa(coche.gameObject, capa);
                activos[id] = coche;
            }
            if (ConRutas && (rutaMov.TryGetValue(cr * 16 + a * 4 + s, out var ruta) || rutaDe.TryGetValue(cr * 4 + a, out ruta)))
            {
                ruta.Colocar(cr, x, datos.largo_veh, sep, out var pos, out var dir);
                pos += Derecha(dir.normalized) * lat * ANCHO_CARRIL;
                coche.Colocar(pos, dir, c.est[k], x, paleta);
            }
            else coche.Colocar(Punto(cr, a, x - datos.largo_veh / 2), DIR[a], c.est[k], x, paleta);

            // View Frustum Culling: si la caja del coche no toca la vista de la cámara, no se dibuja
            bool ve = planos == null || GeometryUtility.TestPlanesAABB(planos, new Bounds(coche.transform.position + Vector3.up, new Vector3(4.6f, 2.2f, 4.6f)));
            foreach (var r in coche.renderers) r.enabled = ve;
            if (ve) visibles++;
        }

        // semáforos: 0 rojo, 1 verde, 2 verde intermitente, 3 amarillo
        bool parpadeo = Mathf.Repeat(t * 2f, 1f) < 0.5f;
        for (int cr = 0; cr < N; cr++)
        {
            var e = c.cr[cr];
            for (int a = 0; a < 4; a++)
            {
                if (semaforos[cr * 4 + a] == null || detectores[cr * 4 + a] == null) continue;
                semaforos[cr * 4 + a].Poner(e.luz[a], parpadeo, paleta);
                detectores[cr * 4 + a].sharedMaterial = paleta.Unlit(e.det[a] == 1 ? new Color(0.1f, 0.95f, 1f) : new Color(0.1f, 0.25f, 0.45f));
            }
        }
    }
}
