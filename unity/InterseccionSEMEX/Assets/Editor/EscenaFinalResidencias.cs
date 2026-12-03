// Esquina oeste de A (García Roel × Junco de la Vega, lado poniente), según las fotos de Street View:
//  - en la esquina, el edificio blanco con la torre redonda de franjas de vidrio verde viendo al cruce,
//    alas planas con ventanas horizontales, un ala baja redonda con barandal de vidrio y un cubo de escalera;
//    al frente una plaza de adoquín en damero con bolardos y el poste azul de emergencia, y reja de barrotes
//    sobre un murete oscuro;
//  - sobre Junco, hacia el norte, las Residencias nuevas: dos bloques de 7 pisos de panel gris claro
//    con ventanas verticales escalonadas, planta baja remetida con columnas y un núcleo de vidrio entre ellos;
//    reja negra con seto, banqueta de adoquín con árboles en cajete y bolardos.
using UnityEngine;

public static partial class EscenaFinal
{
    static readonly Color PANEL_RESIS = new(0.8f, 0.8f, 0.78f);
    static readonly Color VENTANA_RESIS = new(0.16f, 0.18f, 0.21f);
    static readonly Color VIDRIO_VERDE = new(0.42f, 0.6f, 0.58f);
    static readonly Color MURETE = new(0.24f, 0.25f, 0.28f);

    static void EsquinaResidencias(Transform g)
    {
        var c = Grupo(g, "Esquina oeste (Residencias)");
        var tr = Polilinea(TRANSVERSALES[0]);
        var gr = Polilinea(GARCIA_ROEL);
        var junco = Desde(tr, TR_CRUCE[0], -1);       // Junco hacia el norte: la esquina queda a su izquierda
        var garcia = Desde(gr, GR_CRUCES[0], -1);     // García Roel hacia el poniente: la esquina queda a su derecha
        float oJ = -(AnchoLados(0, 0).izq + BANQUETA); // fondo de banqueta (negativo: lado izquierdo)
        float oG = AnchoLados(0, 3).der + BANQUETA;

        // ------------------------------------------------ edificio de la torre redonda
        const float ROT = -4f;
        var q = Quaternion.Euler(0, ROT, 0);
        Vector3 este = q * Vector3.right, norte = q * Vector3.forward;
        var cabeza = P(168, 183);
        var e = Grupo(c, "Edificio torre redonda");
        BloqueVentanas(e, "Cabeza", cabeza, 14, 34, ROT, 0, 7, 3.6f, BLANCO_TEC, 0);
        BloqueVentanas(e, "Cuerpo", cabeza - este * 32, 50, 16, ROT, 0, 7, 3.6f, BLANCO_TEC, 0);
        Torre(e, "Torre redonda", cabeza + este * 7, 8.5f, 6, BLANCO_TEC, VIDRIO_VERDE);
        Torre(e, "Ala baja redonda", cabeza + norte * 9 + este * 6, 8, 2, BLANCO_TEC, VIDRIO_VERDE);
        Cilindro(e, "Barandal de vidrio", cabeza + norte * 9 + este * 6 + Vector3.up * (2 * 3.6f + 1.35f), 7.9f, 1.1f, new Color(0.62f, 0.8f, 0.8f));
        Cilindro(e, "Cubo de escalera", cabeza + norte * 17 - este * 2 + Vector3.up * 14f, 3.8f, 28f, BLANCO_TEC);
        Caja(e, "Marquesina", cabeza + este * 15.5f + Vector3.up * 3.6f, new Vector3(6, 0.3f, 4), ROT, BLANCO_TEC);
        foreach (var (x, z, h) in new[] { (-4f, 10f, 9f), (-40f, 3f, 6f), (2f, -12f, 5f) })
            Caja(e, "Antena", cabeza + este * x + norte * z + Vector3.up * (25.2f + h / 2), new Vector3(0.15f, h, 0.15f), 0, new Color(0.5f, 0.5f, 0.5f));

        // ------------------------------------------------ esquina: plaza en damero, bolardos, poste de emergencia, reja
        float dCab = DistanciaSobre(junco, cabeza + norte * 17);   // a la altura del cubo de escalera
        const int BLOQUES = 3;
        float dR0 = dCab + 9, dR1 = dR0 + BLOQUES * 30 + (BLOQUES - 1) * 6;                       // las Residencias nuevas sobre Junco
        float fJ = oJ - 1.5f, fG = oG + 1.5f;                        // línea de reja
        const float ESQ = 22f;
        // la punta de la plaza es donde se cruzan los fondos de las dos banquetas (antes se metía al cruce)
        var punta = Cruce(Lateral(junco, ESQ, oJ), Lateral(junco, ESQ + 10, oJ) - Lateral(junco, ESQ, oJ), Lateral(garcia, ESQ, oG), Lateral(garcia, ESQ + 10, oG));
        var plaza = new[] { punta, Lateral(junco, ESQ, oJ), Lateral(junco, ESQ, fJ), Lateral(garcia, ESQ, fG), Lateral(garcia, ESQ, oG) };
        Damero(c, "Plaza esquina", plaza, junco, ESQ);
        var gEsq = Grupo(c, "Reja esquina");
        var a0 = Lateral(junco, ESQ, fJ);
        var b0 = Lateral(garcia, ESQ, fG);
        var diag = PoliDe(a0, Vector3.Lerp(a0, b0, 0.42f), Vector3.Lerp(a0, b0, 0.58f), b0);
        RejaMurete(gEsq, diag, 0, diag.s[1]);
        RejaMurete(gEsq, diag, diag.s[2], diag.s[3]);                // el acceso peatonal en medio
        RejaMurete(gEsq, junco, ESQ, dCab - 3, fJ);
        RejaMurete(gEsq, junco, dCab + 4, dR0 - 0.5f, fJ);          // el portón de autos entre los dos
        Poligono(gEsq, "Guarnición amarilla", new[] { Lateral(junco, dCab - 3, oJ), Lateral(junco, dCab + 4, oJ), Lateral(junco, dCab + 4, oJ - 0.25f), Lateral(junco, dCab - 3, oJ - 0.25f) }, ALTO_BANQUETA + 0.02f, new Color(0.95f, 0.78f, 0.15f));
        // sobre García Roel: reja gris hasta el vestíbulo del extremo poniente del edificio, luego la reja verde
        float dVest = DistanciaSobre(garcia, cabeza - este * 50);
        RejaMurete(gEsq, garcia, ESQ, dVest - 4, fG);
        RejaVerdeGarciaRoel(c, garcia, dVest + 6, oG, fG);
        Poligono(c, "Jardín", new[] { Lateral(junco, ESQ, fJ - 0.3f), Lateral(junco, dCab - 3, fJ - 0.3f), cabeza - este * 60 + norte * 25, Lateral(garcia, dVest, fG + 0.3f), Lateral(garcia, ESQ, fG + 0.3f) }, 0.012f, PASTO);
        // bolardos gris oscuro en la orilla de la plaza
        var bol = Grupo(c, "Bolardos");
        foreach (var (calle, o) in new[] { (junco, oJ + 2.6f), (garcia, oG - 2.6f) })
            for (float d = 10; d < ESQ + 1; d += 2.2f)
                Bolardo(bol, Lateral(calle, d, o));
        var poste = Lateral(junco, 15, oJ - 1.8f) + Vector3.up * ALTO_BANQUETA;
        var azul = new Color(0.15f, 0.5f, 0.85f);
        Cilindro(c, "Poste de emergencia", poste + Vector3.up * 1.8f, 0.2f, 3.6f, azul);
        Caja(c, "Poste de emergencia caja", poste + Vector3.up * 1.6f, new Vector3(0.5f, 0.8f, 0.5f), 0, azul);
        Cilindro(c, "Poste de emergencia luz", poste + Vector3.up * 3.75f, 0.22f, 0.3f, Color.white);
        // árboles grandes alrededor del edificio, adentro de la reja
        int n = 0;
        foreach (var pos in new[] { Lateral(junco, ESQ + 6, fJ - 3), Lateral(junco, ESQ + 15, fJ - 4), Lateral(junco, ESQ + 25, fJ - 3),
                                    Lateral(garcia, ESQ + 5, fG + 3), Lateral(garcia, ESQ + 15, fG + 4), Lateral(garcia, ESQ + 27, fG + 3.5f),
                                    Lateral(garcia, ESQ + 40, fG + 3), Lateral(garcia, ESQ + 54, fG + 3.5f), Lateral(garcia, ESQ + 68, fG + 3) })
            Synty(c, "Environments/SM_Env_Tree_0" + (n % 3 == 1 ? 1 : 3), pos, n++ * 67 % 360, new Vector3(3.2f, 2.6f, 3.2f));

        // ------------------------------------------------ Residencias nuevas sobre Junco
        var r = Grupo(c, "Residencias");
        const float FONDO = 14, BLOQUE = 30, HUECO = 6, PB = 5f, PISO = 3.2f;
        float frente = oJ - 3f;                                 // fachada a 3 m del fondo de la banqueta
        for (int k = 0; k < BLOQUES; k++)
        {
            float d0 = dR0 + k * (BLOQUE + HUECO), dm = d0 + BLOQUE / 2;
            var t = junco.En(dm + 1) - junco.En(dm - 1);
            float rot = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg - 90;
            var centro = Lateral(junco, dm, frente - FONDO / 2);
            var bq = BloqueVentanas(r, "Bloque " + (k + 1), centro, BLOQUE, FONDO, rot, PB, 7, PISO, PANEL_RESIS, 1);
            // planta baja remetida con columnas
            Caja(bq, "Planta baja", centro + Vector3.up * PB / 2, new Vector3(BLOQUE - 1, PB, FONDO - 5), rot, VIDRIO_OSCURO);
            for (float x = -BLOQUE / 2 + 0.6f; x < BLOQUE / 2; x += 7.2f)
                foreach (float z in new[] { -FONDO / 2 + 0.5f, FONDO / 2 - 0.5f })
                    Caja(bq, "Columna", centro + Quaternion.Euler(0, rot, 0) * new Vector3(x, 0, z) + Vector3.up * PB / 2, new Vector3(0.7f, PB, 0.7f), rot, CONCRETO);
        }
        for (int k = 1; k < BLOQUES; k++)
        {
            float dm = dR0 + k * (BLOQUE + HUECO) - HUECO / 2;
            var t = junco.En(dm + 1) - junco.En(dm - 1);
            float rot = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg - 90;
            var centro = Lateral(junco, dm, frente - FONDO / 2);
            float H = PB + 7 * PISO;
            Caja(r, "Núcleo de vidrio", centro + Vector3.up * H / 2, new Vector3(HUECO + 0.4f, H, FONDO - 3), rot, VIDRIO_OSCURO);
            for (int p = 1; p <= 7; p++)
                Caja(r, "Losa", centro + Vector3.up * (PB + p * PISO - PISO), new Vector3(HUECO + 0.4f, 0.25f, FONDO - 2.6f), rot, new Color(0.55f, 0.55f, 0.55f));
        }
        // banqueta: damero hasta la fachada, seto y reja negra, árboles en cajete y bolardos
        Damero(r, "Banqueta", new[] { Lateral(junco, dR0 - 1, oJ), Lateral(junco, dR1, oJ), Lateral(junco, dR1, frente), Lateral(junco, dR0 - 1, frente) }, junco, dR0);
        var negro = new Color(0.12f, 0.12f, 0.13f);
        for (int k = 0; k < BLOQUES; k++)
            RejaTubos(r, junco, dR0 + k * (BLOQUE + HUECO) - (k > 0 ? 1 : 0), dR0 + k * (BLOQUE + HUECO) + BLOQUE + (k < BLOQUES - 1 ? 1 : 0), frente - 0.6f, 0, negro);
        for (float d = dR0 + 1; d < dR1 - 1; d += 1.6f)
            if ((d - dR0) % (BLOQUE + HUECO) < BLOQUE + 1)
                Caja(r, "Seto", Lateral(junco, d, frente - 0.1f) + Vector3.up * (ALTO_BANQUETA + 0.35f), new Vector3(1.7f, 0.7f, 0.8f), 0, new Color(0.22f, 0.4f, 0.2f));
        n = 0;
        for (float d = dR0 + 4; d < dR1; d += 9, n++)
        {
            var pos = Lateral(junco, d, oJ + 1.8f);
            Caja(r, "Cajete", pos + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(1.6f, 0.04f, 1.6f), 0, new Color(0.3f, 0.3f, 0.3f));
            Synty(r, "Environments/SM_Env_Tree_0" + (n % 2 == 0 ? 2 : 1), pos + Vector3.up * ALTO_BANQUETA, n * 53 % 360, new Vector3(1.6f, 1.7f, 1.6f));
        }
        for (float d = dR0; d < dR1; d += 3.5f)
            Bolardo(r, Lateral(junco, d, oJ + 2.6f));

        // los edificios del fondo (VI y IX) recorridos al poniente para dejar sitio a las Residencias nuevas
        EdificioFranjas(c, "Residencias VI", P(60, 138), 46, 15, -4, 7, BLANCO_TEC, VIDRIO_OSCURO);
        EdificioFranjas(c, "Residencias IX", P(0, 80), 40, 16, -4, 8, BLANCO_TEC, VIDRIO);
    }

    // García Roel del lado de las Residencias, al poniente del edificio de la torre redonda (fotos de Street View):
    // reja de paneles perforados verde agua y muchos árboles, en la banqueta y detrás de la reja, con bancas.
    // (el edificio bajo que se ve detrás de la reja no se hace)
    static void RejaVerdeGarciaRoel(Transform padre, Poli garcia, float d0, float oG, float fG)
    {
        const float D1 = 195f;
        var g = Grupo(padre, "García Roel reja verde");
        var verde = new Color(0.36f, 0.72f, 0.7f);
        var poste = new Color(0.22f, 0.5f, 0.5f);
        var rejas = Grupo(g, "Reja verde");
        for (int i = 0; i < garcia.p.Count - 1; i++)
        {
            float a = Mathf.Max(d0, garcia.s[i]), b = Mathf.Min(D1, garcia.s[i + 1]);
            if (b - a < 0.5f) continue;
            var (p0, t, n, rot) = TramoValla(garcia, a, b, fG);
            float L = b - a;
            int paneles = Mathf.Max(1, Mathf.RoundToInt(L / 2.4f));
            float w = L / paneles;
            for (int k = 0; k < paneles; k++)
            {
                var m = p0 + t * (w * (k + 0.5f));
                Caja(rejas, "Panel", m + Vector3.up * 1.35f, new Vector3(w - 0.08f, 2.3f, 0.04f), rot, verde);
                // franjas de la perforación, un poco más oscuras
                for (float y = 0.55f; y < 2.4f; y += 0.36f)
                    Caja(rejas, "Perforación", m + Vector3.up * y - n * 0.03f, new Vector3(w - 0.3f, 0.12f, 0.02f), rot, verde * 0.8f);
                Caja(rejas, "Poste", p0 + t * (w * k) + Vector3.up * 1.3f, new Vector3(0.1f, 2.6f, 0.1f), rot, poste);
            }
            Caja(rejas, "Poste", p0 + t * L + Vector3.up * 1.3f, new Vector3(0.1f, 2.6f, 0.1f), rot, poste);
        }
        // pasto detrás de la reja
        Poligono(g, "Pasto", new[] { Lateral(garcia, d0, fG + 0.2f), Lateral(garcia, D1, fG + 0.2f), Lateral(garcia, D1, fG + 40), Lateral(garcia, d0 - 6, fG + 48) }, 0.012f, PASTO);
        // árboles: una fila en la banqueta junto a la guarnición y dos filas tupidas detrás de la reja
        var arb = Grupo(g, "Árboles");
        int n2 = 0;
        for (float d = d0 + 2; d < D1; d += 7.5f, n2++)
        {
            var q = Lateral(garcia, d, oG - 2.2f) + Vector3.up * ALTO_BANQUETA;
            Caja(arb, "Cajete", q + Vector3.up * 0.02f, new Vector3(1.4f, 0.04f, 1.4f), 0, TIERRA);
            Synty(arb, "Environments/SM_Env_Tree_0" + (n2 % 3 == 2 ? 1 : 3), q, n2 * 61 % 360, new Vector3(2.6f + 0.3f * (n2 % 3), 2.4f + 0.2f * (n2 % 2), 2.6f + 0.3f * (n2 % 3)));
            if (n2 % 4 == 1)
            {
                var bq = Lateral(garcia, d + 3.5f, fG - 1.2f);
                var haciaCalle = Lateral(garcia, d + 3.5f, 0) - bq;
                Synty(arb, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
            }
        }
        n2 = 0;
        for (float d = d0 + 4; d < D1 - 2; d += 6f, n2++)
            foreach (float atras in new[] { 4f, 11f, 19f })
            {
                int v = (n2 * 5 + (int)atras) % 7;
                if (atras > 15 && v > 3) continue;
                Synty(arb, "Environments/SM_Env_Tree_0" + (v < 4 ? 3 : 1 + v % 2), Lateral(garcia, d + (atras > 8 ? 3 : 0) + (v - 3) * 0.4f, fG + atras),
                    (n2 * 47 + atras * 31) % 360, new Vector3(3f + 0.4f * (v % 3), 2.5f + 0.3f * (v % 2), 3f + 0.4f * (v % 3)));
            }
    }

    // bloque con ventanas en las 4 caras (x: ancho, z: fondo). patrón 0: ventanas horizontales por piso
    // (edificio viejo); patrón 1: ventanas verticales angostas escalonadas (Residencias nuevas)
    static Transform BloqueVentanas(Transform padre, string nombre, Vector3 centro, float ancho, float fondo, float rotY, float y0, int pisos, float altoPiso, Color muro, int patron)
    {
        var g = Grupo(padre, nombre);
        var q = Quaternion.Euler(0, rotY, 0);
        float H = pisos * altoPiso;
        Caja(g, "Cuerpo", centro + Vector3.up * (y0 + H / 2), new Vector3(ancho, H, fondo), rotY, muro);
        Caja(g, "Pretil", centro + Vector3.up * (y0 + H + 0.4f), new Vector3(ancho + 0.15f, 0.8f, fondo + 0.15f), rotY, muro * 0.93f);
        int cara = 0;
        foreach (var (nx, nz) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
        {
            cara++;
            float largo = nx == 0 ? ancho : fondo, dist = nx == 0 ? fondo / 2 : ancho / 2;
            var normal = q * new Vector3(nx, 0, nz);
            var tang = q * new Vector3(nz, 0, -nx);
            float rotCara = rotY + (nx == 0 ? 0 : 90);
            float paso = patron == 0 ? 6f : 2.9f, ancho0 = patron == 0 ? 3.8f : 1.15f;
            int col = 0;
            for (float x = -largo / 2 + paso / 2 + 0.4f; x < largo / 2 - 0.8f; x += paso, col++)
                for (int f = 0; f < pisos; f++)
                {
                    float y, h;
                    if (patron == 0) { y = 1.1f; h = 1.4f; }
                    else
                    {
                        int tipo = (col * 7 + cara * 3) % 5;
                        if (tipo == 2)
                        {
                            if ((f + col) % 2 == 1) continue;           // ventana alta de dos pisos
                            if (f == pisos - 1) { y = 0.6f; h = 2.2f; } else { y = 0.6f; h = altoPiso + 2.2f; }
                        }
                        else if (tipo >= 3 && (f + col) % 3 == 0) continue;
                        else { y = tipo == 1 ? 0.95f : 0.4f; h = tipo >= 3 ? 1.8f : 2.3f; }
                    }
                    var pos = centro + normal * (dist + 0.1f) + tang * x + Vector3.up * (y0 + f * altoPiso + y + h / 2);
                    Caja(g, "Ventana", pos, new Vector3(ancho0, h, 0.3f) , rotCara, patron == 0 ? VIDRIO_OSCURO : VENTANA_RESIS);
                    if (patron == 1 && (col + f) % 4 == 0)   // ventila abierta, clara
                        Caja(g, "Ventila", pos + normal * 0.2f + Vector3.up * (h / 2 - 0.45f), new Vector3(ancho0 - 0.15f, 0.5f, 0.12f), rotCara, new Color(0.85f, 0.87f, 0.86f));
                }
        }
        return g;
    }

    // piso de adoquín en damero gris oscuro / claro dentro de un polígono, alineado con la calle
    static void Damero(Transform padre, string nombre, Vector3[] poligono, Poli calle, float dRef)
    {
        var g = Grupo(padre, nombre);
        Poligono(g, "Base", poligono, ALTO_BANQUETA + 0.005f, new Color(0.78f, 0.78f, 0.76f));
        var t = (calle.En(dRef + 1) - calle.En(dRef - 1)).normalized;
        var nrm = new Vector3(t.z, 0, -t.x);
        float rot = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
        var o = poligono[0];
        float uMin = float.MaxValue, uMax = float.MinValue, vMin = float.MaxValue, vMax = float.MinValue;
        foreach (var p in poligono)
        {
            float u = Vector3.Dot(p - o, t), v = Vector3.Dot(p - o, nrm);
            uMin = Mathf.Min(uMin, u); uMax = Mathf.Max(uMax, u); vMin = Mathf.Min(vMin, v); vMax = Mathf.Max(vMax, v);
        }
        const float L = 1.0f;
        for (int i = Mathf.FloorToInt(uMin / L); i * L < uMax; i++)
            for (int j = Mathf.FloorToInt(vMin / L); j * L < vMax; j++)
            {
                if (((i + j) & 1) == 0) continue;
                var c = o + t * (i + 0.5f) * L + nrm * (j + 0.5f) * L;
                if (!DentroPoligono(poligono, c)) continue;
                Caja(g, "Cuadro", c + Vector3.up * (ALTO_BANQUETA + 0.012f), new Vector3(L * 0.98f, 0.01f, L * 0.98f), rot, new Color(0.38f, 0.38f, 0.4f));
            }
    }

    static bool DentroPoligono(Vector3[] pol, Vector3 q)
    {
        bool dentro = false;
        for (int i = 0, j = pol.Length - 1; i < pol.Length; j = i++)
            if ((pol[i].z > q.z) != (pol[j].z > q.z) &&
                q.x < (pol[j].x - pol[i].x) * (q.z - pol[i].z) / (pol[j].z - pol[i].z) + pol[i].x)
                dentro = !dentro;
        return dentro;
    }

    static Poli PoliDe(params Vector3[] puntos)
    {
        var l = new Poli();
        foreach (var q in puntos)
        {
            l.s.Add(l.p.Count == 0 ? 0 : l.s[l.s.Count - 1] + Vector3.Distance(l.p[l.p.Count - 1], q));
            l.p.Add(q);
        }
        return l;
    }

    // reja de barrotes sobre murete gris oscuro; sobre una polilínea recta por tramos (o = 0) o sobre una calle
    static void RejaMurete(Transform padre, Poli eje, float d0, float d1, float o = 0)
    {
        if (d1 - d0 < 0.5f) return;
        for (int i = 0; i < eje.p.Count - 1; i++)
        {
            float a = Mathf.Max(d0, eje.s[i]), b = Mathf.Min(d1, eje.s[i + 1]);
            if (b - a < 0.3f) continue;
            var (p0, t, _, rot) = TramoValla(eje, a, b, o);
            Caja(padre, "Murete", p0 + t * (b - a) / 2 + Vector3.up * 0.3f, new Vector3(b - a, 0.6f, 0.35f), rot, MURETE);
            var gris = new Color(0.82f, 0.83f, 0.84f);
            Caja(padre, "Larguero", p0 + t * (b - a) / 2 + Vector3.up * 2.35f, new Vector3(b - a, 0.06f, 0.06f), rot, gris);
            for (float x = 0.08f; x < b - a; x += 0.16f)
                Caja(padre, "Barrote", p0 + t * x + Vector3.up * 1.5f, new Vector3(0.05f, 1.8f, 0.05f), rot, gris);
        }
    }

    static void Bolardo(Transform padre, Vector3 pos)
    {
        pos += Vector3.up * ALTO_BANQUETA;
        Cilindro(padre, "Bolardo", pos + Vector3.up * 0.45f, 0.11f, 0.9f, new Color(0.3f, 0.31f, 0.33f));
    }
}
