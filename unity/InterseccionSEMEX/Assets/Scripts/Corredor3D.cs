// Dibuja el corredor García Roel (N intersecciones en línea de oeste a este) y
// reproduce un Replay de Python.
// Las calles, semáforos, detectores y edificios los arma el script del Editor
// (menú SEMEX) y quedan guardados en la escena: se ven y se pueden mover en Edit mode.
// En Play solo se crean los coches, a partir del JSON.
// Relación datos -> objetos visuales:
//   cru + acc + x de cada vehículo -> posición y rotación de un Coche3D (interpolado entre segundos;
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
    [SerializeField] Renderer[] focos;          // [cruce * 12 + acceso * 3 + foco] foco: rojo, amarillo, verde
    [SerializeField] Renderer[] detectores;     // [cruce * 4 + acceso]
    [SerializeField] TextMesh[] nombres;        // nombre de la calle y su demanda [cruce * 4 + acceso]

    public int N => n;
    float Mitad => W / 2 + L;

    Paleta paleta;
    readonly Dictionary<int, Coche3D> activos = new();
    readonly Stack<Coche3D> libres = new();
    int cuadroIdx = -1;
    readonly Dictionary<int, int> siguiente = new();

    // por si la escena no trae el corredor: lo arma en Play
    public static Corredor3D Crear(string nombre, Replay datos, Vector3 origen, Paleta paleta)
    {
        var go = new GameObject(nombre);
        go.transform.position = origen;
        var i = go.AddComponent<Corredor3D>();
        i.Construir(datos, paleta);
        return i;
    }

    // en Play: usar este replay (cambia letreros y quita los coches del escenario anterior)
    public void Usar(Replay d, Paleta p, Camera cam)
    {
        if (d.n_cruces != n || d.separacion != sep)
            Debug.LogWarning($"{name}: la escena se armó con otra geometría; vuelve a correr SEMEX/1. Construir escena");
        datos = d;
        paleta = p;
        camara = cam;
        cuadroIdx = -1;
        foreach (var coche in activos.Values)
        {
            coche.raiz.SetActive(false);
            coche.Reiniciar();
            libres.Push(coche);
        }
        activos.Clear();
        Letreros();
    }

    static Vector3 Derecha(Vector3 d) => new(d.z, 0, -d.x);

    public Vector3 Centro(int c) => transform.position + new Vector3(c * sep, 0, 0);
    public Vector3 CentroCorredor => transform.position + new Vector3((N - 1) * sep / 2, 0, 0);
    public float Largo => (N - 1) * sep + 2 * Mitad;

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
        focos = new Renderer[n * 12];
        detectores = new Renderer[n * 4];
        nombres = new TextMesh[n * 4];

        var asfalto = paleta.Lit(new Color(0.22f, 0.22f, 0.24f), "Asfalto");
        var banqueta = paleta.Lit(new Color(0.62f, 0.62f, 0.6f), "Banqueta");
        var blanco = paleta.Unlit(new Color(0.92f, 0.92f, 0.92f), "Pintura blanca");
        var amarillo = paleta.Unlit(new Color(0.95f, 0.78f, 0.1f), "Pintura amarilla");
        var detector = paleta.Unlit(new Color(0.1f, 0.25f, 0.45f), "Detector libre");
        var poste = paleta.Lit(new Color(0.15f, 0.15f, 0.15f), "Poste");
        var cajaMat = paleta.Lit(new Color(0.1f, 0.1f, 0.1f), "Caja semaforo");
        var apagado = paleta.Unlit(new Color(0.05f, 0.05f, 0.05f), "Foco apagado");
        var edificios = new Material[4];
        for (int k = 0; k < 4; k++)
        {
            float gris = 0.58f + k * 0.08f;
            edificios[k] = paleta.Lit(new Color(gris, gris * 0.97f, gris * 0.92f), "Edificio " + (k + 1));
        }
        float largoNS = 2 * Mitad + 40;
        float largoEO = Largo + 40;
        var mid = CentroCorredor;

        Bloque("Pasto", mid + new Vector3(0, -0.06f, 0), new Vector3(largoEO + 120, 0.1f, largoNS + 120), paleta.Lit(new Color(0.42f, 0.55f, 0.36f), "Pasto"));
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
                Bloque("Poste", basePoste + Vector3.up * 2.5f, new Vector3(0.25f, 2.5f, 0.25f), poste, PrimitiveType.Cylinder);
                var caja = Bloque("Semáforo " + d.accesos[a], basePoste + Vector3.up * 5.6f, Vector3.one, cajaMat);
                caja.transform.rotation = Quaternion.LookRotation(-dir);
                caja.transform.localScale = new Vector3(0.9f, 2.6f, 0.6f);
                for (int f = 0; f < 3; f++)
                {
                    var foco = Bloque("Foco " + "RAV"[f], basePoste + Vector3.up * (6.4f - f * 0.8f) - dir * 0.35f, Vector3.one * 0.6f, apagado, PrimitiveType.Sphere);
                    focos[k * 3 + f] = foco.GetComponent<Renderer>();
                }

                nombres[k] = Texto("Nombre " + d.accesos[a], Punto(c, a, L - 45, 0.2f) + der * 6.5f,
                    Quaternion.Euler(90, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90, 0), "", 0.3f, Color.white);
            }

            // edificios en las esquinas, para dar escala (sin tapar las calles)
            var rng = new System.Random(c * 31 + 7);
            for (int k = 0; k < 18; k++)
            {
                float sx = rng.Next(2) == 0 ? -1 : 1, sz = rng.Next(2) == 0 ? -1 : 1;
                float x = (14 + (float)rng.NextDouble() * (sep / 2 - 30)) * sx, z = (14 + (float)rng.NextDouble() * 110) * sz;
                float h = 4 + (float)rng.NextDouble() * 22;
                Bloque("Edificio", pc + new Vector3(x, h / 2, z), new Vector3(8 + (float)rng.NextDouble() * 8, h, 8 + (float)rng.NextDouble() * 8),
                    edificios[rng.Next(4)]);
            }

            // ordenar la jerarquía: todo lo de esta intersección dentro de su carpeta
            for (int k = transform.childCount - 1; k >= 0; k--)
            {
                var hijo = transform.GetChild(k);
                if (hijo != raiz && hijo.name != "Pasto" && hijo.name != "Banqueta García Roel" && hijo.name != "García Roel" && hijo.name != "Línea"
                    && !hijo.name.StartsWith("Intersección")) hijo.SetParent(raiz, true);
            }
        }
        Letreros();
    }

    public int NumCuadros => datos.cuadros.Length;

    public Cuadro CuadroEn(float t)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(t) - 1, 0, datos.cuadros.Length - 1);
        return datos.cuadros[i];
    }

    // t en segundos de simulación (con decimales: se interpola entre cuadros)
    public void Actualizar(float t)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(t) - 1, 0, datos.cuadros.Length - 1);
        var c = datos.cuadros[i];
        var n = datos.cuadros[Mathf.Min(i + 1, datos.cuadros.Length - 1)];
        float f = Mathf.Clamp01(t - c.t);

        if (i != cuadroIdx)
        {
            cuadroIdx = i;
            siguiente.Clear();
            for (int k = 0; k < n.ids.Length; k++) siguiente[n.ids[k]] = k;
            // regresar al montón los coches que ya no están
            var vivos = new HashSet<int>(c.ids);
            var quitar = new List<int>();
            foreach (var par in activos) if (!vivos.Contains(par.Key)) quitar.Add(par.Key);
            foreach (var id in quitar)
            {
                var coche = activos[id];
                coche.raiz.SetActive(false);
                coche.Reiniciar();
                libres.Push(coche);
                activos.Remove(id);
            }
        }

        var planos = camara != null ? GeometryUtility.CalculateFrustumPlanes(camara) : null;
        visibles = 0;
        totales = c.ids.Length;
        for (int k = 0; k < c.ids.Length; k++)
        {
            int id = c.ids[k], a = c.acc[k], cr = c.cru[k];
            float x = c.x[k];
            if (siguiente.TryGetValue(id, out int j))
            {
                // si en el siguiente segundo ya pasó a la otra intersección, su x se cuenta desde allá
                float xn = n.cru[j] == cr ? n.x[j] : n.x[j] + sep;
                x = Mathf.Lerp(c.x[k], xn, f);
            }
            if (!activos.TryGetValue(id, out var coche))
            {
                coche = libres.Count > 0 ? libres.Pop() : new Coche3D(transform, Color.white, paleta);
                coche.id = id;
                foreach (var r in coche.renderers)
                    if (r.transform.localScale.z > 4f) r.sharedMaterial = paleta.Lit(ColorAcceso[a]);
                coche.raiz.SetActive(true);
                activos[id] = coche;
            }
            coche.Colocar(Punto(cr, a, x - datos.largo_veh / 2), DIR[a], c.est[k], x, paleta);

            // View Frustum Culling: si la caja del coche no toca la vista de la cámara, no se dibuja
            bool ve = planos == null || GeometryUtility.TestPlanesAABB(planos, new Bounds(coche.raiz.transform.position + Vector3.up, new Vector3(4.6f, 2.2f, 4.6f)));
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
                int luz = e.luz[a];
                focos[cr * 12 + a * 3 + 0].sharedMaterial = paleta.Unlit(luz == 0 ? new Color(1f, 0.1f, 0.1f) : new Color(0.25f, 0.05f, 0.05f));
                focos[cr * 12 + a * 3 + 1].sharedMaterial = paleta.Unlit(luz == 3 ? new Color(1f, 0.8f, 0.05f) : new Color(0.25f, 0.2f, 0.03f));
                bool verde = luz == 1 || (luz == 2 && parpadeo);
                focos[cr * 12 + a * 3 + 2].sharedMaterial = paleta.Unlit(verde ? new Color(0.1f, 1f, 0.3f) : new Color(0.03f, 0.22f, 0.08f));
                detectores[cr * 4 + a].sharedMaterial = paleta.Unlit(e.det[a] == 1 ? new Color(0.1f, 0.95f, 1f) : new Color(0.1f, 0.25f, 0.45f));
            }
        }
    }
}
