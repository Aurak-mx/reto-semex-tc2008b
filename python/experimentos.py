# Corre todos los experimentos del reto y guarda tablas, gráficas y replays para Unity.
#   python experimentos.py            -> todo (10 semillas)
#   python experimentos.py --rapido   -> 3 semillas, para probar

import json
import os
import sys
from multiprocessing import Pool

import matplotlib
matplotlib.use("Agg")
import numpy as np
import pandas as pd
from matplotlib import pyplot as plt

import simulacion as sim

SEMILLAS = 3 if "--rapido" in sys.argv else 10
AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.join(AQUI, "..", "resultados")
REPLAYS = os.path.join(SALIDA, "replays")
UNITY = os.path.join(AQUI, "..", "unity", "InterseccionSEMEX", "Assets", "StreamingAssets")
COLOR = {"fija": "#8a8a8a", "actuada": "#1f77b4", "actuada_perm": "#9467bd", "split": "#ff7f0e", "qlearning": "#2ca02c", "mixta": "#d62728"}
N = sim.PARAMETROS["n_cruces"]
LETRAS = sim.LETRAS[:N]
Q_TABLA = None


def con_tabla(p):
    # la política D usa la tabla Q que dejó aprendizaje.py
    global Q_TABLA
    if p["politica"] == "qlearning":
        if Q_TABLA is None:
            import aprendizaje
            Q_TABLA = aprendizaje.cargar()
        p["q_tabla"] = Q_TABLA
    return p


def una_corrida(args):
    escenario, demanda, politica, seed, extra = args
    p = con_tabla(dict(sim.PARAMETROS, demanda=demanda, politica=politica, seed=seed, **extra))
    r = sim.metricas(sim.correr(p))
    r.update({"escenario": escenario, "politica": politica, "seed": seed})
    r.update({k: v for k, v in extra.items()})
    return r


def correr_lote(tareas):
    with Pool() as pool:
        return pd.DataFrame(pool.map(una_corrida, tareas))


def mejora(fijo, nuevo, menor_es_mejor=True):
    if fijo == 0:
        return np.nan
    if menor_es_mejor:
        return (fijo - nuevo) / fijo * 100
    return (nuevo - fijo) / fijo * 100


def escalar(demanda, f):
    return [{a: v * f for a, v in d.items()} for d in demanda]


# 1. Experimento principal: 4 escenarios x 4 políticas x N semillas
def experimento_principal():
    tareas = [(e, d, pol, s, {}) for e, d in sim.ESCENARIOS.items() for pol in sim.POLITICAS for s in range(SEMILLAS)]
    df = correr_lote(tareas)
    df.to_csv(os.path.join(SALIDA, "corridas.csv"), index=False)

    cols = ["W_prom", "W_todos", "Q_prom", "Q_max", "throughput", "T_recorrido",
            "verde_prom_NS", "verde_prom_EO", "g_min_real", "g_max_real", "cambios_plan",
            "conflictos", "encimados", "terminaron", "sin_terminar", "transferidos"]
    cols += [f"W_{L}" for L in LETRAS] + [f"Q_{L}" for L in LETRAS] + [f"verde_EO_{L}" for L in LETRAS]
    orden = list(sim.ESCENARIOS)
    resumen = df.groupby(["escenario", "politica"])[cols].agg(["mean", "std"])
    resumen = resumen.reindex(pd.MultiIndex.from_product([orden, list(sim.POLITICAS)]))
    resumen.round(2).to_csv(os.path.join(SALIDA, "resumen.csv"))

    filas = []
    for e in orden:
        base = df[(df.escenario == e) & (df.politica == "fija")]
        for pol in [p for p in sim.POLITICAS if p != "fija"]:
            otra = df[(df.escenario == e) & (df.politica == pol)]
            fila = {
                "escenario": e, "politica": pol,
                "mejora_W_%": mejora(base.W_prom.mean(), otra.W_prom.mean()),
                "mejora_Q_prom_%": mejora(base.Q_prom.mean(), otra.Q_prom.mean()),
                "mejora_Q_max_%": mejora(base.Q_max.mean(), otra.Q_max.mean()),
                "mejora_throughput_%": mejora(base.throughput.mean(), otra.throughput.mean(), False),
                "mejora_T_recorrido_%": mejora(base.T_recorrido.mean(), otra.T_recorrido.mean()),
                # la misma semilla en las dos políticas: diferencia pareada
                "semillas_mejor_W": int(sum(o < b for o, b in zip(otra.sort_values("seed").W_prom, base.sort_values("seed").W_prom))),
            }
            for L in LETRAS:
                fila[f"mejora_W_{L}_%"] = mejora(base[f"W_{L}"].mean(), otra[f"W_{L}"].mean())
            filas.append(fila)
    mejoras = pd.DataFrame(filas).round(1)
    mejoras.to_csv(os.path.join(SALIDA, "mejoras.csv"), index=False)
    return df, mejoras


def barras(df, columna, titulo, ylabel, archivo, log=False):
    orden = list(sim.ESCENARIOS)
    fig, ax = plt.subplots(figsize=(9, 3.8))
    ancho = 0.2
    for k, pol in enumerate(sim.POLITICAS):
        g = df[df.politica == pol].groupby("escenario")[columna]
        media = g.mean().reindex(orden)
        err = g.std().reindex(orden)
        x = np.arange(len(orden)) + (k - 1.5) * ancho
        ax.bar(x, media, ancho, yerr=err, capsize=3, label=sim.POLITICAS[pol], color=COLOR[pol])
        for xi, v in zip(x, media):
            ax.text(xi, v, f"{v:.0f}", ha="center", va="bottom", fontsize=7)
    ax.set_xticks(np.arange(len(orden)))
    ax.set_xticklabels(orden)
    if log:
        ax.set_yscale("log")
    ax.set_ylabel(ylabel)
    ax.set_title(titulo)
    ax.legend(fontsize=8)
    ax.spines[["top", "right"]].set_visible(False)
    fig.tight_layout()
    fig.savefig(os.path.join(SALIDA, archivo), dpi=150)
    plt.close(fig)


# Espera en cada intersección: lo que se desfoga en A le llega a B y a C
def espera_por_interseccion(df):
    fig, axes = plt.subplots(1, 2, figsize=(11, 3.6), sharey=False)
    ancho = 0.2
    for ax, e in zip(axes, ["Media", "Alta"]):
        for k, pol in enumerate(sim.POLITICAS):
            g = df[(df.politica == pol) & (df.escenario == e)]
            media = [g[f"W_{L}"].mean() for L in LETRAS]
            x = np.arange(N) + (k - 1.5) * ancho
            ax.bar(x, media, ancho, label=sim.POLITICAS[pol], color=COLOR[pol])
            for xi, v in zip(x, media):
                ax.text(xi, v, f"{v:.0f}", ha="center", va="bottom", fontsize=7)
        ax.set_xticks(np.arange(N))
        ax.set_xticklabels([f"{L}: {sim.CRUCES[i].split(' ')[0]} {sim.CRUCES[i].split(' ')[1]}" for i, L in enumerate(LETRAS)])
        ax.set_title(f"Escenario {e}")
        ax.set_ylabel("espera en esa intersección (s)")
        ax.spines[["top", "right"]].set_visible(False)
    axes[0].legend(fontsize=8)
    fig.suptitle("Espera promedio en cada intersección del corredor", fontsize=10)
    fig.tight_layout()
    fig.savefig(os.path.join(SALIDA, "espera_por_interseccion.png"), dpi=150)
    plt.close(fig)


# 2. Una corrida de cada política (semilla 0) para ver qué pasa en el tiempo
def series_en_el_tiempo():
    for escenario in ["Media", "Alta"]:
        fig, axes = plt.subplots(2, 1, figsize=(9, 5.5), sharex=True)
        for pol in sim.POLITICAS:
            m = sim.correr(con_tabla(dict(sim.PARAMETROS, demanda=sim.ESCENARIOS[escenario], politica=pol, seed=0)))
            fila = pd.Series(m.fila_t).rolling(60).mean()
            axes[0].plot(np.arange(len(fila)) / 60, fila, label=sim.POLITICAS[pol], color=COLOR[pol])
            for c, estilo in zip(m.controladores[:2], ["-", "--"]):
                eo = [(inicio, g) for e, g, inicio in c.verdes_dados if e == c.fases[c.inicio][0]]
                axes[1].step([a / 60 for a, _ in eo], [g for _, g in eo], where="post", color=COLOR[pol], ls=estilo,
                             label=f"{sim.POLITICAS[pol]} ({c.letra})" if pol == "split" else None)
            eventos = [e for c in m.controladores for e in c.eventos]
            pd.DataFrame(eventos, columns=["t", "interseccion", "accion", "detalle"]).sort_values("t").to_csv(
                os.path.join(SALIDA, f"eventos_{escenario}_{pol}.csv".replace(" ", "_")), index=False)
        axes[0].axvline(sim.PARAMETROS["calentamiento"] / 60, color="k", ls=":", lw=1)
        axes[0].set_ylabel("fila total del corredor (veh)\npromedio móvil 60 s")
        axes[0].set_title(f"Escenario {escenario}: fila y verde de García Roel en el tiempo (semilla 0)")
        axes[0].legend(fontsize=8)
        axes[1].set_ylabel("verde de García Roel\nhacia el este (s)\nA continua, B punteada")
        axes[1].set_xlabel("tiempo (min)")
        axes[1].legend(fontsize=7)
        for ax in axes:
            ax.spines[["top", "right"]].set_visible(False)
        fig.tight_layout()
        fig.savefig(os.path.join(SALIDA, f"tiempo_{escenario.lower()}.png"), dpi=150)
        plt.close(fig)


# 3. Curva de demanda: ¿a partir de qué demanda conviene adaptar?
def curva_demanda():
    pico = sim.ESCENARIOS["Alta"]
    factores = [0.25, 0.4, 0.55, 0.7, 0.85, 1.0, 1.15]
    tareas = []
    for f in factores:
        for pol in sim.POLITICAS:
            for s in range(min(SEMILLAS, 5)):
                tareas.append((f"x{f}", escalar(pico, f), pol, s, {}))
    df = correr_lote(tareas)
    df["factor"] = df.escenario.str[1:].astype(float)
    df.to_csv(os.path.join(SALIDA, "curva_demanda.csv"), index=False)
    total_A = sum(pico[0].values())
    fig, ax = plt.subplots(figsize=(8, 3.8))
    for pol in sim.POLITICAS:
        g = df[df.politica == pol].groupby("factor").W_prom.mean()
        ax.plot(g.index * total_A, g.values, "o-", label=sim.POLITICAS[pol], color=COLOR[pol])
    ax.set_yscale("log")
    ax.set_xlabel("demanda total en la Int. 02 (veh/h), con las proporciones de la hora pico")
    ax.set_ylabel("espera promedio (s, escala log)")
    ax.set_title("Espera contra demanda: dónde empieza a convenir el control adaptativo")
    ax.legend(fontsize=8)
    ax.spines[["top", "right"]].set_visible(False)
    fig.tight_layout()
    fig.savefig(os.path.join(SALIDA, "curva_demanda.png"), dpi=150)
    plt.close(fig)
    return df


# 4. Coordinación: ¿sirve el aviso entre intersecciones y el desfase?
def coordinacion():
    n = SEMILLAS
    tareas = []
    for e in ["Media", "Alta"]:
        d = sim.ESCENARIOS[e]
        tareas += [(e, d, "fija", s, {"coordinar": True}) for s in range(n)]
        tareas += [(e, d, "split", s, {"coordinar": False}) for s in range(n)]
        tareas += [(e, d, "split", s, {"coordinar": True}) for s in range(n)]
    df = correr_lote(tareas)
    df["variante"] = np.where(df.politica == "fija", "A. Tiempos fijos",
                              np.where(df.coordinar, "C. Split con aviso", "C. Split sin aviso"))
    cols = ["W_prom"] + [f"W_{L}" for L in LETRAS] + ["Q_prom", "throughput", "cambios_plan"]
    tabla = df.groupby(["escenario", "variante"])[cols].mean().round(1)
    tabla.to_csv(os.path.join(SALIDA, "coordinacion.csv"))
    return tabla


# 5. Sensibilidad de los parámetros (escenario Alta)
def sensibilidad():
    d = sim.ESCENARIOS["Alta"]
    n = min(SEMILLAS, 5)
    tareas = [("Alta", d, "split", s, {"permanencia": v}) for v in [30, 160, 300, 600] for s in range(n)]
    tareas += [("Alta", d, "split", s, {"D_split": v}) for v in [1.5, 2.0, 2.5, 3.0] for s in range(n)]
    tareas += [("Media", sim.ESCENARIOS["Media"], "fija", s, {"desfase": v}) for v in [0, 10, 20, 30, 40, 50, 60, 70] for s in range(n)]
    tareas += [("Alta", d, "actuada", s, {"g_max": v}) for v in [40, 50, 60, 90] for s in range(n)]
    tareas += [("Alta", d, "actuada", s, {"brecha": v}) for v in [1.5, 3.0, 5.0] for s in range(n)]
    df = correr_lote(tareas)
    df.to_csv(os.path.join(SALIDA, "sensibilidad.csv"), index=False)
    fig, axes = plt.subplots(1, 5, figsize=(16, 3.3))
    for ax, (pol, par, nombre, esc) in zip(axes, [("split", "permanencia", "permanencia (s)", "Alta"),
                                                  ("split", "D_split", "umbral D_split", "Alta"),
                                                  ("fija", "desfase", "desfase entre intersecciones (s)", "Media"),
                                                  ("actuada", "g_max", "g_max (s)", "Alta"),
                                                  ("actuada", "brecha", "brecha (s)", "Alta")]):
        g = df[(df.politica == pol) & (df.escenario == esc) & df[par].notna()].groupby(par).W_prom.mean()
        ax.plot(g.index, g.values, "o-", color=COLOR[pol])
        ax.set_xlabel(nombre)
        ax.set_ylabel("espera promedio (s)")
        ax.set_title(f"{sim.POLITICAS[pol]} · {esc}", fontsize=9)
        ax.spines[["top", "right"]].set_visible(False)
    fig.suptitle("Sensibilidad de los parámetros", fontsize=10)
    fig.tight_layout()
    fig.savefig(os.path.join(SALIDA, "sensibilidad.png"), dpi=150)
    plt.close(fig)
    return df


# 6. Guion de SEMEX: normal -> sube García Roel -> baja otra vez
def guion():
    filas = []
    fig, axes = plt.subplots(3, 1, figsize=(9, 7), sharex=True)
    t_dem = np.arange(0, 1800)
    dem = [next(d["Oeste"] for t0, d in reversed(sim.GUION[0]) if t0 <= t) for t in t_dem]
    axes[0].plot(t_dem / 60, dem, color="k")
    axes[0].set_ylabel("llegadas a García Roel\nen A (veh/h)")
    axes[0].set_title("Guion SEMEX: tráfico normal, sube el volumen y vuelve a bajar (semilla 0)")
    for pol in sim.POLITICAS:
        p = con_tabla(dict(sim.PARAMETROS, **sim.PARAMETROS_GUION, demanda=sim.GUION, politica=pol, seed=0))
        m = sim.correr(p)
        r = sim.metricas(m)
        r.update({"politica": pol})
        filas.append(r)
        fila = pd.Series(m.fila_t).rolling(60, min_periods=1).mean()
        axes[2].plot(np.arange(len(fila)) / 60, fila, color=COLOR[pol], label=sim.POLITICAS[pol])
        if pol in ["fija", "split"]:
            for c, estilo in zip(m.controladores, ["-", "--", ":"]):
                eo = [(inicio, g) for e, g, inicio in c.verdes_dados if e == c.fases[c.inicio][0]]
                axes[1].step([a / 60 for a, _ in eo], [g for _, g in eo], where="post", color=COLOR[pol], ls=estilo,
                             label=f"{sim.POLITICAS[pol]} · {c.letra}")
        eventos = [e for c in m.controladores for e in c.eventos]
        pd.DataFrame(eventos, columns=["t", "interseccion", "accion", "detalle"]).sort_values("t").to_csv(
            os.path.join(SALIDA, f"eventos_guion_{pol}.csv"), index=False)
    for x in [10, 20]:
        for ax in axes:
            ax.axvline(x, color="k", ls=":", lw=0.8)
    axes[1].set_ylabel("verde de García Roel (s)")
    axes[1].legend(fontsize=7, ncol=2)
    axes[2].set_ylabel("fila total (veh)")
    axes[2].set_xlabel("tiempo (min)")
    axes[2].legend(fontsize=7)
    for ax in axes:
        ax.spines[["top", "right"]].set_visible(False)
    fig.tight_layout()
    fig.savefig(os.path.join(SALIDA, "guion_semex.png"), dpi=150)
    plt.close(fig)
    pd.DataFrame(filas).to_csv(os.path.join(SALIDA, "guion.csv"), index=False)


# 7. Replays para Unity: 30 min de cada escenario y política, semilla 0
def replay(args):
    escenario, pol = args
    if escenario == "Guion SEMEX":
        demanda = sim.GUION
        p = con_tabla(dict(sim.PARAMETROS, **sim.PARAMETROS_GUION, demanda=demanda, politica=pol, seed=0, grabar=1800))
        dem_tabla = [d[1][1] for d in demanda]
    else:
        demanda = sim.ESCENARIOS[escenario]
        p = con_tabla(dict(sim.PARAMETROS, demanda=demanda, politica=pol, seed=0, grabar=1800))
        dem_tabla = demanda
    m = sim.correr(p)
    r = sim.metricas(m)
    datos = {
        "escenario": escenario, "politica": pol, "nombre_politica": sim.POLITICAS[pol],
        "n_cruces": m.n, "separacion": m.fin_ruta, "desfase": p["desfase"], "permanencia": p["permanencia"],
        "cruces": sim.CRUCES[:m.n], "accesos": sim.ACCESOS,
        "carriles": [m.n_carriles[(c, a)][0] for c in range(m.n) for a in sim.ACCESOS],
        "calles": [sim.CALLES[c][a] for c in range(m.n) for a in sim.ACCESOS],
        "demanda": [round(dem_tabla[c].get(a, 0)) if sim.viene_de(c, a, m.n) is None else -1
                    for c in range(m.n) for a in sim.ACCESOS],
        "largo_entrada": p["largo_entrada"], "ancho_cruce": p["ancho_cruce"], "largo_salida": p["largo_salida"],
        "largo_veh": p["largo_veh"], "pos_detector": p["pos_detector"], "largo_detector": p["largo_detector"],
        "W_final": round(r["W_prom"], 1), "Q_prom_final": round(r["Q_prom"], 1), "throughput_final": round(r["throughput"]),
        "cuadros": m.cuadros,
    }
    nombre = f"{escenario}_{pol}".replace(" ", "_").lower() + ".json"
    for carpeta in [REPLAYS, UNITY]:
        os.makedirs(carpeta, exist_ok=True)
        with open(os.path.join(carpeta, nombre), "w") as f:
            json.dump(datos, f, separators=(",", ":"), ensure_ascii=False)
    return nombre


if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    print(f"Experimento principal ({SEMILLAS} semillas, {N} intersecciones)...")
    df, mejoras = experimento_principal()
    print(mejoras.to_string(index=False))
    barras(df, "W_prom", "Tiempo promedio de espera en el corredor", "segundos (escala log)", "espera.png", log=True)
    barras(df, "Q_prom", "Longitud promedio de fila (todo el corredor)", "vehículos (escala log)", "fila_promedio.png", log=True)
    barras(df, "Q_max", "Longitud máxima de fila (todo el corredor)", "vehículos", "fila_maxima.png")
    barras(df, "throughput", "Throughput del corredor", "veh/h", "throughput.png")
    barras(df, "T_recorrido", "Tiempo promedio de recorrido", "segundos (escala log)", "recorrido.png", log=True)
    espera_por_interseccion(df)
    print("Coordinación...")
    print(coordinacion())
    print("Series en el tiempo...")
    series_en_el_tiempo()
    print("Guion SEMEX...")
    guion()
    print("Curva de demanda...")
    curva_demanda()
    print("Sensibilidad...")
    sensibilidad()
    print("Replays para Unity...")
    for viejo in os.listdir(UNITY) if os.path.isdir(UNITY) else []:
        if viejo.endswith(".json"):
            os.remove(os.path.join(UNITY, viejo))
    with Pool() as pool:
        print(pool.map(replay, [(e, pol) for e in list(sim.ESCENARIOS) + ["Guion SEMEX"] for pol in sim.POLITICAS]))
    with open(os.path.join(SALIDA, "parametros.json"), "w") as f:
        json.dump({"parametros": {k: v for k, v in sim.PARAMETROS.items() if k not in ["demanda", "q_tabla"]},
                   "escenarios": sim.ESCENARIOS, "guion": sim.GUION, "parametros_guion": sim.PARAMETROS_GUION,
                   "semillas": SEMILLAS}, f, indent=2, ensure_ascii=False)
    print("Listo.")
