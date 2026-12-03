// Componente de los prefabs de coche (Assets/Prefabs: Coche Sedan, Coche Camioneta, Coche Pickup).
// Cada coche de Unity es un agente Vehiculo de Python: tiene su mismo id y se
// coloca donde dice el JSON. La luz del techo muestra el estado del agente.
using UnityEngine;

public class Coche : MonoBehaviour
{
    public int id = -1;
    // partes del prefab (se asignan en el Inspector)
    // (todo es opcional: los coches de PolygonCity dejan la carrocería vacía para no perder su textura)
    public Renderer[] carroceria;   // lo que se pinta del color del acceso
    public Renderer techo;          // luz con el estado del agente
    public Renderer[] frenos;
    public Transform[] llantas;
    public Vector3 ejeLlanta = Vector3.up;   // eje local de giro de las llantas (PolygonCity: X)
    public float radioLlanta = 0.38f;
    // variantes de color (PolygonCity: PolygonCity_Mat_01_A ... 04_C); a cada agente le toca una según su id
    public Material[] colores;
    public Renderer[] conColor;     // los renderers que usan esa textura

    [System.NonSerialized] public Renderer[] renderers;
    float ultimaX = float.NaN;

    public static readonly Color[] ColorEstado =
    {
        new Color(0.2f, 0.85f, 0.3f),   // circulando
        new Color(1f, 0.85f, 0.1f),     // desacelerando
        new Color(0.95f, 0.15f, 0.15f), // detenido por el semáforo
        new Color(1f, 0.5f, 0.05f),     // esperando al de enfrente
        new Color(0.2f, 0.6f, 1f),      // cruzando
    };

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
    }

    // el mismo agente sale del mismo color arriba y abajo
    public void ElegirColor(int agente)
    {
        if (colores == null || colores.Length == 0 || conColor == null) return;
        var m = colores[(int)((((uint)agente * 2246822519u) >> 16) % (uint)colores.Length)];
        foreach (var r in conColor)
        {
            if (r == null) continue;
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                if (System.Array.IndexOf(colores, ms[i]) >= 0) ms[i] = m;
            r.sharedMaterials = ms;
        }
    }

    public void Pintar(Material pintura)
    {
        if (carroceria == null) return;
        foreach (var r in carroceria) if (r != null) r.sharedMaterial = pintura;
    }

    // coloca el coche: centro, hacia dónde ve, estado y cuánto avanzó (para girar llantas)
    public void Colocar(Vector3 centro, Vector3 direccion, int estado, float x, Paleta paleta)
    {
        transform.position = centro;
        transform.rotation = Quaternion.LookRotation(direccion);
        if (techo != null) techo.sharedMaterial = paleta.Unlit(ColorEstado[Mathf.Clamp(estado, 0, 4)]);
        bool frena = estado == 1 || estado == 2 || estado == 3;
        if (frenos != null)
        {
            var mf = paleta.Unlit(frena ? new Color(1f, 0.1f, 0.1f) : new Color(0.35f, 0.05f, 0.05f));
            foreach (var f in frenos) if (f != null) f.sharedMaterial = mf;
        }
        if (!float.IsNaN(ultimaX) && llantas != null)
        {
            float giro = (x - ultimaX) / radioLlanta * Mathf.Rad2Deg;
            foreach (var l in llantas) if (l != null) l.Rotate(ejeLlanta, giro, Space.Self);
        }
        ultimaX = x;
    }
}
