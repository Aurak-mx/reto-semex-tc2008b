// Estacionamiento del Estadio Borregos: lado norte de García Roel antes de C y lado poniente de Jesús Cantú Leal
// (fotos de Street View y vista satelital). Sin coches.
//  - García Roel: banqueta en damero con árboles, bancas y postes; muro bajo de block con malla oscura encima;
//    jardinera elevada con agaves y una fila de palmas altas.
//  - Esquina con Jesús Cantú Leal: recinto de malla con grava y el transformador; junto, la entrada de coches.
//  - Jesús Cantú Leal: muro bajo de block, jardinera de mantillo rojo con árboles y la malla detrás;
//    postes de luz con cables sobre la banqueta.
//  - Adentro: asfalto con tres columnas de cajones dobles (rayas amarillas), pasillos, postes altos y,
//    del lado del estadio, las torres de iluminación (marcos tipo escalera).
// Se genera con el menú de E1 (6); usa las mallas combinadas de E1 (CajaM / Quad).
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    static void EstacionamientoEstadio(Transform g, Poli gr)
    {
        var raiz = Grupo(g, "Estacionamiento Estadio Borregos");
        var jcl = Desde(Polilinea(TRANSVERSALES[2]), TR_CRUCE[2], -1);       // Jesús Cantú Leal hacia el norte
        float dC = gr.s[GR_CRUCES[2] - GR_CRUCES[0]];

        // líneas (negativo = a la izquierda del sentido de avance: norte de García Roel, poniente de Cantú Leal)
        float oN = -(AnchoLados(0, 2).izq + BANQUETA);       // atrás de la banqueta norte de García Roel
        float oGR = oN - 2.5f;                                // banqueta más ancha: el muro va 2.5 m más adentro
        float oJ = -(AnchoLados(2, 0).izq + BANQUETA);       // atrás de la banqueta poniente de Cantú Leal
        float oJF = oJ - 0.3f;                                // muro bajo sobre Cantú Leal
        const float JARDIN_GR = 7f, JARDIN_J = 5.5f;
        float vE = oJF - JARDIN_J;                            // orilla oriente del asfalto
        const float vW = -66f;                                // orilla poniente (camino junto al estadio)
        Vector3 JP(float u, float v) => Lateral(jcl, u, v);

        // d sobre García Roel donde una línea paralela (offset o) cruza la paralela de Cantú Leal con offset v
        float CruceGR(float o, float v)
        {
            for (float d = dC - 120; d < dC; d += 0.1f)
                if (OffsetSobre(jcl, Lateral(gr, d, o)) >= v) return d;
            return dC;
        }
        float dEsq = CruceGR(oGR, oJF);                       // esquina de los muros
        float dIni = CruceGR(oGR, vW - 1);                    // empieza donde llega el camino del estadio
        float uEsq = DistanciaSobre(jcl, Lateral(gr, dEsq, oGR));
        float uFin = DistanciaSobre(jcl, P(1540, -60));
        const float RECINTO = 8f;                             // recinto del transformador (fondo sobre Cantú Leal)
        float dRec = CruceGR(oGR, oJF - RECINTO);
        float uEnt0 = uEsq + RECINTO + 1, uEnt1 = uEnt0 + 9;  // entrada de coches por Cantú Leal

        var bloque = new Color(0.6f, 0.6f, 0.58f);
        var malla = new Color(0.33f, 0.35f, 0.36f);
        var amarilla = new Color(0.95f, 0.7f, 0.2f);

        // ------------------------------------------------ banqueta de García Roel
        var ban = Grupo(raiz, "Banqueta García Roel");
        foreach (var (a, b) in Tramos(gr, dIni, dEsq))
            Damero(ban, "Damero", new[] { Lateral(gr, a, oN + BANQUETA), Lateral(gr, b, oN + BANQUETA), Lateral(gr, b, oGR), Lateral(gr, a, oGR) }, gr, (a + b) / 2);
        int m = 0;
        for (float d = dIni + 2; d < dEsq - 6; d += 9, m++)
        {
            var q = Lateral(gr, d, oN + BANQUETA - 0.9f) + Vector3.up * ALTO_BANQUETA;
            Caja(ban, "Cajete", q + Vector3.up * 0.12f, new Vector3(1.8f, 0.25f, 1.4f), 0, new Color(0.25f, 0.42f, 0.2f));
            Synty(ban, "Environments/SM_Env_Tree_0" + (m % 3 == 1 ? 1 : 3), q, m * 67 % 360, new Vector3(2f + 0.3f * (m % 2), 2.1f, 2f + 0.3f * (m % 2)));
            if (m % 2 == 1)
            {
                var bq = Lateral(gr, d + 4.5f, oGR + 0.7f);
                var haciaCalle = Lateral(gr, d + 4.5f, 0) - bq;
                Synty(ban, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
            }
            else PosteAlto(ban, gr, d + 4.5f, oN + BANQUETA - 0.6f, false);
        }

        // ------------------------------------------------ muro con malla y jardinera de agaves y palmas (García Roel)
        var jar = Grupo(raiz, "Agaves y palmas");
        MuroMallaM(gr, dIni, dRec, oGR, 0.7f, 2.3f, bloque, malla);
        foreach (var (a, b) in Tramos(gr, dIni, dRec))
        {
            var c = (Lateral(gr, a, oGR - JARDIN_GR / 2) + Lateral(gr, b, oGR - JARDIN_GR / 2)) / 2;
            var t = (Lateral(gr, b, oGR) - Lateral(gr, a, oGR)).normalized;
            CajaM(new Color(0.36f, 0.28f, 0.22f), c + Vector3.up * 0.27f, new Vector3(JARDIN_GR - 0.3f, 0.55f, b - a), Quaternion.LookRotation(t));
        }
        int k = 0;
        for (float d = dIni + 0.8f; d < dRec - 0.6f; d += 1.4f)
            for (float o = 1f; o < JARDIN_GR - 0.6f; o += 1.3f, k++)
                Agave(Lateral(gr, d + (k % 2) * 0.6f, oGR - o) + Vector3.up * 0.55f, k);
        int pm = 0;
        for (float d = dIni + 4; d < dRec - 2; d += 8.5f, pm++)
            Palma(jar, Lateral(gr, d, oGR - JARDIN_GR / 2 + (pm % 2 == 0 ? 0.8f : -0.8f)) + Vector3.up * 0.55f, 13f + (pm * 7 % 4), pm);

        // ------------------------------------------------ esquina: recinto del transformador
        var rec = Grupo(raiz, "Recinto transformador");
        var esq = Lateral(gr, dEsq, oGR);
        var r1 = JP(uEsq + RECINTO, oJF);
        var r2 = JP(uEsq + RECINTO, oJF - RECINTO);
        var r3 = Lateral(gr, dRec, oGR);
        Poligono(rec, "Grava", new[] { esq, r1, r2, r3 }, ALTO_BANQUETA + 0.02f, new Color(0.62f, 0.61f, 0.58f));
        var borde = PoliDe(esq, r1, r2, r3, esq);
        MuroMallaM(borde, 0, borde.Largo, 0, 0.25f, 2.3f, bloque, new Color(0.6f, 0.62f, 0.63f));
        {
            var c = (esq + r1 + r2 + r3) / 4 + Vector3.up * ALTO_BANQUETA;
            var tJ = (JP(uEsq + 5, 0) - JP(uEsq, 0)).normalized;
            float rotJ = Mathf.Atan2(tJ.x, tJ.z) * Mathf.Rad2Deg;
            Caja(rec, "Transformador", c + Vector3.up * 0.75f, new Vector3(1.8f, 1.5f, 1.4f), rotJ, new Color(0.42f, 0.47f, 0.43f));
            Caja(rec, "Gabinete", c + tJ * 2.2f + Vector3.up * 0.9f, new Vector3(0.8f, 1.8f, 0.6f), rotJ, new Color(0.7f, 0.71f, 0.7f));
        }

        // ------------------------------------------------ entrada de coches por Cantú Leal
        var ent = Grupo(raiz, "Entrada Cantú Leal");
        Poligono(ent, "Rampa", new[] { JP(uEnt0, oJ + BANQUETA), JP(uEnt1, oJ + BANQUETA), JP(uEnt1, vE), JP(uEnt0, vE) }, ALTO_BANQUETA + 0.012f, new Color(0.62f, 0.62f, 0.6f));
        foreach (float u in new[] { uEnt0, uEnt1 })
            Caja(ent, "Poste portón", JP(u, oJF) + Vector3.up * 1.2f, new Vector3(0.18f, 2.4f, 0.18f), 0, malla);
        Caja(ent, "Barrera", JP(uEnt0 + 2, vE + 1.5f) + Vector3.up * 0.45f, new Vector3(1.4f, 0.9f, 0.4f), 0, new Color(0.95f, 0.45f, 0.1f));

        // ------------------------------------------------ Cantú Leal: muro, jardinera de mantillo rojo con árboles, malla
        var cl = Grupo(raiz, "Jardinera Cantú Leal");
        MuroMallaM(jcl, uEnt1, uFin, oJF, 0.75f, 0.75f, bloque, malla);
        MuroMallaM(jcl, uEnt1, uFin, vE, 0f, 2.1f, bloque, malla);
        foreach (var (a, b) in Tramos(jcl, uEnt1, uFin))
        {
            var c = (JP(a, (oJF + vE) / 2) + JP(b, (oJF + vE) / 2)) / 2;
            var t = (JP(b, 0) - JP(a, 0)).normalized;
            CajaM(new Color(0.5f, 0.25f, 0.19f), c + Vector3.up * 0.25f, new Vector3(JARDIN_J - 0.3f, 0.5f, b - a), Quaternion.LookRotation(t));
        }
        int n = 0;
        for (float u = uEnt1 + 4; u < uFin - 2; u += 7.5f, n++)
            Synty(cl, "Environments/SM_Env_Tree_0" + (n % 3 == 0 ? 1 : 3), JP(u, (oJF + vE) / 2 + (n % 2 == 0 ? 0.7f : -0.7f)) + Vector3.up * 0.5f, n * 53 % 360, new Vector3(2.4f, 2.1f + 0.2f * (n % 2), 2.4f));

        // postes de luz con cables sobre la banqueta de Cantú Leal
        var cab = Grupo(raiz, "Postes y cables");
        var postes = new List<Vector3>();
        for (float u = uEsq + 4; u < uFin + 10; u += 36)
        {
            var q = JP(u, oJ + BANQUETA - 0.4f) + Vector3.up * ALTO_BANQUETA;
            postes.Add(q);
            Cilindro(cab, "Poste", q + Vector3.up * 5.5f, 0.15f, 11f, new Color(0.56f, 0.55f, 0.52f));
            var tJ = (JP(u + 1, 0) - JP(u - 1, 0)).normalized;
            float rotJ = Mathf.Atan2(tJ.x, tJ.z) * Mathf.Rad2Deg;
            Caja(cab, "Cruceta", q + Vector3.up * 10.3f, new Vector3(2.2f, 0.12f, 0.12f), rotJ, new Color(0.5f, 0.48f, 0.45f));
        }
        var negro = new Color(0.08f, 0.08f, 0.09f);
        for (int i = 0; i + 1 < postes.Count; i++)
        {
            var a = postes[i];
            var b = postes[i + 1];
            var lado = Vector3.Cross(Vector3.up, (b - a).normalized);
            foreach (var (h, s) in new[] { (10.4f, 1f), (10.4f, -1f), (8.8f, 0.2f), (8.1f, 0.2f), (7.6f, 0.25f) })
                Cable(a + Vector3.up * h + lado * s, b + Vector3.up * h + lado * s, negro);
        }

        // ------------------------------------------------ asfalto con cajones dobles
        var est = Grupo(raiz, "Asfalto");
        float dB = CruceGR(oGR - JARDIN_GR, vE);
        var borde0 = new List<Vector3> { Lateral(gr, dIni, oGR - JARDIN_GR) };
        foreach (var (_, b) in Tramos(gr, dIni, dB)) borde0.Add(Lateral(gr, b, oGR - JARDIN_GR));
        borde0.Add(JP(uFin, vE));
        borde0.Add(JP(uFin, vW));
        var asfalto = borde0.ToArray();
        Poligono(est, "Asfalto", asfalto, 0.03f, new Color(0.34f, 0.34f, 0.36f));

        // tres columnas de cajones dobles a lo largo de Cantú Leal, con pasillos de 6 m y cruces cada ~45 m
        var cruces = new[] { 62f, 108f, 154f };
        bool EnCruce(float u) { foreach (var c in cruces) if (u > c - 0.5f && u < c + 6.5f) return true; return false; }
        foreach (float v0 in new[] { vW + 6, vW + 22.5f, vW + 39 })
        {
            float v1 = v0 + 10.5f, vm = (v0 + v1) / 2;
            float uPrev = float.NaN;
            for (float u = 0; u < uFin - 6; u += 2.6f)
            {
                bool ok = !EnCruce(u)
                    && DentroPoligono(asfalto, JP(u - 6, v0)) && DentroPoligono(asfalto, JP(u - 6, v1));
                if (!ok) { uPrev = float.NaN; continue; }
                var tJ = (JP(u + 1, 0) - JP(u - 1, 0)).normalized;
                var rot = Quaternion.LookRotation(tJ);
                CajaM(amarilla, JP(u, vm) + Vector3.up * 0.045f, new Vector3(10.5f, 0.01f, 0.12f), rot);
                if (!float.IsNaN(uPrev))
                    CajaM(amarilla, JP((u + uPrev) / 2, vm) + Vector3.up * 0.045f, new Vector3(0.12f, 0.01f, u - uPrev), rot);
                uPrev = u;
            }
            // postes altos al centro de cada columna
            for (float u = 30; u < uFin - 10; u += 34)
            {
                var q = JP(u, vm);
                if (!DentroPoligono(asfalto, JP(u - 6, vm))) continue;
                Cilindro(est, "Poste", q + Vector3.up * 5.5f, 0.13f, 11f, new Color(0.32f, 0.35f, 0.38f));
                Caja(est, "Reflectores", q + Vector3.up * 11f, new Vector3(1.6f, 0.25f, 0.4f), 0, new Color(0.32f, 0.35f, 0.38f));
            }
        }

        // para el estadio y su explanada (EscenaFinalEstadioBorregos.cs)
        estJcl = jcl; estDIni = dIni; estVW = vW; estON = oN; estOGR = oGR; estJardin = JARDIN_GR;
    }

    static Poli estJcl;
    static float estDIni, estVW, estON, estOGR, estJardin;

    // desplazamiento lateral con signo (positivo a la derecha del sentido de avance) de q respecto al eje
    static float OffsetSobre(Poli eje, Vector3 q)
    {
        float d = DistanciaSobre(eje, q);
        var t = (eje.En(d + 3) - eje.En(d - 3)).normalized;
        return Vector3.Dot(q - eje.En(d), new Vector3(t.z, 0, -t.x));
    }

    // muro bajo de block (alto `muro`) con malla electrosoldada encima hasta `alto` (malla combinada en E1)
    static void MuroMallaM(Poli eje, float d0, float d1, float o, float muro, float alto, Color bloque, Color malla)
    {
        foreach (var (a, b) in Tramos(eje, d0, d1))
        {
            var (q0, t, _, _) = TramoValla(eje, a, b, o);
            float L = Vector3.Distance(Lateral(eje, a, o), Lateral(eje, b, o));
            var rot = Quaternion.LookRotation(t);
            if (muro > 0)
            {
                CajaM(bloque, q0 + t * L / 2 + Vector3.up * muro / 2, new Vector3(0.25f, muro, L), rot);
                CajaM(bloque * 1.12f, q0 + t * L / 2 + Vector3.up * (muro + 0.03f), new Vector3(0.3f, 0.06f, L), rot);
            }
            if (alto <= muro + 0.1f) continue;
            for (float y = muro + 0.15f; y < alto; y += 0.3f)
                CajaM(malla, q0 + t * L / 2 + Vector3.up * y, new Vector3(0.025f, 0.025f, L), rot);
            for (float x = 0.1f; x < L; x += 0.2f)
                CajaM(malla, q0 + t * x + Vector3.up * (muro + alto) / 2, new Vector3(0.02f, alto - muro, 0.02f), rot);
            int k = Mathf.Max(1, Mathf.RoundToInt(L / 2.5f));
            for (int i = 0; i <= k; i++)
                CajaM(malla * 0.85f, q0 + t * (L * i / k) + Vector3.up * (muro + alto) / 2, new Vector3(0.07f, alto - muro + 0.1f, 0.07f), rot);
        }
    }

    // agave: hojas largas y rígidas en roseta, azul verdoso
    static void Agave(Vector3 c, int semilla)
    {
        var col = semilla % 3 == 0 ? new Color(0.36f, 0.52f, 0.5f) : new Color(0.44f, 0.6f, 0.57f);
        float esc = 0.8f + (semilla * 7 % 5) * 0.08f;
        for (int i = 0; i < 9; i++)
        {
            float yaw = i * 40 + semilla * 23, pitch = i % 2 == 0 ? 55 : 32;
            float L = (i % 2 == 0 ? 0.9f : 1.15f) * esc;
            var r = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-pitch, 0, 0);
            CajaM(col, c + r * new Vector3(0, 0, L / 2), new Vector3(0.14f, 0.03f, L), r);
        }
    }

    // palma alta (washingtonia): tronco delgado, falda de hojas secas y copa
    static void Palma(Transform padre, Vector3 b, float alto, int semilla)
    {
        Cilindro(padre, "Tronco", b + Vector3.up * alto / 2, 0.22f, alto, new Color(0.5f, 0.45f, 0.38f));
        Cilindro(padre, "Falda", b + Vector3.up * (alto - 0.9f), 0.5f, 1.8f, new Color(0.48f, 0.4f, 0.3f));
        var verde = semilla % 2 == 0 ? new Color(0.3f, 0.47f, 0.24f) : new Color(0.34f, 0.5f, 0.27f);
        var top = b + Vector3.up * alto;
        for (int i = 0; i < 22; i++)
        {
            float yaw = i * 360f / 11 + (i >= 11 ? 16 : 0) + semilla * 17, pitch = i >= 11 ? -35 : (i % 2 == 0 ? 25 : 0);
            var r = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-pitch, 0, 0);
            CajaM(verde, top + r * new Vector3(0, 0, 1.3f), new Vector3(0.9f, 0.04f, 2.6f), r);
        }
    }

    static void Cable(Vector3 a, Vector3 b, Color c)
    {
        // con una pequeña catenaria (dos tramos)
        var m = (a + b) / 2 + Vector3.down * 0.35f;
        foreach (var (p, q) in new[] { (a, m), (m, b) })
            CajaM(c, (p + q) / 2, new Vector3(0.07f, 0.07f, Vector3.Distance(p, q)), Quaternion.LookRotation(q - p));
    }
}
