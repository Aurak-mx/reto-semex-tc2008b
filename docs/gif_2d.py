# GIF del corredor en 2D para el README: tiempos fijos arriba y mixta abajo.
# Lee los mismos JSON que reproduce Unity (StreamingAssets), así que los coches
# están exactamente donde los dibuja Unity. Las funciones de dibujo son las del notebook.
#   python docs/gif_2d.py
import json
import os

import matplotlib
matplotlib.use("Agg")
from matplotlib import animation

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(RAIZ, "unity", "InterseccionSEMEX", "Assets", "StreamingAssets")
NB = os.path.join(RAIZ, "python", "Reto_SEMEX_Corredor_COMPLETO.ipynb")

# celda "Funciones para dibujar el corredor" del notebook
celdas = json.load(open(NB, encoding="utf-8"))["cells"]
codigo = next("".join(c["source"]) for c in celdas if "def dibujar_cuadro" in "".join(c["source"]))
exec(codigo)

fija = json.load(open(os.path.join(ASSETS, "alta_fija.json")))["cuadros"]
mixta = json.load(open(os.path.join(ASSETS, "alta_mixta.json")))["cuadros"]

# del minuto 8 (ya hay fila en A) al 28, un cuadro cada 8 s de simulación
anim = animar(fija, mixta, ["Tiempos fijos (hoy)", "Mixta (propuesta)"], desde=8 * 60, hasta=28 * 60, cada=8)
salida = os.path.join(RAIZ, "docs", "img", "corredor_2d_fija_vs_mixta.gif")
anim.save(salida, writer=animation.PillowWriter(fps=8), dpi=70)
print(salida, round(os.path.getsize(salida) / 1e6, 1), "MB")
