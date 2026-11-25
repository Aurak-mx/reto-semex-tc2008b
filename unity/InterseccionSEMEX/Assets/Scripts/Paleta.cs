// Materiales compartidos (uno por color) para no crear miles de materiales.
// Los dos materiales base vienen de la escena (los crea el script del Editor),
// así Unity incluye sus shaders en la compilación.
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

    public Material Lit(Color c)
    {
        if (!lit.TryGetValue(c, out var m))
        {
            m = new Material(baseLit) { color = c };
            lit[c] = m;
        }
        return m;
    }

    public Material Unlit(Color c)
    {
        if (!unlit.TryGetValue(c, out var m))
        {
            m = new Material(baseUnlit) { color = c };
            unlit[c] = m;
        }
        return m;
    }

}
