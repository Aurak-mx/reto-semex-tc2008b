# Pruebas de las reglas de seguridad, de la coordinación y de las políticas.
#   python -m pytest test_simulacion.py -q

import simulacion as sim


def correr(politica, escenario, seed=0, **extra):
    p = dict(sim.PARAMETROS, politica=politica, demanda=sim.ESCENARIOS[escenario], seed=seed, duracion=900, **extra)
    return sim.correr(p)


def test_nunca_hay_conflictos_ni_choques():
    for politica in sim.POLITICAS:
        for escenario in sim.ESCENARIOS:
            m = correr(politica, escenario)
            assert m.conflictos == 0, (politica, escenario)
            assert m.encimados == 0, (politica, escenario)


def test_no_se_bloquea_el_cruce_cuando_la_fila_llega_de_la_vecina():
    # Alta, semilla 9: la fila de C llega hasta B. Sin la regla de "no bloquear el
    # cruce" los coches de García Roel se quedaban parados dentro de B.
    p = dict(sim.PARAMETROS, politica="split", demanda=sim.ESCENARIOS["Alta"], seed=9)
    m = sim.correr(p)
    assert m.conflictos == 0
    assert m.encimados == 0


def test_nunca_hay_verde_para_dos_fases():
    for fases in [sim.FASES, sim.FASES_EJE]:
        for _, intervalo in fases:
            assert intervalo in ["verde", "intermitente", "amarillo", "todo_rojo"]
        # cada fase siempre pasa por amarillo y todo rojo antes de la siguiente
        for k, (fase, intervalo) in enumerate(fases):
            if intervalo == "amarillo":
                assert fases[k + 1] == (fase, "todo_rojo")
    # con fases por acceso, cada acceso tiene su propio verde
    assert len(set(sim.armar_fases("por_acceso")[3].values())) == 4
    m = correr("fija", "Media")
    for ctrl in m.controladores:
        for _ in range(5):
            ctrl.mandar_colores()
            verdes = [a for a in sim.ACCESOS if m.semaforos[(ctrl.cruce, a)].color != "rojo"]
            assert len(verdes) <= 1
            ctrl.fase = (ctrl.fase + 1) % len(ctrl.fases)


def test_verdes_entre_g_min_y_g_max():
    p = sim.PARAMETROS
    for politica in ["actuada", "split"]:
        for escenario in sim.ESCENARIOS:
            r = sim.metricas(correr(politica, escenario))
            assert r["g_min_real"] >= p["g_min"] - p["dt"], (politica, escenario)
            assert r["g_max_real"] <= p["g_max"] + p["dt"], (politica, escenario)


def test_mismas_llegadas_en_todas_las_politicas():
    llegadas = [correr(pol, "Media").llegadas for pol in sim.POLITICAS]
    assert llegadas[0] == llegadas[1] == llegadas[2] == llegadas[3]


def test_con_demanda_baja_split_no_cambia_el_plan():
    m = correr("split", "Baja")
    for c in m.controladores:
        assert all(v[1] == c.plan[v[0]] for v in c.verdes_dados), c.letra


def test_heuristica_actuada():
    p = sim.PARAMETROS
    assert sim.decidir_actuada(5, 3.0, 0.1, 0, p)[0] == "MANTENER"     # verde mínimo
    assert sim.decidir_actuada(60, 3.0, 2.0, 0, p)[0] == "TERMINAR"    # verde máximo
    assert sim.decidir_actuada(20, 0.3, 0.2, 0, p)[0] == "MANTENER"    # demanda baja: plan base
    assert sim.decidir_actuada(34, 0.3, 0.2, 0, p)[0] == "TERMINAR"
    assert sim.decidir_actuada(15, 0.5, 2.0, 0, p)[0] == "TERMINAR"    # la otra espera
    assert sim.decidir_actuada(15, 2.0, 1.2, 0, p)[0] == "EXTENDER"    # demanda alta y sigue llegando


def test_split_conserva_el_ciclo_y_respeta_el_umbral():
    p = sim.PARAMETROS
    verdes = {"NS": 34, "EO": 34}
    nuevos, accion, _ = sim.decidir_split(verdes, {"NS": 1.0, "EO": 3.0}, p)
    assert accion == "ALARGAR EO"
    assert nuevos["NS"] + nuevos["EO"] == 68
    assert abs(nuevos["NS"] - 34) <= p["paso_split"]                     # cambio gradual
    assert sim.decidir_split(verdes, {"NS": 2.0, "EO": 2.1}, p)[1] == "MANTENER"   # nadie rebasa D_split
    assert sim.decidir_split({"NS": 24, "EO": 44}, {"NS": 0.5, "EO": 0.6}, p)[1] == "REGRESAR"
    # con 4 fases (una por acceso)
    verdes = {"Oeste": 34, "Este": 34, "Norte": 34, "Sur": 34}
    D = {"Oeste": 3.5, "Este": 1.5, "Norte": 1.0, "Sur": 0.3}
    nuevos, accion, _ = sim.decidir_split(verdes, D, p)
    assert accion == "ALARGAR Oeste"
    assert sum(nuevos.values()) == 136
    assert all(abs(nuevos[f] - 34) <= p["paso_split"] for f in verdes)
    assert all(p["g_min"] <= g <= p["g_max"] for g in nuevos.values())
    assert nuevos["Sur"] < 34


def test_volumen_del_detector_parecido_a_la_demanda():
    p = dict(sim.PARAMETROS, politica="fija", demanda=sim.ESCENARIOS["Baja"], duracion=3600)
    m = sim.correr(p)
    for det in m.detectores:
        if sim.viene_de(det.cruce, det.acceso, m.n) is not None:
            continue   # a ese acceso le llega lo que desfoga la vecina, no el aforo
        medido = sum(det.conteo) / m.tiempo * 3600
        esperado = sim.ESCENARIOS["Baja"][det.cruce][det.acceso]
        assert abs(medido - esperado) < 0.3 * esperado + 15, (det.cruce, det.acceso, medido, esperado)


def test_lo_que_desfoga_A_le_llega_a_B():
    m = correr("fija", "Media")
    assert m.transferidos > 0
    # ningún vehículo se pierde: los que llegaron = los que salieron + los que siguen dentro o esperando
    llegaron = sum(1 for k in m.carriles_id for t in m.llegadas[k] if t <= m.tiempo)
    dentro = len(list(m.en_vehiculos())) + sum(len(c) for c in m.pendientes.values())
    assert llegaron == len(m.terminados) + dentro
    # el volumen que mide el detector Oeste de B se parece al que sale de A por la calle Este
    # (los que siguen derecho por García Roel más los que dan vuelta hacia ella)
    det_B = [d for d in m.detectores if d.cruce == 1 and d.acceso == "Oeste"][0]
    salieron = m.salieron_por[(0, "Este")]
    assert abs(sum(det_B.conteo) - salieron) < 0.15 * salieron + 10


def test_las_vueltas_siguen_los_aforos():
    m = correr("fija", "Media")
    # proporción de los que salieron de A por cada calle, contra la de los aforos
    for acceso in ["Oeste", "Norte"]:
        salidas = {}
        for veh_clave in range(400):
            s = m.elegir_salida(0, acceso, (0, sim.ACCESOS.index(acceso), veh_clave))
            salidas[s] = salidas.get(s, 0) + 1
        for s, f in sim.GIROS[0][acceso].items():
            assert abs(salidas.get(s, 0) / 400 - f) < 0.08, (acceso, s, salidas)
    # el mismo vehículo elige lo mismo con cualquier política
    m2 = correr("split", "Media")
    assert m.elegir_salida(1, "Oeste", (0, 3, 17)) == m2.elegir_salida(1, "Oeste", (0, 3, 17))
    # nadie sale por la calle por la que entró
    for veh in m.en_vehiculos():
        assert veh.salida != veh.acceso


def test_el_desfase_se_mantiene_con_split():
    p = sim.PARAMETROS
    m = correr("split", "Alta")
    C = sim.ciclo_fijo(p)
    inicios = [[t for e, g, t in c.verdes_dados if e == c.fases[c.inicio][0]] for c in m.controladores]
    for k in range(1, m.n):
        for a, b in zip(inicios[0][2:], inicios[k][2:]):
            assert abs(((b - a) - k * p["desfase"]) % C) < 1 or abs(((b - a) - k * p["desfase"]) % C - C) < 1


def test_el_controlador_recibe_el_aviso_del_vecino():
    m = correr("split", "Media")
    assert set(m.controladores[0].avisos) == {"Este"}
    assert set(m.controladores[1].avisos) == {"Oeste", "Este"}
    assert set(m.controladores[2].avisos) == {"Oeste"}
    assert m.controladores[1].avisos["Oeste"]["desde"] == "A"


def test_actuada_con_permanencia_mantiene_la_decision_2_ciclos():
    # B': un ciclo decide con la regla actuada y los 2 siguientes repiten esos verdes
    m = sim.correr(dict(sim.PARAMETROS, politica="actuada_perm", demanda=sim.ESCENARIOS["Alta"],
                        seed=0, duracion=1200, calentamiento=0))
    for ctrl in m.controladores:
        assert any(e[2] == "FIJAR" for e in ctrl.eventos)
        eo = [g for fase, g, _ in ctrl.verdes_dados if fase == ctrl.fases[ctrl.inicio][0]]
        # el ciclo que decide y los 2 que repiten dan el mismo verde (± 1 s por redondeo)
        assert any(abs(eo[k] - eo[k + 1]) <= 1 and eo[k + 1] == eo[k + 2] for k in range(len(eo) - 2)), (ctrl.letra, eo)


def test_carriles_por_vuelta():
    m = correr("fija", "Media")
    # A: García Roel con 2 carriles; B: Ahuehuetes y Nogales con 1
    assert m.n_carriles[(0, "Oeste")] == (2, 2)
    assert m.n_carriles[(0, "Sur")] == (2, 1)
    assert m.n_carriles[(1, "Norte")] == (1, 0)
    # Ahuehuetes es de un sentido: nadie sale por ella
    assert all(veh.salida != "Norte" for veh in m.en_vehiculos() if veh.cruce == 1)
    for (c, a, l), carril in m.carriles.items():
        for veh in carril:
            if m.n_carriles[(c, a)][0] > 1 and veh.salida == sim.IZQUIERDA[a]:
                assert l == 0, (c, a, veh.salida)
            if m.n_carriles[(c, a)][0] > 1 and veh.salida == sim.DERECHA[a]:
                assert l == m.n_carriles[(c, a)][0] - 1, (c, a, veh.salida)
    # con un carril por acceso, todo cabe en el carril 0
    m1 = correr("fija", "Media", carriles="uno")
    assert all(k[2] == 0 for k in m1.carriles)


def test_plan_de_webster():
    p = sim.PARAMETROS
    planes = sim.plan_webster(p)
    C = sim.ciclo_fijo(p)
    for plan in planes:
        # mismo ciclo en las 3 intersecciones y verdes entre g_min y g_max
        assert sum(plan.values()) + len(plan) * (p["amarillo"] + p["todo_rojo"]) == C
        assert all(p["g_min"] <= g <= p["g_max"] for g in plan.values())
        # García Roel hacia el este (el acceso más cargado) recibe el verde más largo
        assert plan["Oeste"] == max(plan.values())


def test_mixta_es_la_fija_sin_pico_y_actuada_en_el_pico():
    # el cruce que no entra a modo pico da exactamente los mismos verdes que la fija
    # (con 4 fases y el plan de Webster de la hora pico, en Baja algún cruce puede
    # cargarse de un lado y entrar a modo pico; los demás siguen con la fija)
    fija = correr("fija", "Baja")
    mixta = correr("mixta", "Baja")
    sin_pico = 0
    for a, b in zip(fija.controladores, mixta.controladores):
        if b.cambios_modo == 0:
            sin_pico += 1
            assert [round(g, 1) for _, g, _ in a.verdes_dados] == [round(g, 1) for _, g, _ in b.verdes_dados]
    assert sin_pico >= 1
    # en el guion A entra a modo pico durante el pico y regresa a la fija al acabar
    m = sim.correr(dict(sim.PARAMETROS, **sim.PARAMETROS_GUION, demanda=sim.GUION, politica="mixta", seed=0))
    modos = [(t, tipo) for t, _, tipo, _ in m.controladores[0].eventos if tipo.startswith("MODO")]
    assert [tipo for _, tipo in modos] == ["MODO PICO", "MODO FIJA"]
    assert 600 <= modos[0][0] <= 1200 and modos[1][0] >= 1200
