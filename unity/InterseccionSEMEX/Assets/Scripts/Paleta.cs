// Materiales compartidos (uno por color) para no crear miles de materiales.
// Los dos materiales base (URP Lit y URP Unlit) son archivos .mat de Assets/Materiales.
// Las calles y edificios usan materiales guardados en la escena; aquí solo se crean
// en tiempo de ejecución los de los coches y los focos del semáforo.
using System.Collections.Generic;
using UnityEngine;

public class Paleta
{
    readonly Material baseLit, baseUnlit;
    readonly Dictionary<Color, Material> lit = new(), unlit = new();

    public Paleta(Material baseLit, Material baseUnlit)
    {
        this.baseLit = baseLit;
        this.baseUnlit = baseUnlit;
    }

    // nombre: con qué nombre se guarda el material si lo crea el script del Editor
    public Material Lit(Color c, string nombre = null)
    {
        if (!lit.TryGetValue(c, out var m))
        {
            m = new Material(baseLit) { color = c, name = nombre ?? "Lit " + ColorUtility.ToHtmlStringRGB(c) };
            lit[c] = m;
        }
        return m;
    }

    public Material Unlit(Color c, string nombre = null)
    {
        if (!unlit.TryGetValue(c, out var m))
        {
            m = new Material(baseUnlit) { color = c, name = nombre ?? "Unlit " + ColorUtility.ToHtmlStringRGB(c) };
            unlit[c] = m;
        }
        return m;
    }
}
