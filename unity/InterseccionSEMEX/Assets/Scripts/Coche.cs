// Componente de los prefabs de coche (Assets/Prefabs: Coche Sedan, Coche Camioneta, Coche Pickup).
// Cada coche de Unity es un agente Vehiculo de Python: tiene su mismo id y se
// coloca donde dice el JSON. La luz del techo muestra el estado del agente.
using UnityEngine;

public class Coche : MonoBehaviour
{
    public int id = -1;
    // partes del prefab (se asignan en el Inspector)
    public Renderer[] carroceria;   // lo que se pinta del color del acceso
    public Renderer techo;
    public Renderer[] frenos;
    public Transform[] llantas;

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

    public void Pintar(Material pintura)
    {
        foreach (var r in carroceria) r.sharedMaterial = pintura;
    }

    // coloca el coche: centro, hacia dónde ve, estado y cuánto avanzó (para girar llantas)
    public void Colocar(Vector3 centro, Vector3 direccion, int estado, float x, Paleta paleta)
    {
        transform.position = centro;
        transform.rotation = Quaternion.LookRotation(direccion);
        techo.sharedMaterial = paleta.Unlit(ColorEstado[Mathf.Clamp(estado, 0, 4)]);
        bool frena = estado == 1 || estado == 2 || estado == 3;
        var mf = paleta.Unlit(frena ? new Color(1f, 0.1f, 0.1f) : new Color(0.35f, 0.05f, 0.05f));
        foreach (var f in frenos) f.sharedMaterial = mf;
        if (!float.IsNaN(ultimaX))
        {
            float giro = (x - ultimaX) / 0.38f * Mathf.Rad2Deg;
            foreach (var l in llantas) l.Rotate(Vector3.up, giro, Space.Self);
        }
        ultimaX = x;
    }
}
