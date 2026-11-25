# Genera las tablas (PNG) y las configuraciones de los dos documentos (reporte técnico y
# documento individual) a partir de los resultados. Los números salen de resultados/*.csv.
#   python docs/generar_documentos.py  ->  docs/reporte.json, docs/individual.json, docs/tablas/*.png
import json
import os
import sys

import matplotlib
matplotlib.use("Agg")
import pandas as pd
from matplotlib import pyplot as plt

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
RES = os.path.join(RAIZ, "resultados")
sys.path.insert(0, os.path.join(RAIZ, "python"))
import simulacion as sim  # noqa: E402

TAB = os.path.join(AQUI, "tablas")
os.makedirs(TAB, exist_ok=True)
AZUL = "#2E4A7A"
FECHA = "Diciembre de 2026"
MATERIA = "Modelación de sistemas multiagentes con gráficas computacionales (Gpo 306)"
PROFES = "Raúl V. Ramírez Velarde y Alfredo Alan Flores Saldivar"

corr = pd.read_csv(os.path.join(RES, "corridas.csv"))
mej = pd.read_csv(os.path.join(RES, "mejoras.csv"))
sens = pd.read_csv(os.path.join(RES, "sensibilidad.csv"))
coord = pd.read_csv(os.path.join(RES, "coordinacion.csv"))
guion = pd.read_csv(os.path.join(RES, "guion.csv"))
ev_guion = pd.read_csv(os.path.join(RES, "eventos_guion_split.csv"))
P = sim.PARAMETROS
ESC = list(sim.ESCENARIOS)
POL = list(sim.POLITICAS)
LET = sim.LETRAS[:P["n_cruces"]]


def tabla_png(df, archivo, anchos=None, alto_fila=0.34, fs=9):
    filas, cols = df.shape
    fig, ax = plt.subplots(figsize=(7.2, alto_fila * (filas + 1) + 0.1))
    ax.axis("off")
    t = ax.table(cellText=df.values, colLabels=list(df.columns), loc="center", cellLoc="center", colWidths=anchos)
    t.auto_set_font_size(False)
    t.set_fontsize(fs)
    t.scale(1, 1.45)
    for (r, c), celda in t.get_celld().items():
        celda.set_edgecolor("#c9d1dd")
        if r == 0:
            celda.set_facecolor(AZUL)
            celda.set_text_props(color="white", weight="bold")
        elif r % 2 == 0:
            celda.set_facecolor("#f1f4f8")
    fig.tight_layout(pad=0.1)
    ruta = os.path.join(TAB, archivo)
    fig.savefig(ruta, dpi=200, bbox_inches="tight")
    plt.close(fig)
    w, h = fig.get_size_inches()
    return ruta, h / w


def media(esc, pol, col):
    return corr[(corr.escenario == esc) & (corr.politica == pol)][col].mean()


def std(esc, pol, col):
    return corr[(corr.escenario == esc) & (corr.politica == pol)][col].std()


def mejora(esc, pol, col="mejora_W_%"):
    return float(mej[(mej.escenario == esc) & (mej.politica == pol)][col].iloc[0])


def cw(esc, variante, col="W_prom"):
    return float(coord[(coord.escenario == esc) & (coord.variante == variante)][col].iloc[0])


def img(ruta, pie, ancho=560, proporcion=None):
    if proporcion is None:
        im = plt.imread(ruta)
        proporcion = im.shape[0] / im.shape[1]
    return {"tipo": "imagen", "ruta": ruta, "ancho": ancho, "alto": round(ancho * proporcion), "pie": pie}


# ---------------------------------------------------------------- tablas
t_req = pd.DataFrame([
    ["Mínimo 2 intersecciones;\n\"lo que desfogas en A le llega a B\"", "Corredor de 3 (Int. 02 → 03 → 04). El coche que sale\nde A entra a B; B y C se miden por separado"],
    ["Los datos vienen de los sensores\n(volumen y ocupación)", "Detectores de lazo: V = 60·N (ventana 60 s),\nO = T_ocupado/T_obs·100, más fila y salidas"],
    ["Cerrar el ciclo: decidir y actuar", "El controlador alarga o acorta el verde y manda\nel color; cada decisión queda en una bitácora"],
    ["Tiempos mínimos de seguridad\ninamovibles (verde, flash, ámbar)", "g_min 10 s ≥ 2 coches, intermitente 3 s, amarillo 3 s,\ntodo rojo 3 s. Ninguna política los puede saltar"],
    ["Permanencia mínima entre cambios\n(5 min; 30 s para mostrar)", "permanencia = 300 s (parámetro). Se barrió de 30\na 600 s y el guion de la demo usa 160 s"],
    ["Ciclo siempre fijo (sincronía)", "Split: 80 s siempre; lo que le quita a una fase\nse lo da a la otra. Desfase de 40 s entre cruces"],
    ["Tráfico normal → sin cambios;\nsube volumen → más verde;\nsecundaria → paso y se regresa", "Baja y Balanceada: 0 cambios de plan. Guion:\nA, B y C alargan García Roel y luego regresan"],
    ["Comparar contra tiempos fijos\ne identificar el enfoque", "A fija contra B, C y D con las mismas llegadas.\nPropuesta: C heurística; D aprendizaje"],
], columns=["Lo que pidió SEMEX (10 nov)", "Cómo lo cumplimos"])
r_req = tabla_png(t_req, "requisitos_semex.png", [0.44, 0.56], alto_fila=0.62, fs=8)

t_agentes = pd.DataFrame([
    ["Vehículo", "Reactivo basado\nen modelos (IDM)", "líder (aunque esté en el siguiente\ncruce), su semáforo, cruce ocupado", "acelera / frena / se\ndetiene / pasa al otro cruce"],
    ["Detector", "Sensor", "vehículos en su zona (5 m),\nfila y salidas por la línea", "INFORM {V, O, Q,\nespera, V_sal}"],
    ["Semáforo", "Actuador", "orden del controlador", "muestra el color"],
    ["Controlador\n(uno por cruce)", "Deliberativo (B, C)\no que aprende (D)", "sus 4 detectores y el\naviso de sus vecinos", "decide el fin del verde;\nAVISO {V_sal, Q, D} al vecino"],
], columns=["Agente", "Arquitectura", "Percibe", "Acción"])
r_agentes = tabla_png(t_agentes, "agentes.png", [0.15, 0.22, 0.35, 0.28], alto_fila=0.55)

t_param = pd.DataFrame([
    ["Intersecciones / separación", f"{P['n_cruces']} / 264 m", "Verde fijo (con 3 s intermitente)", f"{P['verde_fijo']} s"],
    ["Paso / medición / calentamiento", f"{P['dt']} / {P['duracion']} / {P['calentamiento']} s", "Amarillo / todo rojo", f"{P['amarillo']} / {P['todo_rojo']} s"],
    ["Entrada / cruce / salida", f"{P['largo_entrada']} / {P['ancho_cruce']} / {P['largo_salida']} m", "g_min / g_max", f"{P['g_min']} / {P['g_max']} s"],
    ["Velocidad deseada", "50 km/h", "Ciclo / desfase", f"{sim.ciclo_fijo(P)} / {P['desfase']} s"],
    ["Separación mín. / T seguridad", f"{P['s0']} m / {P['T_seg']} s", "Detector: posición / largo / ventana", f"{P['pos_detector']} / {P['largo_detector']} m / {P['ventana']} s"],
    ["Pesos w_q, w_o, w_v", f"{P['w_q']}, {P['w_o']}, {P['w_v']}", "Q_ref / V_ref", f"{P['Q_ref']} veh / {P['V_ref']} veh/h"],
    ["D_bajo / D_alto / D_split", f"{P['D_bajo']} / {P['D_alto']} / {P['D_split']}", "Permanencia / paso / tolerancia", f"{P['permanencia']} / {P['paso_split']} / {P['tolerancia_split']} s"],
    ["Q-Learning α / γ", f"{P['alpha_rl']} / {P['gamma_rl']}", "Castigo espera / cambio", f"{P['castigo_espera']} / {P['castigo_cambio']}"],
], columns=["Parámetro", "Valor", "Parámetro ", "Valor "])
r_param = tabla_png(t_param, "parametros.png", [0.3, 0.2, 0.32, 0.18])

E = sim.ESCENARIOS
t_esc = pd.DataFrame([[e, E[e][0]["Norte"], E[e][0]["Sur"], E[e][0]["Oeste"], E[e][1]["Norte"], E[e][1]["Sur"],
                       E[e][2]["Norte"], E[e][2]["Sur"], E[e][2]["Este"]] for e in ESC],
                     columns=["Escenario", "A Norte", "A Sur", "A Oeste\n(G. Roel)", "B Norte", "B Sur", "C Norte", "C Sur", "C Este"])
r_esc = tabla_png(t_esc, "escenarios.png", [0.2, 0.1, 0.09, 0.12, 0.1, 0.09, 0.1, 0.09, 0.1], alto_fila=0.42)

filas = []
for e in ESC:
    for pol in POL:
        filas.append([e if pol == "fija" else "", sim.POLITICAS[pol],
                      f"{media(e, pol, 'W_prom'):.1f} ± {std(e, pol, 'W_prom'):.1f}",
                      " / ".join(f"{media(e, pol, f'W_{L}'):.0f}" for L in LET),
                      f"{media(e, pol, 'Q_prom'):.1f}", f"{media(e, pol, 'Q_max'):.0f}",
                      f"{media(e, pol, 'throughput'):.0f}",
                      "—" if pol == "fija" else f"{mejora(e, pol):+.1f} %"])
t_res = pd.DataFrame(filas, columns=["Escenario", "Política", "Espera (s)", "A / B / C (s)", "Fila prom.", "Fila máx.", "Veh/h", "Mejora espera"])
r_res = tabla_png(t_res, "resultados.png", [0.15, 0.21, 0.15, 0.13, 0.09, 0.09, 0.08, 0.12], alto_fila=0.3, fs=8)

t_coord = coord.copy()
t_coord["W A / B / C"] = [f"{a:.0f} / {b:.0f} / {c:.0f}" for a, b, c in zip(coord.W_A, coord.W_B, coord.W_C)]
t_coord = t_coord[["escenario", "variante", "W_prom", "W A / B / C", "throughput", "cambios_plan"]]
t_coord.columns = ["Escenario", "Variante", "Espera (s)", "A / B / C (s)", "Veh/h", "Cambios/h"]
t_coord["Veh/h"] = t_coord["Veh/h"].round(0).astype(int)
r_coord = tabla_png(t_coord, "coordinacion.png", [0.14, 0.26, 0.14, 0.18, 0.12, 0.13], alto_fila=0.32)

# ---------------------------------------------------------------- números para el texto
W = {(e, p): media(e, p, "W_prom") for e in ESC for p in POL}
M = {(e, p): mejora(e, p) for e in ESC for p in POL if p != "fija"}
MA = {(e, p, L): mejora(e, p, f"mejora_W_{L}_%") for e in ESC for p in POL if p != "fija" for L in LET}
TH = {(e, p): mejora(e, p, "mejora_throughput_%") for e in ESC for p in POL if p != "fija"}
WL = {(e, p, L): media(e, p, f"W_{L}") for e in ESC for p in POL for L in LET}
cambios = {(e, p): media(e, p, "cambios_plan") for e in ESC for p in POL}
s_perm = sens[sens.permanencia.notna()].groupby("permanencia").W_prom.mean()
s_dsplit = sens[sens.D_split.notna()].groupby("D_split").W_prom.mean()
s_desf = sens[sens.desfase.notna()].groupby("desfase").W_prom.mean()
s_gmax = sens[sens.g_max.notna()].groupby("g_max").W_prom.mean()
conflictos = int(corr.conflictos.sum())
encimados = int(corr.encimados.sum())
n_corr = len(corr)
semillas = corr.seed.nunique()
q_hist = json.load(open(os.path.join(RES, "q_tabla.json")))["historia"]
c_con, c_sin, c_fija = cw("Alta", "C. Split con aviso"), cw("Alta", "C. Split sin aviso"), cw("Alta", "A. Tiempos fijos")
g = {r.politica: r for r in guion.itertuples()}
prim = ev_guion[ev_guion.accion.str.startswith("ALARGAR")].groupby("interseccion").t.min()
regreso = ev_guion[ev_guion.accion == "REGRESAR"].t.min()

G = os.path.join(RES, "{}.png").format
D = os.path.join(AQUI, "diagramas", "{}.png").format
C = os.path.join(AQUI, "capturas", "{}.png").format

# ---------------------------------------------------------------- reporte técnico
reporte = {
    "actividad": "REPORTE TÉCNICO - Reto SEMEX: Corredor García Roel con control semafórico adaptativo",
    "materia": MATERIA, "profesor": PROFES, "fecha": FECHA,
    "output": os.path.join(AQUI, "Reporte_tecnico_Reto_SEMEX.docx"),
    "secciones": [
        {"titulo": "1. Problema, pregunta guía y lo que pidió SEMEX", "bloques": [
            {"tipo": "p", "texto": "Con un plan de tiempos fijos, una intersección con demanda desigual le da verde a una calle casi vacía mientras otra junta fila. Y si se arregla una intersección, el problema se recorre: lo que se desfoga en A le llega a B. Para estudiarlo armamos un sistema multiagente de **tres intersecciones en línea sobre Av. García Roel** (Monterrey) con los aforos reales de SEMEX: A = Int. 02 (Junco de la Vega), B = Int. 03 (Ahuehuetes / Los Nogales) y C = Int. 04 (Jesús Cantú Leal / Covarrubias)."},
            {"tipo": "p", "texto": "**Pregunta guía:** ¿cómo cambia el flujo del corredor cuando cada controlador ajusta el verde con el volumen y la ocupación que miden sus detectores, y qué pasa en la siguiente intersección? ¿Bajo qué condiciones conviene y cuáles son sus límites?"},
            img(r_req[0], "Requisitos de Rodolfo Betanzos (SEMEX) en la sesión del 10 de noviembre y cómo se cumplen.", 560, r_req[1]),
        ]},
        {"titulo": "2. Entorno", "bloques": [
            {"tipo": "p", "texto": "Cada intersección tiene 4 accesos de un carril con movimiento recto, como recomienda el reto; los croquis se giraron para que quedaran en cruz. Cada acceso es un carril de 150 m de entrada, línea de alto, 14 m de cruce y 100 m de salida. La salida este de A y la entrada oeste de B forman la cuadra entre las dos (264 m de línea a línea), igual entre B y C. Los accesos de García Roel que vienen de otra intersección no tienen llegadas propias: les llega lo que desfoga la vecina. Eso valida el modelo: en Media A manda ~649 veh/h hacia el este y los aforos de SEMEX miden 640 en B y 648 en C."},
            {"tipo": "p", "texto": "Hay dos fases por intersección: **Fase 1 Norte–Sur** (las secundarias) y **Fase 2 Este–Oeste** (García Roel). Cada cambio pasa por verde intermitente (3 s, como en México), amarillo (3 s) y todo rojo (3 s). El ciclo se cuenta desde el verde de García Roel y el de cada intersección empieza 40 s después que el de la anterior. El desfase se eligió con un barrido de 0 a 70 s con el plan fijo, como en el proyecto de onda verde del curso."},
            img(r_param[0], "Parámetros principales. Todos están documentados en PARAMETROS (simulacion.py) y se pueden cambiar.", 540, r_param[1]),
        ]},
        {"titulo": "3. Agentes y arquitecturas", "bloques": [
            img(r_agentes[0], "Agentes del sistema, su arquitectura, lo que perciben y lo que hacen.", 540, r_agentes[1]),
            {"tipo": "p", "texto": "**Vehículo.** Su estado es s_i(t) = (x, v, a, intersección, acceso, estado), con estado circulando, desacelerando, detenido, esperando o cruzando. Es reactivo basado en modelos: el Intelligent Driver Model (IDM) lo hace acelerar hacia 50 km/h y frenar según la distancia y la velocidad del de enfrente (2 m de separación mínima, 1.2 s de tiempo de seguridad). Al final de la salida percibe al último coche del siguiente cruce, así que si B está lleno, la fila se regresa hacia A. En amarillo se detiene solo si le alcanza para frenar a 4.5 m/s². No entra si hay alguien del otro eje en el cruce, ni si del otro lado no le cabe: es la regla de no bloquear el cruce, que hizo falta al pasar a tres intersecciones porque en la hora pico la fila de C llegaba hasta B y dejaba coches parados dentro del cruce."},
            {"tipo": "p", "texto": "**Detector.** Es un lazo virtual de 5 m a 30 m de la línea. Mide el volumen q = N/Δt (con ventana de 60 s, q = 60·N veh/h) y la ocupación O = T_ocupado/T_obs·100, contando cada vehículo una sola vez. También mide la fila, la espera acumulada y cuántos vehículos salen por la línea de alto (V_sal), que es lo que se le avisa al vecino."},
            {"tipo": "p", "texto": "**Controlador.** Hay uno por intersección. Su estado es s_c(t) = (fase, tiempo_fase, V, O, Q de sus 4 accesos, avisos de los vecinos, plan vigente). Sigue el ciclo percepción → decisión → acción: lee su buzón, decide, manda el color a sus semáforos y le avisa a cada vecino lo que le va a mandar. La secuencia de fases está fija y la política solo decide **cuándo** termina un verde, así que nunca hay verde para dos ejes ni se salta un intervalo de seguridad."},
            img(D("clases"), "Diagrama de clases: modelo en AgentPy (arriba) y visualización en Unity (abajo).", 600),
        ]},
        {"titulo": "4. Interacciones", "bloques": [
            {"tipo": "bullets", "items": [
                "**Comunicación explícita:** Detector → Controlador manda INFORM {V, O, Q, espera, brecha, V_sal} cada paso. Controlador → Semáforo es la orden de color. **Controlador → Controlador vecino** manda AVISO {V_sal, Q, D_aviso}: lo que está desfogando hacia él y lo que tiene formado.",
                "**Percepción del entorno:** el vehículo percibe el color de su semáforo, al vehículo de enfrente (aunque ya esté en la siguiente intersección) y si el cruce está ocupado.",
                "**Interacción indirecta:** el vehículo cambia su posición, eso cambia lo que miden los detectores y la decisión del controlador. Lo que A deja pasar se convierte en la demanda de B: el problema de una intersección se recorre a la siguiente.",
            ]},
            img(D("protocolo_paso"), "Protocolo de interacción de un paso de simulación.", 520),
        ]},
        {"titulo": "5. Políticas de control", "bloques": [
            {"tipo": "p", "texto": "Las políticas adaptativas usan el indicador de demanda de cada acceso D_i = w_q·Q_i/Q_ref + w_o·O_i/100 + w_v·V_i/V_ref, con Q_ref = 10 veh y V_ref = 900 veh/h. Usamos volumen y ocupación juntos porque una ocupación alta no siempre es mucho volumen (puede ser una fila parada). La demanda de una fase es la de su acceso más cargado. En todas se cumple g_min (10 s) ≤ g ≤ g_max (60 s)."},
            {"tipo": "sub", "texto": "A. Tiempos fijos (referencia)"},
            {"tipo": "p", "texto": "Ciclo de 80 s = 2 × (34 de verde + 3 de amarillo + 3 de todo rojo), con desfase de 40 s entre intersecciones. No mira a los detectores."},
            {"tipo": "sub", "texto": "C. Split coordinado (nuestra propuesta: heurística)"},
            {"tipo": "p", "texto": f"Mantiene el ciclo de 80 s y el desfase, así las intersecciones siguen sincronizadas. Cada {P['permanencia']} s (la permanencia mínima de SEMEX), y solo al iniciar el verde de García Roel, calcula la demanda promedio de cada fase. En el acceso que viene de otra intersección usa max(D propio, D_aviso), con D_aviso = w_v·V_sal/V_ref + w_q·Q/Q_ref del vecino: así **B se prepara con lo que A le va a mandar** en lugar de esperar a que se le forme la fila. Reglas, en orden:"},
            {"tipo": "bullets", "items": [
                f"Las dos fases con D < {P['D_bajo']} → plan base. Con tráfico normal no cambia nada.",
                f"Ninguna con D ≥ {P['D_alto']} y el plan no es el base → le regresa hasta {P['paso_split']} s a la otra fase (histéresis).",
                f"Ninguna rebasa D_split = {P['D_split']} → MANTENER.",
                f"Si no, mueve hasta {P['paso_split']} s hacia el reparto proporcional a la demanda; lo que le quita a una fase se lo da a la otra. Si ya está a menos de {P['tolerancia_split']} s, MANTENER.",
            ]},
            {"tipo": "sub", "texto": "B. Adaptativa actuada (reglas, referencia)"},
            {"tipo": "p", "texto": "Revisa cada paso del verde: g < g_min → MANTENER; g ≥ g_max → TERMINAR; las dos fases con D < 1.0 → plan base; la otra espera y la mía ya desfogó (3 s sin vehículos en el detector) → TERMINAR; D ≥ 1.5 → EXTENDER. Responde rápido, pero cambia el ciclo y no respeta la permanencia, así que **no cumple los requisitos de SEMEX**: la usamos como cota de lo que se podría ganar."},
            {"tipo": "sub", "texto": "D. Q-Learning (aprendizaje)"},
            {"tipo": "bullets", "items": [
                "**Estado:** s = (eje en verde, nivel de fila propia 0–3, nivel de fila del otro eje 0–3, tiempo de verde 0–2): 96 estados.",
                "**Acciones:** MANTENER o TERMINAR, cada 2 s. Un escudo de seguridad impone g_min y g_max.",
                f"**Recompensa:** r = −{P['castigo_espera']} por cada segundo-vehículo de espera en su intersección − {P['castigo_cambio']} por cada cambio de fase.",
                "**Actualización:** Q(s,a) ← Q(s,a) + α[r + γ^τ·max Q(s′,·) − Q(s,a)], con τ = tiempo real entre decisiones (semi-MDP).",
                f"**Entrenamiento:** {len(q_hist)} episodios de 30 min del corredor con demanda al azar; los 3 controladores comparten la tabla y la actualizan con su experiencia. Sin el descuento γ^τ aprendía a no cambiar nunca.",
            ]},
        ]},
        {"titulo": "6. Escenarios y diseño experimental", "bloques": [
            img(r_esc[0], "Demanda que entra al corredor (veh/h), de los aforos de 15 min de SEMEX. García Roel entre cruces la pone la vecina.", 560, r_esc[1]),
            {"tipo": "bullets", "items": [
                "**Baja:** el intervalo de 15 min más bajo de cada intersección × 4, con las proporciones de la hora promedio.",
                "**Media:** la hora promedio de mañana, mediodía y tarde.",
                "**Alta:** la hora pico de la tarde (17:30–18:30). Desbalanceada: García Roel trae 968 veh/h en A.",
                "**Alta balanceada:** 513 veh/h en cada acceso. Es el control: no hay a quién quitarle verde.",
                f"**Guion SEMEX** (30 min, permanencia {sim.PARAMETROS_GUION['permanencia']} s): tráfico bajo → García Roel sube a 1,050 veh/h → vuelve a bajar. Es la demo que pidió Rodolfo.",
            ]},
            {"tipo": "p", "texto": f"Cada escenario y política se corrió con {semillas} semillas: {n_corr} corridas de 1 h más 5 min de calentamiento. Las llegadas de Poisson dependen solo de la semilla, así que las cuatro políticas reciben los mismos vehículos. La espera de un vehículo es la suma de lo que esperó en las intersecciones por las que pasó."},
        ]},
        {"titulo": "7. Integración Python – Unity", "bloques": [
            {"tipo": "p", "texto": "Usamos la estrategia **fuera de línea** del módulo 6.1. experimentos.py exporta cada corrida (30 min, semilla 0) a un JSON con un cuadro por segundo: id, intersección, acceso, posición y estado de cada vehículo, y por intersección el color de cada semáforo, V, O, Q y D de cada detector, plan vigente, aviso del vecino, decisión, motivo y segundos que faltan para cumplir la permanencia. Unity lee el JSON e interpola cada id entre cuadros; si el coche pasó de A a B, suma la separación para que no brinque."},
            {"tipo": "p", "texto": "La pantalla se divide en dos bandas: arriba el corredor con tiempos fijos y abajo la política adaptativa, con las mismas llegadas. Cada banda tiene una tabla con una fila por intersección, los detectores de la intersección en foco y la fila de los últimos 5 min apilada por intersección. Los coches se hacen por código con primitivas y aplicamos View Frustum Culling (módulo 6.2)."},
            img(C("unity_corredor_alta"), "Escenario Alta en Unity: el corredor con tiempos fijos (arriba) contra el split coordinado (abajo).", 600, 0.5625),
        ]},
        {"titulo": "8. Resultados", "bloques": [
            img(r_res[0], f"Promedio de {semillas} semillas (± desviación estándar). A / B / C = espera en cada intersección. Mejora = (W_fija − W)/W_fija.", 600, r_res[1]),
            {"tipo": "bullets", "items": [
                f"**Baja y Alta balanceada:** el split coordinado no cambia el plan ni una vez y queda igual que la fija, como pidió SEMEX. La actuada y Q-Learning sí cambian y en la balanceada pierden ({M[('Alta balanceada','actuada')]:+.0f} % y {M[('Alta balanceada','qlearning')]:+.0f} %).",
                f"**Media:** el plan fijo con desfase ya funciona bien ({W[('Media','fija')]:.1f} s). El split cambia el plan {cambios[('Media','split')]:.1f} veces por hora y queda en {M[('Media','split')]:+.1f} %; la actuada llega a {M[('Media','actuada')]:+.0f} %.",
                f"**Alta (pico):** la fija no alcanza a dar servicio a García Roel en A ({WL[('Alta','fija','A')]:.0f} s de espera ahí). El split coordinado baja la espera del corredor {M[('Alta','split')]:.0f} % y la de A {MA[('Alta','split','A')]:.0f} %, con {cambios[('Alta','split')]:.0f} cambios de plan por hora. La actuada ({M[('Alta','actuada')]:.0f} %) y Q-Learning ({M[('Alta','qlearning')]:.0f} %) ganan más porque no tienen que respetar el ciclo ni la permanencia.",
                f"**Lo que se desfoga en A le llega a B y C:** en Alta, todas las adaptativas suben la espera de B (fija {WL[('Alta','fija','B')]:.0f} s → split {WL[('Alta','split','B')]:.0f} s) y de C ({WL[('Alta','fija','C')]:.0f} → {WL[('Alta','split','C')]:.0f} s). Con la fija, A funciona como un tapón que protege a B y C. Aun así el corredor completo gana porque A era el cuello de botella.",
                f"**Seguridad:** {conflictos} conflictos y {encimados} vehículos encimados en las {n_corr} corridas; todos los verdes cumplieron g_min ≤ g ≤ g_max (12 pruebas automáticas).",
            ]},
            img(G("espera_por_interseccion"), "Espera en cada intersección: al liberar A, B y C reciben más vehículos.", 600),
            {"tipo": "sub", "texto": "¿Sirve la coordinación?"},
            img(r_coord[0], f"Split con y sin el aviso entre intersecciones ({semillas} semillas).", 520, r_coord[1]),
            {"tipo": "p", "texto": f"En Alta, el aviso baja la espera del corredor de {c_sin:.0f} s a {c_con:.0f} s ({(c_sin - c_con) / c_sin * 100:.0f} %): B y C empiezan a dar más verde a García Roel en cuanto A empieza a soltar, en lugar de esperar una ventana de 5 min a que se les forme la fila. El desfase también importa: con el plan fijo en Media, la espera va de {s_desf.max():.0f} s con el peor desfase a {s_desf.min():.0f} s con el mejor."},
            {"tipo": "sub", "texto": "Guion SEMEX: normal → sube el volumen → baja"},
            img(G("guion_semex"), "Guion de la demo: llegadas a García Roel, verde de García Roel en A, B y C, y fila total.", 560),
            {"tipo": "p", "texto": f"Con tráfico normal (0–10 min) ningún controlador cambia el plan. Al subir el volumen, A alarga García Roel en el minuto {prim.get('A', float('nan')) / 60:.0f}, B en el {prim.get('B', float('nan')) / 60:.0f} y C en el {prim.get('C', float('nan')) / 60:.0f}: la decisión se recorre por el corredor junto con los coches. Las secundarias siguen recibiendo al menos su verde mínimo, y cuando baja el volumen se les regresa el tiempo (primer REGRESAR en el minuto {regreso / 60:.0f}). La espera del guion baja de {g['fija'].W_prom:.0f} s con la fija a {g['split'].W_prom:.0f} s con el split."},
        ]},
        {"titulo": "9. Análisis crítico: cuándo conviene y límites", "bloques": [
            img(G("curva_demanda"), "Espera contra demanda, con las proporciones de la hora pico.", 520),
            {"tipo": "p", "texto": "Con poca demanda las cuatro políticas son casi iguales y adaptar no aporta. Conviene cuando la demanda es alta y desigual: el plan fijo se satura primero en el acceso más cargado y mover verde hacia él evita que la fila crezca sin límite. En un corredor, además, liberar una intersección le pasa el problema a la siguiente, así que conviene coordinar: mismo ciclo, desfase y aviso entre controladores."},
            img(G("sensibilidad"), "Sensibilidad de los parámetros principales.", 600),
            {"tipo": "bullets", "items": [
                f"**Permanencia (split, Alta):** con 30 s la espera es {s_perm.get(30.0, float('nan')):.0f} s y con 600 s es {s_perm.get(600.0, float('nan')):.0f} s. Reaccionar lento cuesta, pero cambiar seguido no es aceptable en la calle (SEMEX). Es un compromiso explícito.",
                f"**Umbral D_split (Alta):** con 1.5 la espera es {s_dsplit.get(1.5, float('nan')):.0f} s y con 3.0 es {s_dsplit.get(3.0, float('nan')):.0f} s. Un umbral bajo gana más en Alta, pero empieza a mover el plan en Media y en la balanceada sin ganar nada; elegimos 2.5 para no cambiar con tráfico normal.",
                "**Q-Learning:** aprende una política útil en congestión, pero pierde en la balanceada y en Media sube la espera en C: su estado no ve al vecino ni tiene una regla de \"si no pasa nada, no cambies\".",
                "**Límites del modelo:** un carril por acceso, sin vueltas ni peatones, detectores sin ruido, cuadras de la misma longitud y dos fases en la Int. 04 (en la realidad tiene 5 accesos). Con los 2–3 carriles reales de García Roel las mejoras serían menores.",
            ]},
        ]},
        {"titulo": "10. Conclusiones y mejoras", "bloques": [
            {"tipo": "p", "texto": f"Nuestra propuesta es el **split coordinado**, una heurística que cumple todas las restricciones de SEMEX: datos solo de sensores, tiempos de seguridad, permanencia de 5 min y ciclo fijo sincronizado. Con tráfico normal no cambia nada; en la hora pico baja la espera del corredor {M[('Alta','split')]:.0f} %, y el aviso entre intersecciones aporta {(c_sin - c_con) / c_sin * 100:.0f} % de esa mejora. La actuada y Q-Learning muestran cuánto más se podría ganar si se relajara la permanencia, a costa de cambios constantes que SEMEX no aceptaría."},
            {"tipo": "bullets", "items": [
                "Agregar la Int. 01 (glorieta) o más cruces, y calcular el desfase con la distancia real de cada cuadra.",
                "Que el aviso también funcione hacia atrás: si B está lleno, que A no le mande más (control por contrapresión).",
                "Agregar vueltas, más carriles y peatones, y calibrar el IDM con la capacidad observada.",
                "Dar al Q-Learning el aviso del vecino como parte del estado.",
            ]},
        ]},
    ],
    "referencias": [
        "Treiber, M., Hennecke, A., & Helbing, D. (2000). Congested traffic states in empirical observations and microscopic simulations. Physical Review E, 62(2), 1805–1824.",
        "Wooldridge, M. (2009). An Introduction to MultiAgent Systems (2a ed.). Wiley.",
        "Sutton, R. S., & Barto, A. G. (2018). Reinforcement Learning: An Introduction (2a ed.). MIT Press.",
        "Koonce, P., et al. (2008). Traffic Signal Timing Manual (FHWA-HOP-08-024). Federal Highway Administration.",
        "Foramitti, J. (2021). AgentPy: A package for agent-based modeling in Python. Journal of Open Source Software, 6(62), 3065.",
        "SEMEX (2026). Aforos vehiculares y croquis de las intersecciones de Av. García Roel. Material del curso TC2008B.306.",
        "Betanzos, R. (2026, 10 de noviembre). Sesión con el socio formador SEMEX sobre el reto de control adaptativo. TC2008B.306, Tec de Monterrey.",
    ],
}

# ---------------------------------------------------------------- documento individual
individual = {
    "actividad": "EVIDENCIA 2 - Análisis de la solución y reflexión individual",
    "materia": MATERIA, "profesor": PROFES, "fecha": FECHA,
    "output": os.path.join(AQUI, "Evidencia2_Individual_Marcelo_Guille.docx"),
    "secciones": [
        {"titulo": "1. ¿Por qué seleccionamos este modelo multiagente?", "bloques": [
            {"tipo": "p", "texto": "Porque el problema ya viene repartido en partes que perciben y actúan por su cuenta. Los vehículos solo ven al de enfrente y su semáforo, los detectores solo ven su tramo y cada controlador solo conoce lo que le mandan sus detectores y su vecino. Separarlos en agentes nos dejó cambiar la política del controlador (fija, actuada, split o Q-Learning) sin tocar el vehículo ni el detector, y pasar de una intersección a tres solo repitiendo agentes y conectando los carriles."},
            {"tipo": "p", "texto": "Elegimos cada arquitectura según lo que hace el agente. El vehículo es reactivo basado en modelos, porque reacciona a lo que percibe y guarda su velocidad. El controlador es deliberativo en las políticas de reglas, porque evalúa la demanda contra umbrales y la permanencia. En Q-Learning es un agente que aprende de recompensas y castigos, como vimos en el módulo 5.2."},
        ]},
        {"titulo": "2. ¿Qué variables tomamos para decidir?", "bloques": [
            {"tipo": "p", "texto": "Las que pidió SEMEX y miden los sensores, nunca datos puestos a mano:"},
            {"tipo": "bullets", "items": [
                "**Volumen V y ocupación O** de cada detector. Van juntas porque una ocupación alta no siempre es mucho volumen.",
                "**Fila Q** del acceso y **salidas V_sal** por la línea de alto.",
                "**El aviso del vecino:** cuánto está desfogando hacia esta intersección y cuántos tiene formados.",
                "**El tiempo de verde y el tiempo desde el último cambio de plan** (permanencia).",
            ]},
            {"tipo": "p", "texto": "Las juntamos en D_i = w_q·Q/Q_ref + w_o·O/100 + w_v·V/V_ref. Las restricciones también son variables de decisión: g_min, g_max, intermitente, amarillo, todo rojo, ciclo fijo, desfase y permanencia."},
        ]},
        {"titulo": "3. ¿Cómo interactúan esas variables con el resultado?", "bloques": [
            {"tipo": "p", "texto": f"Si un acceso recibe menos verde del que necesita, su fila crece, sube su D y el controlador le da más verde. Con la fija ese lazo no existe, y en la hora pico la fila de García Roel en A crece sin límite ({WL[('Alta','fija','A')]:.0f} s de espera ahí). Pero al liberar A, sus coches llegan a B y C: con el split la espera de B pasa de {WL[('Alta','fija','B')]:.0f} a {WL[('Alta','split','B')]:.0f} s. Es justo lo que dijo Rodolfo: no solo te deshaces de un problema, se lo pasas a la siguiente."},
            {"tipo": "p", "texto": f"Por eso conectamos a los controladores. Con el aviso, B empieza a dar más verde cuando A empieza a soltar, y la espera del corredor en Alta baja de {c_sin:.0f} s (sin aviso) a {c_con:.0f} s. La permanencia también interactúa con el resultado: reaccionar cada 5 min es más lento, pero evita que el plan cambie a cada rato."},
        ]},
        {"titulo": "4. ¿Por qué ese diseño gráfico?", "bloques": [
            {"tipo": "p", "texto": "La pantalla dividida responde directo a la pregunta del reto: arriba el corredor con tiempos fijos y abajo el adaptativo, con las mismas llegadas, y la diferencia de espera en vivo. Usamos bandas horizontales porque el corredor es largo. Cada intersección tiene una fila en la tabla con su fase, su plan, el aviso que recibe, la decisión, el motivo y cuánto falta para que pueda volver a cambiar. Así se ven las interacciones del modelo y no solo coches moviéndose. Los coches y las calles se hacen por código con primitivas, como en las actividades de OBJ y C#."},
            img(C("unity_calle_alta"), "Vista a nivel de calle en B (hora pico): con el split, la fila que A desfoga llega a B (abajo); con la fija, B está vacía (arriba).", 560, 0.5625),
        ]},
        {"titulo": "5. Ventajas de la solución", "bloques": [
            {"tipo": "bullets", "items": [
                "Cumple todo lo que pidió SEMEX: datos de sensores, tiempos de seguridad, permanencia, ciclo fijo y al menos dos intersecciones (tenemos tres).",
                "Usa los aforos reales y el modelo se valida solo: lo que A manda a B coincide con el aforo de B.",
                "La seguridad no depende de la política, y 12 pruebas automáticas lo revisan.",
                "Con tráfico normal no cambia nada; cada decisión queda en una bitácora con su motivo.",
                "Se puede cambiar el número de intersecciones con un parámetro.",
            ]},
        ]},
        {"titulo": "6. Desventajas", "bloques": [
            {"tipo": "bullets", "items": [
                "Un carril por acceso, sin vueltas ni peatones, y cuadras de la misma longitud.",
                "Los umbrales los elegimos con barridos sobre los mismos escenarios, no con datos de otro día.",
                "El split gana menos que la actuada porque respeta la permanencia y el ciclo fijo.",
                "Q-Learning no ve al vecino y pierde con demanda balanceada.",
                "La visualización es fuera de línea: no se puede cambiar la demanda mientras corre.",
            ]},
        ]},
        {"titulo": "7. ¿Qué modificaríamos?", "bloques": [
            {"tipo": "bullets", "items": [
                "Contrapresión: si B está lleno, que A no le mande más verde a García Roel.",
                "Modelar los carriles y vueltas reales del croquis y calibrar con la capacidad observada.",
                "Elegir los umbrales con datos de otro periodo para no sobreajustarlos.",
                "Dar al Q-Learning el aviso del vecino en su estado.",
                "Conectar Unity con Python por HTTP para mover la demanda en vivo.",
            ]},
        ]},
        {"titulo": "8. Reflexión sobre mi aprendizaje", "bloques": [
            {"tipo": "p", "texto": "[Marcelo: revisa y ajusta este párrafo con tus palabras y con lo que escribiste en las expectativas de la Revisión 1.]"},
            {"tipo": "p", "texto": "Al inicio del bloque esperaba aprender a programar agentes y a mover cosas en Unity, y pensaba que lo difícil iba a ser la parte gráfica. Lo más difícil fue que la comparación fuera justa y que el resultado respondiera lo que pide el socio formador. Primero hicimos una sola intersección y el adaptativo se veía muy bien. Al escuchar a SEMEX pasamos a tres, y vimos que liberar la primera le cargaba el problema a la siguiente. Ahí entendí que un sistema multiagente no se evalúa por un agente, sino por el todo."},
            {"tipo": "p", "texto": "También aprendí que adaptar no es cambiar todo el tiempo. Una heurística que cumple la permanencia y el ciclo fijo gana menos en la simulación que una que cambia cada segundo, pero es la única que se podría poner en la calle. Con Q-Learning entendí qué hacen las recompensas y los castigos: un premio mal puesto volvía al agente miope y olvidar el descuento por tiempo hacía que nunca cambiara de fase. Para lo que sigue me quedo con separar bien a los agentes, medir antes de afirmar y documentar cada parámetro."},
        ]},
    ],
}

for nombre, cfg in [("reporte", reporte), ("individual", individual)]:
    with open(os.path.join(AQUI, f"{nombre}.json"), "w") as f:
        json.dump(cfg, f, ensure_ascii=False, indent=1)
print("Listo:", [r_req[0], r_agentes[0], r_param[0], r_esc[0], r_res[0], r_coord[0]])
