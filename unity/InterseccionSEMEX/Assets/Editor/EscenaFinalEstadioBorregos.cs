// Estadio Borregos y su explanada sobre García Roel (vista satelital y Street View).
// Medidas de la satelital (0.355 m/px): 149 x 138 m. Coordenadas locales: X al oriente, Z al norte,
// origen en la esquina suroeste. El estadio se gira un poco para que la explanada quede como en la
// realidad (angosta al poniente, ancha junto al estacionamiento), porque en el mapa de la escena
// García Roel baja más inclinada que en la satelital.
//  - cancha de futbol americano con zonas de anotación azules;
//  - tribuna principal al poniente (edificio, dos gradas azules y techo volado);
//  - gradas norte y oriente, edificio de servicios y la entrada al sureste (piedra clara, vidrio, marquesina);
//  - torres de iluminación tipo escalera inclinadas hacia la cancha; marcador;
//  - explanada: piso en damero, franja de pasto y de ladrillo junto a la reja del estadio, árboles en
//    cuadrícula, palmas al poniente, mesas de picnic de colores, bancas, bolardos y postes.
// Se genera con el menú de E1 (6), después del estacionamiento (usa sus medidas).
using UnityEngine;

public static partial class EscenaFinal
{
    const float EST_ROT = 4f, EST_ANCHO = 149f, EST_FONDO = 138f;
    static Vector3 estO;
    static Quaternion estR;

    static void EstadioBorregos(Transform g, Poli gr)
    {
        var raiz = Grupo(g, "Estadio Borregos");
        var jcl = estJcl;
        float oN = estON;
        var R = Quaternion.Euler(0, EST_ROT, 0);
        Vector3 JP(float u, float v) => Lateral(jcl, u, v);

        // esquina SE a 16 m del estacionamiento; la SO a 9 m de la banqueta de García Roel
        float xPark = JP(60, estVW).x;
        Vector3 O = Vector3.zero;
        for (float z = -80; z < 250; z += 0.25f)
        {
            var se0 = new Vector3(xPark - 16, 0, z);
            var so0 = se0 - R * new Vector3(EST_ANCHO, 0, 0);
            if (OffsetSobre(gr, so0) <= oN - 9) { O = so0; break; }
        }
        Vector3 W(float x, float y, float z) => O + R * new Vector3(x, y, z);
        estO = O; estR = R;
        Vector3 Loc(Vector3 w) => Quaternion.Inverse(R) * (w - O);
        void Box(Color c, float x, float y, float z, float sx, float sy, float sz) => CajaM(c, W(x, y, z), new Vector3(sx, sy, sz), R);

        var concreto = new Color(0.7f, 0.69f, 0.66f);
        var azul = new Color(0.15f, 0.32f, 0.78f);
        var azul2 = new Color(0.12f, 0.26f, 0.66f);
        var blanco = new Color(0.95f, 0.95f, 0.93f);

        // gradas escalonadas (rake a lo largo de X o de Z, de la orilla baja a la alta)
        void GradaX(float xBajo, float xAlto, float z0, float z1, float hBajo, float hAlto)
        {
            int n = Mathf.CeilToInt(Mathf.Abs(xAlto - xBajo) / 0.85f);
            for (int i = 0; i < n; i++)
            {
                float xa = Mathf.Lerp(xBajo, xAlto, i / (float)n), xb = Mathf.Lerp(xBajo, xAlto, (i + 1f) / n);
                float h = Mathf.Lerp(hBajo, hAlto, (i + 1f) / n);
                Box(i % 2 == 0 ? azul : azul2, (xa + xb) / 2, h / 2, (z0 + z1) / 2, Mathf.Abs(xb - xa), h, z1 - z0);
            }
        }
        void GradaZ(float zBajo, float zAlto, float x0, float x1, float hBajo, float hAlto)
        {
            int n = Mathf.CeilToInt(Mathf.Abs(zAlto - zBajo) / 0.85f);
            for (int i = 0; i < n; i++)
            {
                float za = Mathf.Lerp(zBajo, zAlto, i / (float)n), zb = Mathf.Lerp(zBajo, zAlto, (i + 1f) / n);
                float h = Mathf.Lerp(hBajo, hAlto, (i + 1f) / n);
                Box(i % 2 == 0 ? azul : azul2, (x0 + x1) / 2, h / 2, (za + zb) / 2, x1 - x0, h, Mathf.Abs(zb - za));
            }
        }

        // ------------------------------------------------ cancha
        Box(new Color(0.3f, 0.52f, 0.25f), 82.5f, 0.02f, 56.5f, 73f, 0.04f, 111.5f);
        foreach (var (z0, z1) in new[] { (1.8f, 8.5f), (98.7f, 107.1f) })
            Box(new Color(0.13f, 0.22f, 0.55f), 82.2f, 0.045f, (z0 + z1) / 2, 48.8f, 0.01f, z1 - z0);
        foreach (float x in new[] { 57.8f, 106.6f })
            Box(blanco, x, 0.05f, 54.45f, 0.15f, 0.01f, 105.3f);
        foreach (float z in new[] { 1.8f, 107.1f })
            Box(blanco, 82.2f, 0.05f, z, 48.8f, 0.01f, 0.15f);
        for (float z = 8.5f; z < 98.8f; z += 4.51f)
            Box(blanco, 82.2f, 0.05f, z, 48.8f, 0.01f, 0.12f);
        foreach (var (x, z) in new[] { (72f, 5.1f), (82f, 5.1f), (92f, 5.1f), (72f, 102.9f), (82f, 102.9f), (92f, 102.9f) })
            Box(blanco, x, 0.055f, z, 7f, 0.01f, 2.2f);                     // letras ("TEC" / "BORREGOS"), esquemáticas

        // ------------------------------------------------ tribuna principal (poniente)
        Box(concreto, 6, 8, 57.7f, 12, 16, 108.2f);
        foreach (float y in new[] { 4.5f, 10.5f })
            Box(VIDRIO_OSCURO, -0.05f, y, 57.7f, 0.2f, 2.2f, 104);
        GradaX(46, 30, 3.6f, 111.8f, 0.8f, 6);
        GradaX(30, 12, 3.6f, 111.8f, 6.5f, 15);
        Box(new Color(0.5f, 0.52f, 0.55f), 15.5f, 19.4f, 57.7f, 33, 0.8f, 108.2f);   // techo volado
        Box(new Color(0.8f, 0.8f, 0.78f), 31.9f, 19.2f, 57.7f, 0.3f, 1.4f, 108.2f);
        for (float z = 6; z < 111; z += 15)
            Box(concreto, 12.3f, 17.5f, z, 0.6f, 3.4f, 0.6f);

        // gradas norte y oriente
        GradaZ(113, 122.5f, 39, 119, 0.8f, 6);
        GradaX(119, 130.6f, 1, 111.8f, 0.8f, 7);
        // explanada y edificio al norte; edificio de servicios al oriente
        Box(new Color(0.74f, 0.74f, 0.72f), 79.5f, 0.02f, 130, 139, 0.04f, 16);
        Box(BLANCO_TEC, 116, 2.2f, 131.3f, 18, 4.4f, 10.7f);
        Box(concreto, 135.8f, 4, 59, 10.4f, 8, 122);
        Box(VIDRIO_OSCURO, 141.05f, 5, 59, 0.2f, 1.6f, 118);
        Box(new Color(0.74f, 0.74f, 0.72f), 145, 0.02f, 59, 8, 0.04f, 122);
        // pasto entre la cancha y la reja sur
        Box(new Color(0.36f, 0.56f, 0.3f), 64, 0.015f, 0.5f, 128, 0.03f, 1);

        // entrada al sureste: piedra clara, vidrio y marquesina
        var piedra = new Color(0.8f, 0.74f, 0.62f);
        Box(piedra, 138.5f, 4.5f, -5.5f, 21, 9, 9);
        Box(VIDRIO, 137, 2.2f, -10.05f, 11, 4, 0.2f);
        Box(new Color(0.85f, 0.85f, 0.83f), 137, 4.4f, -10.1f, 11.6f, 0.3f, 0.3f);
        Box(new Color(0.42f, 0.44f, 0.47f), 122, 5.4f, -6, 14, 0.4f, 10);
        foreach (var (x, z) in new[] { (116f, -10.5f), (128f, -10.5f) })
            Box(new Color(0.42f, 0.44f, 0.47f), x, 2.7f, z, 0.25f, 5.4f, 0.25f);

        // marcador al sur de la cancha
        foreach (float x in new[] { 101f, 111f })
            Box(new Color(0.3f, 0.3f, 0.32f), x, 2.5f, 2.2f, 0.4f, 5, 0.4f);
        Box(new Color(0.07f, 0.07f, 0.08f), 106, 7.5f, 2.2f, 13, 5, 0.6f);
        Box(new Color(0.75f, 0.15f, 0.12f), 106, 10.2f, 2.2f, 13, 0.5f, 0.62f);

        // reja sur del estadio (muro bajo con malla)
        var sur = PoliDe(W(0, 0, 0), W(116, 0, 0));
        MuroMallaM(sur, 0, sur.Largo, 0, 0.5f, 2.5f, concreto, new Color(0.3f, 0.32f, 0.33f));

        // torres de iluminación, inclinadas hacia la cancha
        void TorreLuz(float x, float z, float H, bool haciaOriente)
        {
            var q = R * Quaternion.AngleAxis(haciaOriente ? -8 : 8, Vector3.forward);
            var b = W(x, 0, z);
            var gris = new Color(0.62f, 0.64f, 0.65f);
            const float A = 6.5f;
            foreach (float s in new[] { -A / 2, A / 2 })
            {
                CajaM(gris, b + q * new Vector3(0, H / 2, s), new Vector3(0.45f, H, 0.45f), q);
                CajaM(concreto, b + R * new Vector3(0, 0.5f, s), new Vector3(1.2f, 1, 1.2f), R);
            }
            for (float y = 5; y < H; y += 4.3f)
                CajaM(gris, b + q * new Vector3(0, y, 0), new Vector3(0.25f, 0.25f, A), q);
            CajaM(new Color(0.4f, 0.42f, 0.44f), b + q * new Vector3(0, H + 1.2f, 0), new Vector3(0.7f, 2.6f, A + 0.6f), q);
            CajaM(new Color(0.88f, 0.88f, 0.82f), b + q * new Vector3(haciaOriente ? 0.37f : -0.37f, H + 1.2f, 0), new Vector3(0.05f, 2.2f, A), q);
        }
        foreach (float z in new[] { 9f, 46f, 66f, 103f }) TorreLuz(6, z, 44, true);
        foreach (float z in new[] { 12.4f, 33.7f, 51.5f, 69f, 89f, 108f }) TorreLuz(136, z, 38, false);

        // camino de servicio entre el estadio y el estacionamiento
        var se = W(EST_ANCHO, 0, 0);
        var ne = W(EST_ANCHO, 0, EST_FONDO);
        float uSE = DistanciaSobre(jcl, se), uNE = DistanciaSobre(jcl, ne);
        Poligono(raiz, "Camino del estadio", new[] { se, ne, JP(uNE, estVW), JP(uSE, estVW) }, 0.03f, new Color(0.34f, 0.34f, 0.36f));

        // ------------------------------------------------ explanada
        var exp = Grupo(raiz, "Explanada");
        var so = W(0, 0, 0);
        float dW = DistanciaSobre(gr, so) - 2, dIni = estDIni;
        var bordeExp = new System.Collections.Generic.List<Vector3> { Lateral(gr, dW, oN + BANQUETA) };
        foreach (var (_, b) in Tramos(gr, dW, dIni)) bordeExp.Add(Lateral(gr, b, oN + BANQUETA));
        bordeExp.Add(Lateral(gr, dIni, estOGR - estJardin));
        bordeExp.Add(JP(uSE, estVW));
        bordeExp.Add(se);
        bordeExp.Add(so);
        var plaza = bordeExp.ToArray();

        bool Reservado(Vector3 w)
        {
            var l = Loc(w);
            if (l.z > -7.2f && l.x < 118) return true;                     // pasto y ladrillo junto a la reja
            if (l.x > 114 && l.z > -13) return true;                       // entrada y marquesina
            return false;
        }
        // piso en damero (beige y gris), alineado con García Roel
        float dRef = (dW + dIni) / 2;
        var t = (gr.En(dRef + 1) - gr.En(dRef - 1)).normalized;
        var nrm = new Vector3(t.z, 0, -t.x);
        var o0 = plaza[0];
        float uMin = 1e9f, uMax = -1e9f, vMin = 1e9f, vMax = -1e9f;
        foreach (var p in plaza)
        {
            float u = Vector3.Dot(p - o0, t), v = Vector3.Dot(p - o0, nrm);
            uMin = Mathf.Min(uMin, u); uMax = Mathf.Max(uMax, u); vMin = Mathf.Min(vMin, v); vMax = Mathf.Max(vMax, v);
        }
        var beige = new Color(0.8f, 0.76f, 0.68f);
        var grisP = new Color(0.56f, 0.54f, 0.51f);
        const float L = 1.1f;
        float yP = ALTO_BANQUETA + 0.012f;
        for (int i = Mathf.FloorToInt(uMin / L); i * L < uMax; i++)
            for (int j = Mathf.FloorToInt(vMin / L); j * L < vMax; j++)
            {
                var c = o0 + t * (i + 0.5f) * L + nrm * (j + 0.5f) * L;
                if (!DentroPoligono(plaza, c)) continue;
                var col = ((i + j) & 1) == 0 ? beige : grisP;
                Vector3 Esq(float a, float b) => c + t * a * L / 2 + nrm * b * L / 2 + Vector3.up * yP;
                Quad(col, Esq(-1, -1), Esq(1, -1), Esq(1, 1), Esq(-1, 1), Vector3.up);
            }
        // franja de pasto y de ladrillo junto a la reja del estadio
        Box(new Color(0.38f, 0.56f, 0.3f), 59, 0.1f, -2.6f, 118, 0.2f, 5.2f);
        Box(new Color(0.62f, 0.3f, 0.24f), 59, 0.09f, -6.2f, 118, 0.18f, 1.8f);

        // palmas al poniente, sobre el pasto junto a la reja
        int pm = 0;
        for (float x = 4; x < 72; x += 9.5f, pm++)
            Palma(exp, W(x, 0.2f, -2.6f), 12.5f + (pm * 5 % 4), pm);

        // mesas de picnic de colores
        var mesas = new[] { new Color(0.85f, 0.3f, 0.25f), new Color(0.35f, 0.65f, 0.35f), new Color(0.92f, 0.75f, 0.2f) };
        int k = 0;
        foreach (var (x, z) in new[] { (86f, -12f), (93f, -12f), (100f, -12f), (89f, -18f), (96f, -18f), (103f, -18f) })
        {
            var c = W(x, 0, z);
            if (!DentroPoligono(plaza, c)) continue;
            var col = mesas[k++ % 3];
            CajaM(col, c + Vector3.up * (yP + 0.75f), new Vector3(2f, 0.06f, 0.8f), R);
            foreach (float s in new[] { -0.75f, 0.75f })
                CajaM(col, c + R * new Vector3(0, 0, s) + Vector3.up * (yP + 0.45f), new Vector3(2f, 0.05f, 0.3f), R);
            foreach (float s in new[] { -0.8f, 0.8f })
                CajaM(new Color(0.3f, 0.3f, 0.32f), c + R * new Vector3(s, 0, 0) + Vector3.up * (yP + 0.37f), new Vector3(0.08f, 0.74f, 1.6f), R);
        }

        // árboles: fila junto a la guarnición y cuadrícula en la explanada
        int n = 0;
        for (float d = dW + 4; d < dIni - 2; d += 9, n++)
        {
            var q = Lateral(gr, d, oN + BANQUETA - 1.2f) + Vector3.up * ALTO_BANQUETA;
            Caja(exp, "Cajete", q + Vector3.up * 0.02f, new Vector3(1.6f, 0.04f, 1.6f), 0, new Color(0.38f, 0.27f, 0.2f));
            Synty(exp, "Environments/SM_Env_Tree_0" + (n % 3 == 0 ? 1 : 3), q, n * 61 % 360, new Vector3(1.8f, 2f, 1.8f));
            if (n % 3 == 1)
            {
                var bq = Lateral(gr, d + 4.5f, oN + BANQUETA - 1.6f);
                var haciaCalle = Lateral(gr, d + 4.5f, 0) - bq;
                Synty(exp, "Props/SM_Prop_ParkBench_01", bq + Vector3.up * ALTO_BANQUETA, Mathf.Atan2(haciaCalle.x, haciaCalle.z) * Mathf.Rad2Deg, Vector3.one);
            }
            if (n % 3 == 0) PosteAlto(exp, gr, d + 4.5f, oN + BANQUETA - 0.7f, false, 9f);
            for (float o = 9; o < 60; o += 9)
            {
                var a = Lateral(gr, d + (o % 18 == 0 ? 4.5f : 0), oN + BANQUETA - 1.2f - o);
                var l = Loc(a);
                if (!DentroPoligono(plaza, a) || Reservado(a) || l.z > -9.5f) continue;
                if (l.x > 82 && l.x < 107 && l.z > -22) continue;           // mesas
                Caja(exp, "Cajete", a + Vector3.up * (yP + 0.01f), new Vector3(1.6f, 0.04f, 1.6f), 0, new Color(0.38f, 0.27f, 0.2f));
                Synty(exp, "Environments/SM_Env_Tree_0" + ((n + (int)o) % 3 == 0 ? 1 : 3), a + Vector3.up * yP, (n * 37 + o * 11) % 360, new Vector3(1.9f, 2f, 1.9f));
                if ((n + (int)o / 9) % 5 == 0) PosteAlto(exp, gr, d + 2.5f, oN + BANQUETA - 1.2f - o, true, 7f);
            }
        }
        // bolardos a lo largo de la guarnición en la mitad oriente
        for (float d = (dW + dIni) / 2; d < dIni - 1; d += 2.2f)
            CajaM(new Color(0.24f, 0.25f, 0.27f), Lateral(gr, d, oN + BANQUETA - 0.5f) + Vector3.up * (ALTO_BANQUETA + 0.45f), new Vector3(0.2f, 0.9f, 0.2f), Quaternion.identity);
        // tótem blanco junto a la entrada
        CajaM(new Color(0.92f, 0.92f, 0.9f), W(110, yP + 1.3f, -16), new Vector3(1.1f, 2.6f, 0.35f), R);

        Debug.Log($"Estadio: SO a {OffsetSobre(gr, so) - oN:F1} m de la banqueta, SE a {OffsetSobre(gr, se) - oN:F1} m; camino {Vector3.Distance(ne, JP(uNE, estVW)):F1} m al norte");
    }
}
