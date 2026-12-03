// Esquina de García Roel con Nogales, entre Nogales y el Estadio Borregos (lado norte de García Roel),
// según las fotos de Street View y la satelital (sin mucho detalle):
//  - en la esquina, el edificio con mural (negro con garabatos blancos) en dos niveles, sobre las dos calles;
//  - sobre García Roel: muro de block blanco con poste de luz; detrás, el Centro de Reciclaje (nave de dos
//    aguas, tubos plateados, tanques, contenedores verdes y cipreses);
//  - sobre Nogales: muro de block gris azulado con torres de enfriamiento detrás, portón de lámina y reja
//    de barrotes grises;
//  - estacionamiento descubierto con reja de malla, caseta, cajones para discapacitados y conos (sin coches);
//  - el andador entre el estacionamiento y el estadio, con bolardos, grava, árboles y faroles.
// Se genera con el menú de E1 (6), después del estadio (usa su posición).
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    static void EsquinaNogales(Transform g, Poli gr)
    {
        var raiz = Grupo(g, "Esquina Nogales");
        var nog = Desde(Polilinea(TRANSVERSALES[1]), TR_CRUCE[1], 1);      // Nogales hacia el noreste
        float oN = -(AnchoLados(0, 2).izq + BANQUETA);                       // atrás de la banqueta norte de García Roel
        float oG = AnchoLados(1, 1).der + BANQUETA;                          // atrás de la banqueta oriente de Nogales
        var O = estO;
        var R = estR;
        Vector3 W(float x, float z) => O + R * new Vector3(x, 0, z);
        Vector3 Loc(Vector3 w) => Quaternion.Inverse(R) * (w - O);
        Vector3 NG(float s, float o) => Lateral(nog, s, o);
        // s sobre Nogales (línea o2) donde la distancia a García Roel llega a `meta`
        float NogEnGR(float o2, float meta)
        {
            for (float s = 0; s < nog.Largo; s += 0.1f)
                if (OffsetSobre(gr, NG(s, o2)) <= meta) return s;
            return nog.Largo;
        }
        float NogEnZ(float z)
        {
            for (float s = 0; s < nog.Largo; s += 0.25f)
                if (Loc(NG(s, oG)).z >= z) return s;
            return nog.Largo;
        }

        const float ZP = 55f, ZN = 140f, FONDO_MURAL = 24f;
        float sC = NogEnGR(oG, oN);
        var esquina = NG(sC, oG);
        float dNog = DistanciaSobre(gr, esquina);
        float dA = DistanciaSobre(gr, W(-12, -9));             // reja del estacionamiento junto al andador
        float L = dA - dNog;
        float dB1 = dNog + 0.34f * L;                           // fin del edificio con mural
        float dP0 = Mathf.Max(dNog + 0.52f * L, DistanciaSobre(gr, W(-80, -12)));
        float xW = Loc(Lateral(gr, dP0, oN)).x;
        float sB = NogEnGR(oG, oN - FONDO_MURAL);
        float sY = Mathf.Max(sB + 30, NogEnZ(ZP));
        float sN = NogEnZ(ZN);

        var concreto = new Color(0.62f, 0.62f, 0.6f);
        var mallaGris = new Color(0.58f, 0.6f, 0.61f);

        // ------------------------------------------------ banquetas en damero, árboles y postes
        var ban = Grupo(raiz, "Banquetas");
        foreach (var (a, b) in Tramos(gr, dNog, dA))
            Damero(ban, "Damero GR", new[] { Lateral(gr, a, oN + BANQUETA), Lateral(gr, b, oN + BANQUETA), Lateral(gr, b, oN), Lateral(gr, a, oN) }, gr, (a + b) / 2);
        foreach (var (a, b) in Tramos(nog, sC, sN))
            Damero(ban, "Damero Nogales", new[] { NG(a, oG - BANQUETA), NG(b, oG - BANQUETA), NG(b, oG), NG(a, oG) }, nog, (a + b) / 2);
        int m = 0;
        for (float d = dB1 + 4; d < dA - 3; d += 10, m++)
        {
            var q = Lateral(gr, d, oN + BANQUETA - 0.9f) + Vector3.up * ALTO_BANQUETA;
            if (d > dP0)
            {
                Caja(ban, "Cajete", q + Vector3.up * 0.03f, new Vector3(1.4f, 0.05f, 1.4f), 0, new Color(0.38f, 0.38f, 0.36f));
                Synty(ban, "Environments/SM_Env_Tree_03", q, m * 67 % 360, new Vector3(1.9f, 2f, 1.9f));
            }
            if (m % 2 == 0) PosteAlto(ban, gr, d + 5, oN + BANQUETA - 0.5f, false, 9f);
        }
        int k = 0;
        for (float s = sB + 3; s < sN - 3; s += 10, k++)
        {
            var q = NG(s, oG - BANQUETA + 0.9f) + Vector3.up * ALTO_BANQUETA;
            Synty(ban, "Environments/SM_Env_Tree_0" + (k % 2 == 0 ? 3 : 1), q, k * 53 % 360, new Vector3(1.9f, 2f, 1.9f));
        }
        // postes de madera con cables sobre Nogales
        var postes = new List<Vector3>();
        for (float s = sC + 6; s < sN + 10; s += 34)
        {
            var q = NG(s, oG - BANQUETA + 0.35f) + Vector3.up * ALTO_BANQUETA;
            postes.Add(q);
            Cilindro(ban, "Poste", q + Vector3.up * 5.5f, 0.15f, 11, new Color(0.38f, 0.3f, 0.22f));
            Caja(ban, "Cruceta", q + Vector3.up * 10.2f, new Vector3(2f, 0.12f, 0.12f), 0, new Color(0.38f, 0.3f, 0.22f));
        }
        for (int i = 0; i + 1 < postes.Count; i++)
            foreach (var (h, s) in new[] { (10.3f, 0.9f), (10.3f, -0.9f), (8.5f, 0.2f) })
            {
                var lado = Vector3.Cross(Vector3.up, (postes[i + 1] - postes[i]).normalized);
                Cable(postes[i] + Vector3.up * h + lado * s, postes[i + 1] + Vector3.up * h + lado * s, new Color(0.08f, 0.08f, 0.09f));
            }

        // ------------------------------------------------ edificio con mural en la esquina
        var mur = Grupo(raiz, "Edificio mural");
        var G1 = Lateral(gr, dB1, oN);
        var G2 = Lateral(gr, dB1, oN - FONDO_MURAL);
        var N2 = NG(sB, oG);
        var muro = new Color(0.17f, 0.18f, 0.2f);
        Prisma(mur, new[] { esquina, G1, G2, N2 }, 0, 3.3f, muro);
        float sC2 = NogEnGR(oG + 1.2f, oN - 1.2f);
        var e2 = NG(sC2, oG + 1.2f);
        var G1b = Lateral(gr, dB1 - 1.2f, oN - 1.2f);
        var G2b = Lateral(gr, dB1 - 1.2f, oN - FONDO_MURAL + 0.5f);
        var N2b = NG(NogEnGR(oG + 1.2f, oN - FONDO_MURAL + 0.5f), oG + 1.2f);
        Prisma(mur, new[] { e2, G1b, G2b, N2b }, 3.3f, 7.8f, muro);
        var remate = new Color(0.72f, 0.72f, 0.7f);
        foreach (var (a, b) in new[] { (esquina, G1), (N2, esquina) })
        {
            var t = (b - a).normalized;
            CajaM(remate, (a + b) / 2 + Vector3.up * 3.35f, new Vector3(0.5f, 0.12f, Vector3.Distance(a, b)), Quaternion.LookRotation(t));
        }
        Garabatos(esquina, G1, 0.2f, 3.2f, 1);
        Garabatos(N2, esquina, 0.2f, 3.2f, 2);
        Garabatos(e2, G1b, 3.5f, 7.6f, 3);
        Garabatos(N2b, e2, 3.5f, 7.6f, 4);
        // rejillas de ventilación en el nivel alto sobre García Roel
        {
            var t = (G1b - e2).normalized;
            var afuera = Vector3.Cross(t, Vector3.up);
            if (Vector3.Dot(afuera, Lateral(gr, dNog, 0) - e2) < 0) afuera = -afuera;
            float largo = Vector3.Distance(e2, G1b);
            for (float x = 6; x < largo - 3; x += 7)
                CajaM(new Color(0.62f, 0.62f, 0.6f), e2 + t * x + afuera * 0.06f + Vector3.up * 5.6f, new Vector3(0.1f, 1.1f, 1.8f), Quaternion.LookRotation(t));
        }

        // ------------------------------------------------ patio del Centro de Reciclaje
        var pat = Grupo(raiz, "Centro de Reciclaje");
        var patio = new List<Vector3> { G1 };
        foreach (var (_, b) in Tramos(gr, dB1, dP0)) patio.Add(Lateral(gr, b, oN));
        patio.Add(W(xW, ZP));
        patio.Add(NG(sY, oG));
        patio.Add(N2);
        patio.Add(G2);
        var patioA = patio.ToArray();
        Poligono(pat, "Patio", patioA, 0.02f, concreto);
        // muro blanco sobre García Roel
        MuroMallaM(gr, dB1, dP0, oN - 0.15f, 3f, 3f, new Color(0.84f, 0.84f, 0.82f), mallaGris);
        Caja(pat, "Registro", Lateral(gr, dB1 + 0.45f * (dP0 - dB1), oN + 0.05f) + Vector3.up * 1.4f, new Vector3(0.8f, 1f, 0.15f), 0, new Color(0.7f, 0.72f, 0.72f));
        // poste con transformadores en la banqueta
        {
            var q = Lateral(gr, dB1 + 0.3f * (dP0 - dB1), oN + BANQUETA - 0.5f) + Vector3.up * ALTO_BANQUETA;
            Cilindro(pat, "Poste CFE", q + Vector3.up * 6, 0.17f, 12, new Color(0.56f, 0.56f, 0.54f));
            Caja(pat, "Cruceta", q + Vector3.up * 11.2f, new Vector3(2.2f, 0.12f, 0.12f), 0, new Color(0.5f, 0.5f, 0.48f));
            foreach (float s in new[] { -0.5f, 0.5f })
                Cilindro(pat, "Transformador", q + Vector3.right * s + Vector3.up * 9.6f, 0.28f, 1.1f, new Color(0.6f, 0.62f, 0.62f));
        }
        // nave de dos aguas detrás del muro
        {
            float d0 = dB1 + 3, d1 = dP0 - 4, o0 = oN - 3.5f, o1 = oN - 16;
            Prisma(pat, new[] { Lateral(gr, d0, o0), Lateral(gr, d1, o0), Lateral(gr, d1, o1), Lateral(gr, d0, o1) }, 0, 5, new Color(0.64f, 0.64f, 0.62f));
            float om = (o0 + o1) / 2;
            var techo = new Color(0.55f, 0.56f, 0.55f);
            Vector3 T(float d, float o, float y) => Lateral(gr, d, o) + Vector3.up * y;
            Quad(techo, T(d0 - 0.4f, o0 + 0.5f, 4.9f), T(d1 + 0.4f, o0 + 0.5f, 4.9f), T(d1 + 0.4f, om, 8), T(d0 - 0.4f, om, 8), Vector3.up);
            Quad(techo, T(d0 - 0.4f, o1 - 0.5f, 4.9f), T(d1 + 0.4f, o1 - 0.5f, 4.9f), T(d1 + 0.4f, om, 8), T(d0 - 0.4f, om, 8), Vector3.up);
            var pared = new Color(0.64f, 0.64f, 0.62f);
            foreach (float d in new[] { d0, d1 })
            {
                var afuera = (Lateral(gr, d, om) - Lateral(gr, (d0 + d1) / 2, om)).normalized;
                Quad(pared, T(d, o0, 5), T(d, o1, 5), T(d, om, 8), T(d, om, 8), afuera);
            }
            CajaM(VIDRIO_OSCURO, T(d0, om, 5.8f) - (Lateral(gr, d1, om) - Lateral(gr, d0, om)).normalized * 0.05f, new Vector3(4.5f, 1.2f, 0.1f), Quaternion.LookRotation((Lateral(gr, d1, om) - Lateral(gr, d0, om)).normalized));
        }
        // tubos plateados sobre marcos, del edificio con mural hacia la nave
        foreach (float o in new[] { oN - 6.5f, oN - 8.5f })
            Tubo(pat, Lateral(gr, dB1 - 1, o) + Vector3.up * 6.3f, Lateral(gr, dB1 + 14, o) + Vector3.up * 6.3f, 0.75f, new Color(0.78f, 0.77f, 0.74f));
        for (float d = dB1 + 1; d < dB1 + 15; d += 4.5f)
        {
            var a = Lateral(gr, d, oN - 5.3f);
            var b = Lateral(gr, d, oN - 9.7f);
            foreach (var q in new[] { a, b }) CajaM(new Color(0.55f, 0.57f, 0.58f), q + Vector3.up * 2.8f, new Vector3(0.2f, 5.6f, 0.2f), Quaternion.identity);
            var t = (b - a).normalized;
            CajaM(new Color(0.55f, 0.57f, 0.58f), (a + b) / 2 + Vector3.up * 5.5f, new Vector3(0.2f, 0.2f, Vector3.Distance(a, b)), Quaternion.LookRotation(t));
        }
        // tanques redondos (negros y uno blanco), contenedores verdes y cipreses
        int n = 0;
        foreach (var (f, o, r, blanco) in new[] { (0.15f, -30f, 4.5f, false), (0.4f, -27f, 4.5f, false), (0.2f, -42f, 4.2f, false), (0.45f, -40f, 4.2f, false), (0.7f, -32f, 5f, true) })
        {
            var c = Lateral(gr, Mathf.Lerp(dB1, dP0, f), oN + o);
            if (!DentroPoligono(patioA, c)) continue;
            Cilindro(pat, "Tanque", c + Vector3.up * (blanco ? 2.5f : 1.6f), r, blanco ? 5 : 3.2f, blanco ? new Color(0.9f, 0.9f, 0.88f) : new Color(0.12f, 0.12f, 0.13f));
            n++;
        }
        for (int i = 0; i < 3; i++)
            CajaM(new Color(0.25f, 0.5f, 0.3f), Lateral(gr, dP0 - 8 + i * 2.6f, oN - 19) + Vector3.up * 0.8f, new Vector3(2.4f, 1.6f, 1.8f), Quaternion.LookRotation((Lateral(gr, dP0, oN) - Lateral(gr, dP0 - 5, oN)).normalized));
        foreach (var (f, o) in new[] { (0.85f, -22f), (0.92f, -26f), (0.95f, -32f), (0.6f, -48f) })
        {
            var c = Lateral(gr, Mathf.Lerp(dB1, dP0, f), oN + o);
            if (!DentroPoligono(patioA, c)) continue;
            Cilindro(pat, "Ciprés", c + Vector3.up * 5, 0.9f, 10, new Color(0.17f, 0.32f, 0.18f));
            Cilindro(pat, "Ciprés punta", c + Vector3.up * 10.8f, 0.5f, 1.6f, new Color(0.17f, 0.32f, 0.18f));
        }

        // ------------------------------------------------ Nogales: muro gris azulado, torres de enfriamiento, portón y reja de barrotes
        float sMuro = sB + 0.45f * (sY - sB), sPorton = sMuro + 6;
        var azulGris = new Color(0.25f, 0.29f, 0.34f);
        MuroMallaM(nog, sB, sMuro, oG + 0.15f, 3f, 3f, azulGris, mallaGris);
        foreach (var (a, b) in Tramos(nog, sMuro, sPorton))
        {
            var (q0, t, _, _) = TramoValla(nog, a, b, oG + 0.15f);
            float Lp = b - a;
            CajaM(new Color(0.66f, 0.68f, 0.69f), q0 + t * Lp / 2 + Vector3.up * 1.4f, new Vector3(0.08f, 2.8f, Lp), Quaternion.LookRotation(t));
            for (float x = 0.15f; x < Lp; x += 0.3f)
                CajaM(new Color(0.58f, 0.6f, 0.61f), q0 + t * x + Vector3.up * 1.4f, new Vector3(0.12f, 2.8f, 0.05f), Quaternion.LookRotation(t));
        }
        Barrotes(nog, sPorton + 0.5f, sY, oG + 0.15f, 2.2f, new Color(0.7f, 0.71f, 0.72f));
        foreach (float f in new[] { 0.25f, 0.65f })
        {
            float s = Mathf.Lerp(sB, sMuro, f);
            var c = NG(s, oG + 6.5f);
            var tN = (NG(s + 1, 0) - NG(s - 1, 0)).normalized;
            var q = Quaternion.LookRotation(tN);
            CajaM(new Color(0.88f, 0.88f, 0.85f), c + Vector3.up * 2.8f, new Vector3(6, 5.6f, 7), q);
            CajaM(new Color(0.75f, 0.75f, 0.72f), c + Vector3.up * 0.4f, new Vector3(6.2f, 0.8f, 7.2f), q);
            foreach (var (x, z) in new[] { (-3f, -3.5f), (3f, -3.5f), (3f, 3.5f), (-3f, 3.5f) })
                CajaM(new Color(0.6f, 0.62f, 0.63f), c + q * new Vector3(x, 6.2f, z), new Vector3(0.06f, 1.1f, 0.06f), q);
            CajaM(new Color(0.6f, 0.62f, 0.63f), c + q * new Vector3(0, 6.7f, -3.5f), new Vector3(6, 0.06f, 0.06f), q);
            CajaM(new Color(0.6f, 0.62f, 0.63f), c + q * new Vector3(0, 6.7f, 3.5f), new Vector3(6, 0.06f, 0.06f), q);
        }
        // patio con transformadores detrás de la reja de barrotes
        for (int i = 0; i < 3; i++)
        {
            float s = Mathf.Lerp(sPorton + 4, sY - 4, (i + 0.5f) / 3);
            Caja(pat, "Gabinete", NG(s, oG + 5) + Vector3.up * 0.9f, new Vector3(1.6f, 1.8f, 1.2f), 0, new Color(0.55f, 0.6f, 0.56f));
        }

        // ------------------------------------------------ estacionamiento (sin coches)
        var est = Grupo(raiz, "Estacionamiento reciclaje");
        var bordeE = new List<Vector3> { Lateral(gr, dP0, oN - 0.4f) };
        foreach (var (_, b) in Tramos(gr, dP0, dA)) bordeE.Add(Lateral(gr, b, oN - 0.4f));
        bordeE.Add(W(-12, ZP));
        bordeE.Add(W(xW, ZP));
        var estA = bordeE.ToArray();
        Poligono(est, "Asfalto", estA, 0.03f, new Color(0.38f, 0.38f, 0.4f));
        // reja de malla sobre García Roel (con la entrada y la caseta al poniente), junto al andador y al norte
        MuroMallaM(gr, dP0 + 7, dA, oN - 0.4f, 0f, 2.1f, new Color(0.6f, 0.6f, 0.62f), mallaGris);
        var orilla = PoliDe(Lateral(gr, dA, oN - 0.4f), W(-12, ZP), W(xW, ZP), Lateral(gr, dP0, oN - 0.4f));
        MuroMallaM(orilla, 0, orilla.Largo, 0, 0f, 2.1f, new Color(0.6f, 0.6f, 0.62f), mallaGris);
        {
            var c = Lateral(gr, dP0 + 9, oN - 4);
            var tG = (Lateral(gr, dP0 + 10, oN) - Lateral(gr, dP0 + 8, oN)).normalized;
            var q = Quaternion.LookRotation(tG);
            CajaM(new Color(0.9f, 0.9f, 0.88f), c + Vector3.up * 1.3f, new Vector3(2.4f, 2.6f, 2.6f), q);
            CajaM(VIDRIO, c + Vector3.up * 1.6f + Vector3.Cross(tG, Vector3.up) * -1.22f, new Vector3(0.05f, 0.9f, 1.6f), q);
            CajaM(new Color(0.8f, 0.8f, 0.78f), c + Vector3.up * 2.7f, new Vector3(3f, 0.15f, 3.2f), q);
        }
        // cajones (columnas a lo largo del estadio), dos cajones azules y conos
        var amarilla = new Color(0.93f, 0.68f, 0.25f);
        var rotL = R;
        for (float x0 = -18; x0 - 10.5f > xW + 4; x0 -= 16.5f)
            for (float z = -40; z < ZP - 6; z += 2.6f)
            {
                var a = W(x0, z);
                var b = W(x0 - 10.5f, z);
                if (!DentroPoligono(estA, a) || !DentroPoligono(estA, b) || !DentroPoligono(estA, W(x0, z - 6)) || !DentroPoligono(estA, W(x0 - 10.5f, z - 6))) continue;
                CajaM(amarilla, (a + b) / 2 + Vector3.up * 0.045f, new Vector3(10.5f, 0.01f, 0.12f), rotL);
            }
        var tGR = (Lateral(gr, dP0 + 21, oN) - Lateral(gr, dP0 + 19, oN)).normalized;
        foreach (float f in new[] { 18f, 22.5f })
        {
            var c = Lateral(gr, dP0 + f, oN - 4);
            CajaM(new Color(0.25f, 0.5f, 0.85f), c + Vector3.up * 0.045f, new Vector3(6f, 0.01f, 4f), Quaternion.LookRotation(tGR));
        }
        foreach (var (f, o) in new[] { (12f, -7f), (14f, -9f), (26f, -11f), (31f, -8f), (40f, -13f), (11f, -12f) })
        {
            var c = Lateral(gr, dP0 + f, oN + o);
            CajaM(new Color(0.95f, 0.4f, 0.1f), c + Vector3.up * 0.38f, new Vector3(0.35f, 0.7f, 0.35f), Quaternion.identity);
        }

        // ------------------------------------------------ andador junto al estadio
        var and = Grupo(raiz, "Andador estadio");
        float d0E = DistanciaSobre(gr, W(0, -9));
        Poligono(and, "Concreto", new[] { Lateral(gr, dA, oN), Lateral(gr, d0E, oN), W(0, ZN), W(-12, ZN) }, ALTO_BANQUETA + 0.01f, new Color(0.74f, 0.74f, 0.72f));
        float zG = Loc(Lateral(gr, dA, oN)).z;
        var grava = new Color(0.55f, 0.53f, 0.5f);
        CajaM(grava, W(-10.5f, (zG + ZN) / 2) + Vector3.up * (ALTO_BANQUETA + 0.03f), new Vector3(3f, 0.04f, ZN - zG - 3), R);
        CajaM(grava, W(-1.5f, (zG + 4 + ZN) / 2) + Vector3.up * (ALTO_BANQUETA + 0.03f), new Vector3(3f, 0.04f, ZN - zG - 7), R);
        int j = 0;
        for (float z = zG + 6; z < ZN - 3; z += 9, j++)
        {
            Synty(and, "Environments/SM_Env_Tree_03", W(-10.5f, z) + Vector3.up * ALTO_BANQUETA, j * 47 % 360, new Vector3(1.7f, 1.9f, 1.7f));
            Synty(and, "Environments/SM_Env_Tree_01", W(-1.6f, z + 4.5f) + Vector3.up * ALTO_BANQUETA, j * 71 % 360, new Vector3(1.3f, 1.7f, 1.3f));
            if (j % 2 == 0)
            {
                var q = W(-9.3f, z + 4.5f) + Vector3.up * ALTO_BANQUETA;
                Cilindro(and, "Farol", q + Vector3.up * 2, 0.07f, 4, new Color(0.12f, 0.12f, 0.13f));
                Caja(and, "Farol luz", q + Vector3.up * 4.1f, new Vector3(0.35f, 0.5f, 0.35f), 0, new Color(0.15f, 0.15f, 0.16f));
            }
        }
        // bolardos en la boca del andador y tótem del estadio
        for (float x = -9.5f; x < -2; x += 2.2f)
            CajaM(new Color(0.24f, 0.25f, 0.28f), W(x, zG + 2.5f) + Vector3.up * (ALTO_BANQUETA + 0.45f), new Vector3(0.22f, 0.9f, 0.22f), R);
        CajaM(new Color(0.33f, 0.34f, 0.37f), W(-1.2f, zG + 4) + Vector3.up * (ALTO_BANQUETA + 1.3f), new Vector3(0.9f, 2.6f, 0.3f), R);

        // ------------------------------------------------ al norte, hasta Álamos: pasto con árboles
        var norte = Grupo(raiz, "Norte (hasta Álamos)");
        var verde = new[] { W(xW, ZP), W(-12, ZP), W(-12, ZN), NG(sN, oG), NG(sY, oG) };
        Poligono(norte, "Pasto", verde, 0.02f, PASTO);
        int nt = 0;
        for (float x = -14; x > -160; x -= 11)
            for (float z = ZP + 6; z < ZN; z += 11, nt++)
            {
                var q = W(x + (nt * 7) % 4, z + (nt * 3) % 5);
                if (!DentroPoligono(verde, q)) continue;
                Synty(norte, "Environments/SM_Env_Tree_0" + (nt % 3 == 0 ? 1 : 3), q, nt * 59 % 360, new Vector3(2.4f, 2.2f, 2.4f));
            }
    }

    // prisma vertical sobre un polígono (paredes con Quad hacia afuera; tapa con un polígono)
    static void Prisma(Transform padre, Vector3[] pol, float y0, float y1, Color c)
    {
        var centro = Vector3.zero;
        foreach (var p in pol) centro += p;
        centro /= pol.Length;
        for (int i = 0; i < pol.Length; i++)
        {
            var a = pol[i];
            var b = pol[(i + 1) % pol.Length];
            var afuera = Vector3.Cross(Vector3.up, (b - a).normalized);
            if (Vector3.Dot(afuera, (a + b) / 2 - centro) < 0) afuera = -afuera;
            Quad(c, a + Vector3.up * y0, b + Vector3.up * y0, b + Vector3.up * y1, a + Vector3.up * y1, afuera);
        }
        Poligono(padre, "Techo", pol, y1, c * 0.9f);
    }

    // garabatos blancos sobre una fachada (de a a b, entre y0 y y1), para el mural
    static void Garabatos(Vector3 a, Vector3 b, float y0, float y1, int semilla)
    {
        var t = (b - a).normalized;
        float L = Vector3.Distance(a, b);
        var afuera = Vector3.Cross(t, Vector3.up);
        var rnd = new System.Random(semilla * 7919);
        var blanco = new Color(0.86f, 0.86f, 0.86f);
        int n = Mathf.RoundToInt(L * (y1 - y0) * 1.6f);
        foreach (float lado in new[] { 1f, -1f })
            for (int i = 0; i < n; i++)
            {
                float x = (float)rnd.NextDouble() * L, y = y0 + (float)rnd.NextDouble() * (y1 - y0);
                float ang = (float)rnd.NextDouble() * 180, largo = 0.25f + (float)rnd.NextDouble() * 0.9f;
                var q = Quaternion.LookRotation(t) * Quaternion.Euler(ang, 0, 0);
                CajaM(blanco, a + t * x + Vector3.up * y + afuera * lado * 0.03f, new Vector3(0.025f, 0.04f, largo), Quaternion.LookRotation(afuera * lado) * Quaternion.Euler(0, 0, ang) * Quaternion.Euler(0, 90, 0));
            }
    }

    // reja de barrotes verticales (tipo lanza) con travesaños
    static void Barrotes(Poli eje, float d0, float d1, float o, float alto, Color c)
    {
        foreach (var (a, b) in Tramos(eje, d0, d1))
        {
            var (q0, t, _, _) = TramoValla(eje, a, b, o);
            float L = b - a;
            var rot = Quaternion.LookRotation(t);
            foreach (float y in new[] { 0.3f, alto - 0.25f })
                CajaM(c, q0 + t * L / 2 + Vector3.up * y, new Vector3(0.05f, 0.07f, L), rot);
            for (float x = 0.06f; x < L; x += 0.14f)
                CajaM(c, q0 + t * x + Vector3.up * alto / 2, new Vector3(0.06f, alto, 0.03f), rot);
            for (float x = 0; x < L; x += 2.5f)
                CajaM(c * 0.9f, q0 + t * x + Vector3.up * (alto + 0.1f) / 2, new Vector3(0.1f, alto + 0.1f, 0.1f), rot);
        }
    }

    // tubo horizontal (cilindro entre dos puntos)
    static void Tubo(Transform padre, Vector3 a, Vector3 b, float r, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = "Tubo";
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation((a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a));
        go.transform.localScale = new Vector3(r * 2, Vector3.Distance(a, b) / 2, r * 2);
        go.GetComponent<Renderer>().sharedMaterial = MatColor(c);
        go.isStatic = true;
    }
}
