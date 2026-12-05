# Figuras del reporte final (todas salen de resultados/corridas.csv y del video de Unity).
#   python docs/reporte_final/figuras.py
import os
import subprocess

import matplotlib
matplotlib.use("Agg")
import pandas as pd
from matplotlib import pyplot as plt
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch, Rectangle

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(os.path.dirname(AQUI))
FIG = os.path.join(AQUI, "figuras")
os.makedirs(FIG, exist_ok=True)
plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 9})

AZUL, GRIS, ROJO, NAR, VERDE, MORADO = "#2E4A7A", "#8C8C8C", "#C0392B", "#E67E22", "#2E8B57", "#8E5BB5"
COLORES = {"fija": GRIS, "split": NAR, "actuada": "#2F7FC1", "actuada_perm": MORADO, "qlearning": VERDE, "mixta": ROJO}
NOMBRES = {"fija": "Fija (caso base)", "split": "C · Split", "actuada": "B · Actuada",
           "actuada_perm": "B' · Actuada con perm.", "qlearning": "D · Q-Learning", "mixta": "Mixta (propuesta)"}
ORDEN = ["fija", "split", "actuada", "actuada_perm", "qlearning", "mixta"]
ESC = ["Baja", "Media", "Alta", "Alta balanceada"]

corr = pd.read_csv(os.path.join(RAIZ, "resultados", "corridas.csv"))


def caja(ax, x, y, w, h, texto, color, fs=8.5, negrita=False):
    ax.add_patch(FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.02,rounding_size=0.06",
                                fc=color, ec="#333333", lw=0.8))
    ax.text(x + w / 2, y + h / 2, texto, ha="center", va="center", fontsize=fs,
            weight="bold" if negrita else "normal")


def flecha(ax, a, b, texto="", color="#333333", estilo="-|>", ls="-", fs=7.5, dx=0, dy=0.08, rad=0.0):
    ax.add_patch(FancyArrowPatch(a, b, arrowstyle=estilo, mutation_scale=10, color=color, lw=1.0,
                                 linestyle=ls, connectionstyle=f"arc3,rad={rad}"))
    if texto:
        ax.text((a[0] + b[0]) / 2 + dx, (a[1] + b[1]) / 2 + dy, texto, ha="center", va="bottom",
                fontsize=fs, color=color)


def fig_corredor():
    # Esquema del corredor: 3 cruces, 12 detectores, controladores y mensajes.
    fig, ax = plt.subplots(figsize=(7.2, 3.3))
    ax.set_xlim(-0.6, 10.6)
    ax.set_ylim(-1.75, 3.35)
    ax.axis("off")
    xs = [1.6, 5.0, 8.4]
    # García Roel
    ax.add_patch(Rectangle((-0.4, -0.18), 10.8, 0.36, fc="#d9d9d9", ec="none"))
    ax.text(2.1, -0.45, "Av. García Roel", fontsize=7.5, color="#555555")
    nombres = ["A · Int. 02\nJunco de la Vega", "B · Int. 03\nAhuehuetes / Los Nogales", "C · Int. 04\nJesús Cantú Leal"]
    for i, x in enumerate(xs):
        ax.add_patch(Rectangle((x - 0.18, -1.45), 0.36, 2.55, fc="#d9d9d9", ec="none"))
        ax.add_patch(Rectangle((x - 0.18, -0.18), 0.36, 0.36, fc="#bfbfbf", ec="none"))
        # semáforos (cuadritos) y detectores (rectángulos naranjas) en los 4 accesos
        for (dx, dy, w, h) in [(-0.62, 0.0, 0.22, 0.12), (0.4, -0.12, 0.22, 0.12), (-0.12, 0.42, 0.12, 0.22), (0.0, -0.64, 0.12, 0.22)]:
            ax.add_patch(Rectangle((x + dx, y0 := dy), w, h, fc=NAR, ec="none"))
        ax.text(x, -1.65, nombres[i], ha="center", va="top", fontsize=7.5)
        caja(ax, x - 0.85, 1.55, 1.7, 0.62, f"Controlador {'ABC'[i]}\nfija ⇄ modo pico", "#e8eef7", fs=7.5, negrita=False)
        flecha(ax, (x + 0.05, 0.66), (x + 0.05, 1.53), "INFORM\n{V, O, Q, D}", color=NAR, dx=0.42, dy=-0.25, fs=6.8)
        flecha(ax, (x - 0.35, 1.53), (x - 0.35, 0.25), "color", color="#333333", dx=-0.25, dy=-0.2, fs=6.8)
    for i in range(2):
        flecha(ax, (xs[i] + 0.87, 1.95), (xs[i + 1] - 0.87, 1.95), "AVISO {V_sal, Q, D}", color=AZUL, fs=7)
        flecha(ax, (xs[i + 1] - 0.87, 1.75), (xs[i] + 0.87, 1.75), color=AZUL)
        ax.annotate("", xy=(xs[i + 1] - 0.2, 0.32), xytext=(xs[i] + 0.2, 0.32),
                    arrowprops=dict(arrowstyle="<->", color="#777777", lw=0.7))
        ax.text((xs[i] + xs[i + 1]) / 2, 0.36, "264 m", ha="center", fontsize=7, color="#555555")
    ax.text(-0.45, 0.25, "968 veh/h\n(pico)", fontsize=7, color=ROJO, ha="left")
    ax.annotate("", xy=(0.95, 0.05), xytext=(-0.4, 0.05), arrowprops=dict(arrowstyle="-|>", color=ROJO, lw=1.6))
    ax.add_patch(Rectangle((6.7, 2.62), 0.18, 0.1, fc=NAR, ec="none"))
    ax.text(6.95, 2.67, "detector (12 en total, a 30 m del alto)", fontsize=7, va="center")
    ax.text(-0.45, 2.67, "Lo que A desfoga por García Roel es la demanda de B, y lo de B la de C.", fontsize=7.5, va="center")
    fig.tight_layout(pad=0.2)
    fig.savefig(os.path.join(FIG, "fig1_corredor.png"), dpi=220)
    plt.close(fig)


def fig_mixta():
    # Máquina de estados de la política mixta (por controlador).
    fig, ax = plt.subplots(figsize=(7.2, 2.1))
    ax.set_xlim(0, 10)
    ax.set_ylim(0.55, 3.35)
    ax.axis("off")
    caja(ax, 0.2, 0.9, 3.4, 1.6, "MODO FIJO\nplan de hoy: 34 s / 34 s\nciclo 80 s · desfase 40 s\n(no mira los detectores)", "#eeeeee", fs=8.5)
    caja(ax, 6.4, 0.9, 3.4, 1.6, "MODO PICO = actuada (B)\n6 reglas SI…ENTONCES cada 0.5 s\n10 s ≤ verde ≤ 60 s\nintermitente + amarillo + todo rojo", "#fbe3e0", fs=8.5)
    flecha(ax, (3.65, 2.15), (6.35, 2.15), "max D̄ ≥ 3.0  y  min D̄ ≤ 0.5·max D̄", color=ROJO, fs=8, dy=0.06)
    flecha(ax, (6.35, 1.25), (3.65, 1.25), "", color=AZUL)
    ax.text(5.0, 0.98, "max D̄ < 1.0  y  ≥ 120 s en modo pico", ha="center", va="top", fontsize=8, color=AZUL)
    ax.text(5.0, 3.15, "D̄ = promedio de D del último minuto por eje (NS, EO); D = Q/10 + O/100 + V/900", ha="center", fontsize=8)
    fig.tight_layout(pad=0.2)
    fig.savefig(os.path.join(FIG, "fig2_mixta.png"), dpi=220)
    plt.close(fig)


def fig_unity():
    video = os.path.join(os.path.dirname(RAIZ), "Video_Unity_SEMEX.mp4")
    salida = os.path.join(FIG, "fig3_unity.png")
    if os.path.exists(video):
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-ss", "50", "-i", video, "-frames:v", "1", salida], check=True)


def fig_resultados():
    fig, axs = plt.subplots(1, 2, figsize=(7.2, 2.9), gridspec_kw={"width_ratios": [2.3, 1]})
    ax = axs[0]
    ancho = 0.13
    for j, pol in enumerate(ORDEN):
        m = [corr[(corr.escenario == e) & (corr.politica == pol)].W_prom.mean() for e in ESC]
        s = [corr[(corr.escenario == e) & (corr.politica == pol)].W_prom.std() for e in ESC]
        xs = [i + (j - 2.5) * ancho for i in range(len(ESC))]
        ax.bar(xs, m, ancho, yerr=s, color=COLORES[pol], label=NOMBRES[pol], error_kw=dict(lw=0.6, capsize=1.5))
    ax.set_xticks(range(len(ESC)))
    ax.set_xticklabels(["Baja", "Media", "Alta (pico)", "Alta balanceada"])
    ax.set_ylabel("espera promedio por coche (s)")
    ax.set_title("(a) Espera del corredor por escenario (10 semillas, ± d.e.)", fontsize=8.5)
    ax.legend(fontsize=6.8, ncol=3, frameon=False, loc="upper left")
    ax.set_ylim(0, 235)
    ax.spines[["top", "right"]].set_visible(False)
    ax = axs[1]
    pols = ["fija", "split", "actuada", "mixta"]
    ancho = 0.2
    for j, pol in enumerate(pols):
        d = corr[(corr.escenario == "Alta") & (corr.politica == pol)]
        m = [d.W_A.mean(), d.W_B.mean(), d.W_C.mean()]
        ax.bar([i + (j - 1.5) * ancho for i in range(3)], m, ancho, color=COLORES[pol], label=NOMBRES[pol])
    ax.set_xticks(range(3))
    ax.set_xticklabels(["A", "B", "C"])
    ax.set_ylabel("espera en el cruce (s)")
    ax.set_title("(b) Alta: espera por cruce", fontsize=8.5)
    ax.spines[["top", "right"]].set_visible(False)
    fig.tight_layout(pad=0.3)
    fig.savefig(os.path.join(FIG, "fig4_resultados.png"), dpi=220)
    plt.close(fig)


if __name__ == "__main__":
    fig_corredor()
    fig_mixta()
    fig_unity()
    fig_resultados()
    print(sorted(os.listdir(FIG)))
