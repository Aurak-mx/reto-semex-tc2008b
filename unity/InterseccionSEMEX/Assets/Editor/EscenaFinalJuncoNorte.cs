// Esquina norte de A, sobre Junco de la Vega (rama noroeste del cruce A), de la OXXO hacia el
// noroeste (Street View de 2525 y 2523 Av. Junco de la Vega):
//  - Lirios, calle local perpendicular a Junco que va de Junco a Cipreses, junto al lote de la OXXO.
//  - Edificio de 3 pisos de Clinitec / Diagno / Farmacias Benavides con estacionamiento al frente.
//  - Edificio gris "2523" de 6 pisos con el atrio de vidrio en arco.
//  - Edificio blanco del Tec con fachada de celosía (dos cuerpos) y una torre blanca lisa en medio.
// Lo llama ColoniaCipreses (menú 6), que con eso acomoda las casas genéricas del resto de la manzana.
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    const float D_LIRIOS = 50f;   // eje de Lirios, medido sobre Junco desde el centro de A

    // devuelve las calles (Junco, Lirios) para el acomodo de casas y agrega lo construido a ocupados
    static List<CalleLote> JuncoNorte(Transform raiz, List<Vector3[]> ocupados, Vector3 c0, Vector3 c1, Vector3 nCip, float medioCip, float asfCip, float dV, System.Func<float, float, Vector3> GF)
    {
        var g = Grupo(raiz, "Junco norte");
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], -1);   // hacia el noroeste; la esquina norte queda a la derecha
        var gr = Polilinea(GARCIA_ROEL);
        var grE = Desde(gr, GR_CRUCES[0], 1);
        float oJ = AnchoLados(0, 0).der + BANQUETA;       // línea de lotes de Junco (lado derecho)
        float oJg = oJ - BANQUETA;                         // guarnición
        float oGA = AnchoLados(0, 2).izq + BANQUETA;      // línea de lotes norte de García Roel en A
        const float MEDIO = 6.2f, ASF = 3.8f;
        var rnd = new System.Random(2602);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        Vector3 JT(float d) => (junco.En(d + 3) - junco.En(d - 3)).normalized;
        Vector3 JN(float d) { var t = JT(d); return new Vector3(t.z, 0, -t.x); }       // hacia adentro de la manzana
        Vector3 JF(float d, float y) => Lateral(junco, d, oJ + y);
        void BoxJ(Color c, float d0, float d1, float y0, float y1, float h0, float h1)
        {
            float dm = (d0 + d1) / 2;
            CajaM(c, JF(dm, (y0 + y1) / 2) + Vector3.up * (h0 + h1) / 2, new Vector3(Mathf.Abs(y1 - y0), h1 - h0, Mathf.Abs(d1 - d0)), Quaternion.LookRotation(JT(dm)));
        }
        float rotTxt = Mathf.Atan2(JN(100).x, JN(100).z) * Mathf.Rad2Deg;           // se lee desde Junco
        void Letras(string s, float d, float y, float h, float tam, Color c) => Texto(g, s, JF(d, y + 0.36f) + Vector3.up * h, rotTxt, tam, c, false);

        var blanco = new Color(0.93f, 0.92f, 0.89f);
        var crema = new Color(0.92f, 0.89f, 0.83f);
        var concreto = new Color(0.72f, 0.71f, 0.68f);
        var oscuro = VIDRIO_OSCURO;

        // ------------------------------------------------ Lirios: de la guarnición de Junco a la de Cipreses
        var lirS = Lateral(junco, D_LIRIOS, oJg);
        var nL = JN(D_LIRIOS);
        var qL = Quaternion.LookRotation(nL);
        var lirE = Cruce(lirS, nL, c0 - nCip * asfCip, c1 - nCip * asfCip);
        var lir = PoliDe(lirS, lirE);
        var tL = JT(D_LIRIOS);                                   // a lo ancho de Lirios
        Vector3 HastaCip(Vector3 p, float o) => Cruce(p, nL, c0 - nCip * o, c1 - nCip * o);
        var lg = Grupo(g, "Lirios");
        var b0 = Lateral(junco, D_LIRIOS - MEDIO, oJ); var b1 = Lateral(junco, D_LIRIOS + MEDIO, oJ);
        Poligono(lg, "Banqueta", new[] { b0, b1, HastaCip(b1, medioCip), HastaCip(b0, medioCip) }, ALTO_BANQUETA, new Color(0.76f, 0.75f, 0.72f));
        var a0 = Lateral(junco, D_LIRIOS - ASF, oJg); var a1 = Lateral(junco, D_LIRIOS + ASF, oJg);
        Poligono(lg, "Asfalto", new[] { a0, a1, HastaCip(a1, asfCip), HastaCip(a0, asfCip) }, ALTO_BANQUETA + 0.01f, new Color(0.33f, 0.33f, 0.35f));
        for (float s = BANQUETA + 3; s < lir.Largo - 3; s += 6)
            CajaM(new Color(0.85f, 0.85f, 0.8f), lir.En(s + 1.25f) + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(0.12f, 0.01f, 2.5f), qL);
        CajaM(Color.white, lir.En(BANQUETA + 1.2f) + tL * ASF / 2 + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(0.4f, 0.01f, ASF), Quaternion.LookRotation(tL));
        for (float k = -ASF + 0.5f; k < ASF - 0.3f; k += 0.9f)     // cebra en la boca de Lirios (sobre la banqueta de Junco)
            CajaM(Color.white, Lateral(junco, D_LIRIOS + k, oJg + BANQUETA / 2) + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(0.45f, 0.01f, BANQUETA - 0.4f), qL);
        for (int i = 0; i < 4; i++)
        {
            float k = 9 + i * 19;
            if (k > lir.Largo - 6) break;
            int lado = i % 2 == 0 ? 1 : -1;
            Synty(lg, "Environments/SM_Env_Tree_0" + (i % 2 == 0 ? 1 : 3), lir.En(k) + tL * lado * (MEDIO - 1.1f) + Vector3.up * ALTO_BANQUETA, i * 77 % 360, new Vector3(1.5f, 1.7f, 1.5f));
        }

        // ------------------------------------------------ lote de la OXXO hasta Lirios (estacionamiento lateral)
        var K = Cruce(Lateral(junco, 5, oJ), JT(5), Lateral(grE, 5, -oGA), Lateral(grE, 60, -oGA));
        float dSur = D_LIRIOS - MEDIO - 0.2f;
        Poligono(g, "Estacionamiento lateral", new[] { JF(28, 0.2f), JF(dSur, 0.2f), JF(dSur, 30), JF(28, 30) }, 0.025f, new Color(0.38f, 0.38f, 0.39f));
        ocupados.Add(new[] { K, JF(dSur, 0), JF(dSur, 34), P(357, 122), GF(dV, 0) });

        // ------------------------------------------------ Clinitec / Diagno / Benavides (3 pisos, estacionamiento al frente)
        float c0d = D_LIRIOS + MEDIO + 0.4f, c1d = c0d + 37f;
        const float YF = 7f, YB = 24f, HP = 3.5f;
        var malva = new Color(0.62f, 0.42f, 0.42f);
        Poligono(g, "Frente Clinitec", new[] { JF(c0d, 0), JF(c1d, 0), JF(c1d, YF), JF(c0d, YF) }, ALTO_BANQUETA + 0.005f, new Color(0.74f, 0.73f, 0.7f));
        for (float d = c0d + 2.6f; d < c1d - 1; d += 2.6f)
            BoxJ(Color.white, d - 0.05f, d + 0.05f, 0.6f, YF - 0.4f, ALTO_BANQUETA + 0.006f, ALTO_BANQUETA + 0.016f);
        BoxJ(crema, c0d, c1d, YF, YB, 0, 3 * HP + 0.6f);
        foreach (float h in new[] { HP, 2 * HP })
            BoxJ(malva, c0d, c1d, YF - 0.25f, YF, h - 0.1f, h + 0.25f);
        BoxJ(malva, c0d - 0.1f, c1d + 0.1f, YF - 0.35f, YF + 0.5f, 3 * HP + 0.3f, 3 * HP + 0.9f);
        for (float d = c0d; d <= c1d + 0.01f; d += (c1d - c0d) / 5)
            BoxJ(malva, d - 0.25f, d + 0.25f, YF - 0.3f, YF, HP, 3 * HP + 0.3f);
        // planta baja: Benavides (blanco, junto a Lirios) y luego Diagno y Clinitec (azul claro)
        float dBen = c0d + 14;
        BoxJ(new Color(0.85f, 0.12f, 0.15f), c0d + 0.5f, c0d + 4.5f, YF - 0.2f, YF - 0.1f, 2.3f, 3.2f);
        BoxJ(Color.white, c0d + 4.5f, dBen - 0.3f, YF - 0.2f, YF - 0.1f, 2.3f, 3.2f);
        for (float d = c0d + 1; d < dBen - 2; d += 3.6f) BoxJ(oscuro, d, d + 2.8f, YF - 0.15f, YF - 0.1f, 0.2f, 2.2f);
        BoxJ(new Color(0.62f, 0.82f, 0.88f), dBen, c1d, YF - 0.1f, YF, 0, HP - 0.1f);
        BoxJ(Color.white, dBen + 0.2f, c1d - 0.2f, YF - 0.2f, YF - 0.1f, 2.3f, 3.2f);
        for (float d = dBen + 1; d < c1d - 2; d += 4.2f) BoxJ(oscuro, d, d + 2.6f, YF - 0.15f, YF - 0.1f, 0.2f, 2.2f);
        Letras("Farmacias Benavides", (c0d + 4.5f + dBen) / 2, YF - 0.2f, 2.75f, 0.5f, new Color(0.1f, 0.2f, 0.6f));
        Letras("DIAGNO", dBen + 7, YF - 0.2f, 2.75f, 0.6f, new Color(0.15f, 0.25f, 0.6f));
        Letras("CLINITEC", c1d - 7, YF - 0.2f, 2.75f, 0.6f, new Color(0.3f, 0.35f, 0.45f));
        // pisos 1 y 2: ventanas en arco al centro y celosía de ladrillo hacia Benavides
        float dCel0 = c0d + 4, dCel1 = c0d + 10;
        var ladrillo = new Color(0.66f, 0.42f, 0.32f);
        for (int p = 1; p <= 2; p++)
        {
            float h0 = p * HP + 0.7f;
            BoxJ(ladrillo, dCel0, dCel1, YF - 0.12f, YF, h0 - 0.3f, h0 + 2.3f);
            for (float d = dCel0 + 0.3f; d < dCel1; d += 0.6f) BoxJ(ladrillo * 0.8f, d, d + 0.08f, YF - 0.16f, YF - 0.12f, h0 - 0.3f, h0 + 2.3f);
            for (float d = c0d + 1.2f; d < c1d - 1.5f; d += 2.3f)
            {
                if (d + 1.5f > dCel0 && d < dCel1) continue;
                bool arco = d > dCel1 && d < c1d - 10;
                BoxJ(oscuro, d, d + 1.4f, YF - 0.08f, YF, h0, h0 + (arco ? 1.6f : 1.8f));
                if (arco) BoxJ(oscuro, d + 0.25f, d + 1.15f, YF - 0.08f, YF, h0 + 1.6f, h0 + 1.95f);
                if (rnd.NextDouble() < 0.3) BoxJ(new Color(0.85f, 0.85f, 0.85f), d + 0.2f, d + 1.1f, YF - 0.6f, YF, h0 - 0.4f, h0 + 0.1f);   // minisplit
            }
        }
        BoxJ(new Color(0.1f, 0.1f, 0.1f), c0d + 4, c0d + 5.2f, YB - 3, YB - 1.8f, 3 * HP + 0.6f, 3 * HP + 1.8f);   // tinacos
        BoxJ(new Color(0.1f, 0.1f, 0.1f), c1d - 6, c1d - 4.8f, YB - 3, YB - 1.8f, 3 * HP + 0.6f, 3 * HP + 1.8f);
        // anuncio alto de Benavides en la esquina con Lirios
        var pa = JF(c0d + 1.2f, 1.0f);
        Cilindro(g, "Anuncio Benavides poste", pa + Vector3.up * 5f, 0.18f, 10f, new Color(0.55f, 0.55f, 0.57f));
        CajaM(Color.white, pa + Vector3.up * 10.5f, new Vector3(0.5f, 4.5f, 1.4f), Quaternion.LookRotation(JT(c0d)));
        CajaM(new Color(0.85f, 0.12f, 0.15f), pa + Vector3.up * 11.8f, new Vector3(0.55f, 1.2f, 1.45f), Quaternion.LookRotation(JT(c0d)));
        ocupados.Add(new[] { JF(c0d - 0.2f, 0), JF(c1d, 0), JF(c1d, YB + 4), JF(c0d - 0.2f, YB + 4) });

        // ------------------------------------------------ edificio gris "2523" con atrio de vidrio en arco (6 pisos)
        float e0 = c1d + 0.8f, e1 = e0 + 26f;
        const float EY = 3f, EYB = 26f, EH = 22.5f;
        var gris = new Color(0.44f, 0.41f, 0.39f);
        var beige = new Color(0.86f, 0.79f, 0.64f);
        BoxJ(gris, e0, e1, EY, EYB, 0, EH);
        BoxJ(beige, e0 + 0.5f, e0 + 6, EYB, EYB + 8, 0, EH + 2.5f);                    // ala beige detrás (se ve desde Lirios)
        float em = (e0 + e1) / 2;
        // atrio: vidrio azul con parteluces y remate en arco
        var vidrioA = new Color(0.45f, 0.6f, 0.75f);
        BoxJ(vidrioA, em - 4.2f, em + 4.2f, EY - 0.4f, EY, 3.6f, EH - 3.5f);
        for (int i = 1; i <= 6; i++)
        {
            float a = Mathf.PI * i / 7;
            float w = 4.2f * Mathf.Sin(a + Mathf.PI / 14);
            BoxJ(vidrioA, em - w * 0.98f, em + w * 0.98f, EY - 0.4f, EY, EH - 3.5f + (i - 1) * 0.5f, EH - 3.5f + i * 0.5f);
        }
        for (float d = em - 4.2f; d <= em + 4.21f; d += 1.4f) BoxJ(new Color(0.85f, 0.85f, 0.85f), d - 0.06f, d + 0.06f, EY - 0.5f, EY - 0.4f, 3.6f, EH - 3.5f);
        for (float h = 3.6f; h < EH - 3.4f; h += 3.6f) BoxJ(new Color(0.85f, 0.85f, 0.85f), em - 4.2f, em + 4.2f, EY - 0.5f, EY - 0.4f, h - 0.06f, h + 0.06f);
        BoxJ(gris * 0.85f, em - 5, em + 5, EY - 0.6f, EY, EH - 1.2f, EH);
        // costados beige con balcones y ventanas blancas, 6 pisos
        foreach (var (d0, d1) in new[] { (e0, em - 5.2f), (em + 5.2f, e1) })
        {
            BoxJ(beige, d0, d0 + 1.2f, EY - 0.5f, EY, 3.6f, EH);
            BoxJ(beige, d1 - 1.2f, d1, EY - 0.5f, EY, 3.6f, EH);
            for (int p = 1; p < 6; p++)
            {
                float h = p * 3.6f;
                BoxJ(Color.white, d0 + 1.5f, d1 - 1.5f, EY - 0.1f, EY, h + 0.8f, h + 2.7f);
                BoxJ(oscuro, d0 + 1.7f, d1 - 1.7f, EY - 0.12f, EY - 0.1f, h + 0.95f, h + 2.55f);
                BoxJ(beige, d0 + 1.2f, d1 - 1.2f, EY - 0.6f, EY, h - 0.1f, h + 0.25f);
            }
        }
        // planta baja: base gris oscuro, número 2523, portón dorado y bicicleteros amarillos
        BoxJ(gris * 0.75f, e0, e1, EY - 0.3f, EY, 0, 3.6f);
        var dorado = new Color(0.78f, 0.62f, 0.25f);
        for (float d = em - 4; d < em + 2; d += 0.18f) BoxJ(dorado, d, d + 0.05f, EY - 0.4f, EY - 0.3f, 0.1f, 2.8f);
        BoxJ(dorado, em - 4, em + 2, EY - 0.42f, EY - 0.3f, 2.75f, 2.9f);
        Letras("2523", em + 4.2f, EY - 0.3f, 2.2f, 1.1f, beige);
        for (float d = em + 6; d < e1 - 1; d += 0.9f)
        {
            BoxJ(new Color(0.95f, 0.75f, 0.1f), d, d + 0.06f, 1.0f, 1.8f, ALTO_BANQUETA, ALTO_BANQUETA + 0.8f);
            BoxJ(new Color(0.95f, 0.75f, 0.1f), d, d + 0.06f, 1.0f, 1.06f, ALTO_BANQUETA, ALTO_BANQUETA + 0.8f);
        }
        Poligono(g, "Frente 2523", new[] { JF(e0, 0), JF(e1, 0), JF(e1, EY), JF(e0, EY) }, ALTO_BANQUETA + 0.005f, new Color(0.62f, 0.6f, 0.57f));
        for (float d = e0 + 2; d < e1 - 1; d += 4) BoxJ(Color.white, d, d + 2.2f, EYB - 6, EYB - 5.95f, EH, EH + 1.1f);   // barandal de azotea
        ocupados.Add(new[] { JF(e0, 0), JF(e1, 0), JF(e1, EYB + 9), JF(e0, EYB + 9) });

        // ------------------------------------------------ edificio blanco del Tec: dos cuerpos de celosía y torre lisa
        float t0 = e1 + 1.5f;
        float tC1 = t0 + 11, tT1 = tC1 + 10, tFin = tT1 + 28;
        const float TY = 8f, TYB = 32f, TH = 13f;
        void Celosia(float d0, float d1)
        {
            BoxJ(blanco, d0, d1, TY, TYB, 0, TH);
            BoxJ(oscuro, d0 + 0.3f, d1 - 0.3f, TY - 0.05f, TY, 0.6f, 3.0f);
            BoxJ(concreto, d0, d1, TY - 1.4f, TY - 0.2f, 0, 0.8f);                              // jardinera corrida
            BoxJ(new Color(0.4f, 0.55f, 0.3f), d0 + 0.1f, d1 - 0.1f, TY - 1.3f, TY - 0.3f, 0.8f, 1.0f);
            for (float d = d0 + 0.6f; d < d1 - 0.3f; d += 1.15f)
                BoxJ(blanco, d - 0.07f, d + 0.07f, TY - 0.55f, TY, 3.4f, TH);
            for (float h = 3.4f; h < TH; h += 1.1f)
                BoxJ(blanco, d0, d1, TY - 0.55f, TY, h - 0.07f, h + 0.07f);
            BoxJ(oscuro * 0.7f, d0 + 0.3f, d1 - 0.3f, TY + 0.1f, TY + 0.15f, 3.4f, TH - 0.4f);   // vidrio detrás de la celosía
        }
        Celosia(t0, tC1);
        BoxJ(blanco, tC1, tT1, TY - 2, TYB, 0, TH + 5);                                         // torre lisa
        BoxJ(oscuro, tC1 + 3.5f, tC1 + 6.5f, TY - 2.05f, TY - 2, 0, 2.6f);
        Celosia(tT1, tFin);
        Poligono(g, "Plaza Tec", new[] { JF(t0, 0), JF(tFin, 0), JF(tFin, TY - 1.4f), JF(t0, TY - 1.4f) }, ALTO_BANQUETA + 0.005f, new Color(0.8f, 0.79f, 0.76f));
        for (float d = t0 + 1; d < tFin; d += 2.2f)
            Cilindro(g, "Bolardo", JF(d, 0.5f) + Vector3.up * (ALTO_BANQUETA + 0.45f), 0.1f, 0.9f, new Color(0.18f, 0.18f, 0.2f));
        ocupados.Add(new[] { JF(t0, 0), JF(tFin, 0), JF(tFin, TYB + 3), JF(t0, TYB + 3) });

        // ------------------------------------------------ banqueta de Junco: postes de luz y cableado, árboles jóvenes
        var postes = new List<Vector3>();
        for (float d = c0d + 4; d < tFin; d += 28)
        {
            var q = Lateral(junco, d, oJg + 0.6f) + Vector3.up * ALTO_BANQUETA;
            Cilindro(g, "Poste", q + Vector3.up * 5.5f, 0.15f, 11f, new Color(0.6f, 0.58f, 0.52f));
            CajaM(new Color(0.55f, 0.53f, 0.48f), q + Vector3.up * 10.2f, new Vector3(2.2f, 0.12f, 0.12f), Quaternion.LookRotation(JN(d)));
            postes.Add(q + Vector3.up * 10.3f);
        }
        for (int i = 0; i + 1 < postes.Count; i++)
            foreach (float s in new[] { -0.9f, 0.9f })
                Cable(postes[i] + JN(100) * s, postes[i + 1] + JN(100) * s, new Color(0.12f, 0.12f, 0.12f));
        for (float d = e0 - 2; d < tFin; d += 14)
            Synty(g, "Environments/SM_Env_Tree_02", Lateral(junco, d, oJg + 1.2f) + Vector3.up * ALTO_BANQUETA, d * 31 % 360, new Vector3(1.1f, 1.3f, 1.1f));

        Debug.Log($"Junco norte: Lirios {lir.Largo:F0} m, frente hasta d={tFin:F0} (Junco mide {junco.Largo:F0})");
        return new List<CalleLote>
        {
            new() { eje = junco, pos = oJ, neg = 999 },
            new() { eje = lir, pos = MEDIO, neg = MEDIO },
        };
    }
}
