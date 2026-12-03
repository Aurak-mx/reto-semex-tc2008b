// Estacionamiento E1 del Tec (fotos de Street View en Junco de la Vega y García Roel): un
// "rectángulo curveado" de pisos de estacionamiento abiertos que va de Junco de la Vega (al
// terminar la valla de la esquina este de A) hasta García Roel, a la altura de Nogales.
// - Pisos abiertos: franjas de concreto (pretiles) con el interior oscuro entre ellas y columnas.
// - En la esquina del lado de García Roel de cada extremo, un bloque macizo con ventanas cuadradas.
// - Arriba, una cubierta de lámina sobre estructura de acero.
// - Accesos con portón, arco azul de altura máxima y letrero "Estacionamiento E1".
// - Sobre García Roel, reja de tubos y jardín con árboles entre la banqueta y el edificio.
// El edificio se arma como mallas (una por color) guardadas en Assets/Modelos/E1.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class EscenaFinal
{
    const float E1_DESDE = 119.5f;   // distancia sobre Junco (desde el cruce A) donde empieza la fachada de E1
    const float E1_ANCHO = 60f;      // fachada a Junco
    const float E1_PISO = 3.2f;
    const int E1_PISOS = 6;
    const string MODELOS_E1 = "Assets/Modelos/E1";

    static readonly Color CONCRETO_E1 = new(0.8f, 0.79f, 0.76f);
    static readonly Color CONCRETO_E1_BAJO = new(0.72f, 0.71f, 0.68f);
    static readonly Color INTERIOR_E1 = new(0.16f, 0.17f, 0.19f);
    static readonly Color VENTANA_E1 = new(0.1f, 0.11f, 0.13f);
    static readonly Color ACERO = new(0.33f, 0.35f, 0.4f);
    static readonly Color AZUL_E1 = new(0.1f, 0.3f, 0.75f);
    static readonly Color PORTON = new(0.42f, 0.43f, 0.45f);

    // banqueta + franja de adoquín de Junco: ahí va la línea de la valla y la fachada de E1
    static float LineaValla() => AnchoLados(0, 1).izq + BANQUETA + 4.8f;
    static float OrillaGRSur() => AnchoLados(0, 2).der + BANQUETA;   // paramento sur de García Roel este

    // Esquina cerrada entre García Roel este (lado sur) y Junco sur (lado este): punto donde la línea
    // a oGR de García Roel (positivo = al sur) cruza la línea a oJ de Junco (hacia el este).
    static Vector3 EsquinaJG(float oGR, float oJ)
    {
        var gr = Desde(Polilinea(GARCIA_ROEL), GR_CRUCES[0], 1);
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], 1);
        float dg = 30, dj = 30;
        var x = Vector3.zero;
        for (int i = 0; i < 4; i++)
        {
            var p = Lateral(gr, dg, oGR);
            var t = gr.En(dg + 2) - gr.En(dg - 2);
            x = Cruce(p, t, Lateral(junco, dj - 5, -oJ), Lateral(junco, dj + 5, -oJ));
            dg = Mathf.Max(3, Proyeccion(gr, x).d);
            dj = Mathf.Max(3, Proyeccion(junco, x).d);
        }
        return x;
    }

    [MenuItem("SEMEX/Final/6. Estacionamiento E1")]
    public static void EntornoE1()
    {
        if (!AbrirEscena()) return;
        var g = GrupoEntorno("E1 (estacionamiento)");
        mallas = new Dictionary<Color, List<(Vector3[] v, Vector3 n)>>();

        // ---------------------------------------------------------------- forma: rectángulo curveado entre las dos calles
        // Dos fachadas rectas (a Junco y a García Roel, paralelas a cada calle) y dos fachadas largas
        // curvas (orilla noroeste y sureste, del mapa de referencia). Cada sección transversal es la
        // recta entre los puntos correspondientes de las dos orillas.
        var junco = Desde(Polilinea(TRANSVERSALES[0]), TR_CRUCE[0], 1);
        var gr = Polilinea(GARCIA_ROEL);
        var grEste = Desde(gr, GR_CRUCES[0], 1);
        float W = E1_ANCHO;
        float orilla = AnchoLados(0, 2).der + BANQUETA;     // borde de atrás de la banqueta sur de García Roel
        const float PLAZA_GR = 4f;                          // banqueta extra (adoquín) entre García Roel y la fachada
        // Banda de ancho casi constante (~55-65 m) que se va doblando hacia el norte: la orilla SE va
        // pegada al camino interno del campus (junto a Grupo 30 Scout) y la NO es paralela a ella.
        // La fachada a García Roel va de pasando Nogales hasta el camino junto al Hotel chn.
        var jNO = Lateral(junco, E1_DESDE, -(LineaValla() + 0.5f));
        var jSE = Lateral(junco, E1_DESDE + W, -(LineaValla() + 0.5f));
        var gNO = Lateral(grEste, DistanciaSobre(grEste, P(742, 136)), orilla + PLAZA_GR);
        var gSE = Lateral(grEste, DistanciaSobre(grEste, P(890, 125)), orilla + PLAZA_GR);
        var orillaNO = new[] { jNO, P(583, 318), P(636, 282), P(677, 247), P(710, 209), gNO };
        var orillaSE = new[] { jSE, P(659, 415), P(721, 368), P(783, 309), P(836, 250), P(866, 209), gSE };
        const int N = 70;
        var no = Remuestrear(orillaNO, N);
        var se = Remuestrear(orillaSE, N);
        var eje = new List<Vector3>();
        var der = new List<Vector3>();      // de la orilla NO a la SE
        var esc = new List<float>();        // ancho real / W
        var sNO = new List<float>();
        var nNO = new List<Vector3>();      // normal hacia afuera de la fachada larga NO
        for (int i = 0; i < N; i++)
        {
            eje.Add((no[i] + se[i]) / 2);
            der.Add((se[i] - no[i]).normalized);
            esc.Add(Vector3.Distance(no[i], se[i]) / W);
            sNO.Add(i == 0 ? 0 : sNO[i - 1] + Vector3.Distance(no[i - 1], no[i]));
            var t = (no[Mathf.Min(i + 1, N - 1)] - no[Mathf.Max(i - 1, 0)]).normalized;
            var n = new Vector3(t.z, 0, -t.x);
            nNO.Add(Vector3.Dot(n, der[i]) > 0 ? -n : n);
        }
        int ultimo = N - 1;
        int IndiceNO(float d) { int i = 0; while (i < ultimo && sNO[i] < d) i++; return i; }
        // x metros desde la orilla NO sobre la sección i (para las fachadas de los extremos)
        Vector3 EnCara(int i, float x) => no[i] + der[i] * x;
        // desplazamiento desde el eje (escalado al ancho de cada sección) para "x metros desde la orilla NO"
        float O(float x) => x - W / 2;
        var tIni = Vector3.Cross(der[0], Vector3.up).normalized;            // hacia adentro desde Junco
        if (Vector3.Dot(tIni, eje[1] - eje[0]) < 0) tIni = -tIni;
        var tFin = Vector3.Cross(der[ultimo], Vector3.up).normalized;       // hacia García Roel
        if (Vector3.Dot(tFin, eje[ultimo] - eje[ultimo - 1]) < 0) tFin = -tFin;

        // ---------------------------------------------------------------- volumen
        float H = E1_PISOS * E1_PISO;
        const float BLOQUE_JUNCO = 18f, BLOQUE_GR = 20f;      // largo de los bloques de ventanas sobre la fachada NO
        const float ANCHO_BLOQUE = 24f;
        int iB0 = IndiceNO(BLOQUE_JUNCO), iB1 = IndiceNO(sNO[ultimo] - BLOQUE_GR);
        // interior oscuro de los pisos abiertos y franjas (pretiles + losas) por piso
        Barrido(INTERIOR_E1, eje, der, esc, 1, ultimo - 1, -W / 2 + 1.1f, W / 2 - 1.1f, 0, H + 0.4f);   // un poco hacia adentro de las fachadas
        Barrido(CONCRETO_E1_BAJO, eje, der, esc, 0, ultimo, -W / 2, W / 2, 0, 2.3f);
        for (int p = 1; p <= E1_PISOS; p++)
            Barrido(CONCRETO_E1, eje, der, esc, 0, ultimo, -W / 2, W / 2, p * E1_PISO - 0.3f, p * E1_PISO + 1.05f);
        // columnas en las dos fachadas largas
        for (int i = 2; i < ultimo - 1; i += 3)
        {
            var rot = Quaternion.LookRotation(der[i]);
            foreach (var q in new[] { no[i] + der[i] * 0.4f, se[i] - der[i] * 0.4f })
                CajaM(CONCRETO_E1, q + Vector3.up * H / 2, new Vector3(0.7f, H, 0.7f), rot);
        }
        // bloques macizos con ventanas cuadradas, en la esquina NO de cada extremo
        Barrido(CONCRETO_E1, eje, der, esc, 0, iB0, O(0), O(ANCHO_BLOQUE), 0, H + 1.4f);
        Barrido(CONCRETO_E1, eje, der, esc, iB1, ultimo, O(0), O(ANCHO_BLOQUE), 0, H + 1.4f);
        float bloqueGR = ANCHO_BLOQUE * esc[ultimo];
        for (int fila = 0; fila < E1_PISOS; fila++)
        {
            float y = fila == 0 ? 1.6f : 4.4f + (fila - 1) * E1_PISO;
            // fachada a Junco y fachada a García Roel (abajo no donde están los portones)
            for (float x = 2.2f; x < ANCHO_BLOQUE - 1; x += 3.3f)
            {
                if (fila == 0 && x > 5.5f && x < 13.5f) continue;
                CajaM(VENTANA_E1, EnCara(0, x) + Vector3.up * y - tIni * 0.02f, new Vector3(1.5f, 1.5f, 0.1f), Quaternion.LookRotation(tIni));
            }
            for (float x = 2.2f; x < bloqueGR - 1; x += 3.3f)
            {
                if (fila == 0 && x > 6.5f && x < 14.5f) continue;
                CajaM(VENTANA_E1, EnCara(ultimo, x) + Vector3.up * y + tFin * 0.02f, new Vector3(1.5f, 1.5f, 0.1f), Quaternion.LookRotation(tFin));
            }
            // fachada larga NO, sobre los bloques
            foreach (var (d0, d1) in new[] { (0f, BLOQUE_JUNCO), (sNO[ultimo] - BLOQUE_GR, sNO[ultimo]) })
                for (float d = d0 + 2.2f; d < d1 - 1; d += 3.3f)
                {
                    int i = IndiceNO(d);
                    CajaM(VENTANA_E1, no[i] + nNO[i] * 0.02f + Vector3.up * y, new Vector3(1.5f, 1.5f, 0.1f), Quaternion.LookRotation(nNO[i]));
                }
        }
        // cubierta de lámina sobre columnas de acero
        float yCubierta = H + 4.2f;
        Barrido(ACERO, eje, der, esc, 0, ultimo, -W / 2 - 1.5f, W / 2 + 1.5f, yCubierta, yCubierta + 0.35f);
        for (int i = 3; i < ultimo - 1; i += 7)
        {
            float w = esc[i] * W;
            foreach (float x in new[] { 4f, w / 2, w - 4 })
                CajaM(ACERO, EnCara(i, x) + Vector3.up * (H + 1 + (yCubierta - H - 1) / 2), new Vector3(0.35f, yCubierta - H - 1, 0.35f), Quaternion.LookRotation(der[i]));
            // armadura: viga a lo ancho bajo la cubierta
            CajaM(ACERO, eje[i] + Vector3.up * (yCubierta - 0.5f), new Vector3(w + 2, 0.6f, 0.25f), Quaternion.LookRotation(Vector3.Cross(der[i], Vector3.up)));
        }

        // ---------------------------------------------------------------- accesos y letreros
        var det = Grupo(g, "Detalles");
        // fachada a Junco: portón de SALIDA en el bloque, entrada de autos en la parte abierta, conos naranjas
        PortonE1(det, EnCara(0, 9), -tIni, der[0], 0, 6f, "SALIDA 2.20 m");
        Acceso(det, EnCara(0, 33), -tIni, der[0], 0, 7.5f, "SALIDA 2.20 m");
        for (float x = ANCHO_BLOQUE + 1; x < 29; x += 0.8f)
            Synty(det, "Props/SM_Prop_Cone_01", EnCara(0, x) - tIni * 0.6f, x * 40, Vector3.one);
        // fachada a García Roel (fotos de 73 García Roel), de oeste a este: portón de ENTRADA en el
        // bloque de ventanas, caseta azul, ENTRADA con arco azul y SALIDA bajo los pisos abiertos
        var accesosGR = new[] { (10.5f, 6f), (33f, 7.5f), (47f, 7.5f) };
        PortonE1(det, EnCara(ultimo, accesosGR[0].Item1), tFin, der[ultimo], 0, accesosGR[0].Item2, "ENTRADA 2.20 m");
        Acceso(det, EnCara(ultimo, accesosGR[1].Item1), tFin, der[ultimo], 0, accesosGR[1].Item2, "ENTRADA 2.20 m");
        Acceso(det, EnCara(ultimo, accesosGR[2].Item1), tFin, der[ultimo], 0, accesosGR[2].Item2, "SALIDA 2.20 m");
        var caseta = EnCara(ultimo, bloqueGR - 2) + tFin * 2.2f;
        CajaM(AZUL_E1, caseta + Vector3.up * 1.3f, new Vector3(2.6f, 2.6f, 2.2f), Quaternion.LookRotation(tFin));
        CajaM(VIDRIO, caseta + Vector3.up * 1.7f + tFin * 1.12f, new Vector3(1.8f, 0.9f, 0.05f), Quaternion.LookRotation(tFin));
        CajaM(Color.white, caseta + Vector3.up * 2.7f, new Vector3(3f, 0.2f, 2.6f), Quaternion.LookRotation(tFin));
        // banqueta ancha de adoquín frente a la fachada y rampas de concreto de cada acceso hasta la calle
        var plaza = new Color(0.62f, 0.62f, 0.62f);
        float yPlaza = ALTO_BANQUETA + 0.005f;
        float dNO = DistanciaSobre(grEste, gNO) - 3, dSE = DistanciaSobre(grEste, gSE) + 3;
        for (float d = dNO; d < dSE; d += 2)
        {
            float d2 = Mathf.Min(d + 2, dSE);
            Quad(plaza, Lateral(grEste, d, orilla) + Vector3.up * yPlaza, Lateral(grEste, d2, orilla) + Vector3.up * yPlaza,
                Lateral(grEste, d2, orilla + PLAZA_GR + 0.3f) + Vector3.up * yPlaza, Lateral(grEste, d, orilla + PLAZA_GR + 0.3f) + Vector3.up * yPlaza, Vector3.up);
        }
        var dRampas = new List<(float d, float ancho)>();
        foreach (var (x, ancho) in accesosGR)
        {
            float d = DistanciaSobre(grEste, EnCara(ultimo, x));
            dRampas.Add((d, ancho));
            float y = ALTO_BANQUETA + 0.015f;
            Quad(new Color(0.55f, 0.55f, 0.53f), Lateral(grEste, d - ancho / 2, orilla - BANQUETA - 0.2f) + Vector3.up * y, Lateral(grEste, d + ancho / 2, orilla - BANQUETA - 0.2f) + Vector3.up * y,
                Lateral(grEste, d + ancho / 2, orilla + PLAZA_GR + 0.3f) + Vector3.up * y, Lateral(grEste, d - ancho / 2, orilla + PLAZA_GR + 0.3f) + Vector3.up * y, Vector3.up);
            // guarniciones amarillas a los lados de la rampa
            foreach (float lado in new[] { -1f, 1f })
            {
                var a = Lateral(grEste, d + lado * ancho / 2, orilla - BANQUETA);
                var b = Lateral(grEste, d + lado * ancho / 2, orilla + PLAZA_GR);
                CajaM(new Color(0.95f, 0.65f, 0.1f), (a + b) / 2 + Vector3.up * (ALTO_BANQUETA + 0.08f), new Vector3(0.25f, 0.16f, Vector3.Distance(a, b)), Quaternion.LookRotation(b - a));
            }
        }
        // bolardos negros en la orilla de la banqueta, fuera de las rampas
        for (float d = dNO; d < dSE; d += 2.2f)
        {
            bool enRampa = false;
            foreach (var (dr, ancho) in dRampas)
                if (Mathf.Abs(d - dr) < ancho / 2 + 0.8f) enRampa = true;
            if (enRampa) continue;
            CajaM(new Color(0.12f, 0.12f, 0.13f), Lateral(grEste, d, orilla - BANQUETA + 0.5f) + Vector3.up * (ALTO_BANQUETA + 0.45f), new Vector3(0.22f, 0.9f, 0.22f), Quaternion.identity);
        }
        // letrero "Estacionamiento E1" en la fachada larga NO (se ve desde Nogales)
        {
            int i = IndiceNO(sNO[ultimo] * 0.55f);
            Letrero(det, no[i] + nNO[i] * 0.05f + Vector3.up * (E1_PISO + 0.4f), nNO[i]);
        }

        // ---------------------------------------------------------------- García Roel, de Junco de la Vega hasta E1
        GarciaRoelSurE1(g, grEste, orilla, dNO - 1);
        GarciaRoelE1aC(g, grEste, orilla);
        EstacionamientoEstadio(g, grEste);
        EstadioBorregos(g, grEste);
        EsquinaNogales(g, grEste);
        ColoniasC(g);
        EsquinaAhuehuetes(g);
        ColoniaCipreses(g);

        GuardarMallasE1(g);
        Suelo();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"E1 listo: fachada NO de {sNO[ultimo]:F0} m, {E1_PISOS} pisos");
    }

    // Lado sur de García Roel desde la esquina con Junco de la Vega hasta la esquina NO de E1 (fotos de Street View):
    // banqueta de adoquín en damero con árboles en cajete y bancas; una franja de plantas y luego la cerca:
    // listones grises junto a la esquina, después paneles pintados del Tec (con jardinera elevada de piedra
    // enfrente) y otra vez listones hasta E1. Detrás, pasto y muchos árboles. Los edificios de atrás no se hacen.
    static void GarciaRoelSurE1(Transform g, Poli gr, float orilla, float dFin)
    {
        var raiz = Grupo(g, "García Roel sur (Junco a E1)");
        float oF = orilla + 4f;                 // línea de la cerca
        const float D0 = 20f;
        float v1 = gr.s[1], v2 = gr.s[2];       // quiebres del trazo (en el cruce de Ahuehuetes/Nogales)
        float p0 = v1, p1 = v2 - 3;             // tramo de paneles con jardinera
        var tierra = new Color(0.4f, 0.32f, 0.26f);
        var piedra = new Color(0.72f, 0.7f, 0.62f);

        // banqueta en damero (por tramo recto) y piso de la franja de plantas / pasto de atrás
        var piso = Grupo(raiz, "Piso");
        float oJ = AnchoLados(0, 1).izq, linea = LineaValla();
        var X = EsquinaJG(orilla - BANQUETA, oJ);          // guarniciones
        var K = EsquinaJG(orilla, oJ + BANQUETA);          // paramentos (fondo de las dos banquetas)
        var KV = EsquinaJG(orilla, linea);                 // paramento de García Roel con la valla de Junco
        var F = EsquinaJG(oF, linea);                      // esquina de la cerca con la valla
        var F2 = EsquinaJG(oF + 16, linea);
        float dX = Proyeccion(gr, X).d, dF = Proyeccion(gr, F).d;
        bool primero = true;
        foreach (var (a, b) in Tramos(gr, dX, dFin))
        {
            var q0 = primero ? X : Lateral(gr, a, orilla - BANQUETA);
            var q3 = primero ? K : Lateral(gr, a, orilla);
            primero = false;
            Damero(piso, "Banqueta", new[] { q0, Lateral(gr, b, orilla - BANQUETA), Lateral(gr, b, orilla), q3 }, gr, (a + b) / 2);
        }
        // tierra y pasto de la punta: empiezan en la valla de Junco (antes va su franja de adoquín)
        float dIni = Mathf.Ceil(Mathf.Max(Proyeccion(gr, KV).d, Proyeccion(gr, F).d, Proyeccion(gr, F2).d) / 2f) * 2f;
        Quad(tierra, KV + Vector3.up * 0.03f, Lateral(gr, dIni, orilla) + Vector3.up * 0.03f, Lateral(gr, dIni, oF) + Vector3.up * 0.03f, F + Vector3.up * 0.03f, Vector3.up);
        Quad(PASTO, F + Vector3.up * 0.02f, Lateral(gr, dIni, oF) + Vector3.up * 0.02f, Lateral(gr, dIni, oF + 16) + Vector3.up * 0.02f, F2 + Vector3.up * 0.02f, Vector3.up);
        for (float d = dIni; d < dFin; d += 2)
        {
            float d2 = Mathf.Min(d + 2, dFin);
            bool jardinera = d >= p0 && d2 <= p1;
            float y = jardinera ? 0.6f : 0.03f;
            Quad(tierra, Lateral(gr, d, orilla) + Vector3.up * y, Lateral(gr, d2, orilla) + Vector3.up * y, Lateral(gr, d2, oF) + Vector3.up * y, Lateral(gr, d, oF) + Vector3.up * y, Vector3.up);
            Quad(PASTO, Lateral(gr, d, oF) + Vector3.up * 0.02f, Lateral(gr, d2, oF) + Vector3.up * 0.02f, Lateral(gr, d2, oF + 16) + Vector3.up * 0.02f, Lateral(gr, d, oF + 16) + Vector3.up * 0.02f, Vector3.up);
        }
        // jardinera elevada: muro bajo de piedra al frente y en los extremos
        {
            var (a, t, n, rot) = TramoValla(gr, p0, p1, orilla + 0.2f);
            Caja(raiz, "Muro de piedra", a + t * (p1 - p0) / 2 + Vector3.up * 0.25f, new Vector3(p1 - p0, 0.7f, 0.35f), rot, piedra);
            foreach (float d in new[] { p0, p1 })
            {
                var q0 = Lateral(gr, d, orilla);
                var q1 = Lateral(gr, d, oF);
                var dir = q1 - q0;
                Caja(raiz, "Muro de piedra", (q0 + q1) / 2 + Vector3.up * 0.3f, new Vector3(0.35f, 0.6f, dir.magnitude), Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + 90, piedra);
            }
        }

        // cerca
        var cerca = Grupo(raiz, "Cerca");
        RejaListones(cerca, gr, dF, p0, oF);
        var colores = new[] {
            (new Color(0.85f, 0.88f, 0.9f), new Color(0.75f, 0.85f, 0.8f)), (new Color(0.95f, 0.85f, 0.45f), new Color(0.6f, 0.8f, 0.75f)),
            (new Color(0.88f, 0.9f, 0.92f), new Color(0.88f, 0.9f, 0.92f)), (new Color(0.95f, 0.75f, 0.45f), new Color(0.45f, 0.65f, 0.8f)),
            (new Color(0.25f, 0.55f, 0.85f), new Color(0.2f, 0.45f, 0.8f)), (new Color(0.9f, 0.92f, 0.85f), new Color(0.95f, 0.9f, 0.7f)) };
        Paneles(cerca, gr, p0, Mathf.FloorToInt((p1 - p0) / 3f), oF, colores, null);
        RejaListones(cerca, gr, p0 + Mathf.FloorToInt((p1 - p0) / 3f) * 3f, dFin, oF);

        // plantas: setos frente a los listones, matas sueltas en la jardinera
        var plantas = Grupo(raiz, "Plantas");
        int k = 0;
        for (float d = dF + 1; d < dFin - 1; d += 1.8f, k++)
        {
            bool jardinera = d > p0 && d < p1;
            if (jardinera && k % 5 != 0) continue;
            float o = oF - 0.9f - (k % 3) * 0.5f;
            var q = Lateral(gr, d, o) + Vector3.up * (jardinera ? 0.6f : 0);
            Caja(plantas, "Arbusto", q + Vector3.up * 0.4f, new Vector3(1.8f, 0.8f + 0.2f * (k % 2), 1.3f), k * 23 % 360, new Color(0.2f + 0.03f * (k % 3), 0.4f, 0.18f));
        }

        // árboles: en cajete junto a la guarnición, en la jardinera y dos filas detrás de la cerca; bancas
        var arb = Grupo(raiz, "Árboles");
        int m = 0;
        float dArb = Proyeccion(gr, EsquinaJG(orilla - BANQUETA + 0.9f, oJ + 1.5f)).d;
        for (float d = D0 - 4; d < dFin; d += 9, m++)
        {
            if (d < dArb) continue;
            var q = Lateral(gr, d, orilla - BANQUETA + 0.9f) + Vector3.up * ALTO_BANQUETA;
            Caja(arb, "Cajete", q + Vector3.up * 0.15f, new Vector3(1.6f, 0.3f, 1.4f), 0, new Color(0.25f, 0.42f, 0.2f));
            Synty(arb, "Environments/SM_Env_Tree_0" + (m % 3 == 0 ? 1 : 3), q, m * 59 % 360, new Vector3(2.3f + 0.3f * (m % 2), 2.1f, 2.3f + 0.3f * (m % 2)));
            if (m % 3 == 1)
            {
                var bq = Lateral(gr, d + 4, orilla - 0.6f);
                var haciaCalle = Lateral(gr, d + 4, 0) - bq;
                Synty(arb, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
            }
        }
        for (float d = p0 + 5; d < p1 - 3; d += 11)
            Synty(arb, "Environments/SM_Env_Tree_03", Lateral(gr, d, orilla + 2.2f) + Vector3.up * 0.6f, d * 17 % 360, new Vector3(2.8f, 2.3f, 2.8f));
        // una fila detrás de la cerca (alternando el fondo), sin encimarse con los de la valla de Junco
        var yaHay = new List<Vector3>();
        var vallaJ = GameObject.Find("Entorno/Intersección A/Esquina este (valla Junco)/Árboles");
        if (vallaJ != null) foreach (Transform a in vallaJ.transform) yaHay.Add(a.position);
        m = 0;
        for (float d = D0 + 6; d < dFin - 2; d += 11, m++)
        {
            float atras = m % 2 == 0 ? 5f : 10f;
            var q = Lateral(gr, d, oF + atras);
            bool ocupado = d < Proyeccion(gr, EsquinaJG(oF + atras, linea + 3)).d;   // del lado de la calle de la valla
            foreach (var y in yaHay) if (Vector3.Distance(y, q) < 9) { ocupado = true; break; }
            if (ocupado) continue;
            int v = (m * 3 + (int)atras) % 5;
            Synty(arb, "Environments/SM_Env_Tree_0" + (v < 3 ? 3 : 1 + v % 2), q,
                (m * 41 + atras * 29) % 360, new Vector3(2.6f + 0.3f * (v % 3), 2.2f + 0.2f * (v % 2), 2.6f + 0.3f * (v % 3)));
        }
    }

    // tramos rectos de una polilínea entre d0 y d1 (partidos en sus vértices)
    static List<(float a, float b)> Tramos(Poli eje, float d0, float d1)
    {
        var r = new List<(float, float)>();
        for (int i = 0; i < eje.p.Count - 1; i++)
        {
            float a = Mathf.Max(d0, eje.s[i]), b = Mathf.Min(d1, eje.s[i + 1]);
            if (b - a > 0.3f) r.Add((a, b));
        }
        return r;
    }

    // cerca de listones verticales grises
    static void RejaListones(Transform padre, Poli eje, float d0, float d1, float o)
    {
        var gris = new Color(0.7f, 0.71f, 0.72f);
        foreach (var (a, b) in Tramos(eje, d0, d1))
        {
            var (p0, t, _, rot) = TramoValla(eje, a, b, o);
            float L = b - a;
            Caja(padre, "Larguero", p0 + t * L / 2 + Vector3.up * 0.2f, new Vector3(L, 0.08f, 0.06f), rot, gris * 0.85f);
            Caja(padre, "Larguero", p0 + t * L / 2 + Vector3.up * 2.1f, new Vector3(L, 0.08f, 0.06f), rot, gris * 0.85f);
            for (float x = 0.06f; x < L; x += 0.2f)
                Caja(padre, "Listón", p0 + t * x + Vector3.up * 1.2f, new Vector3(0.11f, 2.4f, 0.04f), rot, gris);
        }
    }

    // curva suave (Catmull-Rom) por los puntos de control, remuestreada en n puntos a igual distancia
    static List<Vector3> Remuestrear(Vector3[] control, int n)
    {
        var fina = new List<Vector3>();
        for (int i = 0; i < control.Length - 1; i++)
        {
            var p0 = control[Mathf.Max(i - 1, 0)];
            var p1 = control[i];
            var p2 = control[i + 1];
            var p3 = control[Mathf.Min(i + 2, control.Length - 1)];
            int m = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(p1, p2) / 0.5f));
            for (int k = 0; k < m; k++)
            {
                float t = k / (float)m;
                fina.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t));
            }
        }
        fina.Add(control[control.Length - 1]);
        var acum = new List<float> { 0 };
        for (int i = 1; i < fina.Count; i++) acum.Add(acum[i - 1] + Vector3.Distance(fina[i - 1], fina[i]));
        var r = new List<Vector3>();
        int j = 0;
        for (int k = 0; k < n; k++)
        {
            float d = acum[acum.Count - 1] * k / (n - 1);
            while (j < fina.Count - 2 && acum[j + 1] < d) j++;
            r.Add(Vector3.Lerp(fina[j], fina[j + 1], Mathf.InverseLerp(acum[j], acum[j + 1], d)));
        }
        return r;
    }

    // d sobre el eje donde queda más cerca el punto q
    static float DistanciaSobre(Poli eje, Vector3 q)
    {
        float mejor = 0, dist = float.MaxValue;
        for (float d = 0; d <= eje.Largo; d += 0.5f)
        {
            float x = Vector3.Distance(eje.En(d), q);
            if (x < dist) { dist = x; mejor = d; }
        }
        return mejor;
    }

    // portón de lámina en una fachada (afuera = normal de la fachada, o = desplazamiento lateral del centro)
    static void PortonE1(Transform padre, Vector3 centroFachada, Vector3 afuera, Vector3 der, float o, float ancho, string letrero)
    {
        var p = centroFachada + der * o + afuera * 0.06f;
        var rot = Quaternion.LookRotation(afuera);
        CajaM(PORTON, p + Vector3.up * 1.6f, new Vector3(ancho, 3.2f, 0.1f), rot);
        for (float y = 0.2f; y < 3.2f; y += 0.25f)
            CajaM(new Color(0.34f, 0.35f, 0.37f), p + Vector3.up * y + afuera * 0.06f, new Vector3(ancho, 0.04f, 0.02f), rot);
        CartelAzul(padre, p + Vector3.up * 3.55f, afuera, letrero);
    }

    // entrada abierta de autos con arco azul (gálibo) al frente
    static void Acceso(Transform padre, Vector3 centroFachada, Vector3 afuera, Vector3 der, float o, float ancho, string letrero)
    {
        var p = centroFachada + der * o;
        var rot = Quaternion.LookRotation(afuera);
        CajaM(new Color(0.06f, 0.06f, 0.07f), p + Vector3.up * 1.4f + afuera * 0.05f, new Vector3(ancho, 2.8f, 0.1f), rot);
        var arco = p + afuera * 2.5f;
        foreach (float lado in new[] { -1f, 1f })
        {
            var poste = arco + der * lado * (ancho / 2 + 0.4f);
            CajaM(AZUL_E1, poste + Vector3.up * 1.6f, new Vector3(0.22f, 3.2f, 0.22f), rot);
            for (float y = 0.15f; y < 1.4f; y += 0.4f)   // franjas amarillas y negras abajo
                CajaM(new Color(0.95f, 0.8f, 0.1f), poste + Vector3.up * y, new Vector3(0.24f, 0.2f, 0.24f), rot);
        }
        CajaM(AZUL_E1, arco + Vector3.up * 3.2f, new Vector3(ancho + 1.0f, 0.22f, 0.22f), rot);
        CartelAzul(padre, p + Vector3.up * 3.3f + afuera * 0.1f, afuera, letrero);
        Letrero(padre, p + Vector3.up * 4.4f + afuera * 0.1f + der * 1.5f, afuera);
    }

    static void CartelAzul(Transform padre, Vector3 pos, Vector3 afuera, string texto)
    {
        CajaM(AZUL_E1, pos, new Vector3(2.4f, 0.4f, 0.05f), Quaternion.LookRotation(afuera));
        Texto(padre, texto, pos + afuera * (0.06f - 0.42f), Mathf.Atan2(-afuera.x, -afuera.z) * Mathf.Rad2Deg, 0.22f, Color.white, false);
    }

    // "Estacionamiento | E1": placa gris con el cuadro azul
    static void Letrero(Transform padre, Vector3 pos, Vector3 afuera)
    {
        var rot = Quaternion.LookRotation(afuera);
        var lado = Vector3.Cross(Vector3.up, afuera).normalized;
        CajaM(new Color(0.5f, 0.55f, 0.62f), pos, new Vector3(2.6f, 0.75f, 0.06f), rot);
        CajaM(AZUL_E1, pos - lado * 1.75f + afuera * 0.01f, new Vector3(0.9f, 0.9f, 0.06f), rot);
        float giro = Mathf.Atan2(-afuera.x, -afuera.z) * Mathf.Rad2Deg;
        Texto(padre, "Estacionamiento", pos + afuera * (0.07f - 0.42f), giro, 0.2f, Color.white, false);
        Texto(padre, "E1", pos - lado * 1.75f + afuera * (0.08f - 0.42f), giro, 0.55f, Color.white, false);
    }

    // ------------------------------------------------------------------ mallas por color
    static Dictionary<Color, List<(Vector3[] v, Vector3 n)>> mallas;

    static void Quad(Color c, Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 afuera)
    {
        if (!mallas.TryGetValue(c, out var l)) mallas[c] = l = new List<(Vector3[] v, Vector3 n)>();
        l.Add((new[] { a, b, d, e }, afuera));
    }

    static void CajaM(Color c, Vector3 centro, Vector3 tam, Quaternion rot)
    {
        var h = tam / 2;
        Vector3 Q(float x, float y, float z) => centro + rot * new Vector3(x * h.x, y * h.y, z * h.z);
        Quad(c, Q(1, -1, -1), Q(1, 1, -1), Q(1, 1, 1), Q(1, -1, 1), rot * Vector3.right);
        Quad(c, Q(-1, -1, -1), Q(-1, -1, 1), Q(-1, 1, 1), Q(-1, 1, -1), rot * Vector3.left);
        Quad(c, Q(-1, 1, -1), Q(-1, 1, 1), Q(1, 1, 1), Q(1, 1, -1), rot * Vector3.up);
        Quad(c, Q(-1, -1, -1), Q(1, -1, -1), Q(1, -1, 1), Q(-1, -1, 1), rot * Vector3.down);
        Quad(c, Q(-1, -1, 1), Q(1, -1, 1), Q(1, 1, 1), Q(-1, 1, 1), rot * Vector3.forward);
        Quad(c, Q(-1, -1, -1), Q(-1, 1, -1), Q(1, 1, -1), Q(1, -1, -1), rot * Vector3.back);
    }

    // prisma que sigue el eje entre las muestras i0..i1, de a a b a los lados (sobre der) y de y0 a y1
    // (esc = ancho de cada sección / ancho nominal: los desplazamientos se escalan para que ±W/2 caiga en las orillas)
    static void Barrido(Color c, List<Vector3> eje, List<Vector3> der, List<float> esc, int i0, int i1, float a, float b, float y0, float y1)
    {
        if (i1 - i0 < 1) return;
        Vector3 Pt(int i, float o, float y) => eje[i] + der[i] * o * esc[i] + Vector3.up * y;
        for (int i = i0; i < i1; i++)
        {
            var r = (der[i] + der[i + 1]).normalized;
            Quad(c, Pt(i, a, y0), Pt(i + 1, a, y0), Pt(i + 1, a, y1), Pt(i, a, y1), -r);
            Quad(c, Pt(i, b, y0), Pt(i + 1, b, y0), Pt(i + 1, b, y1), Pt(i, b, y1), r);
            Quad(c, Pt(i, a, y1), Pt(i + 1, a, y1), Pt(i + 1, b, y1), Pt(i, b, y1), Vector3.up);
            Quad(c, Pt(i, a, y0), Pt(i + 1, a, y0), Pt(i + 1, b, y0), Pt(i, b, y0), Vector3.down);
        }
        var t0 = (eje[i0 + 1] - eje[i0]).normalized;
        var t1 = (eje[i1] - eje[i1 - 1]).normalized;
        Quad(c, Pt(i0, a, y0), Pt(i0, b, y0), Pt(i0, b, y1), Pt(i0, a, y1), -t0);
        Quad(c, Pt(i1, a, y0), Pt(i1, b, y0), Pt(i1, b, y1), Pt(i1, a, y1), t1);
    }

    // una malla (asset) y un objeto por color
    static void GuardarMallasE1(Transform padre)
    {
        Directory.CreateDirectory(MODELOS_E1);
        var edificio = Grupo(padre, "Edificio E1");
        foreach (var (color, quads) in mallas)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var (q, n) in quads)
            {
                int k = v.Count;
                v.AddRange(q);
                if (Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), n) >= 0) t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                else t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            string nombre = "E1 " + ColorUtility.ToHtmlStringRGB(color);
            var m = new Mesh { name = nombre, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            string ruta = $"{MODELOS_E1}/{nombre}.asset";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(m, ruta);
            var go = new GameObject(nombre);
            go.transform.SetParent(edificio, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = MatColor(color);
            go.isStatic = true;
        }
        AssetDatabase.SaveAssets();
    }
}
