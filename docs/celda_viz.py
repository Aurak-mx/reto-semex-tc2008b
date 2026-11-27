#@title Funciones para dibujar el corredor
import numpy as np
from matplotlib import pyplot as plt, animation
from matplotlib.patches import Rectangle
from IPython.display import HTML, display

L, W, SEP, CARRIL = 150, 14, 264, 3.5        # entrada, ancho del cruce, distancia entre cruces (m)
DIR = {0: (0, -1), 1: (0, 1), 2: (-1, 0), 3: (1, 0)}   # Norte baja, Sur sube, Este va al oeste, Oeste va al este
COLOR_LUZ = ["#e5484d", "#30a46c", "#8fd19e", "#f5a524"]   # rojo, verde, verde intermitente, amarillo

def posicion(cruce, acceso, x):
    """Convierte 'x metros desde el inicio del carril' en un punto (X, Y) del mapa."""
    dx, dy = DIR[acceso]
    s = x - 2.25 - L - W / 2                 # negativo antes del cruce, positivo después
    return cruce * SEP + dx * s + dy * CARRIL / 2, dy * s - dx * CARRIL / 2

def dibujar_calles(ax, n=3):
    ax.add_patch(Rectangle((-L - W / 2, -CARRIL), (n - 1) * SEP + 2 * L + W, 2 * CARRIL, color="#4a5258", zorder=0))
    for c in range(n):
        ax.add_patch(Rectangle((c * SEP - CARRIL, -L - W / 2), 2 * CARRIL, 2 * L + W, color="#4a5258", zorder=0))
        ax.add_patch(Rectangle((c * SEP - W / 2, -W / 2), W, W, color="#5b646b", zorder=0))
        ax.text(c * SEP - 22, 30, "ABC"[c], color="white", fontsize=13, fontweight="bold")
    ax.set_facecolor("#2b3136")
    ax.set_xlim(-L - W / 2 - 10, (n - 1) * SEP + L + W / 2 + 10)
    ax.set_ylim(-75, 75)          # recorte vertical: las calles secundarias se ven 75 m
    ax.set_aspect("equal")
    ax.set_xticks([]); ax.set_yticks([])

def dibujar_cuadro(ax, cuadro, titulo):
    """Dibuja un segundo de la simulación: coches, semáforos y el estado de cada controlador."""
    ax.clear()
    dibujar_calles(ax)
    pts = np.array([posicion(c, a, x) for c, a, x in zip(cuadro["cru"], cuadro["acc"], cuadro["x"])]).reshape(-1, 2)
    parado = np.isin(cuadro["est"], [2, 3])             # detenido o esperando
    ax.scatter(pts[~parado, 0], pts[~parado, 1], s=7, marker="s", c="#7cc4fa", zorder=3)
    ax.scatter(pts[parado, 0], pts[parado, 1], s=7, marker="s", c="#ff6b6b", zorder=3)
    for c, cr in enumerate(cuadro["cr"]):
        for a in range(4):
            x, y = posicion(c, a, L + 2.25)                  # en la línea de alto
            ax.scatter([x], [y], s=28, c=COLOR_LUZ[cr["luz"][a]], edgecolors="black", linewidths=0.5, zorder=4)
        plan = f"verde G. Roel {cr['verdes'][1]} s" if cr["verdes"][1] else f"{cr['tf']:.0f} s en verde"
        ax.text(c * SEP - 120, -70, f"{'ABC'[c]}: fase {cr['fase']} · {plan}\nfila {sum(cr['Q'])} · {cr['dec']} ({cr['motivo']})",
                color="white", fontsize=7, va="bottom")
    fila = sum(sum(cr["Q"]) for cr in cuadro["cr"])
    ax.set_title(f"{titulo}   t = {cuadro['t']/60:.1f} min   espera promedio {cuadro['wprom']:.0f} s   fila total {fila}",
                 loc="left", fontsize=10)

def animar(cuadros_arriba, cuadros_abajo, titulos, desde=0, hasta=None, cada=2):
    fig, (a1, a2) = plt.subplots(2, 1, figsize=(12, 4.8), dpi=80)
    fig.subplots_adjust(left=0.01, right=0.99, top=0.95, bottom=0.01, hspace=0.12)
    idx = list(range(desde, hasta or len(cuadros_arriba), cada))
    def paso(k):
        dibujar_cuadro(a1, cuadros_arriba[idx[k]], titulos[0])
        dibujar_cuadro(a2, cuadros_abajo[idx[k]], titulos[1])
    anim = animation.FuncAnimation(fig, paso, frames=len(idx), interval=100)
    plt.close(fig)
    return anim
