// Coche hecho con primitivas: carrocería, cabina, 4 llantas que giran, luces de freno
// y una "luz de estado" en el techo con el color del estado del agente.
using UnityEngine;

public class Coche3D
{
    public GameObject raiz;
    public int id = -1;
    readonly Transform[] llantas = new Transform[4];
    readonly Renderer techo;
    readonly Renderer[] frenos = new Renderer[2];
    public readonly Renderer[] renderers;
    float ultimaX = float.NaN;

    public static readonly Color[] ColorEstado =
    {
        new Color(0.2f, 0.85f, 0.3f),   // circulando
        new Color(1f, 0.85f, 0.1f),     // desacelerando
        new Color(0.95f, 0.15f, 0.15f), // detenido por el semáforo
        new Color(1f, 0.5f, 0.05f),     // esperando al de enfrente
        new Color(0.2f, 0.6f, 1f),      // cruzando
    };

    public Coche3D(Transform padre, Color carroceria, Paleta paleta)
    {
        raiz = new GameObject("Coche");
        raiz.transform.SetParent(padre, false);

        Pieza(PrimitiveType.Cube, new Vector3(0, 0.75f, 0), new Vector3(1.8f, 0.8f, 4.4f), paleta.Lit(carroceria));
        Pieza(PrimitiveType.Cube, new Vector3(0, 1.45f, -0.3f), new Vector3(1.6f, 0.65f, 2.2f), paleta.Lit(new Color(0.15f, 0.18f, 0.22f)));
        techo = Pieza(PrimitiveType.Sphere, new Vector3(0, 1.9f, -0.3f), new Vector3(0.5f, 0.3f, 0.5f), paleta.Unlit(ColorEstado[0]));

        Vector3[] pos = { new(0.85f, 0.38f, 1.4f), new(-0.85f, 0.38f, 1.4f), new(0.85f, 0.38f, -1.4f), new(-0.85f, 0.38f, -1.4f) };
        for (int k = 0; k < 4; k++)
        {
            var r = Pieza(PrimitiveType.Cylinder, pos[k], new Vector3(0.76f, 0.15f, 0.76f), paleta.Lit(new Color(0.08f, 0.08f, 0.08f)));
            r.transform.localRotation = Quaternion.Euler(0, 0, 90);
            llantas[k] = r.transform;
        }
        frenos[0] = Pieza(PrimitiveType.Cube, new Vector3(0.6f, 0.85f, -2.22f), new Vector3(0.35f, 0.18f, 0.06f), paleta.Unlit(Color.red));
        frenos[1] = Pieza(PrimitiveType.Cube, new Vector3(-0.6f, 0.85f, -2.22f), new Vector3(0.35f, 0.18f, 0.06f), paleta.Unlit(Color.red));
        renderers = raiz.GetComponentsInChildren<Renderer>();
    }

    Renderer Pieza(PrimitiveType tipo, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(raiz.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        return r;
    }

    // coloca el coche: centro, hacia dónde ve, estado y cuánto avanzó (para girar llantas)
    public void Colocar(Vector3 centro, Vector3 direccion, int estado, float x, Paleta paleta)
    {
        raiz.transform.position = centro;
        raiz.transform.rotation = Quaternion.LookRotation(direccion);
        techo.sharedMaterial = paleta.Unlit(ColorEstado[Mathf.Clamp(estado, 0, 4)]);
        bool frena = estado == 1 || estado == 2 || estado == 3;
        var mf = paleta.Unlit(frena ? new Color(1f, 0.1f, 0.1f) : new Color(0.35f, 0.05f, 0.05f));
        frenos[0].sharedMaterial = mf;
        frenos[1].sharedMaterial = mf;
        if (!float.IsNaN(ultimaX))
        {
            float giro = (x - ultimaX) / 0.38f * Mathf.Rad2Deg;
            foreach (var l in llantas) l.Rotate(Vector3.up, giro, Space.Self);
        }
        ultimaX = x;
    }

    public void Reiniciar()
    {
        ultimaX = float.NaN;
        id = -1;
    }
}
