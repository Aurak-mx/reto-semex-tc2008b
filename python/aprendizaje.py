# Entrena el controlador de Q-Learning (política D) y guarda la tabla Q.
#   python aprendizaje.py
# Cada episodio es media hora del corredor de 3 intersecciones con una demanda
# al azar (entre 30 % y 115 % de la hora pico, a veces con el eje NS más
# cargado), para que aprenda a reaccionar a la fila y no se memorice un solo
# escenario. Los 3 controladores comparten la misma tabla Q y la actualizan con
# su propia experiencia (aprendices independientes con parámetros compartidos).
# Las semillas de entrenamiento (1000 en adelante) son distintas de las de
# evaluación (0 a 9).

import json
import os

import matplotlib
matplotlib.use("Agg")
import numpy as np
from matplotlib import pyplot as plt

import simulacion as sim

AQUI = os.path.dirname(os.path.abspath(__file__))
ARCHIVO_Q = os.path.join(AQUI, "..", "resultados", "q_tabla.json")
EPISODIOS = 150


def demanda_al_azar(rng):
    f = rng.uniform(0.3, 1.15)
    girar = rng.random() < 0.3   # a veces el eje cargado es NS
    demanda = []
    for pico in sim.ESCENARIOS["Alta"]:
        d = {a: v * f for a, v in pico.items()}
        if girar:
            d = {"Norte": d["Oeste"], "Sur": d["Este"], "Este": d["Norte"], "Oeste": d["Sur"]}
        demanda.append(d)
    return demanda


def entrenar():
    rng = np.random.default_rng(7)
    q = sim.tabla_q_vacia()
    historia = []
    for ep in range(EPISODIOS):
        epsilon = max(0.02, 0.3 * (1 - ep / (0.7 * EPISODIOS)))
        p = dict(sim.PARAMETROS, politica="qlearning", demanda=demanda_al_azar(rng), seed=1000 + ep,
                 duracion=1800, calentamiento=0, entrenar=True, epsilon=epsilon, q_tabla=q)
        m = sim.correr(p)
        r = sim.metricas(m)
        historia.append({"episodio": ep, "epsilon": epsilon, "recompensa": r["recompensa"] / 1800 / sim.PARAMETROS["n_cruces"],
                         "W_prom": r["W_prom"]})
        if ep % 25 == 0:
            print(f"episodio {ep:3d}  eps={epsilon:.2f}  recompensa/s={r['recompensa'] / 1800 / 3:6.2f}  W={r['W_prom']:6.1f}")
    return q, historia


def guardar(q, historia):
    os.makedirs(os.path.dirname(ARCHIVO_Q), exist_ok=True)
    with open(ARCHIVO_Q, "w") as f:
        json.dump({"forma": list(sim.FORMA_Q), "q": q.tolist(), "historia": historia,
                   "estado": "(fase 0=transversal 1=García Roel, fila mía 0-3, fila otra 0-3, verde 0-2)", "acciones": ["MANTENER", "TERMINAR"]}, f)
    r = np.array([h["recompensa"] for h in historia])
    w = np.array([h["W_prom"] for h in historia])
    suave = lambda x: np.convolve(x, np.ones(15) / 15, mode="valid")
    fig, axes = plt.subplots(1, 2, figsize=(10, 3.3))
    axes[0].plot(r, alpha=0.3, color="#2ca02c")
    axes[0].plot(np.arange(len(suave(r))) + 7, suave(r), color="#2ca02c")
    axes[0].set_title("Recompensa por segundo y por intersección")
    axes[1].plot(w, alpha=0.3, color="#d62728")
    axes[1].plot(np.arange(len(suave(w))) + 7, suave(w), color="#d62728")
    axes[1].set_yscale("log")
    axes[1].set_title("Espera promedio (s) en cada episodio")
    for ax in axes:
        ax.set_xlabel("episodio")
        ax.spines[["top", "right"]].set_visible(False)
    fig.suptitle("Entrenamiento de Q-Learning en el corredor (demanda al azar en cada episodio)", fontsize=10)
    fig.tight_layout()
    fig.savefig(os.path.join(AQUI, "..", "resultados", "aprendizaje_q.png"), dpi=150)
    plt.close(fig)


def cargar():
    with open(ARCHIVO_Q) as f:
        return np.array(json.load(f)["q"])


if __name__ == "__main__":
    q, historia = entrenar()
    guardar(q, historia)
    print("Tabla Q guardada en", ARCHIVO_Q)
    # política aprendida, legible
    nombres = ["0-2", "3-6", "7-12", ">12"]
    for e, eje in enumerate(["una calle transversal", "García Roel"]):
        print(f"\nVerde en {eje}: fila mía (filas) x fila más larga de las otras fases (columnas), con 20-40 s de verde")
        for i in range(4):
            print(f"  {nombres[i]:>5}: " + " ".join("T" if q[e, i, j, 1, 1] > q[e, i, j, 1, 0] else "M" for j in range(4)))
