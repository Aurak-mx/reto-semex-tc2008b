# Arma el notebook de Colab con TODO el código escrito en celdas (sin importar archivos).
#   python hacer_colab_completo.py salida.ipynb prueba.py
import json, os, re, sys

P = os.path.expanduser("~/Documents/Reto-SEMEX-TC2008B/proyecto/python")
S = os.path.dirname(os.path.abspath(__file__))   # junto a celda_viz.py
sim = open(f"{P}/simulacion.py", encoding="utf-8").read()

celdas = []
def md(t): celdas.append({"cell_type": "markdown", "metadata": {}, "source": t.strip()})
def code(t, form=False):
    c = {"cell_type": "code", "metadata": {}, "execution_count": None, "outputs": [], "source": t.strip()}
    if form: c["metadata"]["cellView"] = "form"
    celdas.append(c)

# ---- partir simulacion.py por sus secciones "# ---\n# N. Título\n# ---"
lineas = sim.split("\n")
cortes = [i - 1 for i, l in enumerate(lineas) if re.match(r"^# \d+\. ", l) and lineas[i - 1].startswith("# ----")]
bloques = ["\n".join(lineas[a:b]).strip() for a, b in zip([0] + cortes, cortes + [len(lineas)])]
cabecera, secciones = bloques[0], bloques[1:]
# la sección 5 trae la heurística y el MDP de Q-Learning: se parte en dos celdas
k5 = next(i for i, b in enumerate(secciones) if "# 5. " in b)
a, b = secciones[k5].split("# Política D (Q-Learning)")
secciones[k5:k5 + 1] = [a.strip(), ("# Política D (Q-Learning)" + b).strip()]
# Interseccion = Corredor es solo un alias viejo
secciones = [s.replace("\n\nInterseccion = Corredor", "") for s in secciones]

EXPLICA = [
    ("## 2.1 Entorno",
     "Las 3 intersecciones van en línea sobre García Roel. Cada acceso es un carril de 150 m; "
     "lo que sale de A hacia el este entra a B, y lo de B entra a C. Aquí están las fases del semáforo y **todos los parámetros**."),
    ("## 2.2 Agente vehículo (reactivo basado en modelos)",
     "Percibe al coche de enfrente, el color de su semáforo y si el cruce está ocupado. Acelera o frena con el modelo IDM, "
     "no se pasa el rojo y **no se mete al cruce si del otro lado no cabe** (no lo bloquea)."),
    ("## 2.3 Agente detector (sensor)",
     "Uno por acceso, 30 m antes de la línea de alto. En una **ventana de 60 s** mide **volumen V** (veh/h), **ocupación O** (%) y **fila Q**, "
     "y se lo manda a su controlador como mensaje `INFORM`."),
    ("## 2.4 Semáforo (actuador)",
     "No decide nada: muestra el color que le ordena el controlador y los coches lo perciben."),
    ("## 2.5 Heurísticas (políticas B, B' y C)",
     "El indicador de demanda junta lo que mide el detector: `D = w_q·Q/Q_ref + w_o·O/100 + w_v·V/V_ref`.\n\n"
     "- **B. Actuada:** cada medio segundo decide si alarga o corta el verde.\n"
     "- **C. Split coordinado:** ciclo fijo de 80 s; cada 5 min revisa la demanda y mueve hasta 10 s de verde a la fase cargada. "
     "Usa el **aviso** del vecino (lo que A le va a mandar a B)."),
    ("## 2.6 Q-Learning (política D)",
     "**Estado:** qué eje está en verde, nivel de fila de ese eje, nivel de fila del otro eje y cuánto lleva en verde. "
     "**Acción:** mantener o terminar el verde. **Recompensa:** castigo por cada segundo que un coche espera y por cada cambio de fase. "
     "Un escudo de seguridad no le deja romper el verde mínimo ni el máximo."),
    ("## 2.7 Agente controlador (uno por intersección)",
     "Ciclo **percibe → decide → actúa**: lee los mensajes de sus 4 detectores y el aviso del vecino, decide con su política y manda el color a sus semáforos. "
     "La secuencia verde → verde intermitente → amarillo → todo rojo nunca se salta.\n\n"
     "**B' (actuada con permanencia)** está en `nuevo_ciclo_perm`: un ciclo decide con la regla actuada y los **2 ciclos siguientes repiten esos verdes**, "
     "como pidió Rodolfo (\"ya que tomaron una decisión, permanezcan así al menos uno o dos ciclos\").\n\n"
     "**Mixta (nuestra propuesta)** está en `revisar_pico`: el controlador trabaja con los tiempos fijos y cada 0.5 s revisa el promedio de D de cada eje "
     "en el último minuto. Si un eje llega a **D ≥ 3.0** y el otro tiene menos de la mitad, entra a **modo pico** y usa la regla de B. "
     "Regresa a los tiempos fijos cuando los dos ejes bajan de D = 1.0 y ya pasaron al menos 2 min."),
    ("## 2.8 Modelo: el corredor",
     "Junta todo. En cada paso de 0.5 s: llegan coches (Poisson, **solo dependen de la semilla**, así todas las políticas reciben los mismos), "
     "los coches perciben y se mueven, pasan a la siguiente intersección, los detectores mandan mensajes, los controladores se avisan y deciden."),
    ("## 2.9 Métricas",
     "`W_prom` espera promedio por coche en todo el corredor (solo los que terminaron; `W_todos` incluye a los que siguen adentro), "
     "`W_A/W_B/W_C` espera en cada intersección, `Q_prom` y `Q_max` fila de los 12 accesos, `throughput` veh/h que salen, `T_recorrido` tiempo de recorrido. "
     "`pct_ciclos_cambian`: % de ciclos en que el verde de García Roel cambia más de 1 s contra el anterior. "
     "Solo cuentan los coches que llegaron después del calentamiento (5 min)."),
    ("## 2.10 Escenarios (aforos reales de SEMEX, veh/h)",
     "Baja, Media, Alta (hora pico real 17:30–18:30) y Alta balanceada (todos los accesos iguales, sirve de control). "
     "El **guion SEMEX** es la demo de 30 min: normal → sube García Roel → baja."),
]
assert len(EXPLICA) == len(secciones), (len(EXPLICA), len(secciones))

# =====================================================================================
md("""
# Reto SEMEX · Corredor García Roel con control semafórico adaptativo

[![Abrir en Colab](https://colab.research.google.com/assets/colab-badge.svg)](https://colab.research.google.com/github/Aurak-mx/reto-semex-tc2008b/blob/main/python/Reto_SEMEX_Corredor_COMPLETO.ipynb)

**TC2008B.306 · Socio formador: SEMEX · Equipo 2**

Marcelo Guillé Martínez · Bruno Chavana · Christopher Evans · Francisco Daniel Mendoza Melo · Mauricio Sánchez

Simulamos **3 intersecciones en línea sobre Av. García Roel** (Monterrey) con los aforos reales de SEMEX:
**A** = Int. 02 (Junco de la Vega), **B** = Int. 03 (Ahuehuetes / Los Nogales), **C** = Int. 04 (Jesús Cantú Leal / Covarrubias).
Lo que A desfoga por García Roel le llega a B, y lo de B a C.

**Todo el código está en este notebook**, sección por sección. No se importa nada del proyecto.

| | Política | Tipo |
|---|---|---|
| A | Tiempos fijos | lo que hay hoy (**caso base**) |
| B | Actuada | heurística, decide cada 0.5 s |
| B' | Actuada con permanencia | la misma B, pero mantiene su decisión 2 ciclos |
| C | Split coordinado | heurística, reparte el verde cada 5 min |
| D | Q-Learning | aprendizaje por refuerzo |
| **Mixta** | **Fija + B solo en el pico** | **nuestra propuesta** |

**Cómo usarlo:** *Entorno de ejecución → Ejecutar todo*. Tarda unos 15 min (entrenar el Q-Learning y los experimentos son lo más largo). Cada sección dice cuánto tarda.

**Índice:** 1 Instalar · 2 Código del modelo · 3 Una corrida · 4 Verlo en 2D · 5 Entrenar Q-Learning · 6 Experimentos · 7 Permanencia mínima · 8 Guion SEMEX · 9 Seguridad · 10 Conclusiones · 11 Conexión con Unity (agent.py)
""")
md("## 1. Instalar")
code("!pip install -q agentpy")
md("""
## 2. Código del modelo

Son 4 tipos de agentes: **vehículo**, **detector**, **semáforo** y **controlador**. Se comunican así:

- **Mensajes explícitos:** detector → controlador (`INFORM {V, O, Q, espera, brecha, V_sal}`), controlador → semáforo, controlador → controlador vecino (`AVISO {V_sal, Q, D}`).
- **Percepción:** el vehículo ve su semáforo y al coche de enfrente.
- **Interacción indirecta:** los coches que avanzan cambian lo que miden los detectores, y eso cambia lo que decide el controlador.
""")
code(cabecera)
for (titulo, texto), bloque in zip(EXPLICA, secciones):
    md(f"{titulo}\n\n{texto}")
    code(bloque)

# =====================================================================================
md("""
## 3. Una corrida: la hora pico con nuestra propuesta (mixta)

1 h simulada (más 5 min de calentamiento), pasos de 0.5 s. Tarda ~15 s.
""")
code("""
import pandas as pd
from matplotlib import pyplot as plt
pd.set_option("display.max_columns", 30)

pd.DataFrame({(esc, LETRAS[c]): d for esc, lista in ESCENARIOS.items() for c, d in enumerate(lista)}).T.fillna("de la vecina")
""")
code("""
m = correr(dict(PARAMETROS, politica="mixta", demanda=ESCENARIOS["Alta"], seed=0))
r = metricas(m)
pd.Series({k: r[k] for k in ["llegaron", "terminaron", "W_prom", "W_A", "W_B", "W_C", "Q_prom", "Q_max", "throughput", "T_recorrido", "conflictos", "encimados", "cambios_modo", "min_pico"]}).round(1)
""")
md("**Mensaje `INFORM` de cada detector de B a su controlador** (volumen V, ocupación O, fila Q de la última ventana):")
code("pd.DataFrame(m.controladores[1].buzon).T.round(1)")
md("**Avisos que recibió B de sus vecinos:** lo que A le manda por el Oeste y lo que C le manda por el Este.")
code("pd.DataFrame(m.controladores[1].avisos).T.round(2)")
md("**Bitácora del controlador:** cuándo cada intersección entra a modo pico (MODO PICO) y cuándo regresa a los tiempos fijos (MODO FIJA).")
code("""
ev = pd.DataFrame([e for c in m.controladores for e in c.eventos], columns=["t (s)", "intersección", "acción", "detalle"])
ev[ev["acción"].str.startswith("MODO")].sort_values("t (s)")
""")

# =====================================================================================
md("""
## 4. Verlo en 2D: tiempos fijos contra otra política

**Arriba** tiempos fijos, **abajo** la política que elijas. Los dos corredores reciben **exactamente los mismos coches** (misma semilla).

- **Cuadro azul:** coche avanzando. **Cuadro rojo:** coche parado en la fila.
- **Puntos en cada cruce:** el semáforo de cada acceso (rojo, verde, amarillo).
- **Texto abajo de cada cruce:** fase en verde, verde de García Roel en el plan, fila y lo que decidió el controlador.
- La animación empieza en el **minuto 8**, cuando la fila de la hora pico ya se formó.
""")
code(open(f"{S}/celda_viz.py", encoding="utf-8").read().replace("plan = f\"verde G. Roel {cr['verdes'][1]} s\" if cr[\"verdes\"][1] else f\"{cr['tf']:.0f} s en verde\"",
     "plan = f\"verde G. Roel {cr['verdes'][1]} s\" if cr[\"verdes\"][1] else f\"{cr['tf']:.0f} s en verde (decide en vivo)\""), form=True)
code("""
ESCENARIO_2D = "Alta"        #@param ["Baja", "Media", "Alta", "Alta balanceada"]
POLITICA_ABAJO = "mixta"     #@param ["mixta", "actuada", "split", "actuada_perm", "qlearning"]
MINUTOS_2D = 20              #@param {type:"integer"}
base = dict(PARAMETROS, demanda=ESCENARIOS[ESCENARIO_2D], seed=0, calentamiento=0,
            duracion=MINUTOS_2D * 60, grabar=MINUTOS_2D * 60, q_tabla=globals().get("Q"))
fija = correr(dict(base, politica="fija"))
abajo = correr(dict(base, politica=POLITICA_ABAJO))
titulos = ["A. Tiempos fijos", POLITICAS[POLITICA_ABAJO]]
print("segundos grabados:", len(fija.cuadros))
""")
md("**Foto del último segundo.** Fíjate en la fila roja de García Roel antes de A.")
code("""
fig, (a1, a2) = plt.subplots(2, 1, figsize=(12, 4.8), dpi=90)
fig.subplots_adjust(left=0.01, right=0.99, top=0.95, bottom=0.01, hspace=0.12)
dibujar_cuadro(a1, fija.cuadros[-1], titulos[0])
dibujar_cuadro(a2, abajo.cuadros[-1], titulos[1])
plt.show()
""")
md("**Animación** del minuto 8 al final (un cuadro cada 4 s, tarda ~1 min en armarse). Dale ▶ y usa la barra.")
code("""
plt.rcParams["animation.embed_limit"] = 60
anim = animar(fija.cuadros, abajo.cuadros, titulos, desde=8 * 60, cada=4)
HTML(anim.to_jshtml())
""")
md("**La fila de cada intersección segundo a segundo** (la misma corrida de arriba):")
code("""
fig, axes = plt.subplots(1, 3, figsize=(13, 3), sharey=True)
for c, ax in enumerate(axes):
    ax.plot([sum(q["cr"][c]["Q"]) for q in fija.cuadros], color="#8a8a8a", label=titulos[0])
    ax.plot([sum(q["cr"][c]["Q"]) for q in abajo.cuadros], color="#ff7f0e", label=titulos[1])
    ax.set_title(f"Intersección {LETRAS[c]}")
    ax.set_xlabel("tiempo (s)")
axes[0].set_ylabel("fila (veh)")
axes[0].legend(fontsize=8)
plt.tight_layout(); plt.show()
""")

md("""
## 4.1 Unity dibuja exactamente lo que calcula este backend

Unity **no decide nada**. Cada segundo, este modelo guarda un **cuadro**: el id, el cruce, el acceso, la posición y el estado de **cada coche**,
y por cruce el color de sus 4 semáforos, V, O, Q y D de sus detectores, la decisión del controlador y si la mixta está en **FIJO** o en **MODO PICO**.
Unity solo lee esos cuadros (en vivo con `agent.py`, sección 11, o del archivo `alta_mixta.json` de `StreamingAssets`) y mueve los coches a esas posiciones.

Aquí corremos **la misma corrida que ve Unity** (escenario Alta, semilla 0, 30 min), armamos el mismo JSON y lo comparamos **cuadro por cuadro**
con el archivo que trae el proyecto de Unity.
""")
code("""
import json

def replay_unity(escenario, politica, seed=0):
    \"\"\"Arma el mismo JSON que lee Unity (igual que experimentos.py).\"\"\"
    p = dict(PARAMETROS, demanda=ESCENARIOS[escenario], politica=politica, seed=seed, grabar=1800, q_tabla=globals().get("Q"))
    m = correr(p)
    r = metricas(m)
    return {"escenario": escenario, "politica": politica, "W_final": round(r["W_prom"], 1),
            "throughput_final": round(r["throughput"]), "cuadros": json.loads(json.dumps(m.cuadros))}

rep_fija = replay_unity("Alta", "fija")
rep_mixta = replay_unity("Alta", "mixta")
with open("alta_mixta.json", "w") as f:
    json.dump(rep_mixta, f, separators=(",", ":"))
print("segundos grabados:", len(rep_mixta["cuadros"]),
      "· coches dibujados en total:", sum(len(c["ids"]) for c in rep_mixta["cuadros"]))
""")
md("""**Comparación con el archivo de Unity.** Baja `unity/InterseccionSEMEX/Assets/StreamingAssets/alta_mixta.json` del repositorio
(si el repo es público lo baja solo; si no, te pide subirlo).""")
code("""
import urllib.request
URL = "https://raw.githubusercontent.com/Aurak-mx/reto-semex-tc2008b/main/unity/InterseccionSEMEX/Assets/StreamingAssets/alta_mixta.json"
try:
    unity = json.load(urllib.request.urlopen(URL, timeout=30))
except Exception:
    from google.colab import files
    print("No se pudo bajar del repo: sube alta_mixta.json de StreamingAssets")
    subido = files.upload()
    unity = json.loads(list(subido.values())[0])

iguales = sum(a == b for a, b in zip(rep_mixta["cuadros"], unity["cuadros"]))
print(f"cuadros idénticos: {iguales} de {len(unity['cuadros'])}")
c, u = rep_mixta["cuadros"][1200], unity["cuadros"][1200]
print(f"t = {u['t']} s · coche {u['ids'][0]}: Python x = {c['x'][0]} m, Unity x = {u['x'][0]} m")
""")
md("""**El mismo segundo, como lo muestra Unity en su tabla** (minuto 20 del replay): fase, plan, fila y decisión de cada controlador.
Compáralo con la tabla de abajo a la izquierda de la pantalla de Unity con la tecla 3 (Alta) y E (Mixta).""")
code("""
k = 1200
filas = []
for nombre, rep in [("Fija", rep_fija), ("Mixta", rep_mixta)]:
    for i, cr in enumerate(rep["cuadros"][k]["cr"]):
        filas.append({"política": nombre, "cruce": LETRAS[i], "modo": cr["modo"].upper(), "fase en verde": cr["fase"],
                      "s en verde": cr["tf"], "fila": sum(cr["Q"]), "decisión": cr["dec"], "motivo": cr["motivo"]})
display(pd.DataFrame(filas))
fig, (a1, a2) = plt.subplots(2, 1, figsize=(12, 4.8), dpi=90)
fig.subplots_adjust(left=0.01, right=0.99, top=0.95, bottom=0.01, hspace=0.12)
dibujar_cuadro(a1, rep_fija["cuadros"][k], "A. Tiempos fijos (lo que dibuja Unity arriba)")
dibujar_cuadro(a2, rep_mixta["cuadros"][k], "Mixta (lo que dibuja Unity abajo)")
plt.show()
""")
md("**Animación de los mismos cuadros que lee Unity** (un cuadro cada 4 s). Los coches se mueven igual que en el video.")
code("""
anim = animar(rep_fija["cuadros"], rep_mixta["cuadros"], ["A. Tiempos fijos", "Mixta (propuesta)"], desde=8 * 60, cada=4)
HTML(anim.to_jshtml())
""")

# =====================================================================================
md("""
## 5. Entrenar el Q-Learning (política D)

Cada **episodio** es media hora del corredor con una demanda al azar (30 % a 115 % de la hora pico, a veces con el eje NS más cargado),
para que aprenda a reaccionar a la fila y no se memorice un solo escenario. Los 3 controladores **comparten la tabla Q**.
Al principio explora al azar (ε = 0.3) y poco a poco usa lo que aprendió (ε = 0.02).
Las semillas de entrenamiento (1000 en adelante) son distintas a las de evaluación (0 a 9). Tarda ~5–8 min con 150 episodios.
""")
code("""
import numpy as np
EPISODIOS = 150   #@param {type:"integer"}

def demanda_al_azar(rng):
    f = rng.uniform(0.3, 1.15)
    girar = rng.random() < 0.3   # a veces el eje cargado es NS
    demanda = []
    for pico in ESCENARIOS["Alta"]:
        d = {a: v * f for a, v in pico.items()}
        if girar:
            d = {"Norte": d["Oeste"], "Sur": d["Este"], "Este": d["Norte"], "Oeste": d["Sur"]}
        demanda.append(d)
    return demanda

def entrenar(episodios):
    rng = np.random.default_rng(7)
    q = tabla_q_vacia()
    historia = []
    for ep in range(episodios):
        epsilon = max(0.02, 0.3 * (1 - ep / (0.7 * episodios)))
        p = dict(PARAMETROS, politica="qlearning", demanda=demanda_al_azar(rng), seed=1000 + ep,
                 duracion=1800, calentamiento=0, entrenar=True, epsilon=epsilon, q_tabla=q)
        r = metricas(correr(p))
        historia.append({"episodio": ep, "epsilon": epsilon, "W_prom": r["W_prom"],
                         "recompensa": r["recompensa"] / 1800 / PARAMETROS["n_cruces"]})
        if ep % 25 == 0:
            print(f"episodio {ep:3d}  epsilon={epsilon:.2f}  espera promedio={r['W_prom']:6.1f} s")
    return q, pd.DataFrame(historia)

Q, historia = entrenar(EPISODIOS)
""")
code("""
fig, axes = plt.subplots(1, 2, figsize=(11, 3.2))
historia["recompensa"].plot(ax=axes[0], alpha=0.3, color="#2ca02c")
historia["recompensa"].rolling(15).mean().plot(ax=axes[0], color="#2ca02c")
axes[0].set_title("Recompensa por segundo (sube = aprende)")
historia["W_prom"].plot(ax=axes[1], alpha=0.3, color="#d62728", logy=True)
historia["W_prom"].rolling(15).mean().plot(ax=axes[1], color="#d62728")
axes[1].set_title("Espera promedio de cada episodio (s)")
for ax in axes: ax.set_xlabel("episodio")
plt.tight_layout(); plt.show()
""")
md("**Qué aprendió:** `T` = terminar el verde, `M` = mantenerlo. Filas: fila del eje en verde (0: 0–2, 1: 3–6, 2: 7–12, 3: más de 12 coches). Columnas: fila del otro eje.")
code("""
niveles = ["0-2", "3-6", "7-12", ">12"]
for g, nombre in enumerate(["< 20 s", "20-40 s", "> 40 s"]):
    for e, eje in enumerate(["NS", "EO"]):
        t = pd.DataFrame([["T" if Q[e, i, j, g, 1] > Q[e, i, j, g, 0] else "M" for j in range(4)] for i in range(4)],
                         index=[f"mi fila {n}" for n in niveles], columns=[f"otra {n}" for n in niveles])
        print(f"\\nVerde en {eje}, lleva {nombre}:"); print(t.to_string())
""")

# =====================================================================================
md("""
## 6. Experimentos: 4 escenarios × 6 políticas × varias semillas

Cada corrida es 1 h simulada. Con `N_SEMILLAS = 3` son 72 corridas (~8–10 min en Colab). Para el reporte final usamos 10 semillas (~30 min).
""")
code("""
import multiprocessing as mp, time
N_SEMILLAS = 3   #@param {type:"integer"}
ORDEN = ["Baja", "Media", "Alta", "Alta balanceada"]

def una_corrida(tarea):
    esc, pol, seed = tarea
    m = correr(dict(PARAMETROS, politica=pol, demanda=ESCENARIOS[esc], seed=seed, q_tabla=Q))
    return {"escenario": esc, "politica": pol, "semilla": seed, **metricas(m)}

tareas = [(e, p, s) for e in ORDEN for p in POLITICAS for s in range(N_SEMILLAS)]
t0 = time.time()
with mp.get_context("fork").Pool() as pool:
    corridas = pd.DataFrame(pool.map(una_corrida, tareas))
print(f"{len(tareas)} corridas en {(time.time() - t0) / 60:.1f} min")
""")
md("""
### 6.1 ¿Todas las políticas reciben los mismos coches?

Rodolfo preguntó si había algo que favoreciera a la B. Las llegadas solo dependen de la semilla, así que **cada política recibe exactamente los mismos coches**:
""")
code("""
llegaron = corridas.pivot_table(index=["escenario", "semilla"], columns="politica", values="llegaron")[list(POLITICAS)]
llegaron = llegaron.rename(columns=POLITICAS).reindex(ORDEN, level=0)
print("¿Mismos coches en todas las políticas, en cada escenario y semilla?", bool((llegaron.nunique(axis=1) == 1).all()))
llegaron
""")
md("### 6.2 Espera promedio del corredor (s)")
code("""
def tabla(col):
    return corridas.pivot_table(index="escenario", columns="politica", values=col).reindex(ORDEN)[list(POLITICAS)].rename(columns=POLITICAS)

W = tabla("W_prom")
W.round(1)
""")
md("### 6.3 % de mejora contra tiempos fijos (verde = menos espera, rojo = más espera)")
code("""
mejora = (1 - W.div(W["A. Tiempos fijos"], axis=0)) * 100
mejora.drop(columns="A. Tiempos fijos").style.format("{:+.0f} %").background_gradient(cmap="RdYlGn", vmin=-60, vmax=60, axis=None)
""")
code("""
ax = W.plot.bar(rot=0, figsize=(11, 3.8), logy=True, color=["#8a8a8a", "#1f77b4", "#9467bd", "#ff7f0e", "#2ca02c", "#d62728"])
ax.set_ylabel("espera promedio (s, escala log)")
ax.set_title(f"Espera promedio del corredor ({N_SEMILLAS} semillas)")
plt.tight_layout(); plt.show()
""")
md("### 6.4 Lo que A desfoga le llega a B y C (hora pico)")
code("""
alta = corridas[corridas.escenario == "Alta"].groupby("politica")[["W_A", "W_B", "W_C"]].mean().reindex(list(POLITICAS)).rename(index=POLITICAS)
ax = alta.plot.bar(rot=0, figsize=(10, 3.5))
ax.set_ylabel("espera en esa intersección (s)"); ax.set_title("Hora pico: espera en A, B y C")
plt.tight_layout(); plt.show()
alta.round(1)
""")
md("### 6.5 Otras métricas (promedio de las semillas)")
code("""
cols = ["W_prom", "W_todos", "Q_prom", "Q_max", "throughput", "T_recorrido", "pct_ciclos_cambian"]
corridas.groupby(["escenario", "politica"])[cols].mean().reindex(pd.MultiIndex.from_product([ORDEN, list(POLITICAS)])).round(1)
""")

# =====================================================================================
md("""
## 7. Estabilidad: ¿por qué no proponemos la B pura?

Rodolfo pidió que, ya que se toma una decisión, **se mantenga al menos 1 o 2 ciclos completos**, porque un semáforo que cambia todo el tiempo vuelve locos a los automovilistas.

- **B** decide cada 0.5 s y **cambia el verde en casi la mitad de los ciclos, haya pico o no**. Por eso baja tanto la espera en la hora pico.
- **B'** es la misma regla pero **mantiene su decisión 2 ciclos** (lo que pidió Rodolfo).
- **C** cambia como mucho cada 5 min y solo si una fase rebasa el umbral.
- **Mixta** (nuestra propuesta) es la fija mientras no hay pico (0 % de cambios) y solo en el pico usa la B.

La tabla compara el **% de ciclos en que cambia el verde de García Roel** contra la mejora en espera:
""")
code("""
cambios = tabla("pct_ciclos_cambian")
resumen = pd.DataFrame({
    "% ciclos que cambian (Baja)": cambios.loc["Baja"],
    "% ciclos que cambian (Alta)": cambios.loc["Alta"],
    "mejora en Alta": mejora.loc["Alta"],
    "mejora en Media": mejora.loc["Media"],
    "mejora en Alta balanceada": mejora.loc["Alta balanceada"],
    "peor caso": mejora.min(),
})
resumen.style.format({**{c: "{:.0f} %" for c in resumen.columns[:2]}, **{c: "{:+.0f} %" for c in resumen.columns[2:]}}) \\
    .background_gradient(cmap="RdYlGn", vmin=-60, vmax=60, subset=list(resumen.columns[2:]))
""")
md("""
**Cómo leerla:** B gana en la hora pico porque cambia el verde en casi la mitad de los ciclos, y por lo mismo empeora con tráfico parejo.
Cuando la obligamos a respetar la permanencia (B'), **empeora en tráfico medio y parejo**. C nunca empeora, pero en la hora pico mejora poco.
**La mixta no cambia nada sin pico, nunca queda peor que la fija en promedio y en la hora pico baja la espera a la mitad.**
""")

# =====================================================================================
md("""
## 8. Guion SEMEX: normal → sube → baja

La demo que pidió Rodolfo (30 min): 0–10 min tráfico bajo, 10–20 min García Roel sube a 1,050 veh/h en A, 20–30 min vuelve a bajar.
Con tráfico normal **no debe cambiar nada**; al subir se alarga el verde de García Roel y al bajar se regresa.
""")
code("""
guion = {}
for pol in ["fija", "actuada", "mixta"]:
    guion[pol] = correr(dict(PARAMETROS, **PARAMETROS_GUION, demanda=GUION, politica=pol, seed=0))

fig, axes = plt.subplots(2, 1, figsize=(11, 6), sharex=True)
colores = {"fija": "#8a8a8a", "actuada": "#1f77b4", "mixta": "#d62728"}
for pol, m in guion.items():
    for c, estilo in zip(range(3), ["-", "--", ":"]):
        vd = [(t0 + g, g) for eje, g, t0 in m.controladores[c].verdes_dados if eje == "EO"]
        if pol != "actuada" or c == 0:
            axes[0].step([t / 60 for t, _ in vd], [g for _, g in vd], where="post", ls=estilo, color=colores[pol],
                         label=f"{POLITICAS[pol]} · {LETRAS[c]}")
    serie = pd.Series(m.fila_t).rolling(30, min_periods=1).mean()
    axes[1].plot(np.arange(len(serie)) / 60, serie, color=colores[pol], label=POLITICAS[pol])
for ax in axes:
    for x in (10, 20): ax.axvline(x, color="black", lw=0.8, ls=":")
axes[0].set_ylabel("verde de García Roel (s)"); axes[0].legend(fontsize=7, ncol=3)
axes[1].set_ylabel("fila total (veh)"); axes[1].set_xlabel("tiempo (min)"); axes[1].legend(fontsize=8)
plt.tight_layout(); plt.show()

pd.DataFrame({POLITICAS[p]: {k: metricas(m)[k] for k in ["llegaron", "W_prom", "Q_prom", "Q_max", "pct_ciclos_cambian", "cambios_modo"]} for p, m in guion.items()}).T.round(1)
""")
md("Bitácora de la mixta en el guion (cuándo cada intersección entra y sale del modo pico):")
code("""
ev = pd.DataFrame([e for c in guion["mixta"].controladores for e in c.eventos], columns=["t (s)", "intersección", "acción", "detalle"])
ev[ev["acción"].str.startswith("MODO")].sort_values("t (s)")
""")

# =====================================================================================
md("""
## 9. Seguridad

En **todas** las corridas de la sección 6 revisamos:
- `conflictos`: veces que hubo coches de los dos ejes dentro de un cruce. Debe ser 0.
- `encimados`: veces que dos coches se enciman. Debe ser 0.
- El verde más corto y el más largo que se dio: siempre entre g_min = 10 s y g_max = 60 s.
""")
code("""
seg = corridas.groupby("politica").agg(corridas=("W_prom", "size"), conflictos=("conflictos", "sum"), encimados=("encimados", "sum"),
                                       verde_min=("g_min_real", "min"), verde_max=("g_max_real", "max")).reindex(list(POLITICAS)).rename(index=POLITICAS)
assert seg.conflictos.sum() == 0 and seg.encimados.sum() == 0
assert seg.verde_min.min() >= PARAMETROS["g_min"] and seg.verde_max.max() <= PARAMETROS["g_max"]
print("Todas las revisiones de seguridad pasan.")
seg
""")

# =====================================================================================
md("## 10. Conclusiones (se calculan con los resultados de arriba)")
code("""
from IPython.display import Markdown
x, c, b, bp, d = POLITICAS["mixta"], POLITICAS["split"], POLITICAS["actuada"], POLITICAS["actuada_perm"], POLITICAS["qlearning"]
F = "A. Tiempos fijos"
def fmt(v):   # v = % de mejora contra tiempos fijos
    return "sin cambio" if abs(v) < 0.5 else f"{abs(v):.0f} % menos espera" if v > 0 else f"{abs(v):.0f} % más espera"
Markdown(f'''
**Caso base:** tiempos fijos (ciclo de 80 s, 34 s de verde por eje). **Medida:** espera promedio por coche en todo el corredor, con los mismos coches para todas las políticas.

**Nuestra propuesta es la mixta: tiempos fijos, y la actuada (B) solo mientras hay pico.**

1. **Hora pico (Alta):** la espera del corredor baja de **{W.loc['Alta', F]:.0f} s a {W.loc['Alta', x]:.0f} s ({fmt(mejora.loc['Alta', x])})**.
2. **Sin pico no cambia nada:** Baja {fmt(mejora.loc['Baja', x])}, Alta balanceada {fmt(mejora.loc['Alta balanceada', x])},
   con {cambios.loc['Baja', x]:.0f} % de ciclos que cambian en Baja (la B cambia {cambios.loc['Baja', b]:.0f} %). En Media: {fmt(mejora.loc['Media', x])}.
3. **La B pura espera menos en la hora pico ({fmt(mejora.loc['Alta', b])})**, pero cambia el verde aunque no haya pico y empeora con tráfico parejo
   ({fmt(mejora.loc['Alta balanceada', b])}). Con la permanencia que pidió SEMEX (B') queda en {fmt(mejora.loc['Alta', bp])} en la hora pico,
   pero {fmt(mejora.loc['Media', bp])} en Media.
4. **C** nunca empeora, pero en la hora pico solo logra {fmt(mejora.loc['Alta', c])}. **El Q-Learning** queda en {fmt(mejora.loc['Alta', d])} en la hora pico
   y {fmt(mejora.loc['Alta balanceada', d])} con tráfico parejo.
5. **Todas las políticas recibieron los mismos coches** y en ninguna corrida hubo conflictos ni coches encimados.
''')
""")

# =====================================================================================
# 11. agent.py: el mismo código que corre en VS Code y se conecta con Unity
ag = open(f"{P}/agent.py", encoding="utf-8").read()
ag = ag[ag.index("PUERTO = 8585"):ag.index("if __name__ == '__main__':")].strip()
ag = ag.replace("aprendizaje.cargar()", "Q").replace("sim.", "")
ag_modelo, ag_servidor = ag.split("# ----------------------------------------------------------------------------\n# 2. Servidor")
ag_servidor = "# ----------------------------------------------------------------------------\n# 2. Servidor" + ag_servidor

md("""
## 11. Conexión con Unity: `agent.py`

Los agentes **se crean aquí, en Python**, y Unity solo los dibuja con prefabs (`Coche` y `Semaforo`). Es la estrategia **pull en red** de clase:

1. Unity (`AgentController.cs`) manda un `POST` pidiendo el siguiente paso.
2. Python avanza el modelo un segundo (`sim_step`).
3. Python responde en **JSON** con cada vehículo (`ids`, `cru`, `acc`, `x`, `est`) y cada semáforo (`luz`).
4. Unity crea un coche cuando aparece un `id` nuevo, lo mueve, y lo quita cuando el agente sale del corredor.

Este código es el mismo de `python/agent.py`. En el proyecto se corre en **VS Code** (`python agent.py`) porque Unity se conecta a `localhost:8585`;
desde Colab no se puede conectar con Unity, pero aquí se ve cómo se crean los modelos y qué se manda.
""")
code("from http.server import BaseHTTPRequestHandler, HTTPServer\nimport logging\nimport json")
md("### 11.1 Crear los modelos y avanzarlos paso a paso\n\nLa política D usa la tabla `Q` que se entrenó en la sección 5.")
code(ag_modelo)
md("### 11.2 Servidor (basado en `tc2008B_server.py`)")
code(ag_servidor)
md("""
### 11.3 Lo que se mandan Unity y Python

Unity → Python:

```json
{"paso": 0, "escenario": "alta", "politica": "mixta", "cuantos": 1}
```

Python → Unity (aquí simulamos 2 minutos y enseñamos el último segundo de la política adaptativa):
""")
code("""
respuesta = paso_de_simulacion({"paso": 0, "escenario": "alta", "politica": "mixta"})
for paso in range(1, 120):
    respuesta = paso_de_simulacion({"paso": paso, "escenario": "alta", "politica": "mixta"})
cuadro = respuesta["adaptativa"]["cuadros"][0]
print("paso:", respuesta["paso"], "  vehículos en el corredor:", len(cuadro["ids"]))
pd.DataFrame({"id": cuadro["ids"], "intersección": [LETRAS[c] for c in cuadro["cru"]], "acceso": [ACCESOS[a] for a in cuadro["acc"]],
              "x (m)": cuadro["x"], "estado": [ESTADOS[e] for e in cuadro["est"]]}).head(10)
""")
md("Los semáforos del mismo segundo (0 rojo, 1 verde, 2 verde intermitente, 3 amarillo), en el orden Norte, Sur, Este, Oeste:")
code("""pd.DataFrame([{"intersección": LETRAS[c], "luz": cr["luz"], "fase": cr["fase"], "decisión": cr["dec"]} for c, cr in enumerate(cuadro["cr"])])""")
md("""
### 11.4 Prender el servidor

En VS Code: `python agent.py` y luego **Play** en Unity. Si se quiere probar desde un notebook local (Jupyter), quitar el `#`:
""")
code("# run()")

nb = {"cells": celdas, "nbformat": 4, "nbformat_minor": 0,
      "metadata": {"colab": {"name": "Reto_SEMEX_Corredor_COMPLETO.ipynb", "provenance": []},
                   "kernelspec": {"name": "python3", "display_name": "Python 3"}, "language_info": {"name": "python"}}}
json.dump(nb, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)

# script para probarlo fuera de Colab: cada celda corre y su última expresión se imprime
with open(sys.argv[2], "w", encoding="utf-8") as f:
    f.write("import matplotlib; matplotlib.use('Agg')\nimport ast\n_celdas = []\n")
    for c in celdas:
        if c["cell_type"] == "code" and not c["source"].startswith("!"):
            f.write(f"_celdas.append({c['source']!r})\n")
    f.write('''
import time
for _i, src in enumerate(_celdas):
    _t = time.time()
    arbol = ast.parse(src)
    ultima = arbol.body[-1] if arbol.body and isinstance(arbol.body[-1], ast.Expr) else None
    if ultima: arbol.body = arbol.body[:-1]
    exec(compile(arbol, f"celda{_i}", "exec"), globals())
    if ultima:
        v = eval(compile(ast.Expression(ultima.value), f"celda{_i}", "eval"), globals())
        if hasattr(v, "data"): v = v.data          # Markdown / Styler
        s = str(v.to_string() if hasattr(v, "to_string") else v)
        print(s[:3000])
    print(f"===== celda {_i} ok ({time.time() - _t:.0f} s)", flush=True)
''')
