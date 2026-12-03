// Lado sur de García Roel desde E1 hasta la intersección C (Luis Elizondo), según las fotos de Street View.
// Sólo lo que se ve desde la calle (el parque no se detalla):
//  1. reja de obra con malla verde (de E1 a la plaza);
//  2. plaza de entrada al Parque Central frente al cruce peatonal: concreto con parches oscuros, árboles en
//     cajete redondo, postes altos, letrero con el mapa, pabellones de concreto (uno con vitrina) con mesas y
//     sillas amarillas, bolardos, portabicis y letrero de cruce; detrás, la orilla del parque (pasto y árboles);
//  3. recinto de malla oscura en la esquina de la plaza, con un árbol grande y una banca;
//  4. estacionamiento descubierto (asfalto con rayas amarillas en diagonal, sin coches) con reja de malla gris
//     hasta Luis Elizondo.
// En todo el tramo: banqueta ancha en damero, árboles en cajete junto a la guarnición, bancas y postes de luz.
// Se genera con el menú de E1 (6).
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    // tramos sobre García Roel (m desde A), según las regiones que marcó el usuario en la escena
    const float BALDIO_FIN = 366f, PLAZA_0 = 368f, PLAZA_1 = 412f, ANDADOR_0 = 445f, ANDADOR_1 = 456f, RECINTO_1 = 464f;

    static void GarciaRoelE1aC(Transform g, Poli gr, float orilla)
    {
        var raiz = Grupo(g, "García Roel sur (E1 a C)");
        float dIni = DistanciaSobre(gr, P(890, 125)) + 2;
        float dC = gr.s[GR_CRUCES[2] - GR_CRUCES[0]];
        float dFin = dC - 20;                                   // donde se corta la banqueta antes de C
        float oF = orilla + 2.2f;                               // banqueta más ancha: la reja va 2.2 m más adentro
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], 1);
        Vector3 J(float d, float o) => Lateral(junco, d, o);
        var le = Desde(Polilinea(TRANSVERSALES[2]), TR_CRUCE[2], 1);     // Luis Elizondo hacia el suroeste
        float oLE = AnchoLados(2, 1).der + BANQUETA + 0.3f;               // a su derecha: el lado del estacionamiento
        var concreto = new Color(0.6f, 0.6f, 0.58f);

        // regiones (del mapa / foto satelital): baldío junto a E1, Wellness Center pegado a Junco,
        // parque entre los dos y el andador, estacionamiento entre el andador y Luis Elizondo
        var fondoBaldio = Lateral(gr, BALDIO_FIN, oF + 48);
        var andadorLejos0 = P(1140, 485);
        var andadorLejos1 = P(1163, 493);
        var baldio = new[] { Lateral(gr, dIni, oF + 0.3f), Lateral(gr, BALDIO_FIN, oF + 0.3f), fondoBaldio, P(842, 256), P(872, 213) };
        var parqueA = new[] { Lateral(gr, BALDIO_FIN, oF + 0.3f), Lateral(gr, ANDADOR_0, oF + 0.3f), andadorLejos0, J(296, -150), fondoBaldio };
        var parqueB = new[] { andadorLejos0, J(300, -15), J(296, -150) };
        // hacia el sur (lo que marcó el usuario): el parque baja hasta el semicírculo; la plaza del semicírculo
        // (piso con dibujos rojos) junto al parque; el estacionamiento baja entre el semicírculo y Luis Elizondo
        var semicirculo = new[] { P(1149, 489), P(1195, 517), P(1216, 565), P(1207, 626), P(1179, 673), P(1124, 695), P(1075, 695) };
        var parqueC = new[] { J(300, -15), andadorLejos0, P(1075, 695), P(1053, 760), P(1029, 760) };
        // (el asfalto pasa por debajo del semicírculo para no dejar huecos; la plaza va encima)
        var bordeLE = new List<Vector3> { andadorLejos1 };
        foreach (float d in new[] { 88f, 102f, 117f, 131f, 145f, 165f, 188f, 210f, 236f, 262f }) bordeLE.Add(Lateral(le, d, oLE + 0.2f));
        bordeLE.AddRange(new[] { P(1178, 827), P(1098, 792), P(1053, 760), P(1075, 695), P(1149, 489) });
        var estacSur = bordeLE.ToArray();
        var estac = new[] { Lateral(gr, ANDADOR_1 + 1, oF + 0.2f), Lateral(gr, dFin, oF + 0.2f), Lateral(le, 20, oLE + 0.2f), Lateral(le, 88, oLE + 0.2f), andadorLejos1 };

        // ------------------------------------------------ banqueta, árboles, bancas, postes
        var piso = Grupo(raiz, "Banqueta");
        foreach (var (a, b) in Tramos(gr, dIni, dFin))
            Damero(piso, "Damero", new[] { Lateral(gr, a, orilla - BANQUETA), Lateral(gr, b, orilla - BANQUETA), Lateral(gr, b, oF), Lateral(gr, a, oF) }, gr, (a + b) / 2);
        var arb = Grupo(raiz, "Árboles de banqueta");
        int m = 0;
        for (float d = dIni + 4; d < dFin - 2; d += 10, m++)
        {
            var q = Lateral(gr, d, orilla - BANQUETA + 0.9f) + Vector3.up * ALTO_BANQUETA;
            Caja(arb, "Cajete", q + Vector3.up * 0.12f, new Vector3(1.8f, 0.25f, 1.4f), 0, new Color(0.25f, 0.42f, 0.2f));
            Synty(arb, "Environments/SM_Env_Tree_0" + (m % 3 == 0 ? 1 : 3), q, m * 59 % 360, new Vector3(2f + 0.3f * (m % 2), 2.1f, 2f + 0.3f * (m % 2)));
            if (m % 3 == 1 && (d < PLAZA_0 || d > RECINTO_1))
            {
                var bq = Lateral(gr, d + 4, orilla - 0.4f);
                var haciaCalle = Lateral(gr, d + 4, 0) - bq;
                Synty(arb, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
            }
            if (m % 2 == 0) PosteAlto(arb, gr, d + 5, orilla - BANQUETA + 0.6f, false);
        }

        // ------------------------------------------------ 1. baldío con la reja verde de obra
        var verde = Grupo(raiz, "Baldío (reja verde)");
        Poligono(verde, "Tierra", baldio, 0.02f, new Color(0.6f, 0.5f, 0.37f));
        RejaVerde(verde, gr, dIni, BALDIO_FIN, oF);
        // y del lado del parque: de la esquina sobre García Roel hacia el fondo, hasta el Wellness
        var ladoParque = PoliDe(Lateral(gr, BALDIO_FIN, oF), fondoBaldio, J(296, -150));
        RejaVerde(verde, ladoParque, 0, ladoParque.Largo, 0);
        // matorrales secos y algunos árboles en la orilla del baldío
        int h = 0;
        for (float d = dIni + 6; d < BALDIO_FIN - 4; d += 7, h++)
            foreach (float o in new[] { 6f, 18f, 31f })
            {
                var q = Lateral(gr, d + (h * 13 + o) % 5, oF + o + (h * 7) % 4);
                if (!DentroPoligono(baldio, q)) continue;
                if ((h + (int)o) % 4 == 0)
                    Synty(verde, "Environments/SM_Env_Tree_03", q, h * 47 % 360, new Vector3(2.4f, 2f, 2.4f));
                else
                    Caja(verde, "Matorral", q + Vector3.up * 0.3f, new Vector3(1.6f, 0.6f, 1.3f), h * 31 % 360, new Color(0.5f, 0.5f, 0.3f));
            }

        // ------------------------------------------------ 2. Wellness Center (pegado a Junco, detrás del baldío)
        WellnessCenter(raiz, junco);

        // ------------------------------------------------ 3. parque (sólo lo que se ve desde la calle)
        var parque = Grupo(raiz, "Parque Central");
        Poligono(parque, "Pasto", parqueA, 0.025f, PASTO);
        Poligono(parque, "Pasto", parqueB, 0.025f, PASTO);
        Poligono(parque, "Pasto", parqueC, 0.025f, PASTO);
        PlazaSemicirculo(parque, semicirculo);
        // andador ancho entre el parque y el estacionamiento
        Poligono(parque, "Andador", new[] { Lateral(gr, ANDADOR_0, oF), Lateral(gr, ANDADOR_1, oF), andadorLejos1, andadorLejos0 }, 0.035f, concreto);
        for (float f = 0.08f; f < 0.95f; f += 0.09f)
        {
            var q = Vector3.Lerp(Lateral(gr, ANDADOR_0 + 1.5f, oF + 2), andadorLejos0 + (andadorLejos1 - andadorLejos0) * 0.15f, f);
            Synty(parque, "Environments/SM_Env_Tree_02", q, f * 900 % 360, new Vector3(1.9f, 2f, 1.9f));
        }
        // pista roja que entra al parque desde la esquina del andador
        var pista = new[] { (ANDADOR_0 - 1, 4f), (ANDADOR_0 - 6, 12f), (ANDADOR_0 - 16, 18f), (ANDADOR_0 - 26, 27f), (ANDADOR_0 - 30, 40f), (ANDADOR_0 - 24, 52f) };
        for (int i = 0; i < pista.Length - 1; i++)
        {
            var (d0, o0) = pista[i];
            var (d1, o1) = pista[i + 1];
            var a0 = Lateral(gr, d0, oF + o0);
            var a1 = Lateral(gr, d1, oF + o1);
            var lado = Vector3.Cross(Vector3.up, (a1 - a0).normalized) * 1.4f;
            Quad(new Color(0.62f, 0.3f, 0.25f), a0 - lado + Vector3.up * 0.05f, a1 - lado + Vector3.up * 0.05f, a1 + lado + Vector3.up * 0.05f, a0 + lado + Vector3.up * 0.05f, Vector3.up);
        }
        // árboles repartidos por el parque
        int j = 0;
        var o0p = Lateral(gr, BALDIO_FIN, oF);
        var tG = (Lateral(gr, ANDADOR_0, oF) - o0p).normalized;
        var nG = Vector3.Cross(tG, Vector3.up);
        if (Vector3.Dot(nG, fondoBaldio - o0p) < 0) nG = -nG;
        for (float u = -120; u < 110; u += 11)
            for (float v = 30; v < 300; v += 12, j++)
            {
                var q = o0p + tG * (u + (j * 7) % 5) + nG * (v + (j * 3) % 4);
                if (!DentroPoligono(parqueA, q) && !DentroPoligono(parqueB, q) && !DentroPoligono(parqueC, q)) continue;
                Synty(parque, "Environments/SM_Env_Tree_0" + (j % 3 == 0 ? 1 : 3), q, j * 53 % 360, new Vector3(2.5f + 0.3f * (j % 3), 2.3f, 2.5f + 0.3f * (j % 3)));
            }

        // ------------------------------------------------ plaza de entrada al parque (pabellones), al empezar el parque
        var plaza = Grupo(raiz, "Plaza Parque Central");
        float p0 = PLAZA_0, p1 = PLAZA_1, dP = (p0 + p1) / 2;
        const float FONDO = 26f;
        for (float d = p0; d < p1; d += 2)
        {
            float d2 = Mathf.Min(d + 2, p1);
            float y = ALTO_BANQUETA + 0.004f;
            Quad(concreto, Lateral(gr, d, oF) + Vector3.up * y, Lateral(gr, d2, oF) + Vector3.up * y, Lateral(gr, d2, oF + FONDO) + Vector3.up * y, Lateral(gr, d, oF + FONDO) + Vector3.up * y, Vector3.up);
        }
        var tP = (gr.En(dP + 1) - gr.En(dP - 1)).normalized;
        float rotP = Mathf.Atan2(tP.x, tP.z) * Mathf.Rad2Deg;          // ejes locales: z a lo largo de la calle
        var nP = new Vector3(tP.z, 0, -tP.x);                           // hacia adentro (lado sur)
        var oscuro = new Color(0.4f, 0.4f, 0.41f);
        foreach (var (dd, oo, w, l) in new[] { (-17f, 4f, 3f, 5f), (-6f, 9f, 4f, 3f), (5f, 5f, 3f, 6f), (14f, 12f, 4f, 3f), (-12f, 16f, 3f, 4f), (9f, 19f, 3f, 5f) })
            Caja(plaza, "Parche", Lateral(gr, dP + dd, oF + oo) + Vector3.up * (ALTO_BANQUETA + 0.012f), new Vector3(w, 0.01f, l), rotP, oscuro);
        // árboles en cajete redondo y postes altos de lámpara redonda
        j = 0;
        foreach (var (dd, oo) in new[] { (-19f, 3f), (-10f, 6f), (-2f, 2.5f), (8f, 6.5f), (18f, 3f), (-16f, 12f), (3f, 14f), (15f, 17f), (-6f, 21f) })
        {
            var q = Lateral(gr, dP + dd, oF + oo) + Vector3.up * ALTO_BANQUETA;
            Cilindro(plaza, "Cajete", q + Vector3.up * 0.03f, 1.1f, 0.06f, new Color(0.35f, 0.25f, 0.2f));
            Synty(plaza, "Environments/SM_Env_Tree_0" + (j % 2 == 0 ? 3 : 1), q, j * 71 % 360, new Vector3(2.1f, 2.2f, 2.1f));
            j++;
        }
        foreach (var (dd, oo) in new[] { (-13f, 2f), (0f, 8f), (12f, 2f), (-4f, 17f) })
            PosteAlto(plaza, gr, dP + dd, oF + oo, true);
        // pabellones de concreto aparente (uno largo con vitrina) con mesas y sillas amarillas
        var gris = new Color(0.66f, 0.66f, 0.64f);
        var vidrio = new Color(0.55f, 0.7f, 0.72f);
        foreach (var (dd, oo, ancho, largo, vitrina) in new[] { (-12f, 10f, 6f, 6f, false), (1f, 13f, 5f, 14f, true), (14f, 9f, 6f, 7f, false) })
        {
            var c = Lateral(gr, dP + dd, oF + oo);
            Caja(plaza, "Pabellón", c + Vector3.up * (ALTO_BANQUETA + 1.75f), new Vector3(ancho, 3.5f, largo), rotP, gris);
            Caja(plaza, "Pabellón losa", c + Vector3.up * (ALTO_BANQUETA + 3.6f), new Vector3(ancho + 0.3f, 0.25f, largo + 0.3f), rotP, gris * 0.95f);
            // juntas de la cimbra (franjas horizontales)
            for (float y = 0.6f; y < 3.5f; y += 0.6f)
                Caja(plaza, "Junta", c - nP * (ancho / 2 + 0.01f) + Vector3.up * (ALTO_BANQUETA + y), new Vector3(0.02f, 0.03f, largo - 0.2f), rotP, gris * 0.85f);
            if (vitrina)
            {
                Caja(plaza, "Vitrina", c - nP * (ancho / 2 + 0.02f) + Vector3.up * (ALTO_BANQUETA + 1.5f), new Vector3(0.05f, 2.6f, largo - 4), rotP, vidrio);
                var colores = new[] { new Color(0.95f, 0.5f, 0.6f), new Color(0.4f, 0.75f, 0.9f), new Color(0.98f, 0.85f, 0.3f) };
                for (int i = 0; i < 3; i++)
                    Caja(plaza, "Cartel", c - nP * (ancho / 2 + 0.05f) + tP * (-3 + i * 3) + Vector3.up * (ALTO_BANQUETA + 1.4f), new Vector3(0.02f, 1.2f, 0.9f), rotP, colores[i]);
            }
            // mesas con sillas del lado de la calle
            for (int i = 0; i < 2; i++)
            {
                var mesa = c - nP * (ancho / 2 + 2.2f) + tP * (i * 3f - 1.5f) + Vector3.up * ALTO_BANQUETA;
                var amarillo = new Color(0.95f, 0.72f, 0.15f);
                Cilindro(plaza, "Mesa", mesa + Vector3.up * 0.72f, 0.35f, 0.04f, amarillo);
                Cilindro(plaza, "Mesa pata", mesa + Vector3.up * 0.36f, 0.03f, 0.72f, amarillo * 0.8f);
                for (int s = 0; s < 3; s++)
                {
                    float ang = s * 120 + i * 40;
                    var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                    Caja(plaza, "Silla", mesa + dir * 0.75f + Vector3.up * 0.23f, new Vector3(0.42f, 0.04f, 0.42f), ang, amarillo);
                    Caja(plaza, "Silla respaldo", mesa + dir * 0.95f + Vector3.up * 0.65f, new Vector3(0.42f, 0.4f, 0.04f), ang, amarillo);
                    Caja(plaza, "Silla patas", mesa + dir * 0.75f + Vector3.up * 0.11f, new Vector3(0.36f, 0.22f, 0.36f), ang, amarillo * 0.7f);
                }
            }
        }
        // letrero con el mapa del parque
        {
            var c = Lateral(gr, dP + 7, oF + 3.5f) + Vector3.up * ALTO_BANQUETA;
            Caja(plaza, "Letrero mapa", c + Vector3.up * 1.4f, new Vector3(0.12f, 1.9f, 1.6f), rotP, new Color(0.93f, 0.94f, 0.94f));
            Caja(plaza, "Letrero mapa dibujo", c - nP * 0.07f + Vector3.up * 1.35f, new Vector3(0.02f, 1.1f, 1.3f), rotP, new Color(0.55f, 0.78f, 0.75f));
            Caja(plaza, "Letrero mapa título", c - nP * 0.07f + Vector3.up * 2.1f, new Vector3(0.02f, 0.2f, 1.2f), rotP, new Color(0.2f, 0.45f, 0.5f));
        }
        // bolardos y portabicis en la orilla de la banqueta, letrero de cruce peatonal
        for (float d = p0 - 6; d <= p1 + 2; d += 2.2f)
            Bolardo(plaza, Lateral(gr, d, orilla - BANQUETA + 0.4f));
        var bici = new Color(0.3f, 0.32f, 0.34f);
        for (int i = 0; i < 3; i++)
        {
            var c = Lateral(gr, dP - 4 + i * 1.2f, orilla - 1.2f) + Vector3.up * ALTO_BANQUETA;
            foreach (int s in new[] { -1, 1 })
                Caja(plaza, "Portabici", c + nP * (0.35f * s) + Vector3.up * 0.45f, new Vector3(0.05f, 0.9f, 0.05f), rotP, bici);
            Caja(plaza, "Portabici", c + Vector3.up * 0.9f, new Vector3(0.05f, 0.05f, 0.75f), rotP + 90, bici);
        }
        {
            var c = Lateral(gr, dP - 1.5f, orilla - BANQUETA + 0.8f) + Vector3.up * ALTO_BANQUETA;
            Cilindro(plaza, "Poste letrero", c + Vector3.up * 1.6f, 0.05f, 3.2f, bici);
            var letrero = Caja(plaza, "Letrero cruce", c + Vector3.up * 2.9f - nP * 0.06f, new Vector3(0.75f, 0.75f, 0.03f), 0, new Color(0.98f, 0.72f, 0.05f));
            letrero.transform.rotation = Quaternion.Euler(0, rotP + 90, 0) * Quaternion.Euler(0, 0, 45);
        }

        // ------------------------------------------------ 4. recinto de malla oscura con árbol grande y banca (esquina del andador)
        var rec = Grupo(raiz, "Recinto de malla");
        float r0 = ANDADOR_1 + 1, r1 = RECINTO_1;
        var oscuraMalla = new Color(0.14f, 0.2f, 0.18f);
        var esquinas = PoliDe(Lateral(gr, r0, oF), Lateral(gr, r1, oF), Lateral(gr, r1, oF + 7), Lateral(gr, r0, oF + 7), Lateral(gr, r0, oF));
        for (int i = 0; i < 4; i++)
            RejaTubos(rec, esquinas, esquinas.s[i], esquinas.s[i + 1], 0, 0, oscuraMalla);
        Synty(rec, "Environments/SM_Env_Tree_03", Lateral(gr, (r0 + r1) / 2, oF - 1.2f) + Vector3.up * ALTO_BANQUETA, 30, new Vector3(3f, 2.6f, 3f));
        {
            var bq = Lateral(gr, r0 - 1.5f, oF - 1.3f);
            var haciaCalle = Lateral(gr, r0 - 1.5f, 0) - bq;
            Synty(rec, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
        }
        // letrero con el mapa del parque en la boca del andador
        {
            var c = Lateral(gr, (ANDADOR_0 + ANDADOR_1) / 2, oF + 3) + Vector3.up * 0.035f;
            var tA = (gr.En(ANDADOR_0 + 1) - gr.En(ANDADOR_0 - 1)).normalized;
            float rA = Mathf.Atan2(tA.x, tA.z) * Mathf.Rad2Deg;
            Caja(rec, "Letrero mapa", c + Vector3.up * 1.4f, new Vector3(0.12f, 1.9f, 1.6f), rA, new Color(0.93f, 0.94f, 0.94f));
            Caja(rec, "Letrero mapa dibujo", c + Vector3.up * 1.35f, new Vector3(0.15f, 1.1f, 1.3f), rA, new Color(0.55f, 0.78f, 0.75f));
        }

        // ------------------------------------------------ 5. estacionamiento (sin coches) con reja de malla gris
        var est = Grupo(raiz, "Estacionamiento");
        Poligono(est, "Asfalto", estac, 0.03f, new Color(0.33f, 0.33f, 0.35f));
        Poligono(est, "Asfalto sur", estacSur, 0.03f, new Color(0.33f, 0.33f, 0.35f));
        var amarilla = new Color(0.95f, 0.7f, 0.2f);
        {
            var o0e = Lateral(gr, RECINTO_1, oF);
            var tE = (Lateral(gr, dFin, oF) - o0e).normalized;
            var nE = Vector3.Cross(tE, Vector3.up);
            if (Vector3.Dot(nE, andadorLejos1 - o0e) < 0) nE = -nE;
            float rotE = Mathf.Atan2(tE.x, tE.z) * Mathf.Rad2Deg;
            for (float v = 4; v < 330; v += 10.5f)
                for (float u = -120f; u < 160; u += 2.8f)
                {
                    var q = o0e + tE * u + nE * v;
                    bool enA = DentroPoligono(estac, q + tE * 2 + nE * 2.5f) && DentroPoligono(estac, q - tE * 2 - nE * 2.5f);
                    bool enB = DentroPoligono(estacSur, q + tE * 2 + nE * 2.5f) && DentroPoligono(estacSur, q - tE * 2 - nE * 2.5f);
                    if (!enA && !enB) continue;
                    if (DentroPoligono(semicirculo, q + tE * 2 + nE * 2.5f) || DentroPoligono(semicirculo, q - tE * 2 - nE * 2.5f) || DentroPoligono(semicirculo, q)) continue;
                    Caja(est, "Raya", q + Vector3.up * 0.045f, new Vector3(0.12f, 0.01f, 5f), rotE + 90 - 40, amarilla);
                }
        }
        RejaMalla(est, gr, RECINTO_1, dFin, oF);
        RejaMalla(est, le, 20, 185, oLE);
        foreach (float f in new[] { 0.3f, 0.7f })
        {
            var c = Vector3.Lerp(Lateral(gr, Mathf.Lerp(RECINTO_1, dFin, f), oF), Lateral(le, 88 * f, oLE), 0.5f);
            var c2 = Vector3.Lerp(c, andadorLejos1, 0.35f);
            Cilindro(est, "Poste", c2 + Vector3.up * 5.5f, 0.12f, 11f, new Color(0.32f, 0.35f, 0.38f));
            Caja(est, "Reflectores", c2 + Vector3.up * 11f, new Vector3(1.6f, 0.25f, 0.4f), 0, new Color(0.32f, 0.35f, 0.38f));
        }
    }

    // plaza en semicírculo del Parque Central: piso claro con franjas onduladas rojas y cafés, y algunos árboles
    static void PlazaSemicirculo(Transform padre, Vector3[] borde)
    {
        var g = Grupo(padre, "Plaza semicírculo");
        Poligono(g, "Piso", borde, 0.04f, new Color(0.78f, 0.75f, 0.68f));
        var centro = Vector3.zero;
        foreach (var q in borde) centro += q;
        centro /= borde.Length;
        var eje = (borde[borde.Length - 1] - borde[0]).normalized;     // a lo largo de la cuerda
        var otro = Vector3.Cross(Vector3.up, eje);
        var rojo = new Color(0.55f, 0.2f, 0.17f);
        var cafe = new Color(0.62f, 0.42f, 0.3f);
        int k = 0;
        for (float v = -60; v < 60; v += 4.5f, k++)
        {
            float fase = k * 1.7f, amp = 2.5f + (k % 3);
            Vector3 Pt(float u) => centro + eje * u + otro * (v + amp * Mathf.Sin(u * 0.18f + fase));
            for (float u = -70; u < 70; u += 1.5f)
            {
                Vector3 a = Pt(u), b = Pt(u + 1.5f);
                if (!DentroPoligono(borde, a) || !DentroPoligono(borde, b)) continue;
                var lado = Vector3.Cross(Vector3.up, (b - a).normalized) * 0.7f;
                Quad(k % 2 == 0 ? rojo : cafe, a - lado + Vector3.up * 0.05f, b - lado + Vector3.up * 0.05f, b + lado + Vector3.up * 0.05f, a + lado + Vector3.up * 0.05f, Vector3.up);
            }
        }
        for (int i = 1; i < borde.Length - 1; i++)
        {
            var q = Vector3.Lerp(borde[i], centro, 0.12f);
            Synty(g, "Environments/SM_Env_Tree_0" + (i % 2 == 0 ? 3 : 2), q, i * 67 % 360, new Vector3(2.2f, 2.1f, 2.2f));
        }
    }

    // Wellness Center del Tec: torre blanca junto a Junco, edificio gris con franjas de vidrio oscuro y
    // un cuerpo blanco detrás (de la foto satelital); alineados con Junco de la Vega, después de E1
    static void WellnessCenter(Transform padre, Poli junco)
    {
        var w = Grupo(padre, "Wellness Center");
        var tJ = (junco.En(260) - junco.En(240)).normalized;
        float rot = Mathf.Atan2(tJ.x, tJ.z) * Mathf.Rad2Deg - 90;
        foreach (var (nombre, d0, d1, o0, o1, pisos, muro, vidrio) in new[] {
            ("Torre", 212f, 246f, -22f, -58f, 5, BLANCO_TEC, VIDRIO),
            ("Edificio gris", 250f, 292f, -25f, -80f, 3, new Color(0.74f, 0.74f, 0.72f), VIDRIO_OSCURO),
            ("Cuerpo trasero", 212f, 290f, -86f, -148f, 3, BLANCO_TEC, VIDRIO) })
            EdificioFranjas(w, nombre, Lateral(junco, (d0 + d1) / 2, (o0 + o1) / 2), d1 - d0, Mathf.Abs(o1 - o0), rot, pisos, muro, vidrio, 4.2f);
        Poligono(w, "Explanada", new[] { Lateral(junco, 205, -14), Lateral(junco, 298, -14), Lateral(junco, 298, -152), Lateral(junco, 205, -152) }, 0.02f, new Color(0.7f, 0.7f, 0.67f));
        int n = 0;
        for (float d = 208; d < 296; d += 8, n++)
            Synty(w, "Environments/SM_Env_Tree_0" + (n % 2 == 0 ? 3 : 2), Lateral(junco, d, -17), n * 37 % 360, new Vector3(2f, 2f, 2f));
    }

    // reja de obra con malla verde, con refuerzos horizontales y postes (sobre una calle o una polilínea con o = 0)
    static void RejaVerde(Transform padre, Poli eje, float d0, float d1, float o)
    {
        var malla = new Color(0.12f, 0.55f, 0.3f);
        foreach (var (a, b) in Tramos(eje, d0, d1))
        {
            var (q0, t, n, rot) = TramoValla(eje, a, b, o);
            float L = b - a;
            int k = Mathf.Max(1, Mathf.RoundToInt(L / 3));
            float w = L / k;
            for (int i = 0; i < k; i++)
            {
                var c = q0 + t * (w * (i + 0.5f));
                Caja(padre, "Panel", c + Vector3.up * 1.3f, new Vector3(w - 0.05f, 2.5f, 0.05f), rot, malla);
                foreach (float y in new[] { 0.5f, 1.3f, 2.1f })
                    Caja(padre, "Refuerzo", c + Vector3.up * y + n * 0.04f, new Vector3(w - 0.1f, 0.05f, 0.03f), rot, malla * 0.8f);
                Caja(padre, "Poste", q0 + t * (w * i) + Vector3.up * 1.35f + n * 0.05f, new Vector3(0.08f, 2.7f, 0.08f), rot, new Color(0.45f, 0.47f, 0.48f));
            }
            Caja(padre, "Poste", q0 + t * L + Vector3.up * 1.35f + n * 0.05f, new Vector3(0.08f, 2.7f, 0.08f), rot, new Color(0.45f, 0.47f, 0.48f));
        }
    }

    // poste gris alto: con brazo y luminaria (de calle) o con lámpara redonda arriba (de plaza)
    static void PosteAlto(Transform padre, Poli eje, float d, float o, bool redonda, float alto = 8f)
    {
        var gris = new Color(0.32f, 0.35f, 0.38f);
        var q = Lateral(eje, d, o) + Vector3.up * ALTO_BANQUETA;
        Cilindro(padre, "Poste", q + Vector3.up * alto / 2, 0.09f, alto, gris);
        Cilindro(padre, "Base", q + Vector3.up * 0.3f, 0.16f, 0.6f, gris);
        if (redonda)
        {
            Cilindro(padre, "Lámpara", q + Vector3.up * (alto + 0.05f), 0.4f, 0.12f, gris);
            return;
        }
        var haciaCalle = (Lateral(eje, d, 0) - Lateral(eje, d, o)).normalized;
        float rot = Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg;
        Caja(padre, "Brazo", q + haciaCalle * 0.9f + Vector3.up * (alto - 0.2f), new Vector3(0.07f, 0.07f, 1.8f), rot, gris);
        Caja(padre, "Luminaria", q + haciaCalle * 1.8f + Vector3.up * (alto - 0.3f), new Vector3(0.35f, 0.12f, 0.7f), rot, gris * 0.8f);
    }

    // reja de malla electrosoldada gris con postes cada ~2.5 m
    static void RejaMalla(Transform padre, Poli eje, float d0, float d1, float o)
    {
        var gris = new Color(0.55f, 0.57f, 0.58f);
        foreach (var (a, b) in Tramos(eje, d0, d1))
        {
            var (q0, t, _, rot) = TramoValla(eje, a, b, o);
            float L = b - a;
            for (float y = 0.15f; y < 2.05f; y += 0.25f)
                Caja(padre, "Alambre", q0 + t * L / 2 + Vector3.up * y, new Vector3(L, 0.02f, 0.02f), rot, gris);
            for (float x = 0.1f; x < L; x += 0.2f)
                Caja(padre, "Alambre", q0 + t * x + Vector3.up * 1.05f, new Vector3(0.02f, 1.9f, 0.02f), rot, gris);
            for (float x = 0; x <= L + 0.01f; x += L / Mathf.Max(1, Mathf.Round(L / 2.5f)))
                Caja(padre, "Poste", q0 + t * x + Vector3.up * 1.1f, new Vector3(0.07f, 2.2f, 0.07f), rot, gris * 0.9f);
        }
    }
}
