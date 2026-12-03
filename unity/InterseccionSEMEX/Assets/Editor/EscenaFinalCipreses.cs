// Entre la esquina de A y Ahuehuetes, al norte de García Roel (satelital + Street View):
//  - Cipreses, calle local paralela a Ahuehuetes, que llega a la guarnición de García Roel.
//  - Frente a García Roel al poniente de Cipreses (después del local naranja de FixMasters de la
//    esquina de A): local con mural, local negro y la barda blanca de "Acción Poética" hasta la
//    esquina, con su poste de la CFE.
//  - Frente a García Roel entre Cipreses y Ahuehuetes: la Casa Solar del Tec, cercada con malla:
//    huerto con bancas, antena de celosía, casetas blancas con equipos, celdas solares, tráiler,
//    invernadero de arcos, contenedor, y un estacionamiento en la esquina de Ahuehuetes.
//  - Detrás, casas genéricas con frente a Cipreses y Ahuehuetes.
// Se genera con el menú 6.
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    // punto donde la recta p + d·s cruza la recta que pasa por a y b
    static Vector3 Cruce(Vector3 p, Vector3 d, Vector3 a, Vector3 b)
    {
        var e = b - a;
        float den = d.x * e.z - d.z * e.x;
        float s = ((a.x - p.x) * e.z - (a.z - p.z) * e.x) / den;
        return p + d * s;
    }

    // barra recta de a a b (tubos, celosías, arcos)
    static void Barra(Color c, Vector3 a, Vector3 b, float grueso)
    {
        if ((b - a).sqrMagnitude < 1e-6f) return;
        CajaM(c, (a + b) / 2, new Vector3(grueso, grueso, Vector3.Distance(a, b)), Quaternion.LookRotation(b - a));
    }

    static void ColoniaCipreses(Transform g)
    {
        var raiz = Grupo(g, "Colonia Cipreses");
        var gr = Polilinea(GARCIA_ROEL);
        var ahu = Desde(Polilinea(TRANSVERSALES[1]), TR_CRUCE[1], -1);   // Ahuehuetes hacia el noroeste (- = poniente)
        float oA = AnchoLados(1, 0).izq + BANQUETA;
        float oG = AnchoLados(1, 3).der + BANQUETA;                         // línea de lotes norte de García Roel
        float oGuar = oG - BANQUETA;                                        // guarnición norte de García Roel
        const float O_CIP = -55f;
        // Cipreses (y la manzana) llegan hasta donde acaba Junco de la Vega por el noroeste
        var juncoN = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], -1);
        float LARGO = 175f;
        while (LARGO < 400 && Proyeccion(juncoN, Lateral(ahu, LARGO, O_CIP)).d < 176) LARGO += 1;
        const float MEDIO = 6.2f, ASF = 3.8f;
        var rnd = new System.Random(77);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        var blanco = new Color(0.9f, 0.9f, 0.88f);
        var malla = new Color(0.62f, 0.64f, 0.65f);
        var concreto = new Color(0.7f, 0.69f, 0.66f);
        var naranja = new Color(0.95f, 0.6f, 0.15f);

        // ------------------------------------------------ marco de García Roel (d a lo largo, y hacia el norte desde la línea de lotes)
        Vector3 GT(float d) => (gr.En(d + 3) - gr.En(d - 3)).normalized;
        Vector3 GF(float d, float y) => Lateral(gr, d, -(oG + y));
        void BoxG(Color c, float d0, float d1, float y0, float y1, float h0, float h1)
        {
            float dm = (d0 + d1) / 2;
            CajaM(c, GF(dm, (y0 + y1) / 2) + Vector3.up * (h0 + h1) / 2, new Vector3(Mathf.Abs(y1 - y0), h1 - h0, Mathf.Abs(d1 - d0)), Quaternion.LookRotation(GT(dm)));
        }

        // ------------------------------------------------ Cipreses
        var c0 = Lateral(ahu, -40, O_CIP);
        var c1 = Lateral(ahu, LARGO + 4, O_CIP);
        var t = (c1 - c0).normalized;                 // hacia el noroeste
        var n = new Vector3(t.z, 0, -t.x);            // hacia Ahuehuetes
        float dC = Proyeccion(gr, Cruce(c0, t, Lateral(gr, 0, -oG), Lateral(gr, 400, -oG))).d;
        Vector3 EnLinea(float oCip, float oGr) => Cruce(c0 + n * oCip, t, Lateral(gr, dC - 30, -oGr), Lateral(gr, dC + 30, -oGr));
        var cip = PoliDe(EnLinea(0, oGuar), c1);
        var calleG = Grupo(raiz, "Cipreses");
        // banqueta desde la línea de lotes de García Roel (la de García Roel sigue de largo) y asfalto desde su guarnición,
        // los dos cortados en paralelo a García Roel
        Poligono(calleG, "Banqueta", new[] { EnLinea(-MEDIO, oG), EnLinea(MEDIO, oG), c1 + n * MEDIO, c1 - n * MEDIO }, ALTO_BANQUETA, new Color(0.76f, 0.75f, 0.72f));
        Poligono(calleG, "Asfalto", new[] { EnLinea(-ASF, oGuar), EnLinea(ASF, oGuar), c1 + n * ASF, c1 - n * ASF }, ALTO_BANQUETA + 0.01f, new Color(0.33f, 0.33f, 0.35f));
        for (float s = 7; s < cip.Largo - 2; s += 6)
            CajaM(new Color(0.85f, 0.85f, 0.8f), cip.En(s + 1.25f) + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(0.12f, 0.01f, 2.5f), Quaternion.LookRotation(t));
        // línea de alto
        CajaM(Color.white, (EnLinea(-ASF, oGuar + 1.2f) + EnLinea(0, oGuar + 1.2f)) / 2 + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(0.4f, 0.01f, Vector3.Distance(EnLinea(-ASF, 0), EnLinea(0, 0))), Quaternion.LookRotation(GT(dC)));

        // esquinas de los lotes sobre García Roel
        var W0 = EnLinea(-MEDIO, oG);     // poniente de Cipreses
        var E0 = EnLinea(MEDIO, oG);      // oriente de Cipreses
        float dW0 = Proyeccion(gr, W0).d, dE0 = Proyeccion(gr, E0).d;
        var E1 = Cruce(Lateral(ahu, -20, -oA), t, Lateral(gr, dE0 - 10, -oG), Lateral(gr, dE0 + 120, -oG));   // poniente de Ahuehuetes
        float dE1 = Proyeccion(gr, E1).d;
        var nG0 = -new Vector3(GT(dC).z, 0, -GT(dC).x);                 // norte de García Roel
        float seno = Vector3.Dot(t, nG0);                                // fondo perpendicular por metro sobre Cipreses
        float corre = Vector3.Dot(t, GT(dC));                            // corrimiento sobre García Roel por metro sobre Cipreses (<0)

        // ------------------------------------------------ poniente de Cipreses: mural, local negro y barda de Acción Poética
        var pon = Grupo(raiz, "García Roel: mural y barda");
        float dV = Proyeccion(gr, P(354, 134.5f)).d;      // donde acaba el local naranja (FixMasters) de la esquina de A
        Debug.Log($"Cipreses: dV={dV:F1} dW0={dW0:F1} dE0={dE0:F1} dE1={dE1:F1} seno={seno:F2} corre={corre:F2} oFix={Proyeccion(gr, P(352, 134)).o:F1} oG={oG:F1}");
        float dM1 = dV + 10, dN1 = dM1 + 12, F_FONDO = 20;
        // local del mural: muro rosa con el mural de colores al frente, techo de lámina y pretil blanco
        var rosa = new Color(0.93f, 0.62f, 0.55f);
        BoxG(rosa, dV + 0.3f, dM1, 0.1f, 13, 0, 4.2f);
        BoxG(blanco, dV + 0.3f, dM1, 0.1f, 1.2f, 4.2f, 5.6f);
        BoxG(new Color(0.75f, 0.76f, 0.75f), dV + 0.3f, dM1, 1.2f, 13, 4.2f, 4.5f);
        var mural = new[] { new Color(0.35f, 0.75f, 0.75f), new Color(0.95f, 0.85f, 0.4f), new Color(0.35f, 0.5f, 0.85f), new Color(0.65f, 0.45f, 0.7f), new Color(0.3f, 0.6f, 0.55f), Color.white };
        for (int i = 0; i < 34; i++)
        {
            float d = R(dV + 1, dM1 - 1), w = R(0.4f, 1.6f), h = R(0.3f, 1.4f), y = R(0.4f, 3.6f);
            BoxG(mural[i % mural.Length], d - w / 2, d + w / 2, 0.04f, 0.1f, y, Mathf.Min(y + h, 4.1f));
        }
        // local negro con su puerta café y un segundo piso blanco remetido
        var negro = new Color(0.12f, 0.12f, 0.13f);
        BoxG(negro, dM1, dN1, 0.1f, 13, 0, 5f);
        BoxG(new Color(0.4f, 0.26f, 0.17f), dM1 + 6.5f, dM1 + 7.8f, 0.04f, 0.1f, 0, 2.5f);
        BoxG(new Color(0.08f, 0.08f, 0.09f), dM1 + 1, dM1 + 5.5f, 0.04f, 0.1f, 0, 3.2f);
        BoxG(blanco, dM1 + 2, dN1, 4, 13, 5f, 7.4f);
        BoxG(new Color(0.75f, 0.76f, 0.75f), dV + 2, dM1 - 1, 3, 9, 5.6f, 8.2f);        // tinaco/cuarto blanco atrás del mural
        // barda de lámina blanca (paneles con postes) hasta la esquina y doblando por Cipreses
        var barda = Grupo(pon, "Barda Acción Poética");
        var dirC = t;
        float largoC = F_FONDO / seno;                     // lo que sube la barda por Cipreses
        var esquina = GF(dW0, 0.15f) - GT(dW0) * 0.15f * corre / seno;
        void Lamina(Vector3 p, Vector3 q, float alto)
        {
            var u = (q - p).normalized;
            float L = Vector3.Distance(p, q);
            var rot = Quaternion.LookRotation(u);
            CajaM(blanco, (p + q) / 2 + Vector3.up * alto / 2, new Vector3(0.08f, alto, L), rot);
            for (float s = 0; s <= L + 0.01f; s += 2.6f)
                CajaM(new Color(0.83f, 0.83f, 0.8f), p + u * s + Vector3.up * (alto + 0.1f) / 2, new Vector3(0.22f, alto + 0.1f, 0.22f), rot);
        }
        int segs = Mathf.Max(1, Mathf.RoundToInt((dW0 - dN1) / 6));
        for (int i = 0; i < segs; i++)
            Lamina(GF(dN1 + (dW0 - dN1) * i / segs, 0.15f), i == segs - 1 ? esquina : GF(dN1 + (dW0 - dN1) * (i + 1) / segs, 0.15f), 2.7f);
        Lamina(esquina, esquina + dirC * largoC, 2.7f);
        float rotTxt = Mathf.Atan2(nG0.x, nG0.z) * Mathf.Rad2Deg;          // se lee desde García Roel
        float dT1 = dN1 + (dW0 - dN1) * 0.25f, dT2 = dN1 + (dW0 - dN1) * 0.68f;
        Texto(barda, "PUEDO DARTE\nRECUERDOS", GF(dT1, 0.52f) + Vector3.up * 1.45f, rotTxt, 0.62f, new Color(0.1f, 0.1f, 0.1f), false);
        Texto(barda, "SOMOS INSTANTES\nETERNOS", GF(dT2, 0.52f) + Vector3.up * 1.45f, rotTxt, 0.62f, new Color(0.1f, 0.1f, 0.1f), false);
        Texto(barda, "ACCIÓN\nPOÉTICA\nTEC", GF(dT2 + 6.5f, 0.52f) + Vector3.up * 0.9f, rotTxt, 0.22f, new Color(0.1f, 0.1f, 0.1f), false);
        // adentro: tierra, árboles y una casa blanca de dos pisos al fondo
        Poligono(pon, "Terreno", new[] { GF(dN1, 0.3f), esquina, esquina + dirC * largoC, GF(dN1, F_FONDO) }, 0.02f, new Color(0.55f, 0.5f, 0.4f));
        foreach (var (d, y) in new[] { (dN1 + 4, 6f), (dN1 + 13, 9f), (dN1 + 22, 5f), (dW0 - 18, 12f), (dN1 + 30, 15f) })
            if (d < dW0 - 4 - y * Mathf.Abs(corre / seno))
                Synty(pon, "Environments/SM_Env_Tree_0" + (rnd.Next(2) == 0 ? 1 : 3), GF(d, y), R(0, 360), new Vector3(1.7f, 1.9f, 1.7f));
        BoxG(blanco, dN1 + 2, dN1 + 11, 13, F_FONDO - 0.5f, 0, 6.2f);
        BoxG(new Color(0.65f, 0.35f, 0.28f), dN1 + 14, dN1 + 21, 14, F_FONDO - 0.5f, 0, 3.4f);
        // poste de concreto de la CFE con transformador en la esquina
        var pc = GF(dW0 - 3, -1.0f) + Vector3.up * ALTO_BANQUETA;
        Cilindro(pon, "Poste CFE", pc + Vector3.up * 5.8f, 0.17f, 11.6f, concreto);
        CajaM(concreto * 0.9f, pc + Vector3.up * 10.6f, new Vector3(2.6f, 0.14f, 0.14f), Quaternion.LookRotation(nG0));
        CajaM(concreto * 0.9f, pc + Vector3.up * 9.6f, new Vector3(2.0f, 0.14f, 0.14f), Quaternion.LookRotation(nG0));
        Cilindro(pon, "Transformador", pc + Vector3.up * 8.2f + nG0 * 0.45f, 0.35f, 1.1f, new Color(0.5f, 0.52f, 0.5f));
        Cable(pc + Vector3.up * 10.7f + GT(dW0) * 1.2f, GF(dN1 - 30, -1.0f) + Vector3.up * 10.5f, new Color(0.12f, 0.12f, 0.12f));

        // ------------------------------------------------ oriente de Cipreses: Casa Solar
        var sol = Grupo(raiz, "Casa Solar");
        float L = Vector3.Distance(E0, E1);
        var g0 = (E1 - E0).normalized;
        const float V = 40f;                                // fondo sobre Cipreses
        Vector3 EC(float u, float v) => E0 + g0 * u + t * v;
        var qE = Quaternion.LookRotation(g0);
        void BoxE(Color c, float u0, float u1, float v0, float v1, float h0, float h1)
        {
            var centro = EC((u0 + u1) / 2, (v0 + v1) / 2) + Vector3.up * (h0 + h1) / 2;
            CajaM(c, centro, new Vector3((v1 - v0) * seno, h1 - h0, u1 - u0), qE);
        }
        float k = L / 58f;                                  // escala del acomodo (medido con ~58 m de frente)
        float uP = 0.76f * L;                               // desde aquí, estacionamiento
        Poligono(sol, "Pasto", new[] { EC(0, 0), EC(uP, 0), EC(uP, V), EC(0, V) }, 0.02f, PASTO);
        Poligono(sol, "Estacionamiento", new[] { EC(uP, 0), EC(L, 0), EC(L, V), EC(uP, V) }, 0.03f, new Color(0.36f, 0.36f, 0.37f));
        for (float v = 6; v < V - 1; v += 2.7f)
            for (int lado = 0; lado < 2; lado++)
            {
                float u = uP + (L - uP) * (lado == 0 ? 0.25f : 0.75f);
                var a = EC(u - 2.4f, v);
                CajaM(Color.white, (a + EC(u + 2.4f, v)) / 2 + Vector3.up * 0.04f, new Vector3(0.1f, 0.01f, 4.8f), qE);
            }
        // malla alrededor (con la entrada del estacionamiento por García Roel)
        void Malla(Vector3 p, Vector3 q, float alto)
        {
            var eje = PoliDe(p, q);
            MuroMallaM(eje, 0, eje.Largo, 0, 0f, alto, malla, malla);
        }
        Malla(EC(0.3f, 0.4f), EC(uP + 2, 0.4f), 2.2f);
        Malla(EC(L - 1.5f, 0.4f), EC(L - 0.3f, 0.4f), 2.2f);
        Malla(EC(0.3f, 0.4f), EC(0.3f, V), 2.2f);
        Malla(EC(0.3f, V), EC(L - 0.3f, V), 2.2f);
        Malla(EC(L - 0.3f, 0.4f), EC(L - 0.3f, V), 2.2f);
        Malla(EC(uP, 3), EC(uP, V), 1.4f);                   // separa el estacionamiento

        // huerto: camas de cultivo, bancas, mesas, la rampa azul y un tinaco negro
        var madera = new Color(0.5f, 0.36f, 0.22f);
        Poligono(sol, "Grava huerto", new[] { EC(2, 3), EC(20 * k, 3), EC(20 * k, 17), EC(2, 17) }, 0.04f, new Color(0.68f, 0.64f, 0.56f));
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 2; j++)
            {
                float u = 4 + i * 3.8f * k, v = 6 + j * 6;
                BoxE(madera, u, u + 2.6f, v, v + 1.4f, 0, 0.45f);
                BoxE(new Color(0.35f, 0.5f, 0.22f), u + 0.1f, u + 2.5f, v + 0.1f, v + 1.3f, 0.45f, 0.6f);
            }
        foreach (float u in new[] { 5f, 12f })
            Synty(sol, "Props/SM_Prop_ParkBench_01", EC(u * k, 2.2f), Mathf.Atan2(-nG0.x, -nG0.z) * Mathf.Rad2Deg + 180, Vector3.one);
        BoxE(madera, 14 * k, 16.5f * k, 9.5f, 11.5f, 0.7f, 0.8f);            // mesa
        var azul = new Color(0.2f, 0.45f, 0.85f);
        var pr = EC(17 * k, 13) + Vector3.up * 1.2f;
        CajaM(azul, pr, new Vector3(2.6f, 0.08f, 4.2f), qE * Quaternion.Euler(28, 0, 0));
        Cilindro(sol, "Tinaco", EC(8 * k, 15.5f) + Vector3.up * 0.65f, 0.6f, 1.3f, new Color(0.1f, 0.1f, 0.1f));
        BoxE(new Color(0.2f, 0.45f, 0.3f), 2.5f, 4.5f, 14, 16.5f, 0, 2.2f);    // caseta de herramienta
        Cilindro(sol, "Baño", EC(19.5f * k, 4) + Vector3.up * 1.15f, 0.6f, 2.3f, new Color(0.2f, 0.5f, 0.85f));

        // antena de celosía con sus tensores
        var bA = EC(22 * k, 14);
        const float H_ANT = 28f;
        var gris = new Color(0.74f, 0.75f, 0.76f);
        Vector3 Pata(int i, float h)
        {
            float r = 0.75f * (1 - 0.6f * h / H_ANT);
            float a = i * 120 * Mathf.Deg2Rad;
            return bA + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r + Vector3.up * h;
        }
        for (float h = 0; h < H_ANT - 0.01f; h += 1.75f)
            for (int i = 0; i < 3; i++)
            {
                Barra(gris, Pata(i, h), Pata(i, h + 1.75f), 0.07f);
                Barra(gris, Pata(i, h + 1.75f), Pata((i + 1) % 3, h + 1.75f), 0.04f);
                Barra(gris, Pata(i, h), Pata((i + 1) % 3, h + 1.75f), 0.03f);
            }
        Barra(gris, bA + Vector3.up * H_ANT, bA + Vector3.up * (H_ANT + 3), 0.06f);
        CajaM(gris, bA + Vector3.up * (H_ANT - 1.5f), new Vector3(1.6f, 0.06f, 0.06f), qE);
        for (int i = 0; i < 3; i++)
        {
            float a = (i * 120 + 60) * Mathf.Deg2Rad;
            var ancla = bA + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 9;
            Barra(new Color(0.3f, 0.3f, 0.3f), ancla, bA + Vector3.up * 19, 0.025f);
        }

        // casetas blancas con equipos y la casa morada de dos pisos; celdas solares al fondo
        BoxE(blanco, 25 * k, 41 * k, 15, 22, 0, 3.4f);
        BoxE(new Color(0.8f, 0.8f, 0.78f), 25 * k, 41 * k, 15, 22, 3.4f, 3.6f);
        BoxE(new Color(0.58f, 0.53f, 0.63f), 30 * k, 36 * k, 22, 30, 0, 6.4f);
        BoxE(VIDRIO_OSCURO, 31 * k, 33 * k, 21.9f, 22, 3.8f, 5.4f);
        for (int i = 0; i < 6; i++)
        {
            float u = 26 * k + i * 2.4f * k;
            BoxE(new Color(0.6f, 0.62f, 0.62f), u, u + 1.4f, 12.5f, 14.8f, 0, 1.6f);     // equipos al frente
            BoxE(new Color(0.55f, 0.57f, 0.58f), u + 0.2f, u + 1.2f, 17, 19, 3.6f, 4.4f);  // en el techo
        }
        var panel = new Color(0.12f, 0.17f, 0.32f);
        for (int fila = 0; fila < 3; fila++)
            for (int i = 0; i < 4; i++)
            {
                var pp = EC((38 + i * 3.4f) * k, 27 + fila * 4f) + Vector3.up * 1.1f;
                CajaM(panel, pp, new Vector3(2.0f, 0.06f, 3.0f), qE * Quaternion.Euler(0, 0, 0) * Quaternion.AngleAxis(-25, Vector3.right));
                CajaM(gris * 0.7f, pp + Vector3.down * 0.6f, new Vector3(0.08f, 1.1f, 2.6f), qE);
            }
        Poligono(sol, "Losa", new[] { EC(20 * k, 31), EC(30 * k, 31), EC(30 * k, 38), EC(20 * k, 38) }, 0.05f, new Color(0.82f, 0.82f, 0.8f));
        // marco inclinado de celdas sobre el pasto, junto a la malla
        var pm = EC(42 * k, 3.2f) + Vector3.up * 1.0f;
        CajaM(panel, pm, new Vector3(1.8f, 0.06f, 3.6f), qE * Quaternion.AngleAxis(-30, Vector3.right));

        // tráiler blanco, invernadero de arcos, baño portátil verde y contenedor rojo
        BoxE(blanco, 28 * k, 41 * k, 5, 9, 0.7f, 3.5f);
        BoxE(new Color(0.75f, 0.75f, 0.73f), 28 * k, 41 * k, 5, 9, 0.55f, 0.7f);
        BoxE(VIDRIO_OSCURO, 30 * k, 39 * k, 4.95f, 5.0f, 2.3f, 2.9f);
        foreach (float u in new[] { 31f, 33f })
            BoxE(new Color(0.1f, 0.1f, 0.1f), u * k, u * k + 0.9f, 4.8f, 9.2f, 0, 0.8f);
        var arco = new Color(0.8f, 0.82f, 0.83f);
        for (float u = 42.5f * k; u <= 47.5f * k; u += 1.0f)
        {
            var cA = EC(u, 7.5f);
            Vector3 prev = cA - t * 2.2f;
            for (int i = 1; i <= 8; i++)
            {
                float a = Mathf.PI * i / 8;
                var q = cA - t * 2.2f * Mathf.Cos(a) + Vector3.up * 2.2f * Mathf.Sin(a);
                Barra(arco, prev, q, 0.06f);
                prev = q;
            }
        }
        Barra(arco, EC(42.5f * k, 7.5f) + Vector3.up * 2.2f, EC(47.5f * k, 7.5f) + Vector3.up * 2.2f, 0.06f);
        BoxE(new Color(0.15f, 0.45f, 0.3f), 40 * k, 41.3f * k, 11, 12.5f, 0, 2.3f);
        BoxE(new Color(0.7f, 0.15f, 0.12f), 41 * k, 43.5f * k, 12, 19, 0, 2.6f);
        BoxE(new Color(0.85f, 0.85f, 0.82f), 39 * k, 40 * k, 13, 15, 0, 1.8f);

        // árboles del frente (dentro de la malla, como en la foto) y alrededor
        foreach (float u in new[] { 3f, 11f, 19f, 27f, 35f, 42f })
            Synty(sol, "Environments/SM_Env_Tree_0" + (rnd.Next(2) == 0 ? 1 : 3), EC(u * k, 1.8f), R(0, 360), new Vector3(1.7f, 1.9f, 1.7f));
        foreach (var (u, v) in new[] { (4f, 22f), (12f, 26f), (6f, 34f), (46f, 33f) })
            Synty(sol, "Environments/SM_Env_Tree_0" + (rnd.Next(2) == 0 ? 1 : 3), EC(u * k, v), R(0, 360), new Vector3(1.8f, 2f, 1.8f));

        // ------------------------------------------------ banqueta norte de García Roel: lámparas, bolardos y guarnición naranja en las esquinas
        var banq = Grupo(raiz, "Banqueta García Roel");
        for (float d = dV + 8; d < dE1 - 4; d += 24)
            if (Mathf.Abs(d - dC) > 9) PosteAlto(banq, gr, d, -(oGuar + 0.8f), false, 9f);
        foreach (float d in new[] { dW0 - 1.5f, dW0 - 3.6f, dE0 + 1.5f, dE0 + 3.6f, dE1 - 1.5f, dE1 - 3.6f, dE1 - 5.7f })
            Cilindro(banq, "Bolardo", Lateral(gr, d, -(oGuar + 0.45f)) + Vector3.up * (ALTO_BANQUETA + 0.45f), 0.11f, 0.9f, new Color(0.2f, 0.21f, 0.22f));
        foreach (var (d0, d1) in new[] { (dW0 - 7, dW0 + 0.5f), (dE0 - 0.5f, dE0 + 7) })
        {
            float dm = (d0 + d1) / 2;
            CajaM(naranja, Lateral(gr, dm, -(oGuar + 0.12f)) + Vector3.up * (ALTO_BANQUETA + 0.005f), new Vector3(0.25f, 0.01f, d1 - d0), Quaternion.LookRotation(GT(dm)));
        }
        // señal de 30 frente a la barda
        var sv = GF(dT2 - 5, -1.2f) + Vector3.up * ALTO_BANQUETA;
        Cilindro(banq, "Señal 30 poste", sv + Vector3.up * 1.3f, 0.04f, 2.6f, new Color(0.4f, 0.4f, 0.42f));
        CajaM(Color.white, sv + Vector3.up * 2.4f, new Vector3(0.55f, 0.7f, 0.03f), Quaternion.LookRotation(nG0));
        Texto(banq, "30", sv + Vector3.up * 2.35f, rotTxt, 0.3f, Color.black, false);

        // ------------------------------------------------ casas detrás (la manzana llega hasta Junco de la Vega, con Lirios en medio)
        float fondoPon = F_FONDO + 1;
        var ocupados = new List<Vector3[]>
        {
            // frente del poniente (mural, local negro, barda)
            new[] { GF(dV, 0), W0, W0 + t * (fondoPon / seno), GF(dV, fondoPon) },
            // Casa Solar
            new[] { E0, E1, E1 + t * V, E0 + t * V },
        };
        var callesJ = JuncoNorte(raiz, ocupados, c0, c1, n, MEDIO, ASF, dV, GF);
        var jEje = callesJ[0].eje;
        Vector3 HastaJunco(float s) => Cruce(Lateral(ahu, s, -oA), -n, jEje.En(0), jEje.En(100));
        var region = new[] { Lateral(ahu, -60, -oA), Lateral(ahu, LARGO, -oA), HastaJunco(LARGO), HastaJunco(-60) };
        var calles = new List<CalleLote>
        {
            new() { eje = gr, pos = 999, neg = oG },          // solo bloquea
            new() { eje = ahu, pos = 999, neg = oA },         // solo el lado poniente
            new() { eje = cip, pos = MEDIO, neg = MEDIO },
        };
        calles.AddRange(callesJ);
        // privada peatonal a la mitad de la manzana, paralela a Junco (detrás de los edificios de Junco):
        // casas con frente a ella por los dos lados, para que no quede baldío el centro de la manzana
        float Dc = Proyeccion(jEje, c0).o;
        float oPriv = (callesJ[0].pos + 36 + Dc - MEDIO - 16) / 2;
        var priv = PoliDe(Lateral(jEje, D_LIRIOS + MEDIO + 0.5f, oPriv), Lateral(jEje, 176, oPriv));
        var tp = (priv.p[1] - priv.p[0]).normalized; var np = new Vector3(tp.z, 0, -tp.x);
        Poligono(raiz, "Privada", new[] { priv.p[0] - np * 2, priv.p[1] - np * 2, priv.p[1] + np * 2, priv.p[0] + np * 2 }, 0.04f, new Color(0.7f, 0.69f, 0.66f));
        calles.Add(new CalleLote { eje = priv, pos = 2, neg = 2 });
        int casas = LlenarCasas(calles, new[] { region }, ocupados, new System.Random(1995));

        // árboles en las banquetas de Cipreses
        var arb = Grupo(raiz, "Árboles");
        int ka = 0;
        for (float s = 14; s < cip.Largo - 6; s += 21, ka++)
        {
            int lado = ka % 2 == 0 ? 1 : -1;
            var q = cip.En(s + (ka * 7) % 9) + n * lado * (MEDIO - 1.1f);
            if (Vector3.Distance(q, callesJ[1].eje.p[1]) < 10) continue;      // no en la boca de Lirios
            Synty(arb, "Environments/SM_Env_Tree_0" + (ka % 3 == 0 ? 1 : 3), q + Vector3.up * ALTO_BANQUETA, ka * 41 % 360, new Vector3(1.6f, 1.8f, 1.6f));
        }
        Debug.Log($"Colonia Cipreses: {casas} casas, frente Casa Solar {L:F0} m");
    }
}
