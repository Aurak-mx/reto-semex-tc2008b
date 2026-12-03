// Ruta de checkpoints por la que se dibuja un carril de Python sobre la calle real (con curvas).
// Python sigue mandando la x de cada vehículo (metros sobre su carril); aquí solo se decide
// en qué punto del mundo queda esa x. Los coches nunca se mueven solos.
//
// Los hijos de la ruta son los checkpoints, en orden de avance. Se unen con una curva suave
// (Catmull-Rom) que pasa por todos. Algunos checkpoints son anclas que deben coincidir con Python:
//   Alto      -> línea de alto del cruce   (x = largo_entrada)
//   FinCruce  -> fin del cruce              (x = largo_entrada + ancho_cruce)
// El primero y el último son el inicio y el fin del carril. Entre dos anclas la distancia de
// Python se estira o encoge para caber en la calle real (mapeo por tramos): así el coche se
// detiene justo en la línea de alto aunque la cuadra real no mida lo mismo que en Python.
//
// Una ruta puede pasar por varios cruces (García Roel: A -> B -> C). Para el cruce k de la ruta,
// la x de Python se cuenta desde k * separacion. En la escena final hay una ruta por movimiento
// (acceso de entrada -> calle de salida) de cada intersección, con un solo cruce.
using System.Collections.Generic;
using UnityEngine;

public class Ruta : MonoBehaviour
{
    [Tooltip("Acceso de Python: 0 Norte, 1 Sur, 2 Este, 3 Oeste")]
    public int acceso;
    [Tooltip("Cruces por los que pasa, en orden (0 = A, 1 = B, 2 = C)")]
    public int[] cruces = { 0 };
    [Tooltip("Calle por la que sale (acceso de esa calle). -1 = la ruta sigue derecho")]
    public int salida = -1;
    public Color color = Color.cyan;

    // curva muestreada: puntos cada ~1 m y su distancia acumulada
    readonly List<Vector3> pts = new();
    readonly List<float> acum = new();
    // anclas: distancia sobre la curva real y distancia de Python
    readonly List<float> sReal = new();
    readonly List<float> sPy = new();
    // distancia sobre la curva de cada ancla Alto / FinCruce, por índice de cruce en la ruta
    float[] altos, fines;
    float hashPreparado = float.NaN;

    public float LargoReal => acum.Count > 0 ? acum[acum.Count - 1] : 0;

    public List<Checkpoint> Checkpoints()
    {
        var l = new List<Checkpoint>();
        foreach (Transform t in transform)
        {
            var c = t.GetComponent<Checkpoint>();
            if (c != null) l.Add(c);
        }
        return l;
    }

    // índice del cruce c dentro de esta ruta (-1 si no pasa por él)
    public int Indice(int c) => System.Array.IndexOf(cruces, c);

    // recalcula la curva si se movió algún checkpoint (o cambió la geometría de Python)
    public void Preparar(float L, float W, float sep)
    {
        var cps = Checkpoints();
        float h = L * 7 + W * 13 + sep * 17 + cps.Count;
        foreach (var c in cps) h += c.transform.position.x * 3.1f + c.transform.position.z * 5.3f + c.transform.position.y + (int)c.tipo * 11;
        if (h == hashPreparado) return;
        hashPreparado = h;

        pts.Clear(); acum.Clear(); sReal.Clear(); sPy.Clear();
        int m = cruces.Length;
        altos = new float[m];
        fines = new float[m];
        if (cps.Count < 2) return;

        // curva Catmull-Rom por todos los checkpoints; se guarda la distancia de cada uno
        var dist = new float[cps.Count];
        pts.Add(cps[0].transform.position);
        acum.Add(0);
        for (int i = 0; i < cps.Count - 1; i++)
        {
            Vector3 p0 = cps[Mathf.Max(i - 1, 0)].transform.position, p1 = cps[i].transform.position;
            Vector3 p2 = cps[i + 1].transform.position, p3 = cps[Mathf.Min(i + 2, cps.Count - 1)].transform.position;
            int pasos = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2)));
            for (int k = 1; k <= pasos; k++)
            {
                var p = CatmullRom(p0, p1, p2, p3, k / (float)pasos);
                acum.Add(acum[acum.Count - 1] + Vector3.Distance(pts[pts.Count - 1], p));
                pts.Add(p);
            }
            dist[i + 1] = acum[acum.Count - 1];
        }

        // anclas: inicio, Alto y FinCruce de cada cruce, fin
        int nAlto = 0, nFin = 0;
        sReal.Add(0); sPy.Add(0);
        for (int i = 1; i < cps.Count - 1; i++)
        {
            if (cps[i].tipo == Checkpoint.Tipo.Alto && nAlto < m)
            {
                altos[nAlto] = dist[i];
                sReal.Add(dist[i]); sPy.Add(nAlto * sep + L);
                nAlto++;
            }
            else if (cps[i].tipo == Checkpoint.Tipo.FinCruce && nFin < m)
            {
                fines[nFin] = dist[i];
                sReal.Add(dist[i]); sPy.Add(nFin * sep + L + W);
                nFin++;
            }
        }
        sReal.Add(LargoReal); sPy.Add(m * sep);
        if (nAlto != m || nFin != m)
            Debug.LogWarning($"{name}: tiene {nAlto} checkpoints Alto y {nFin} FinCruce, pero pasa por {m} cruces");
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
    }

    // distancia de Python (contada desde el inicio de la ruta) -> distancia sobre la curva real
    public float AReal(float s)
    {
        int n = sPy.Count;
        if (n < 2) return s;
        int i = 0;
        while (i < n - 2 && s > sPy[i + 1]) i++;
        float f = (s - sPy[i]) / Mathf.Max(0.001f, sPy[i + 1] - sPy[i]);   // fuera de la ruta se extrapola
        return sReal[i] + f * (sReal[i + 1] - sReal[i]);
    }

    // punto del mundo a una distancia real sobre la curva (fuera de ella sigue derecho)
    public Vector3 PuntoReal(float d)
    {
        int n = pts.Count;
        if (n < 2) return transform.position;
        if (d <= 0) return pts[0] + (pts[1] - pts[0]).normalized * d;
        if (d >= acum[n - 1]) return pts[n - 1] + (pts[n - 1] - pts[n - 2]).normalized * (d - acum[n - 1]);
        int lo = 0, hi = n - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (acum[mid] <= d) lo = mid; else hi = mid;
        }
        float f = (d - acum[lo]) / Mathf.Max(0.0001f, acum[hi] - acum[lo]);
        return Vector3.Lerp(pts[lo], pts[hi], f);
    }

    // centro del coche y hacia dónde ve: s = x de Python en el cruce c (defensa delantera)
    public void Colocar(int c, float s, float largoVeh, float sep, out Vector3 pos, out Vector3 dir)
    {
        int k = Mathf.Max(0, Indice(c));
        float d = AReal(k * sep + s - largoVeh / 2);
        pos = PuntoReal(d);
        // el coche ve de su eje trasero a su eje delantero (así gira bien en las curvas)
        dir = PuntoReal(d + 1.4f) - PuntoReal(d - 1.4f);
        dir.y = 0;
        if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
    }

    // punto y dirección a s metros de Python antes (+) / después (-) de la línea de alto del cruce c
    public void EnAlto(int c, float antes, out Vector3 pos, out Vector3 dir)
    {
        // la distancia antes del alto se mide en metros de Python y se convierte al tramo de entrada
        int k = Mathf.Max(0, Indice(c));
        int i = 1 + 2 * k;   // el ancla Alto del cruce k está en la posición 1 + 2k de la lista
        float s = AReal((i < sPy.Count ? sPy[i] : 0) - antes);
        pos = PuntoReal(s);
        dir = PuntoReal(s + 1) - PuntoReal(s - 1);
        dir.y = 0;
        if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
    }

    // centro del cruce c sobre esta ruta (entre su Alto y su FinCruce)
    public Vector3 CentroCruce(int c)
    {
        int k = Mathf.Max(0, Indice(c));
        if (altos == null || k >= altos.Length) return transform.position;
        return PuntoReal((altos[k] + fines[k]) / 2);
    }

#if UNITY_EDITOR
    // las rutas y sus checkpoints solo se dibujan si se prende SEMEX/Mostrar rutas (apagado por defecto)
    const string PREF_MOSTRAR = "SEMEX.MostrarRutas";
    static bool Mostrar => UnityEditor.EditorPrefs.GetBool(PREF_MOSTRAR, false);

    [UnityEditor.MenuItem("SEMEX/Mostrar rutas")]
    static void CambiarMostrar()
    {
        UnityEditor.EditorPrefs.SetBool(PREF_MOSTRAR, !Mostrar);
        UnityEditor.SceneView.RepaintAll();
    }

    [UnityEditor.MenuItem("SEMEX/Mostrar rutas", true)]
    static bool PalomitaMostrar()
    {
        UnityEditor.Menu.SetChecked("SEMEX/Mostrar rutas", Mostrar);
        return true;
    }

    void OnDrawGizmos()
    {
        if (!Mostrar) return;
        var cps = Checkpoints();
        if (cps.Count < 2) return;
        if (!Application.isPlaying) Preparar(150, 14, 264);   // en Play ya la preparó Corredor3D con la geometría de Python
        Gizmos.color = color;
        for (int i = 1; i < pts.Count; i++) Gizmos.DrawLine(pts[i - 1] + Vector3.up * 0.3f, pts[i] + Vector3.up * 0.3f);
        // flecha de sentido al final
        if (pts.Count > 3)
        {
            var fin = pts[pts.Count - 1] + Vector3.up * 0.3f;
            var d = (pts[pts.Count - 1] - pts[pts.Count - 3]).normalized;
            var der = new Vector3(d.z, 0, -d.x);
            Gizmos.DrawLine(fin, fin - d * 4 + der * 2);
            Gizmos.DrawLine(fin, fin - d * 4 - der * 2);
        }
        foreach (var c in cps)
        {
            var p = c.transform.position + Vector3.up * 0.3f;
            switch (c.tipo)
            {
                case Checkpoint.Tipo.Alto: Gizmos.color = Color.red; Gizmos.DrawCube(p, new Vector3(1.2f, 0.4f, 1.2f)); break;
                case Checkpoint.Tipo.FinCruce: Gizmos.color = Color.yellow; Gizmos.DrawCube(p, new Vector3(1.2f, 0.4f, 1.2f)); break;
                default: Gizmos.color = color; Gizmos.DrawSphere(p, 0.6f); break;
            }
        }
    }
#endif
}
