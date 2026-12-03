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


def test_nunca_hay_verde_para_los_dos_ejes():
    for _, intervalo in sim.FASES:
        assert intervalo in ["verde", "intermitente", "amarillo", "todo_rojo"]
    # cada fase da permiso a un solo eje y siempre pasa por amarillo y todo rojo
    for k, (eje, intervalo) in enumerate(sim.FASES):
        if intervalo == "amarillo":
            assert sim.FASES[k + 1] == (eje, "todo_rojo")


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
        assert all(v[1] == sim.PARAMETROS["verde_fijo"] for v in c.verdes_dados), c.letra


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
    dentro = sum(len(c) for c in m.carriles.values()) + sum(len(c) for c in m.pendientes.values())
    assert llegaron == len(m.terminados) + dentro
    # el volumen que mide el detector Oeste de B se parece al que sale de A hacia el este
    det_B = [d for d in m.detectores if d.cruce == 1 and d.acceso == "Oeste"][0]
    det_A = [d for d in m.detectores if d.cruce == 0 and d.acceso == "Oeste"][0]
    assert abs(sum(det_B.conteo) - sum(det_A.salidas)) < 0.15 * sum(det_A.salidas) + 10


def test_el_desfase_se_mantiene_con_split():
    p = sim.PARAMETROS
    m = correr("split", "Alta")
    C = sim.ciclo_fijo(p)
    inicios = [[t for e, g, t in c.verdes_dados if e == "EO"] for c in m.controladores]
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
        eo = [g for eje, g, _ in ctrl.verdes_dados if eje == "EO"]
        # el ciclo que decide y los 2 que repiten dan el mismo verde (± 1 s por redondeo)
        assert any(abs(eo[k] - eo[k + 1]) <= 1 and eo[k + 1] == eo[k + 2] for k in range(len(eo) - 2)), (ctrl.letra, eo)


def test_mixta_es_la_fija_sin_pico_y_actuada_en_el_pico():
    # sin pico (Baja) la mixta da exactamente los mismos verdes que la fija
    fija = correr("fija", "Baja")
    mixta = correr("mixta", "Baja")
    for a, b in zip(fija.controladores, mixta.controladores):
        assert [round(g, 1) for _, g, _ in a.verdes_dados] == [round(g, 1) for _, g, _ in b.verdes_dados]
        assert b.cambios_modo == 0
    # en el guion A entra a modo pico durante el pico y regresa a la fija al acabar
    m = sim.correr(dict(sim.PARAMETROS, **sim.PARAMETROS_GUION, demanda=sim.GUION, politica="mixta", seed=0))
    modos = [(t, tipo) for t, _, tipo, _ in m.controladores[0].eventos if tipo.startswith("MODO")]
    assert [tipo for _, tipo in modos] == ["MODO PICO", "MODO FIJA"]
    assert 600 <= modos[0][0] <= 1200 and modos[1][0] >= 1200
