// Esquina de Nogales con Ahuehuetes (la punta de la "Y" de B, al norte de García Roel), según Street View:
//  - en la punta, la casa amarilla de dos plantas con techos de teja, bardas de piedra y rejas de herrería,
//    con un pórtico de teja sobre Ahuehuetes y la pared lateral (ventanas con protección) sobre Nogales;
//  - sobre Ahuehuetes: el edificio blanco de dos plantas con balcón de barandal rojo, la barda amarilla con
//    portón de malla rojo, y luego casas al azar; postes con cables;
//  - sobre Nogales: la cancha de básquet (azul sobre piso rojo) con malla ciclónica y muro azul oscuro,
//    y después un estacionamiento descubierto (sin coches); árboles en la banqueta.
// Marco local: x a lo largo de Nogales y z a lo largo de Ahuehuetes, desde la esquina de los lotes.
// Se genera con el menú 6.
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    static void EsquinaAhuehuetes(Transform g)
    {
        var raiz = Grupo(g, "Esquina Ahuehuetes");
        var tr = Polilinea(TRANSVERSALES[1]);
        var ahu = Desde(tr, TR_CRUCE[1], -1);      // Ahuehuetes hacia el noroeste (+ = lado de la "Y")
        var nog = Desde(tr, TR_CRUCE[1], 1);       // Nogales hacia el noreste (- = lado de la "Y")
        float oA = ORILLA + BANQUETA;               // Ahuehuetes es de un sentido: de ese lado solo la orilla
        float oNg = -(AnchoLados(1, 1).izq + BANQUETA);
        var dA = (ahu.En(60) - ahu.En(0)).normalized;
        var dN = (nog.En(60) - nog.En(0)).normalized;
        // esquina de los lotes: cruce de las dos líneas de lote
        var a0 = Lateral(ahu, 30, oA) - dA * 30;
        var n0 = Lateral(nog, 30, oNg) - dN * 30;
        float den = dA.x * dN.z - dA.z * dN.x;
        float sA = ((n0.x - a0.x) * dN.z - (n0.z - a0.z) * dN.x) / den;
        var T = a0 + dA * sA;
        Vector3 W(float x, float z) => T + dN * x + dA * z;
        var qA = Quaternion.LookRotation(dA);       // z local sobre Ahuehuetes
        var qN = Quaternion.LookRotation(dN);       // z local sobre Nogales
        const float FIN = 118f, Z_CASAS = 108f, Z_FIN = 172f;   // fondo sobre Nogales; casas y fondo sobre Ahuehuetes

        var amarillo = new Color(0.88f, 0.7f, 0.3f);
        var teja = new Color(0.6f, 0.3f, 0.2f);
        var piedra = new Color(0.72f, 0.7f, 0.63f);
        var herreria = new Color(0.3f, 0.22f, 0.16f);
        var malla = new Color(0.62f, 0.64f, 0.65f);
        var rnd = new System.Random(4242);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var ocupados = new List<Vector3[]>();
        Vector3[] Lote(float x0, float z0, float x1, float z1) => new[] { W(x0, z0), W(x1, z0), W(x1, z1), W(x0, z1) };

        // caja en el marco local (x de Nogales, z de Ahuehuetes), de y0 a y1
        void BoxL(Color c, float x0, float z0, float x1, float z1, float y0, float y1)
        {
            var centro = W((x0 + x1) / 2, (z0 + z1) / 2) + Vector3.up * (y0 + y1) / 2;
            // qA: z local = dA, x local = derecha de dA ≈ dN
            CajaM(c, centro, new Vector3(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0)), qA);
        }
        // barda de piedra sobre una recta (de p a q), con piedras de otro tono en las dos caras
        void BardaPiedra(Vector3 p, Vector3 q, float alto)
        {
            var t = (q - p).normalized;
            float L = Vector3.Distance(p, q);
            var rot = Quaternion.LookRotation(t);
            var lado = Vector3.Cross(t, Vector3.up);
            CajaM(piedra, (p + q) / 2 + Vector3.up * alto / 2, new Vector3(0.35f, alto, L), rot);
            CajaM(piedra * 0.92f, (p + q) / 2 + Vector3.up * (alto + 0.06f), new Vector3(0.45f, 0.12f, L + 0.1f), rot);
            int n = Mathf.RoundToInt(L * alto * 2.2f);
            foreach (float s in new[] { 1f, -1f })
                for (int i = 0; i < n; i++)
                {
                    var c = rnd.NextDouble() < 0.5 ? piedra * 0.82f : piedra * 1.1f;
                    CajaM(c, p + t * R(0.2f, L - 0.2f) + Vector3.up * R(0.2f, alto - 0.2f) + lado * s * 0.18f, new Vector3(0.03f, R(0.22f, 0.4f), R(0.3f, 0.6f)), rot);
                }
        }
        // reja de herrería (barrotes con remate) entre p y q
        void Herreria(Vector3 p, Vector3 q, float y0, float alto)
        {
            var t = (q - p).normalized;
            float L = Vector3.Distance(p, q);
            var rot = Quaternion.LookRotation(t);
            foreach (float y in new[] { y0 + 0.1f, y0 + alto - 0.1f, y0 + alto * 0.55f })
                CajaM(herreria, (p + q) / 2 + Vector3.up * y, new Vector3(0.05f, 0.05f, L), rot);
            for (float s = 0.1f; s < L; s += 0.14f)
                CajaM(herreria, p + t * s + Vector3.up * (y0 + alto / 2), new Vector3(0.025f, alto, 0.025f), rot);
        }
        // malla ciclónica recta de p a q
        void Ciclonica(Vector3 p, Vector3 q, float alto)
        {
            var eje = PoliDe(p, q);
            MuroMallaM(eje, 0, eje.Largo, 0, 0f, alto, malla, malla);
        }

        // ------------------------------------------------ casa amarilla en la punta
        var casaG = Grupo(raiz, "Casa amarilla");
        ocupados.Add(Lote(0, 0, 30, 22));
        // cuerpo sobre Nogales (pared lateral en la línea del lote) y cuerpo sobre Ahuehuetes, dos plantas
        BoxL(amarillo, 12, 0.1f, 28, 13, 0, 6.2f);
        BoxL(amarillo, 4, 8, 15, 21, 0, 6.2f);
        TejaCuatroAguas(W(20, 6.55f) + Vector3.up * 6.2f, qA, 14.5f, 17.6f, 2.2f, teja);
        TejaCuatroAguas(W(9.5f, 14.5f) + Vector3.up * 6.2f, qA, 14.6f, 12.6f, 2.2f, teja);
        // ventanas con protección sobre Nogales (cara z = 0) y sobre Ahuehuetes (cara x = 4)
        var afueraN = -dA;
        foreach (float x in new[] { 15.5f, 20.5f, 25f })
            foreach (float y in new[] { 1.7f, 4.6f })
            {
                var p = W(x, 0.04f) + Vector3.up * y;
                CajaM(VIDRIO_OSCURO, p, new Vector3(1.6f, 1.3f, 0.06f), Quaternion.LookRotation(afueraN));
                for (float u = -0.7f; u <= 0.71f; u += 0.2f)
                    CajaM(herreria, p + dN * u + afueraN * 0.05f, new Vector3(0.03f, 1.35f, 0.03f), Quaternion.LookRotation(afueraN));
            }
        foreach (float z in new[] { 11f, 18f })
            CajaM(VIDRIO_OSCURO, W(3.96f, z) + Vector3.up * 4.6f, new Vector3(0.06f, 1.2f, 1.6f), qA);
        // pórtico de teja con reja de herrería sobre Ahuehuetes
        BoxL(amarillo, 0.1f, 9.5f, 0.6f, 10.2f, 0, 3f);
        BoxL(amarillo, 0.1f, 14.3f, 0.6f, 15f, 0, 3f);
        BoxL(amarillo, 0.1f, 9.5f, 4f, 15f, 2.7f, 3.1f);
        Herreria(W(0.3f, 10.2f), W(0.3f, 14.3f), 0, 2.6f);
        TejaCuatroAguas(W(2f, 12.25f) + Vector3.up * 3.1f, qA, 5f, 6.6f, 1.2f, teja);
        // bardas de piedra con rejas
        BardaPiedra(W(0, 0), W(4, 0), 2.6f);
        Herreria(W(4, 0), W(10, 0), 0.4f, 2.1f);
        BoxL(new Color(0.75f, 0.66f, 0.48f), 4, -0.1f, 10, 0.2f, 2.5f, 2.62f);
        BardaPiedra(W(10, 0), W(12, 0), 2.6f);
        BardaPiedra(W(0, 0), W(0, 9.5f), 2.6f);
        BardaPiedra(W(0, 15), W(0, 17), 2.6f);
        Herreria(W(0, 17), W(0, 20.5f), 0.4f, 2.1f);
        BardaPiedra(W(0, 20.5f), W(0, 22), 2.6f);
        // gabinete eléctrico en la esquina y jardín con árboles
        CajaM(new Color(0.72f, 0.72f, 0.7f), W(-0.6f, 2.5f) + Vector3.up * 1.6f, new Vector3(0.6f, 1.4f, 1.1f), qA);
        Poligono(casaG, "Jardín", Lote(0.3f, 0.3f, 11.8f, 8), 0.02f, new Color(0.42f, 0.48f, 0.3f));
        Synty(casaG, "Environments/SM_Env_Tree_02", W(5, 4), 30, new Vector3(2.2f, 2f, 2.2f));
        Synty(casaG, "Environments/SM_Env_Tree_01", W(8.5f, 2.5f), 200, new Vector3(1.8f, 1.6f, 1.8f));

        // ------------------------------------------------ sobre Ahuehuetes: edificio blanco, barda amarilla y casas
        {
            var blanco = new Color(0.92f, 0.92f, 0.9f);
            ocupados.Add(Lote(0, 22, 16, 38));
            BoxL(blanco, 2.5f, 22.5f, 15, 37.5f, 0, 6.4f);
            BoxL(blanco, 1.2f, 22, 15.5f, 38, 6.4f, 6.7f);                 // losa con volado
            BoxL(blanco, 1.2f, 24, 2.5f, 36, 3.1f, 3.3f);                  // balcón
            BoxL(new Color(0.75f, 0.2f, 0.15f), 1.2f, 24, 1.3f, 36, 3.3f, 4.2f);
            foreach (float z in new[] { 26f, 31f, 35f })
            {
                CajaM(VIDRIO_OSCURO, W(2.46f, z) + Vector3.up * 1.6f, new Vector3(0.06f, 1.2f, 1.5f), qA);
                CajaM(VIDRIO_OSCURO, W(2.46f, z) + Vector3.up * 4.7f, new Vector3(0.06f, 1.4f, 1.6f), qA);
            }
            CajaM(new Color(0.15f, 0.15f, 0.16f), W(2.46f, 28.5f) + Vector3.up * 5.3f, new Vector3(0.06f, 0.4f, 0.4f), qA);
            BardaPiedra(W(0, 22), W(0, 24), 2.2f);
            // barda amarilla de textura, portón de malla rojo y cochera
            var amarilloT = new Color(0.82f, 0.66f, 0.28f);
            ocupados.Add(Lote(0, 38, 18, 48));
            BoxL(amarilloT, -0.05f, 38, 0.3f, 43, 0, 2.4f);
            BoxL(new Color(0.55f, 0.55f, 0.53f), 0.3f, 38, 0.6f, 43, 2.4f, 2.7f);
            var rojo = new Color(0.72f, 0.16f, 0.13f);
            BoxL(rojo, 0, 43, 0.2f, 47.8f, 2.1f, 2.2f);
            BoxL(rojo, 0, 43, 0.2f, 43.1f, 0, 2.2f);
            BoxL(rojo, 0, 47.7f, 0.2f, 47.8f, 0, 2.2f);
            BoxL(malla, 0.08f, 43.1f, 0.12f, 47.7f, 0.05f, 2.1f);
            BoxL(amarilloT, -0.1f, 47.8f, 0.4f, 48.4f, 0, 2.6f);
            Poligono(raiz, "Cochera", Lote(0.3f, 43, 12, 47.8f), 0.03f, new Color(0.7f, 0.69f, 0.66f));
            BoxL(blanco, 4, 38.3f, 17, 47.5f, 0, 3.1f);
            BoxL(new Color(0.85f, 0.85f, 0.83f), 4, 38.3f, 17, 47.5f, 3.1f, 3.35f);
            CajaM(new Color(0.1f, 0.1f, 0.11f), W(10, 40) + Vector3.up * 4, new Vector3(1.1f, 1.3f, 1.1f), qA);
            // casas al azar hasta el fondo
            for (float z = 49; z < Z_CASAS - 4;)
            {
                float w = Mathf.Min(R(7f, 10f), Z_CASAS - z);
                if (w < 6) break;
                float D = R(15f, 19f);
                var casa = Lote(0, z, D, z + w);
                bool libre = true;
                foreach (var oc in ocupados) if (Encima(oc, casa)) { libre = false; break; }
                if (libre)
                {
                    ocupados.Add(casa);
                    Casa(W(0, z + w / 2), dA, dN, w, D, rnd);
                }
                z += w;
            }
        }

        // ------------------------------------------------ sobre Nogales: canchas de básquet (toda la franja hasta el fondo)
        {
            var can = Grupo(raiz, "Canchas");
            const float X0 = 31, Z1 = 27;
            float X1 = FIN;
            ocupados.Add(Lote(X0, 0, X1, Z1));
            Poligono(can, "Piso", Lote(X0, 0.3f, X1, Z1), 0.04f, new Color(0.58f, 0.33f, 0.3f));
            var azul = new Color(0.33f, 0.55f, 0.85f);
            var linea = new Color(0.95f, 0.95f, 0.95f);
            var rl = qN;
            const int N = 3;
            for (int i = 0; i < N; i++)
            {
                float xc = X0 + (X1 - X0) * (i + 0.5f) / N, zc = Z1 / 2 + 0.3f;
                CajaM(azul, W(xc, zc) + Vector3.up * 0.06f, new Vector3(15f, 0.02f, 26f), rl);
                CajaM(linea, W(xc, zc) + Vector3.up * 0.075f, new Vector3(15f, 0.01f, 0.08f), rl);
                foreach (float s in new[] { -1f, 1f })
                {
                    // líneas: laterales, finales, tiro libre y área
                    CajaM(linea, W(xc, zc) + dA * s * 7.5f + Vector3.up * 0.075f, new Vector3(0.08f, 0.01f, 26f), rl);
                    CajaM(linea, W(xc, zc) + dN * s * 13f + Vector3.up * 0.075f, new Vector3(15f, 0.01f, 0.08f), rl);
                    CajaM(linea, W(xc, zc) + dN * s * 10.2f + Vector3.up * 0.075f, new Vector3(4.9f, 0.01f, 0.08f), rl);
                    foreach (float u in new[] { -2.45f, 2.45f })
                        CajaM(linea, W(xc, zc) + dN * s * 11.6f + dA * u + Vector3.up * 0.075f, new Vector3(0.08f, 0.01f, 2.8f), rl);
                    // tablero y poste
                    var b = W(xc, zc) + dN * s * 13.6f;
                    CajaM(new Color(0.85f, 0.86f, 0.87f), b + Vector3.up * 1.7f, new Vector3(0.2f, 3.4f, 0.2f), rl);
                    CajaM(new Color(0.85f, 0.86f, 0.87f), b - dN * s * 0.6f + Vector3.up * 3.3f, new Vector3(0.1f, 0.1f, 1.2f), rl);
                    CajaM(new Color(0.96f, 0.96f, 0.96f), b - dN * s * 1.2f + Vector3.up * 3.6f, new Vector3(1.8f, 1.05f, 0.06f), rl);
                    CajaM(new Color(0.9f, 0.4f, 0.1f), b - dN * s * 1.45f + Vector3.up * 3.05f, new Vector3(0.45f, 0.03f, 0.45f), rl);
                }
            }
            // malla ciclónica alta alrededor y muro azul oscuro del lado de la casa
            Ciclonica(W(X0, 0.3f), W(X1, 0.3f), 3.6f);
            Ciclonica(W(X1, 0.3f), W(X1, Z1), 3.6f);
            Ciclonica(W(X0, Z1), W(X1, Z1), 3.6f);
            BoxL(new Color(0.22f, 0.27f, 0.35f), X0 - 0.3f, 0.3f, X0, Z1, 0, 2.6f);
            Ciclonica(W(X0, 0.3f), W(X0, Z1), 5f);
            CajaM(new Color(0.1f, 0.1f, 0.11f), W(X0 - 3, 18) + Vector3.up * 3.6f, new Vector3(1.3f, 1.5f, 1.3f), qA);
        }

        // ------------------------------------------------ estacionamiento detrás (sin coches): de las canchas al fondo,
        // y arriba de las casas hasta Ahuehuetes
        {
            var est = Grupo(raiz, "Estacionamiento");
            var asf = new Color(0.4f, 0.4f, 0.42f);
            var zona1 = Lote(20, 27, FIN, Z_CASAS);
            var zona2 = Lote(0.3f, Z_CASAS, FIN, Z_FIN);
            Poligono(est, "Asfalto 1", zona1, 0.03f, asf);
            Poligono(est, "Asfalto 2", zona2, 0.03f, asf);
            Ciclonica(W(FIN, 27), W(FIN, Z_FIN), 2.2f);
            Ciclonica(W(0.3f, Z_FIN), W(FIN, Z_FIN), 2.2f);
            Ciclonica(W(0.3f, Z_CASAS), W(0.3f, Z_FIN - 8), 2.2f);       // con la entrada por Ahuehuetes al fondo
            for (float x = 8; x < FIN - 3; x += 17)
                for (float z = 30; z < Z_FIN - 3; z += 2.7f)
                {
                    var a = W(x - 2.75f, z);
                    var b = W(x + 2.75f, z);
                    bool dentro = (DentroPoligono(zona1, a) && DentroPoligono(zona1, b)) || (DentroPoligono(zona2, a) && DentroPoligono(zona2, b));
                    if (!dentro) continue;
                    CajaM(new Color(0.93f, 0.93f, 0.9f), W(x, z) + Vector3.up * 0.045f, new Vector3(5.5f, 0.01f, 0.1f), qA);
                }
        }

        // ------------------------------------------------ banquetas: árboles, bolardos, postes y cables
        var ban = Grupo(raiz, "Banquetas");
        int k = 0;
        for (float x = 14; x < FIN - 4; x += 10, k++)
        {
            var q = W(x, -1.6f) + Vector3.up * ALTO_BANQUETA;
            Synty(ban, "Environments/SM_Env_Tree_0" + (k % 2 == 0 ? 3 : 1), q, k * 61 % 360, new Vector3(1.6f, 1.7f, 1.6f));
            if (k % 3 == 1) Caja(ban, "Arbusto", q + Vector3.up * 0.4f, new Vector3(1.5f, 0.8f, 1.5f), k * 20, new Color(0.3f, 0.45f, 0.22f));
        }
        foreach (var (x, z) in new[] { (-1.2f, -1.2f), (1.2f, -1.6f), (3f, -1.8f), (-1.6f, 1.2f), (-1.8f, 3f) })
            CajaM(new Color(0.24f, 0.25f, 0.28f), W(x, z) + Vector3.up * (ALTO_BANQUETA + 0.45f), new Vector3(0.22f, 0.9f, 0.22f), qA);
        PosteAlto(ban, ahu, DistanciaSobre(ahu, W(-2.4f, 2)), oA - 2.4f, false, 9f);
        var postes = new List<Vector3>();
        for (float z = 26; z < Z_FIN + 10; z += 33)
        {
            var q = W(-2.5f, z) + Vector3.up * ALTO_BANQUETA;
            postes.Add(q);
            Cilindro(ban, "Poste", q + Vector3.up * 5.5f, 0.16f, 11, new Color(0.6f, 0.6f, 0.58f));
            Caja(ban, "Cruceta", q + Vector3.up * 10.2f, new Vector3(2.2f, 0.12f, 0.12f), Mathf.Atan2(dA.x, dA.z) * Mathf.Rad2Deg, new Color(0.5f, 0.5f, 0.48f));
        }
        for (int i = 0; i + 1 < postes.Count; i++)
            foreach (var (h, s) in new[] { (10.3f, 1f), (10.3f, -1f), (8.4f, 0.2f) })
                Cable(postes[i] + Vector3.up * h + dN * s, postes[i + 1] + Vector3.up * h + dN * s, new Color(0.08f, 0.08f, 0.09f));
    }

    // techo de teja a cuatro aguas sobre un rectángulo (ancho en x local, largo en z local de `q`)
    static void TejaCuatroAguas(Vector3 baseCentro, Quaternion q, float ancho, float largo, float alto, Color c)
    {
        float hx = ancho / 2, hz = largo / 2;
        bool largoZ = largo >= ancho;
        float r = largoZ ? hz - hx : hx - hz;
        Vector3 L(float x, float y, float z) => baseCentro + q * new Vector3(x, y, z);
        Vector3 r0 = largoZ ? L(0, alto, -r) : L(-r, alto, 0);
        Vector3 r1 = largoZ ? L(0, alto, r) : L(r, alto, 0);
        var e00 = L(-hx, 0, -hz); var e10 = L(hx, 0, -hz); var e11 = L(hx, 0, hz); var e01 = L(-hx, 0, hz);
        var up = q * Vector3.up;
        if (largoZ)
        {
            Quad(c, e10, e11, r1, r0, q * Vector3.right + up);
            Quad(c, e01, e00, r0, r1, q * Vector3.left + up);
            Quad(c, e00, e10, r0, r0, q * Vector3.back + up);
            Quad(c, e11, e01, r1, r1, q * Vector3.forward + up);
        }
        else
        {
            Quad(c, e01, e11, r1, r0, q * Vector3.forward + up);
            Quad(c, e10, e00, r0, r1, q * Vector3.back + up);
            Quad(c, e00, e01, r0, r0, q * Vector3.left + up);
            Quad(c, e11, e10, r1, r1, q * Vector3.right + up);
        }
        // alero
        CajaM(c * 0.8f, baseCentro - up * 0.08f, new Vector3(ancho, 0.16f, largo), q);
    }
}
