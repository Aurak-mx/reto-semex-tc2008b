// Colonias alrededor de la intersección C (sin detalle, casas al azar), según las satelitales:
//  - al oriente de Jesús Cantú Leal y al norte de Ricardo Covarrubias: calles Jabatos (paralela a Ricardo
//    Covarrubias), Atlante y Tigres (perpendiculares a Cantú Leal), Oro y Cruz Azul (paralelas a Cantú Leal)
//    y el Parque Estadio Tec entre Atlante, Jabatos, Oro y Cruz Azul;
//  - entre Luis Elizondo y Ricardo Covarrubias: Kiel y Nantes (paralelas a Luis Elizondo) y Porto Alegre
//    (paralela a Ricardo Covarrubias);
//  - un OXXO en la esquina de Jesús Cantú Leal con Ricardo Covarrubias.
// Las casas son cajas de una o dos plantas con techo plano, cochera, ventanas y tinaco, en mallas
// combinadas por color (se guardan con las de E1). Se genera con el menú 6.
using System.Collections.Generic;
using UnityEngine;

public static partial class EscenaFinal
{
    // calle para acomodar casas: eje y distancia del eje a la línea de los lotes a cada lado (+ derecha, - izquierda)
    class CalleLote
    {
        public Poli eje;
        public float pos, neg;
    }

    static readonly Color[] FACHADAS =
    {
        new(0.93f, 0.92f, 0.88f), new(0.9f, 0.86f, 0.76f), new(0.86f, 0.8f, 0.7f), new(0.8f, 0.8f, 0.78f),
        new(0.9f, 0.75f, 0.62f), new(0.78f, 0.52f, 0.4f), new(0.93f, 0.86f, 0.6f), new(0.72f, 0.8f, 0.84f),
        new(0.68f, 0.66f, 0.62f), new(0.95f, 0.95f, 0.95f),
    };
    static readonly Color[] TECHOS = { new(0.86f, 0.86f, 0.84f), new(0.74f, 0.74f, 0.72f), new(0.66f, 0.36f, 0.27f), new(0.92f, 0.92f, 0.9f) };
    static readonly Color[] PORTONES = { new(0.16f, 0.16f, 0.17f), new(0.9f, 0.9f, 0.88f), new(0.45f, 0.3f, 0.2f), new(0.4f, 0.42f, 0.44f) };

    static void ColoniasC(Transform g)
    {
        var raiz = Grupo(g, "Colonias C");
        var gr = Polilinea(GARCIA_ROEL);
        var jcl = Desde(Polilinea(TRANSVERSALES[2]), TR_CRUCE[2], -1);   // Jesús Cantú Leal hacia el norte (+ = oriente)
        var le = Desde(Polilinea(TRANSVERSALES[2]), TR_CRUCE[2], 1);     // Luis Elizondo hacia el suroeste (- = oriente)
        var rc = Desde(gr, GR_CRUCES[2], 1);                              // Ricardo Covarrubias hacia el oriente (- = norte)
        float oJ = AnchoLados(2, 0).der + BANQUETA;
        float oRn = AnchoLados(2, 2).izq + BANQUETA, oRs = AnchoLados(2, 2).der + BANQUETA;
        float oL = AnchoLados(2, 1).izq + BANQUETA;
        const float MEDIO = 6.2f, ASF = 3.8f;      // calles de colonia: del eje al lote y al borde del asfalto

        var ny = (jcl.En(150) - jcl.En(0)).normalized;          // norte (Cantú Leal)
        var e = new Vector3(ny.z, 0, -ny.x);                     // oriente, perpendicular a Cantú Leal
        var r = (rc.En(rc.Largo) - rc.En(0)).normalized;         // Ricardo Covarrubias
        var nR = new Vector3(-r.z, 0, r.x);                      // norte, perpendicular a Ricardo Covarrubias
        var dL = (le.En(115) - le.En(0)).normalized;             // Luis Elizondo (primer tramo)
        var eL = new Vector3(-dL.z, 0, dL.x);                    // oriente, perpendicular a Luis Elizondo
        if (Vector3.Dot(eL, Vector3.right) < 0) eL = -eL;

        // esquinas de lotes de la intersección
        Vector3 K = jcl.En(0);
        for (float s = 0; s < 80; s += 0.1f)
        {
            K = Lateral(jcl, s, oJ);
            if (OffsetSobre(rc, K) <= -oRn) break;
        }
        Vector3 K2 = rc.En(0);
        for (float d = 0; d < 80; d += 0.1f)
        {
            K2 = Lateral(rc, d, oRs);
            if (OffsetSobre(le, K2) <= -oL) break;
        }
        float dRcEnd = rc.Largo;
        var E = Lateral(rc, dRcEnd, -oRn);
        var E2 = Lateral(rc, dRcEnd, oRs);

        // punto sobre una recta paralela a `dir` que pasa por `p0`, donde la coordenada sobre `eje` vale `u`
        Vector3 SobreRecta(Vector3 p0, Vector3 dir, Vector3 ejeU, float u) => p0 + dir * ((u - Vector3.Dot(p0 - K, ejeU)) / Vector3.Dot(dir, ejeU));

        var asfalto = new Color(0.33f, 0.33f, 0.35f);
        var banqueta = new Color(0.76f, 0.75f, 0.72f);
        var calles = new List<CalleLote>
        {
            new() { eje = jcl, pos = oJ, neg = 999 },
            new() { eje = rc, pos = oRs, neg = oRn },
            new() { eje = le, pos = 999, neg = oL },
        };
        var locales = new List<(Poli eje, string nombre)>();
        void Local(string nombre, Vector3 a, Vector3 b)
        {
            var p = PoliDe(a, b);
            calles.Add(new CalleLote { eje = p, pos = MEDIO, neg = MEDIO });
            locales.Add((p, nombre));
        }

        // ------------------------------------------------ al norte de Ricardo Covarrubias (oriente de Cantú Leal)
        float uE = Vector3.Dot(E - K, e);
        const float V_TOPE = 186f;
        var regionN = new List<Vector3> { K };
        for (float d = DistanciaSobre(rc, K) + 5; d < dRcEnd; d += 8) regionN.Add(Lateral(rc, d, -oRn));
        regionN.Add(E);
        regionN.Add(K + e * uE + ny * V_TOPE);
        regionN.Add(K + ny * V_TOPE);
        var regN = regionN.ToArray();

        var jabatos0 = K + nR * 49 - r * BANQUETA * 1.3f;
        Local("Jabatos", jabatos0, jabatos0 + r * (uE + 10));
        foreach (var (nom, v) in new[] { ("Atlante", 90f), ("Tigres", 131f) })
            Local(nom, K + ny * v - e * BANQUETA, K + ny * v + e * (uE + 10));
        foreach (var (nom, u) in new[] { ("Oro", 86f), ("Cruz Azul", 131f) })
        {
            var a = SobreRecta(K, r, e, u) - nR * BANQUETA;
            Local(nom, a, K + e * u + ny * (V_TOPE + 8));
        }

        // ------------------------------------------------ entre Luis Elizondo y Ricardo Covarrubias
        const float V_SUR = 112f;
        var regionS = new List<Vector3> { K2 };
        for (float d = DistanciaSobre(rc, K2) + 5; d < dRcEnd; d += 8) regionS.Add(Lateral(rc, d, oRs));
        regionS.Add(E2);
        regionS.Add(E2 - nR * V_SUR);
        var ladoL = new List<Vector3>();
        for (float d = DistanciaSobre(le, K2) + 2; d < le.Largo; d += 6)
        {
            var q = Lateral(le, d, -oL);
            if (Vector3.Dot(K2 - q, nR) > V_SUR) { ladoL.Add(q); break; }
            ladoL.Add(q);
        }
        ladoL.Reverse();
        regionS.AddRange(ladoL);
        var regS = regionS.ToArray();

        var porto0 = K2 - nR * 82 - r * 60;
        Local("Porto Alegre", porto0, porto0 + r * (Vector3.Dot(E2 - porto0, r) + 10));
        foreach (var (nom, u) in new[] { ("Kiel", 46f), ("Nantes", 106f) })
        {
            var p0 = K2 + eL * u;
            var a = p0 - dL * (Vector3.Dot(p0 - K2, nR) / Vector3.Dot(dL, nR)) + nR * BANQUETA;   // sobre la banqueta de Ricardo Covarrubias
            Local(nom, a, a + dL * (V_SUR + 20) / Mathf.Abs(Vector3.Dot(dL, nR)));
        }

        // ------------------------------------------------ calles locales: asfalto encima de las banquetas
        var calleG = Grupo(raiz, "Calles");
        foreach (var (eje, nom) in locales)
        {
            var a = eje.p[0];
            var b = eje.p[1];
            var t = (b - a).normalized;
            var n = new Vector3(t.z, 0, -t.x);
            // recortar a las regiones (un poco más allá, hasta la orilla)
            float s0 = 0, s1 = eje.Largo;
            bool Dentro(float s) => DentroPoligono(regN, eje.En(s)) || DentroPoligono(regS, eje.En(s));
            while (s0 < s1 && !Dentro(s0 + 4)) s0 += 1;
            while (s1 > s0 && !Dentro(s1 - 4)) s1 -= 1;
            if (s1 - s0 < 5) continue;
            var g2 = Grupo(calleG, nom);
            Poligono(g2, "Banqueta", new[] { eje.En(s0) + n * MEDIO, eje.En(s1) + n * MEDIO, eje.En(s1) - n * MEDIO, eje.En(s0) - n * MEDIO }, ALTO_BANQUETA, banqueta);
            Poligono(g2, "Asfalto", new[] { eje.En(s0) + n * ASF, eje.En(s1) + n * ASF, eje.En(s1) - n * ASF, eje.En(s0) - n * ASF }, ALTO_BANQUETA + 0.01f, asfalto);
            for (float s = s0 + 2; s < s1 - 2; s += 6)
                CajaM(new Color(0.85f, 0.85f, 0.8f), eje.En(s + 1.25f) + Vector3.up * (ALTO_BANQUETA + 0.02f), new Vector3(0.12f, 0.01f, 2.5f), Quaternion.LookRotation(t));
        }

        // ------------------------------------------------ ocupados: OXXO y parque
        var ocupados = new List<Vector3[]>();
        // OXXO en la esquina (frente a Cantú Leal, con cajones adelante)
        {
            var ox = Grupo(raiz, "OXXO");
            Vector3 U(float u, float v) => SobreRecta(K, r, e, u) + ny * v;
            var lote = new[] { U(0, 0), U(22, 0), U(22, 24), U(0, 24) };
            ocupados.Add(lote);
            Poligono(ox, "Estacionamiento", lote, 0.03f, new Color(0.4f, 0.4f, 0.42f));
            var q = Quaternion.LookRotation(-e);                 // fachada hacia Cantú Leal
            var c = U(16, 13.5f);
            var blancoOx = new Color(0.93f, 0.92f, 0.9f);
            var rojo = new Color(0.82f, 0.1f, 0.12f);
            var amarillo = new Color(0.98f, 0.76f, 0.1f);
            CajaM(blancoOx, c + Vector3.up * 2.4f, new Vector3(16, 4.8f, 11), q);
            // franja roja con línea amarilla arriba de la fachada y en el costado sobre Ricardo Covarrubias
            CajaM(rojo, c + q * new Vector3(0, 4.25f, 5.6f), new Vector3(16.2f, 1.1f, 0.25f), q);
            CajaM(amarillo, c + q * new Vector3(0, 3.62f, 5.62f), new Vector3(16.2f, 0.16f, 0.25f), q);
            CajaM(rojo, c + q * new Vector3(-8.1f, 4.25f, 0), new Vector3(0.25f, 1.1f, 11.2f), q);
            CajaM(amarillo, c + q * new Vector3(-8.12f, 3.62f, 0), new Vector3(0.25f, 0.16f, 11.2f), q);
            // vidrio y puerta
            CajaM(VIDRIO, c + q * new Vector3(1.5f, 1.55f, 5.52f), new Vector3(11, 2.5f, 0.1f), q);
            CajaM(new Color(0.55f, 0.56f, 0.58f), c + q * new Vector3(-3.5f, 1.3f, 5.56f), new Vector3(2.2f, 2.6f, 0.1f), q);
            // marquesina
            CajaM(new Color(0.85f, 0.85f, 0.83f), c + q * new Vector3(0, 3.3f, 7f), new Vector3(16, 0.2f, 3f), q);
            LogoOxxo(c + q * new Vector3(2.5f, 4.25f, 5.75f), q, 1f, rojo, amarillo);
            // totem en la esquina
            var t0 = U(2.5f, 3f);
            CajaM(new Color(0.6f, 0.6f, 0.6f), t0 + Vector3.up * 3, new Vector3(0.35f, 6, 0.35f), q);
            CajaM(rojo, t0 + Vector3.up * 6.6f, new Vector3(3.2f, 1.6f, 0.4f), q);
            LogoOxxo(t0 + Vector3.up * 6.6f + q * new Vector3(0, 0, 0.21f), q, 0.7f, rojo, amarillo);
            LogoOxxo(t0 + Vector3.up * 6.6f + q * new Vector3(0, 0, -0.21f), q * Quaternion.Euler(0, 180, 0), 0.7f, rojo, amarillo);
            // cajones
            for (float v = 4; v < 22; v += 2.7f)
                CajaM(new Color(0.95f, 0.95f, 0.93f), U(5, v) + Vector3.up * 0.045f, new Vector3(0.1f, 0.01f, 5), Quaternion.LookRotation(e));
            Synty(ox, "Environments/SM_Env_Tree_01", U(1.2f, 20), 40, new Vector3(1.4f, 1.6f, 1.4f));
        }
        // Parque Estadio Tec: entre Atlante, Jabatos, Oro y Cruz Azul
        {
            var pq = Grupo(raiz, "Parque Estadio Tec");
            var jabN = K + nR * (49 + MEDIO);
            var parque = new[]
            {
                SobreRecta(jabN, r, e, 86 + MEDIO), SobreRecta(jabN, r, e, 131 - MEDIO),
                K + e * (131 - MEDIO) + ny * (90 - MEDIO), K + e * (86 + MEDIO) + ny * (90 - MEDIO),
            };
            ocupados.Add(parque);
            Poligono(pq, "Pasto", parque, 0.04f, new Color(0.5f, 0.52f, 0.34f));
            var cP = (parque[0] + parque[1] + parque[2] + parque[3]) / 4;
            foreach (var (a, b) in new[] { (parque[0], parque[2]), (parque[1], parque[3]) })
            {
                var t = (b - a).normalized;
                CajaM(new Color(0.7f, 0.66f, 0.58f), (a + b) / 2 + Vector3.up * 0.06f, new Vector3(1.8f, 0.04f, Vector3.Distance(a, b) - 1), Quaternion.LookRotation(t));
            }
            var rndP = new System.Random(77);
            for (int i = 0; i < 26; i++)
            {
                var q = Vector3.Lerp(Vector3.Lerp(parque[0], parque[1], (float)rndP.NextDouble()), Vector3.Lerp(parque[3], parque[2], (float)rndP.NextDouble()), (float)rndP.NextDouble());
                q = Vector3.Lerp(q, cP, 0.08f);
                Synty(pq, "Environments/SM_Env_Tree_0" + (i % 3 == 0 ? 1 : 3), q, i * 37 % 360, new Vector3(2, 2.1f, 2));
            }
        }

        // ------------------------------------------------ casas
        int casas = LlenarCasas(calles, new[] { regN, regS }, ocupados, new System.Random(2008));

        // árboles sueltos en las banquetas de las calles locales
        var arb = Grupo(raiz, "Árboles");
        int k = 0;
        foreach (var (eje, _) in locales)
            for (float s = 8; s < eje.Largo - 8; s += 23, k++)
            {
                int lado = k % 2 == 0 ? 1 : -1;
                var t = (eje.p[1] - eje.p[0]).normalized;
                var q = eje.En(s + (k * 7) % 9) + new Vector3(t.z, 0, -t.x) * lado * (MEDIO - 1.1f);
                if (!DentroPoligono(regN, q) && !DentroPoligono(regS, q)) continue;
                Synty(arb, "Environments/SM_Env_Tree_0" + (k % 3 == 0 ? 1 : 3), q + Vector3.up * ALTO_BANQUETA, k * 41 % 360, new Vector3(1.6f, 1.8f, 1.6f));
            }
        Debug.Log($"Colonias C: {casas} casas");
    }

    // casas al azar con frente a las calles, a los dos lados de cada una: dentro de alguna región, sin pisar
    // ninguna calle (de su eje a la línea de lotes) ni lo ya ocupado. Devuelve cuántas puso.
    static int LlenarCasas(List<CalleLote> calles, Vector3[][] regiones, List<Vector3[]> ocupados, System.Random rnd)
    {
        float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        bool Libre(Vector3[] casa)
        {
            var c = (casa[0] + casa[1] + casa[2] + casa[3]) / 4;
            foreach (var q in casa)
            {
                var qi = Vector3.Lerp(q, c, 0.03f);
                bool dentro = false;
                foreach (var r in regiones) if (DentroPoligono(r, qi)) { dentro = true; break; }
                if (!dentro) return false;
                foreach (var cl in calles)
                {
                    var (d, o) = Proyeccion(cl.eje, qi);
                    if (d < -1 || d > cl.eje.Largo + 1) continue;
                    if (o >= 0 && o < cl.pos - 0.05f) return false;
                    if (o < 0 && -o < cl.neg - 0.05f) return false;
                }
            }
            foreach (var oc in ocupados)
                if (Encima(oc, casa)) return false;
            return true;
        }

        int casas = 0;
        foreach (var cl in calles)
            foreach (int lado in new[] { 1, -1 })
            {
                float medio = lado > 0 ? cl.pos : cl.neg;
                if (medio > 100) continue;
                for (float d = -5; d < cl.eje.Largo + 5;)
                {
                    float w = Rand(6.5f, 10f);
                    float dm = d + w / 2;
                    var t = (cl.eje.En(dm + 1) - cl.eje.En(dm - 1)).normalized;
                    var nOut = new Vector3(t.z, 0, -t.x) * lado;            // del eje hacia el lote
                    var frente = cl.eje.En(dm) + nOut * medio;
                    bool puesta = false;
                    foreach (float D in new[] { Rand(14f, 19f), 12f, 9f, 6.5f })
                    {
                        var casa = new[] { frente - t * w / 2, frente + t * w / 2, frente + t * w / 2 + nOut * D, frente - t * w / 2 + nOut * D };
                        if (!Libre(casa)) continue;
                        ocupados.Add(casa);
                        Casa(frente, t, nOut, w, D, rnd);
                        casas++;
                        puesta = true;
                        break;
                    }
                    d += puesta ? w : 1.5f;
                }
            }
        return casas;
    }

    // casa de 1 o 2 plantas: frente sobre la línea del lote, `t` a lo largo de la calle, `n` hacia el fondo
    static void Casa(Vector3 frente, Vector3 t, Vector3 n, float w, float D, System.Random rnd)
    {
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var fach = FACHADAS[rnd.Next(FACHADAS.Length)];
        var techo = rnd.NextDouble() < 0.1 ? TECHOS[2] : TECHOS[new[] { 0, 1, 3 }[rnd.Next(3)]];
        var porton = PORTONES[rnd.Next(PORTONES.Length)];
        var q = Quaternion.LookRotation(n);                   // z local = hacia el fondo, x local = -t o t
        var der = q * Vector3.right;
        bool dos = rnd.NextDouble() < 0.55;
        float ret = rnd.NextDouble() < 0.6 ? R(2.5f, 5f) : 0;  // cochera descubierta al frente
        ret = Mathf.Min(ret, D - 6);
        float H = dos ? R(5.6f, 6.4f) : R(2.8f, 3.3f);
        float fondo = D - ret;
        var c0 = frente + n * (ret + fondo / 2);
        CajaM(fach, c0 + Vector3.up * H / 2, new Vector3(w - 0.15f, H, fondo), q);
        CajaM(techo, c0 + Vector3.up * (H + 0.12f), new Vector3(w - 0.05f, 0.25f, fondo + 0.1f), q);
        // pretil del frente
        CajaM(fach, frente + n * (ret + 0.1f) + Vector3.up * (H + 0.45f), new Vector3(w - 0.15f, 0.7f, 0.2f), q);
        var cara = frente + n * (ret - 0.04f);
        // portón de cochera y puerta / ventana en la planta baja
        float xP = R(-0.2f, 0.2f) * w;
        bool garaje = w > 7.2f && rnd.NextDouble() < 0.75;
        if (garaje)
        {
            CajaM(porton, cara + der * (xP - w * 0.18f) + Vector3.up * 1.15f, new Vector3(Mathf.Min(3.2f, w * 0.45f), 2.3f, 0.1f), q);
            CajaM(VIDRIO_OSCURO, cara + der * (xP + w * 0.25f) + Vector3.up * 1.6f, new Vector3(1.6f, 1.2f, 0.1f), q);
        }
        else
        {
            CajaM(porton, cara + der * (xP - 1.2f) + Vector3.up * 1.05f, new Vector3(1f, 2.1f, 0.1f), q);
            CajaM(VIDRIO_OSCURO, cara + der * (xP + 1.4f) + Vector3.up * 1.6f, new Vector3(2f, 1.2f, 0.1f), q);
        }
        if (dos)
        {
            int nv = w > 8 ? 2 : 1;
            for (int i = 0; i < nv; i++)
            {
                float x = nv == 1 ? xP : (i == 0 ? -w * 0.22f : w * 0.22f);
                CajaM(VIDRIO_OSCURO, cara + der * x + Vector3.up * 4.4f, new Vector3(1.8f, 1.3f, 0.1f), q);
            }
            if (rnd.NextDouble() < 0.3)   // volado / balcón
                CajaM(fach * 0.92f, frente + n * (ret - 0.5f) + Vector3.up * 3.05f, new Vector3(w * 0.6f, 0.2f, 1.1f), q);
        }
        // barda o reja al frente de la cochera
        if (ret > 0)
        {
            CajaM(fach * 0.9f, frente + n * ret * 0.5f - der * (w / 2 - 0.1f) + Vector3.up * 0.9f, new Vector3(0.2f, 1.8f, ret), q);
            if (rnd.NextDouble() < 0.5)
            {
                CajaM(fach * 0.9f, frente + n * 0.1f + Vector3.up * 0.3f, new Vector3(w - 0.2f, 0.6f, 0.2f), q);
                CajaM(new Color(0.15f, 0.15f, 0.16f), frente + n * 0.1f + Vector3.up * 1.25f, new Vector3(w - 0.2f, 1.3f, 0.05f), q);
            }
            CajaM(new Color(0.55f, 0.55f, 0.53f), frente + n * ret * 0.5f + Vector3.up * 0.02f, new Vector3(w - 0.4f, 0.03f, ret), q);
        }
        // tinaco y, a veces, un cuarto de azotea
        var cT = c0 + n * R(0, fondo * 0.35f) + der * R(-w * 0.3f, w * 0.3f) + Vector3.up * (H + 0.25f);
        CajaM(new Color(0.1f, 0.1f, 0.11f), cT + Vector3.up * 0.65f, new Vector3(1.1f, 1.3f, 1.1f), q);
        if (rnd.NextDouble() < 0.25)
            CajaM(fach, c0 + n * fondo * 0.3f + Vector3.up * (H + 1.3f), new Vector3(w * 0.4f, 2.4f, 3.5f), q);
    }

    // letrero de OXXO: rojo con franjas amarillas y letras blancas (O X X O), mirando hacia -z local de `q`… hacia afuera
    static void LogoOxxo(Vector3 c, Quaternion q, float esc, Color rojo, Color amarillo)
    {
        var blanco = new Color(0.98f, 0.98f, 0.98f);
        float W = 4.2f * esc, Hh = 1f * esc;
        CajaM(rojo, c, new Vector3(W, Hh, 0.08f), q);
        CajaM(amarillo, c + q * new Vector3(0, Hh * 0.42f, 0.05f), new Vector3(W, Hh * 0.12f, 0.04f), q);
        CajaM(amarillo, c + q * new Vector3(0, -Hh * 0.42f, 0.05f), new Vector3(W, Hh * 0.12f, 0.04f), q);
        float l = Hh * 0.5f, g = 0.09f * esc;
        for (int i = 0; i < 4; i++)
        {
            var p = c + q * new Vector3((-1.5f + i) * W / 4.4f, 0, 0.07f);
            if (i == 0 || i == 3)
            {
                CajaM(blanco, p + q * new Vector3(0, l / 2, 0), new Vector3(l, g, 0.03f), q);
                CajaM(blanco, p + q * new Vector3(0, -l / 2, 0), new Vector3(l, g, 0.03f), q);
                CajaM(blanco, p + q * new Vector3(l / 2, 0, 0), new Vector3(g, l, 0.03f), q);
                CajaM(blanco, p + q * new Vector3(-l / 2, 0, 0), new Vector3(g, l, 0.03f), q);
            }
            else
            {
                CajaM(blanco, p, new Vector3(g, l * 1.35f, 0.03f), q * Quaternion.Euler(0, 0, 45));
                CajaM(blanco, p, new Vector3(g, l * 1.35f, 0.03f), q * Quaternion.Euler(0, 0, -45));
            }
        }
    }

    // distancia sobre el eje (puede ser negativa o pasar del largo) y desplazamiento lateral (+ a la derecha)
    static (float d, float o) Proyeccion(Poli eje, Vector3 q)
    {
        float mejor = float.MaxValue, dRes = 0, oRes = 0;
        int n = eje.p.Count;
        for (int i = 0; i < n - 1; i++)
        {
            var a = eje.p[i];
            var b = eje.p[i + 1];
            var ab = b - a;
            float L = ab.magnitude;
            var t = ab / L;
            float u = Vector3.Dot(q - a, t);
            float uc = u;
            if (i > 0) uc = Mathf.Max(uc, 0);
            if (i < n - 2) uc = Mathf.Min(uc, L);
            var p = a + t * uc;
            float dist = Vector3.Distance(new Vector3(q.x, 0, q.z), new Vector3(p.x, 0, p.z));
            if (dist < mejor)
            {
                mejor = dist;
                dRes = eje.s[i] + u;
                oRes = Vector3.Dot(q - a, new Vector3(t.z, 0, -t.x));
            }
        }
        return (dRes, oRes);
    }

    // ¿se enciman dos polígonos convexos? (separación por ejes)
    static bool Encima(Vector3[] a, Vector3[] b)
    {
        foreach (var pol in new[] { a, b })
            for (int i = 0; i < pol.Length; i++)
            {
                var ed = pol[(i + 1) % pol.Length] - pol[i];
                var ax = new Vector3(-ed.z, 0, ed.x);
                float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue;
                foreach (var p in a) { float x = Vector3.Dot(p, ax); a0 = Mathf.Min(a0, x); a1 = Mathf.Max(a1, x); }
                foreach (var p in b) { float x = Vector3.Dot(p, ax); b0 = Mathf.Min(b0, x); b1 = Mathf.Max(b1, x); }
                if (a1 <= b0 + 0.01f || b1 <= a0 + 0.01f) return false;
            }
        return true;
    }
}
