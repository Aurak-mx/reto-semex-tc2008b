// Entorno de la escena final, armado a partir de las fotos (Street View) y del mapa:
// edificios con primitivas (franjas de ventanas como en los edificios del Tec), y árboles,
// postes, bolardos, parada de camión, etc. de PolygonCity. Las posiciones salen del mapa de
// referencia (pixeles de la captura, igual que los trazos de las calles).
// Cada intersección es un grupo dentro de "Entorno" y se vuelve a generar con su menú,
// así que los cambios a mano dentro de ese grupo se pierden: mejor cambiar los datos de aquí.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class EscenaFinal
{
    const string SYNTY_PROPS = "Assets/SyntyStudios/PolygonCity/Prefabs/";

    // colores
    static readonly Color BLANCO_TEC = new(0.9f, 0.9f, 0.88f);
    static readonly Color VIDRIO = new(0.32f, 0.45f, 0.5f);
    static readonly Color VIDRIO_OSCURO = new(0.18f, 0.24f, 0.27f);
    static readonly Color CONCRETO = new(0.7f, 0.69f, 0.66f);
    static readonly Color PASTO = new(0.42f, 0.55f, 0.3f);
    static readonly Color TIERRA = new(0.52f, 0.36f, 0.27f);

    [MenuItem("SEMEX/Final/5. Entorno de la intersección A")]
    public static void EntornoA()
    {
        if (!AbrirEscena()) return;
        var g = GrupoEntorno("Intersección A");

        // ---------------------------------------------------------------- esquina norte: comercios
        // (OXXO, i24h, Taquería Rosa Náutica y un local naranja) con estacionamiento al frente
        var c = Grupo(g, "Esquina norte (comercios)");
        Poligono(c, "Estacionamiento", new[] { P(250, 132), P(268, 116), P(352, 137), P(338, 168), P(297, 176), P(270, 160) }, 0.02f, new Color(0.3f, 0.3f, 0.32f));
        var linea = new[] { P(266, 113), P(352, 134) };   // frente de los locales (ven hacia el cruce)
        Local(c, linea, 0.00f, 0.22f, 5.5f, "OXXO", new Color(0.86f, 0.12f, 0.12f), new Color(0.98f, 0.8f, 0.1f), Color.white);
        Local(c, linea, 0.24f, 0.36f, 6.5f, "i24h", new Color(0.1f, 0.1f, 0.1f), new Color(0.85f, 0.1f, 0.15f), Color.white);
        Local(c, linea, 0.40f, 0.72f, 6f, "TAQUERIA ROSA NAUTICA", new Color(0.95f, 0.95f, 0.93f), new Color(0.85f, 0.15f, 0.15f), new Color(0.15f, 0.2f, 0.6f));
        Local(c, linea, 0.75f, 0.92f, 5f, "FixMasters", new Color(0.93f, 0.5f, 0.15f), new Color(0.6f, 0.6f, 0.63f), new Color(0.15f, 0.3f, 0.8f));
        // anuncio alto de OXXO, antena y espectacular
        var poste = P(258, 110);
        Caja(c, "OXXO poste", poste + Vector3.up * 7, new Vector3(0.7f, 14, 0.7f), 0, new Color(0.85f, 0.12f, 0.12f));
        Caja(c, "OXXO anuncio", poste + Vector3.up * 14.5f, new Vector3(4.5f, 2.4f, 0.6f), 20, new Color(0.98f, 0.8f, 0.1f));
        Caja(c, "OXXO anuncio rojo", poste + Vector3.up * 14.5f + Vector3.down * 0.0f, new Vector3(4.0f, 1.6f, 0.7f), 20, new Color(0.86f, 0.12f, 0.12f));
        Texto(c, "OXXO", poste + Vector3.up * 14.5f, 20, 1.1f, Color.white, true);
        var antena = P(275, 96);
        Caja(c, "Antena", antena + Vector3.up * 15, new Vector3(0.9f, 30, 0.9f), 0, new Color(0.8f, 0.25f, 0.2f));
        Caja(c, "Antena plataforma", antena + Vector3.up * 27, new Vector3(2.5f, 0.4f, 2.5f), 0, new Color(0.85f, 0.85f, 0.85f));
        var espectacular = P(300, 104);
        Caja(c, "Espectacular poste", espectacular + Vector3.up * 5, new Vector3(0.8f, 10, 0.8f), 20, new Color(0.45f, 0.45f, 0.48f));
        Caja(c, "Espectacular", espectacular + Vector3.up * 11.5f, new Vector3(10, 4, 0.5f), 20, new Color(0.2f, 0.4f, 0.75f));
        // postes naranjas y bolardos al borde del estacionamiento
        Fila(c, "Props/SM_Prop_SidewalkPoles_02", P(270, 162), P(297, 176), 2.5f, Vector3.one);
        Fila(c, "Props/SM_Prop_SidewalkPoles_02", P(297, 176), P(338, 168), 2.5f, Vector3.one);
        foreach (var q in new[] { P(276, 158), P(286, 163), P(318, 166), P(330, 160) })
            Caja(c, "Poste naranja", q + Vector3.up * 0.6f, new Vector3(0.2f, 1.2f, 0.2f), 0, new Color(1f, 0.45f, 0.1f));
        // la manzana de atrás (Lirios, Junco norte, Cipreses) la arma ColoniaCipreses, menú 6

        // ---------------------------------------------------------------- esquina oeste: Residencias
        EsquinaResidencias(g);

        // ---------------------------------------------------------------- esquina sur: CIAP
        // plaza con árboles y contenedores pintados en la esquina; el edificio curvo detrás
        c = Grupo(g, "Esquina sur (CIAP)");
        Poligono(c, "Plaza", new[] { P(282, 232), P(258, 252), P(245, 300), P(300, 330), P(352, 300), P(318, 240) }, 0.01f, new Color(0.55f, 0.47f, 0.42f));
        Poligono(c, "Jardín CIAP", new[] { P(245, 300), P(200, 345), P(420, 345), P(352, 300), P(300, 330) }, 0.008f, PASTO);
        // del mapa: arco de García Roel hacia Junco; su punta llega a Junco más o menos frente a la 2a entrada de E1
        EdificioCurvo(c, "CIAP", new[] { P(85, 439), P(145, 396), P(211, 382), P(283, 380), P(355, 394), P(415, 418), P(482, 444) }, 14, 5, BLANCO_TEC, VIDRIO);
        LadoCiapJunco(c);
        RejaCiapGarciaRoel(c);
        Contenedor(c, P(262, 262), 50, new Color(0.15f, 0.5f, 0.85f), new Color(0.9f, 0.35f, 0.5f));
        Contenedor(c, P(312, 262), -45, new Color(0.55f, 0.3f, 0.75f), new Color(0.95f, 0.55f, 0.2f));
        Contenedor(c, P(290, 300), 5, new Color(0.95f, 0.6f, 0.3f), new Color(0.3f, 0.3f, 0.75f));
        Arboles(c, new[] { P(270, 245), P(300, 250), P(282, 270), P(258, 285), P(320, 282), P(300, 318), P(338, 298), P(270, 310), P(240, 330), P(380, 330) });
        Synty(c, "Props/SM_Prop_BusStop_01", P(262, 248), 220, Vector3.one);
        Synty(c, "Props/SM_Prop_ParkBench_01", P(292, 285), 0, Vector3.one);
        Synty(c, "Props/SM_Prop_ParkBench_01", P(276, 296), 30, Vector3.one);

        // ---------------------------------------------------------------- esquina este: valla y reja sobre Junco de la Vega
        // (fotos de 1226 Av. Junco de la Vega): banqueta ancha de adoquín, muro pintado, valla de
        // paneles de colores (Distrito Tec), un portón y al final una sección de reja de tubos con
        // carteles. Detrás, árboles grandes. El estacionamiento de varios pisos de al lado no se hace.
        c = Grupo(g, "Esquina este (valla Junco)");
        Poligono(c, "Jardín", new[] { P(322, 212), P(420, 196), P(425, 292), P(400, 330), P(335, 240) }, 0.01f, PASTO);
        ValladoJunco(c);

        // ---------------------------------------------------------------- calles: árboles del camellón de Junco, postes y bolardos
        c = Grupo(g, "Calle");
        var gr = Polilinea(GARCIA_ROEL);
        var tr = Polilinea(TRANSVERSALES[0]);
        foreach (int sentido in new[] { -1, 1 })
        {
            var junco = Desde(tr, TR_CRUCE[0], sentido);
            for (float d = 24; d < 160; d += 11)
                Synty(c, "Environments/SM_Env_Tree_0" + (1 + (int)(d / 11) % 3), junco.En(d), d * 37 % 360, Vector3.one * 1.3f);
        }
        // en cada una de las 4 calles: bolardos en la esquina y un poste de luz
        var calles = new[] { Desde(tr, TR_CRUCE[0], -1), Desde(tr, TR_CRUCE[0], 1), Desde(gr, GR_CRUCES[0], 1), Desde(gr, GR_CRUCES[0], -1) };
        for (int a = 0; a < 4; a++)
        {
            var (izq, der) = AnchoLados(0, a);
            foreach (int lado in new[] { -1, 1 })
            {
                float o = lado > 0 ? der + 0.5f : -izq - 0.5f;
                for (float d = 14; d <= 24; d += 2.5f) Synty(c, "Props/SM_Prop_SidewalkPoles_02", Lateral(calles[a], d, o), 0, Vector3.one);
                var luz = Lateral(calles[a], 30, lado > 0 ? der + 1.2f : -izq - 1.2f);
                var haciaCalle = Lateral(calles[a], 30, 0) - luz;
                Synty(c, "Props/SM_Prop_LightPole_Base_01", luz, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one * 1.3f);
            }
        }

        Suelo();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Entorno de A listo");
    }

    // valla de Junco de la Vega, del lado de la esquina este (a la izquierda de Junco hacia el sur)
    static void ValladoJunco(Transform padre)
    {
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], 1);
        var (izq, _) = AnchoLados(0, 1);
        float banqueta = izq + BANQUETA;          // borde de atrás de la banqueta que ya hacen las calles
        float linea = LineaValla();                // la valla va al fondo
        const float D0 = 20f, D1 = E1_DESDE + E1_ANCHO + 4;   // la franja de adoquín sigue frente a E1

        // franja de adoquín gris (con cuadros más claros y más oscuros, como el piso de la foto)
        // en la esquina con García Roel la franja termina en el paramento de García Roel (corte diagonal)
        float orillaGR = OrillaGRSur(), cercaGR = orillaGR + 4f;
        var K = EsquinaJG(orillaGR, banqueta);
        var KV = EsquinaJG(orillaGR, linea + 0.2f);
        var adoquin = Grupo(padre, "Adoquín");
        var franja = new[] { K, Lateral(junco, D1, -banqueta), Lateral(junco, D1, -linea - 0.2f), KV };
        Poligono(adoquin, "Adoquín", franja, ALTO_BANQUETA + 0.005f, new Color(0.6f, 0.6f, 0.6f));
        float DespuesDeGR(float o, float margen) => Proyeccion(junco, EsquinaJG(orillaGR, o)).d + margen;   // primer d de Junco ya fuera de García Roel
        var tonos = new[] { new Color(0.5f, 0.5f, 0.52f), new Color(0.72f, 0.72f, 0.72f), new Color(0.42f, 0.42f, 0.44f) };
        int k = 0;
        for (float d = D0 + 0.6f; d < D1 - 1; d += 1.2f)
            for (float o = banqueta + 0.6f; o < linea - 0.4f; o += 1.2f)
            {
                k = (k * 7 + 3) % 11;
                if (k > 4) continue;   // sólo algunos cuadros con otro tono
                var q = Lateral(junco, d, -o);
                if (!DentroPoligono(franja, q) || d < DespuesDeGR(o, 0.7f)) continue;
                var t = junco.En(d + 1) - junco.En(d - 1);
                Caja(adoquin, "Cuadro", q + Vector3.up * (ALTO_BANQUETA + 0.012f), new Vector3(1.15f, 0.01f, 1.15f), Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg, tonos[k % 3]);
            }

        // tramos de la valla, de la esquina con la cerca de García Roel hacia el sur
        float d0 = Proyeccion(junco, EsquinaJG(cercaGR, linea)).d;
        var muro = Grupo(padre, "Muro pintado");
        MuroPintado(muro, junco, d0, d0 + 12, -linea); d0 += 12;
        var valla = Grupo(padre, "Valla Distrito Tec");
        d0 = Paneles(valla, junco, d0, 4, -linea, new[] {
            (new Color(0.95f, 0.65f, 0.45f), new Color(0.9f, 0.55f, 0.6f)), (new Color(0.55f, 0.8f, 0.75f), new Color(0.35f, 0.7f, 0.75f)),
            (new Color(0.95f, 0.75f, 0.5f), new Color(0.8f, 0.6f, 0.75f)), (new Color(0.45f, 0.75f, 0.8f), new Color(0.3f, 0.65f, 0.75f)) }, null);
        Porton(valla, junco, d0, d0 + 5, -linea); d0 += 5;
        var azul = (new Color(0.45f, 0.7f, 0.9f), new Color(0.35f, 0.62f, 0.88f));
        var azulFuerte = (new Color(0.2f, 0.55f, 0.85f), new Color(0.25f, 0.6f, 0.88f));
        d0 = Paneles(valla, junco, d0, 12, -linea, new[] { azul, azulFuerte, azulFuerte, azulFuerte, azul, azulFuerte, azulFuerte, azul, azulFuerte, azul, azulFuerte, azul },
            new[] { ("", ""), ("distritotec", ""), ("El poder de", ""), ("los encuentros", "distritotec"), ("", ""), ("", "Comunidad Innovadora"), ("", ""), ("", ""), ("", ""), ("", ""), ("distritotec", ""), ("", "") });
        d0 = Paneles(valla, junco, d0, 5, -linea, new[] {
            (new Color(0.75f, 0.88f, 0.92f), new Color(0.95f, 0.92f, 0.6f)), (new Color(0.95f, 0.75f, 0.75f), new Color(0.98f, 0.85f, 0.8f)),
            (new Color(0.98f, 0.82f, 0.55f), new Color(0.96f, 0.8f, 0.6f)), (new Color(0.85f, 0.9f, 0.85f), new Color(0.92f, 0.9f, 0.82f)),
            (new Color(0.95f, 0.7f, 0.55f), new Color(0.75f, 0.85f, 0.9f)) }, null);
        var reja = Grupo(padre, "Reja de tubos");
        float fin = E1_DESDE - 1.2f;               // la reja termina junto al estacionamiento E1
        RejaTubos(reja, junco, d0 + 0.3f, fin, -linea);

        // árboles grandes detrás de la valla (se asoman por encima desde la calle) y algunos en la banqueta
        var arboles = Grupo(padre, "Árboles");
        int n = 0;
        // copas anchas y tupidas (el árbol de Synty mide ~4 m; se ensancha más de lo que se alarga)
        for (float d = D0 + 6; d < fin - 6; d += 10f, n++)
            foreach (float atras in new[] { n % 2 == 0 ? 6f : 11f })
            {
                int v = (n * 3 + (int)atras) % 5;
                float ancho = 2.6f + 0.3f * (v % 3), alto = 2.1f + 0.2f * (v % 2);
                if (d + (atras > 5 ? 3 : 0) + v * 0.6f < Proyeccion(junco, EsquinaJG(cercaGR + 3, linea + atras)).d) continue;   // quedaría del lado de García Roel
                Synty(arboles, "Environments/SM_Env_Tree_0" + (v < 3 ? 3 : 1 + v % 2), Lateral(junco, d + (atras > 5 ? 3 : 0) + v * 0.6f, -linea - atras),
                    (n * 53 + atras * 31) % 360, new Vector3(ancho, alto, ancho));
            }
        for (float d = D0 + 8; d < D1 - 2; d += 14f, n++)
        {
            if (d < DespuesDeGR(banqueta + 1.8f, 2f)) continue;
            Synty(arboles, "Environments/SM_Env_Tree_0" + (n % 2 == 0 ? 3 : 1), Lateral(junco, d, -(banqueta + 1.8f)) + Vector3.up * ALTO_BANQUETA, n * 71 % 360, new Vector3(2.4f, 1.8f, 2.4f));
            Caja(arboles, "Cajete", Lateral(junco, d, -(banqueta + 1.8f)) + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(1.6f, 0.03f, 1.6f), 0, TIERRA);
        }
        // bancas pegadas a la valla, de frente a la calle
        var bancas = Grupo(padre, "Bancas");
        foreach (float d in new[] { D0 + 15, D0 + 52, D0 + 75, D0 + 80, fin - 12, fin - 4 })
        {
            if (d < DespuesDeGR(linea - 1.2f, 2f)) continue;
            var q = Lateral(junco, d, -(linea - 1.2f));
            var haciaCalle = Lateral(junco, d, 0) - q;
            Synty(bancas, "Props/SM_Prop_ParkBench_01", q + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
        }
    }

    // Junco de la Vega del lado del CIAP (esquina sur de A, hacia el sur):
    // reja de tubos con carteles (Galería abierta Distrito Tec) con pasto detrás hasta la punta del CIAP,
    // luego la entrada peatonal al Tec (plaza de adoquín con árboles en cajetes, bolardos, escalones,
    // muros gris oscuro y reja) y después reja seguida de árboles.
    static void LadoCiapJunco(Transform padre)
    {
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], 1);
        float banqueta = AnchoLados(0, 1).der + BANQUETA;    // a la derecha de Junco hacia el sur
        float linea = banqueta + 3.3f;                         // banqueta ancha: 3 m más de adoquín
        const float D0 = 38f, ENTRADA = 147f, ANCHO_ENTRADA = 14f, D1 = 235f;
        var g = Grupo(padre, "Junco lado CIAP");

        // franja de adoquín y pasto detrás de la reja
        Poligono(g, "Adoquín", new[] { Lateral(junco, D0, banqueta), Lateral(junco, D1, banqueta), Lateral(junco, D1, linea + 0.2f), Lateral(junco, D0, linea + 0.2f) }, ALTO_BANQUETA + 0.005f, new Color(0.6f, 0.6f, 0.6f));
        Poligono(g, "Pasto galería", new[] { Lateral(junco, D0, linea + 0.3f), Lateral(junco, ENTRADA, linea + 0.3f), Lateral(junco, ENTRADA, linea + 9), Lateral(junco, D0, linea + 16) }, 0.012f, PASTO);
        var tonos = new[] { new Color(0.5f, 0.5f, 0.52f), new Color(0.72f, 0.72f, 0.72f), new Color(0.42f, 0.42f, 0.44f) };
        int k = 0;
        for (float d = D0 + 0.6f; d < D1 - 1; d += 1.2f)
            for (float o = banqueta + 0.6f; o < linea - 0.3f; o += 1.2f)
            {
                k = (k * 7 + 3) % 11;
                if (k > 4) continue;
                var t = junco.En(d + 1) - junco.En(d - 1);
                Caja(g, "Cuadro", Lateral(junco, d, o) + Vector3.up * (ALTO_BANQUETA + 0.012f), new Vector3(1.15f, 0.01f, 1.15f), Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg, tonos[k % 3]);
            }

        // galería: reja con carteles hasta la entrada
        RejaTubos(Grupo(g, "Reja galería"), junco, D0, ENTRADA, linea, 999);

        // entrada peatonal al Tec
        var e = Grupo(g, "Entrada Tec");
        float e0 = ENTRADA, e1 = ENTRADA + ANCHO_ENTRADA, fondo = 9f;
        var muro = new Color(0.25f, 0.26f, 0.29f);
        Poligono(e, "Plaza", new[] { Lateral(junco, e0, linea), Lateral(junco, e1, linea), Lateral(junco, e1 - 2, linea + fondo), Lateral(junco, e0 + 2, linea + fondo) }, ALTO_BANQUETA + 0.006f, new Color(0.58f, 0.58f, 0.6f));
        for (float d = e0 + 0.6f; d < e1 - 0.6f; d += 1.2f)
            for (float o = linea + 0.6f; o < linea + fondo - 0.6f; o += 1.2f)
            {
                k = (k * 7 + 3) % 11;
                if (k > 4) continue;
                var t = junco.En(d + 1) - junco.En(d - 1);
                Caja(e, "Cuadro", Lateral(junco, d, o) + Vector3.up * (ALTO_BANQUETA + 0.013f), new Vector3(1.15f, 0.01f, 1.15f), Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg, tonos[k % 3]);
            }
        var tj = junco.En(e0 + 1) - junco.En(e0 - 1);
        float rotJ = Mathf.Atan2(tj.x, tj.z) * Mathf.Rad2Deg;
        // árboles en cajetes cuadrados
        foreach (var (dd, oo) in new[] { (3.5f, 2.5f), (10.5f, 2.5f), (7f, 0.2f - (linea - banqueta) + 1.4f), (4f, 6.5f), (10f, 6.5f) })
        {
            var q = Lateral(junco, e0 + dd, linea + oo);
            Caja(e, "Cajete", q + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(2.2f, 0.04f, 2.2f), rotJ, TIERRA);
            Synty(e, "Environments/SM_Env_Tree_0" + (dd < 7 ? 3 : 1), q + Vector3.up * ALTO_BANQUETA, dd * 47 % 360, new Vector3(2.4f, 2f, 2.4f));
        }
        // bolardos gris oscuro con franja blanca, a lo largo de la guarnición
        for (float d = e0 - 3; d <= e1 + 3; d += 1.6f)
        {
            var q = Lateral(junco, d, banqueta - BANQUETA + 0.45f) + Vector3.up * ALTO_BANQUETA;
            Cilindro(e, "Bolardo", q + Vector3.up * 0.4f, 0.13f, 0.8f, new Color(0.22f, 0.24f, 0.27f));
            Cilindro(e, "Bolardo franja", q + Vector3.up * 0.72f, 0.135f, 0.06f, Color.white);
        }
        // escalones (4) hasta la reja de acceso
        for (int i = 0; i < 4; i++)
        {
            float o = linea + fondo + 0.4f * i + 0.2f, h = 0.15f * (i + 1);
            var a = Lateral(junco, e0 + 3.5f, o);
            var b = Lateral(junco, e1 - 3.5f, o);
            Caja(e, "Escalón", (a + b) / 2 + Vector3.up * (ALTO_BANQUETA + h / 2), new Vector3(0.4f, h, Vector3.Distance(a, b)), rotJ, new Color(0.75f, 0.74f, 0.72f));
        }
        RejaTubos(e, junco, e0 + 4, e1 - 4, linea + fondo + 1.8f, 0);
        // muros gris oscuro que abren en diagonal desde la banqueta hacia los escalones
        foreach (var (da, db) in new[] { (e0, e0 + 3.5f), (e1, e1 - 3.5f) })
        {
            var a = Lateral(junco, da, linea);
            var b = Lateral(junco, db, linea + fondo + 1.8f);
            var dir = b - a;
            Caja(e, "Muro", (a + b) / 2 + Vector3.up * (ALTO_BANQUETA + 0.9f), new Vector3(0.3f, 1.8f, dir.magnitude), Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, muro);
        }
        // muro bajo oscuro que sigue unos metros junto a la banqueta de cada lado
        foreach (var (da, db) in new[] { (e0 - 8, e0), (e1, e1 + 8) })
        {
            var a = Lateral(junco, da, linea);
            var b = Lateral(junco, db, linea);
            var dir = b - a;
            Caja(e, "Muro", (a + b) / 2 + Vector3.up * (ALTO_BANQUETA + 0.9f), new Vector3(0.3f, 1.8f, dir.magnitude), Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, muro);
        }

        // después de la entrada: reja sin carteles con árboles detrás y en la banqueta
        RejaTubos(Grupo(g, "Reja sur"), junco, e1 + 8, D1, linea, 0);
        var arb = Grupo(g, "Árboles");
        int n = 0;
        for (float d = e1 + 6; d < D1; d += 6.5f, n++)
            foreach (float atras in new[] { 4f, 10f })
            {
                int v = (n * 3 + (int)atras) % 5;
                Synty(arb, "Environments/SM_Env_Tree_0" + (v < 3 ? 3 : 1 + v % 2), Lateral(junco, d + (atras > 5 ? 3 : 0), linea + atras),
                    (n * 59 + atras * 23) % 360, new Vector3(3.2f + 0.4f * (v % 3), 2.3f + 0.25f * (v % 2), 3.2f + 0.4f * (v % 3)));
            }
        // árboles de banqueta con arbustos al pie y bancas, a todo lo largo
        for (float d = D0 + 6; d < D1; d += 12, n++)
        {
            if (d > e0 - 4 && d < e1 + 4) continue;
            var q = Lateral(junco, d, banqueta + 1.6f) + Vector3.up * ALTO_BANQUETA;
            Synty(arb, "Environments/SM_Env_Tree_0" + (n % 2 == 0 ? 3 : 1), q, n * 71 % 360, new Vector3(2.2f, 1.8f, 2.2f));
            Caja(arb, "Arbusto", q + Vector3.up * 0.3f, new Vector3(1.6f, 0.6f, 1.6f), n * 30, new Color(0.25f, 0.42f, 0.2f));
            if (n % 3 == 0)
            {
                var bq = Lateral(junco, d + 4, banqueta + 1.6f);
                var haciaCalle = Lateral(junco, d + 4, 0) - bq;
                Synty(arb, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
            }
        }
    }

    // reja perimetral del Tec sobre García Roel, del lado del CIAP: desde donde termina la plaza de la
    // esquina (que queda abierta a la calle) hacia el poniente, al fondo de la banqueta
    static void RejaCiapGarciaRoel(Transform padre)
    {
        var gr = Polilinea(GARCIA_ROEL);
        var oeste = Desde(gr, GR_CRUCES[0], -1);
        var (izq, der) = AnchoLados(0, 3);
        // el CIAP queda del lado de la calle donde está su parte media
        int lado = Vector3.Distance(Lateral(oeste, 100, 15), P(211, 382)) < Vector3.Distance(Lateral(oeste, 100, -15), P(211, 382)) ? 1 : -1;
        float o = lado * ((lado > 0 ? der : izq) + BANQUETA + 0.4f);
        var g = Grupo(padre, "Reja García Roel");
        // la reja de García Roel empieza ya pasando la plaza; de ahí cruza la plaza hasta donde empieza
        // la reja de Junco (la esquina con los contenedores azul y morado queda afuera, abierta a la calle)
        float dInicio = DistanciaSobre(oeste, P(187, 319)), dFin = 175f;
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], 1);
        float lineaJunco = AnchoLados(0, 1).der + BANQUETA + 3.3f;   // la misma de LadoCiapJunco
        var cruce = new Poli();
        foreach (var q in new[] { Lateral(junco, 38f, lineaJunco), P(300, 282), P(271, 292), P(242, 302), P(223, 314), P(206, 323), P(196, 325), Lateral(oeste, dInicio, o) })
        {
            cruce.s.Add(cruce.p.Count == 0 ? 0 : cruce.s[cruce.s.Count - 1] + Vector3.Distance(cruce.p[cruce.p.Count - 1], q));
            cruce.p.Add(q);
        }
        var gc = Grupo(padre, "Reja cruce plaza");
        for (int i = 0; i < cruce.p.Count - 1; i++)
            RejaTubos(gc, cruce, cruce.s[i], cruce.s[i + 1], 0, 0);
        // por tramos rectos, partidos en los quiebres del trazo de García Roel
        var cortes = new List<float> { dInicio };
        for (int i = 1; i < oeste.p.Count - 1; i++)
            if (oeste.s[i] > dInicio && oeste.s[i] < dFin) cortes.Add(oeste.s[i]);
        cortes.Add(dFin);
        for (int i = 0; i < cortes.Count - 1; i++)
            RejaTubos(g, oeste, cortes[i], cortes[i + 1], o, 0);
    }

    // marco de referencia de un tramo recto de la valla: punto de inicio, dirección y normal hacia la calle
    static (Vector3 a, Vector3 t, Vector3 n, float rot) TramoValla(Poli eje, float d0, float d1, float o)
    {
        var a = Lateral(eje, d0, o);
        var t = (Lateral(eje, d1, o) - a).normalized;
        var n = Vector3.Cross(Vector3.up, t);           // a la derecha de t
        var haciaEje = Lateral(eje, d0, 0) - a;
        if (Vector3.Dot(n, haciaEje) < 0) n = -n;
        return (a + Vector3.up * ALTO_BANQUETA, t, n, Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg - 90);
    }

    // muro pintado con triángulos de colores (el mural de la esquina)
    static void MuroPintado(Transform padre, Poli eje, float d0, float d1, float o)
    {
        var (a, t, n, rot) = TramoValla(eje, d0, d1, o);
        float L = d1 - d0, H = 2.7f;
        Caja(padre, "Muro", a + t * L / 2 + Vector3.up * H / 2 - n * 0.15f, new Vector3(L, H, 0.3f), rot, new Color(0.85f, 0.5f, 0.65f));
        var colores = new[] { new Color(0.45f, 0.3f, 0.6f), new Color(0.55f, 0.75f, 0.45f), new Color(0.95f, 0.45f, 0.55f), new Color(0.25f, 0.3f, 0.55f), new Color(0.75f, 0.8f, 0.5f), new Color(0.4f, 0.65f, 0.7f) };
        var frente = a + n * 0.01f;
        int k = 0;
        for (float x = 0; x < L - 0.5f; x += 1.5f, k++)
        {
            float x1 = Mathf.Min(L, x + 2.2f + (k % 3) * 0.6f);
            bool arriba = k % 2 == 0;
            var p0 = frente + t * x + Vector3.up * (arriba ? H : 0);
            var p1 = frente + t * x1 + Vector3.up * (arriba ? H : 0);
            var p2 = frente + t * ((x + x1) / 2 + 0.4f) + Vector3.up * (arriba ? 0.2f : H - 0.2f);
            Triangulo(padre, p0, p1, p2, n, colores[k % colores.Length]);
        }
        Cilindro(padre, "Ojo", frente + t * (L * 0.72f) + Vector3.up * 1.4f, 0.22f, 0.02f, Color.white);
        var ojo = padre.GetChild(padre.childCount - 1);
        ojo.rotation = Quaternion.FromToRotation(Vector3.up, n);
    }

    // triángulo plano visto desde la calle (normal n)
    static void Triangulo(Transform padre, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 n, Color color)
    {
        var m = new Mesh { name = "Triángulo" };
        var lift = n * 0.005f;
        m.SetVertices(new List<Vector3> { p0 + lift, p1 + lift, p2 + lift });
        var cara = Vector3.Cross(p1 - p0, p2 - p0);
        m.SetTriangles(Vector3.Dot(cara, n) >= 0 ? new[] { 0, 1, 2 } : new[] { 0, 2, 1 }, 0);
        m.RecalculateNormals();
        var go = new GameObject("Triángulo");
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = MatColor(color);
        go.isStatic = true;
    }

    // valla de paneles de 3 m (dos filas de lona de colores en un marco gris, malla oscura abajo); regresa dónde termina
    static float Paneles(Transform padre, Poli eje, float d0, int cuantos, float o, (Color arriba, Color abajo)[] colores, (string arriba, string abajo)[] textos)
    {
        const float ANCHO = 3f, BASE = 0.45f, FILA = 1.05f;
        float d1 = d0 + cuantos * ANCHO;
        var (a, t, n, rot) = TramoValla(eje, d0, d1, o);
        var marco = new Color(0.4f, 0.42f, 0.45f);
        Caja(padre, "Malla", a + t * (d1 - d0) / 2 + Vector3.up * BASE / 2, new Vector3(d1 - d0, BASE, 0.04f), rot, new Color(0.2f, 0.21f, 0.23f));
        Caja(padre, "Larguero", a + t * (d1 - d0) / 2 + Vector3.up * (BASE + 2 * FILA + 0.04f), new Vector3(d1 - d0, 0.08f, 0.08f), rot, marco);
        for (int i = 0; i < cuantos; i++)
        {
            var centro = a + t * (i + 0.5f) * ANCHO;
            var (cA, cB) = colores[i % colores.Length];
            Caja(padre, "Panel", centro + Vector3.up * (BASE + FILA * 1.5f), new Vector3(ANCHO - 0.08f, FILA - 0.05f, 0.05f), rot, cA);
            Caja(padre, "Panel", centro + Vector3.up * (BASE + FILA * 0.5f), new Vector3(ANCHO - 0.08f, FILA - 0.05f, 0.05f), rot, cB);
            Caja(padre, "Poste", a + t * i * ANCHO + Vector3.up * (BASE + FILA) - n * 0.05f, new Vector3(0.08f, 2 * FILA + BASE + 0.1f, 0.08f), rot, marco);
            if (textos == null) continue;
            var (txA, txB) = textos[i % textos.Length];
            float giro = Mathf.Atan2(-n.x, -n.z) * Mathf.Rad2Deg;   // TextMesh se lee viendo hacia -n (desde la calle)
            if (txA != "") Texto(padre, txA, centro + Vector3.up * (BASE + FILA * 1.5f) - n * 0.36f, giro, txA.Length > 12 ? 0.32f : 0.42f, Color.white, false);
            if (txB != "") Texto(padre, txB, centro + Vector3.up * (BASE + FILA * 0.5f) - n * 0.36f, giro, txB.Length > 12 ? 0.22f : 0.3f, Color.white, false);
        }
        Caja(padre, "Poste", a + t * cuantos * ANCHO + Vector3.up * (BASE + FILA) - n * 0.05f, new Vector3(0.08f, 2 * FILA + BASE + 0.1f, 0.08f), rot, marco);
        return d1;
    }

    // portón gris de lámina entre dos tramos de valla
    static void Porton(Transform padre, Poli eje, float d0, float d1, float o)
    {
        var (a, t, n, rot) = TramoValla(eje, d0, d1, o);
        float L = d1 - d0;
        Caja(padre, "Portón", a + t * L / 2 + Vector3.up * 1.4f, new Vector3(L - 0.1f, 2.8f, 0.08f), rot, new Color(0.38f, 0.42f, 0.47f));
        Caja(padre, "Portón junta", a + t * L / 2 + Vector3.up * 1.4f + n * 0.05f, new Vector3(0.05f, 2.8f, 0.02f), rot, new Color(0.25f, 0.27f, 0.3f));
    }

    // reja de tubos verticales grises con carteles colgados en la parte de arriba
    static void RejaTubos(Transform padre, Poli eje, float d0, float d1, float o, float largoCarteles = 15, Color? color = null)
    {
        var (a, t, n, rot) = TramoValla(eje, d0, d1, o);
        float L = d1 - d0, H = 2.5f;
        var gris = color ?? new Color(0.62f, 0.63f, 0.65f);
        Caja(padre, "Larguero abajo", a + t * L / 2 + Vector3.up * 0.25f - n * 0.08f, new Vector3(L, 0.06f, 0.06f), rot, gris);
        Caja(padre, "Larguero arriba", a + t * L / 2 + Vector3.up * (H - 0.35f) - n * 0.08f, new Vector3(L, 0.06f, 0.06f), rot, gris);
        for (float x = 0.05f; x < L; x += 0.2f)
            Caja(padre, "Tubo", a + t * x + Vector3.up * H / 2, new Vector3(0.06f, H, 0.06f), rot, gris);
        var carteles = new[] { new Color(0.15f, 0.15f, 0.18f), new Color(0.3f, 0.45f, 0.65f), new Color(0.6f, 0.25f, 0.2f), new Color(0.75f, 0.7f, 0.55f), new Color(0.35f, 0.55f, 0.3f), new Color(0.85f, 0.85f, 0.85f) };
        int k = 0;
        for (float x = 0.9f; x < L - 0.6f && x < largoCarteles; x += 1.3f, k++)
        {
            Caja(padre, "Cartel", a + t * x + Vector3.up * 1.75f + n * 0.05f, new Vector3(0.75f, 1.05f, 0.02f), rot, Color.white);
            Caja(padre, "Cartel imagen", a + t * x + Vector3.up * 1.75f + n * 0.065f, new Vector3(0.65f, 0.9f, 0.01f), rot, carteles[(k * 5) % carteles.Length]);
        }
    }

    // ancho de cada lado de una calle que sale de la intersección c por el acceso a (izquierda, derecha del sentido hacia afuera)
    static (float izq, float der) AnchoLados(int c, int a)
    {
        var carr = CARRILES_CALLE[c][a];
        float cam = a >= 2 ? CAMELLON_GR : CAMELLON_TR[c];
        float der = carr.y > 0 ? cam + carr.y * Corredor3D.ANCHO_CARRIL + ORILLA : ORILLA;
        return (cam + carr.x * Corredor3D.ANCHO_CARRIL + ORILLA, der);
    }

    static Vector3 Lateral(Poli eje, float d, float o)
    {
        var t = (eje.En(d + 3) - eje.En(d - 3)).normalized;
        return eje.En(d) + new Vector3(t.z, 0, -t.x) * o;
    }

    static Vector3 P(float px, float py) => Px(px, py);

    static Transform GrupoEntorno(string nombre)
    {
        var raiz = GameObject.Find("Entorno");
        if (raiz == null)
        {
            raiz = new GameObject("Entorno");
            Undo.RegisterCreatedObjectUndo(raiz, "Entorno");
        }
        var viejo = raiz.transform.Find(nombre);
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);
        var g = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(g, nombre);
        g.transform.SetParent(raiz.transform, false);
        return g.transform;
    }

    static Transform Grupo(Transform padre, string nombre)
    {
        var g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        return g.transform;
    }

    // piso general (debajo del mapa de referencia): se ve al apagar el mapa o en Play sin él
    static void Suelo()
    {
        var raiz = GameObject.Find("Entorno").transform;
        if (raiz.Find("Suelo") != null) return;
        var s = Caja(raiz, "Suelo", new Vector3(290, -0.06f, -60), new Vector3(1500, 0.1f, 900), 0, new Color(0.62f, 0.6f, 0.52f));
        s.isStatic = true;
    }

    static GameObject Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, float rotY, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        go.transform.localScale = tam;
        go.GetComponent<Renderer>().sharedMaterial = MatColor(color);
        go.isStatic = true;
        return go;
    }

    static readonly Dictionary<Color, Material> materialesColor = new();
    static Material MatColor(Color c)
    {
        if (materialesColor.TryGetValue(c, out var m) && m != null) return m;
        m = MatLit($"Entorno {ColorUtility.ToHtmlStringRGB(c)}", c);
        materialesColor[c] = m;
        return m;
    }

    // edificio con franjas de ventanas: un núcleo de vidrio y una losa por piso
    static Transform EdificioFranjas(Transform padre, string nombre, Vector3 centro, float ancho, float fondo, float rotY, int pisos, Color muro, Color vidrio, float altoPiso = 3.6f)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        g.SetPositionAndRotation(centro, Quaternion.Euler(0, rotY, 0));
        float H = pisos * altoPiso;
        Caja(g, "Vidrio", centro + Vector3.up * H / 2, new Vector3(ancho - 0.6f, H, fondo - 0.6f), rotY, vidrio);
        for (int i = 0; i <= pisos; i++)
        {
            float y0 = Mathf.Max(0, i * altoPiso - 0.9f), y1 = i == pisos ? H + 0.8f : i * altoPiso + 1.3f;
            Caja(g, "Piso " + i, centro + Vector3.up * (y0 + y1) / 2, new Vector3(ancho, y1 - y0, fondo), rotY, muro);
        }
        return g;
    }

    // torre redonda con franjas
    static void Torre(Transform padre, string nombre, Vector3 centro, float radio, int pisos, Color muro, Color vidrio, float altoPiso = 3.6f)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        g.position = centro;
        float H = pisos * altoPiso;
        Cilindro(g, "Vidrio", centro + Vector3.up * H / 2, radio - 0.3f, H, vidrio);
        for (int i = 0; i <= pisos; i++)
        {
            float y0 = Mathf.Max(0, i * altoPiso - 0.9f), y1 = i == pisos ? H + 0.8f : i * altoPiso + 1.3f;
            Cilindro(g, "Piso " + i, centro + Vector3.up * (y0 + y1) / 2, radio, y1 - y0, muro);
        }
    }

    static void Cilindro(Transform padre, string nombre, Vector3 pos, float radio, float alto, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(radio * 2, alto / 2, radio * 2);
        go.GetComponent<Renderer>().sharedMaterial = MatColor(color);
        go.isStatic = true;
    }

    // edificio largo que sigue una curva suave por los puntos dados, en tramos de ~10 m
    static void EdificioCurvo(Transform padre, string nombre, Vector3[] puntos, float fondo, int pisos, Color muro, Color vidrio)
    {
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        var curva = new List<Vector3>();
        for (int i = 0; i < puntos.Length - 1; i++)
        {
            var p0 = puntos[Mathf.Max(i - 1, 0)];
            var p1 = puntos[i];
            var p2 = puntos[i + 1];
            var p3 = puntos[Mathf.Min(i + 2, puntos.Length - 1)];
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(p1, p2) / 10));
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)n;
                curva.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t));
            }
        }
        curva.Add(puntos[puntos.Length - 1]);
        for (int i = 0; i < curva.Count - 1; i++)
        {
            var dir = curva[i + 1] - curva[i];
            float rot = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90;
            EdificioFranjas(g, "Tramo " + i, (curva[i] + curva[i + 1]) / 2, dir.magnitude + 0.4f, fondo, rot, pisos, muro, vidrio);
        }
    }

    // local comercial sobre una parte [t0, t1] de la línea de frente: caja, marquesina de color con su nombre
    static void Local(Transform padre, Vector3[] linea, float t0, float t1, float alto, string nombre, Color muro, Color marquesina, Color letras)
    {
        var a = Vector3.Lerp(linea[0], linea[1], t0);
        var b = Vector3.Lerp(linea[0], linea[1], t1);
        var dir = b - a;
        float rot = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90;
        var frente = new Vector3(dir.z, 0, -dir.x).normalized;   // hacia el cruce (a la derecha de la línea)
        float fondo = 12;
        var g = new GameObject(nombre).transform;
        g.SetParent(padre, false);
        Caja(g, "Local", (a + b) / 2 - frente * fondo / 2 + Vector3.up * alto / 2, new Vector3(dir.magnitude, alto, fondo), rot, muro);
        Caja(g, "Marquesina", (a + b) / 2 + frente * 0.25f + Vector3.up * (alto - 1.1f), new Vector3(dir.magnitude, 1.6f, 0.5f), rot, marquesina);
        Caja(g, "Vitrina", (a + b) / 2 + frente * 0.05f + Vector3.up * 1.5f, new Vector3(dir.magnitude * 0.8f, 2.4f, 0.1f), rot, VIDRIO_OSCURO);
        Texto(g, nombre, (a + b) / 2 + frente * 0.55f + Vector3.up * (alto - 1.1f), rot, Mathf.Min(1.1f, dir.magnitude * 0.85f / (nombre.Length * 0.62f)), letras, false);
    }

    // tam = alto de las letras en metros
    static void Texto(Transform padre, string texto, Vector3 pos, float rotY, float tam, Color color, bool dosCaras)
    {
        foreach (float extra in dosCaras ? new[] { 0f, 180f } : new[] { 0f })
        {
            var go = new GameObject("Letrero " + texto);
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY + extra, 0));
            var tm = go.AddComponent<TextMesh>();
            tm.text = texto;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = tam / 6.4f;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            go.transform.position += go.transform.forward * -0.42f;
        }
    }

    // contenedor marítimo pintado (los de la plaza del CIAP)
    static void Contenedor(Transform padre, Vector3 pos, float rotY, Color color, Color mural)
    {
        var g = new GameObject("Contenedor").transform;
        g.SetParent(padre, false);
        Caja(g, "Caja", pos + Vector3.up * 1.3f, new Vector3(6.1f, 2.6f, 2.45f), rotY, color);
        var r = Quaternion.Euler(0, rotY, 0);
        Caja(g, "Mural", pos + Vector3.up * 1.4f + r * new Vector3(0.8f, 0, 1.24f), new Vector3(2.4f, 1.6f, 0.05f), rotY, mural);
        Caja(g, "Mural", pos + Vector3.up * 1.4f + r * new Vector3(-1.2f, 0, -1.24f), new Vector3(2.4f, 1.6f, 0.05f), rotY, mural);
    }

    static void Arboles(Transform padre, Vector3[] posiciones)
    {
        int k = 0;
        foreach (var p in posiciones)
        {
            k++;
            Synty(padre, "Environments/SM_Env_Tree_0" + (1 + k % 3), p, k * 67 % 360, Vector3.one * (1.6f + 0.25f * (k % 3)));
        }
    }

    static void Fila(Transform padre, string prefab, Vector3 a, Vector3 b, float paso, Vector3 escala, float rotExtra = 0)
    {
        var dir = b - a;
        float rot = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + rotExtra;
        for (float d = 0; d <= dir.magnitude; d += paso)
            Synty(padre, prefab, a + dir.normalized * d, rot, escala);
    }

    static GameObject Synty(Transform padre, string prefab, Vector3 pos, float rotY, Vector3 escala)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(SYNTY_PROPS + prefab + ".prefab");
        if (p == null) { Debug.LogWarning("No está " + prefab); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(p, padre);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        go.transform.localScale = escala;
        go.isStatic = true;
        return go;
    }

    // polígono plano (convexo o casi) a la altura y: pasto, plazas, estacionamientos
    static void Poligono(Transform padre, string nombre, Vector3[] puntos, float y, Color color)
    {
        var m = new Mesh();
        var v = new List<Vector3>();
        var centro = Vector3.zero;
        foreach (var p in puntos) centro += p;
        centro /= puntos.Length;
        v.Add(centro + Vector3.up * y);
        foreach (var p in puntos) v.Add(p + Vector3.up * y);
        var t = new List<int>();
        for (int i = 0; i < puntos.Length; i++)
        {
            int a = 1 + i, b = 1 + (i + 1) % puntos.Length;
            // que la cara vea hacia arriba sin importar el orden de los puntos
            var n = Vector3.Cross(v[a] - v[0], v[b] - v[0]);
            if (n.y >= 0) t.AddRange(new[] { 0, a, b }); else t.AddRange(new[] { 0, b, a });
        }
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        m.name = nombre;
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = MatColor(color);
        go.isStatic = true;
    }
}
