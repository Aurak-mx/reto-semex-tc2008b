# Reto SEMEX - TC2008B  (modelo de 4 FASES: un verde por acceso, con vueltas y carriles)
# El modelo que usa el equipo es el de 2 fases (simulacion.py). Este se conserva aparte para
# compararlo y para verlo en Unity (agent.py lo corre cuando Unity pide fases = 4).
# Su tabla Q es resultados/q_tabla_4fases.json.
# Simulación multiagente del corredor García Roel con 3 intersecciones en línea:
#   A = Int. 02 (García Roel x Junco de la Vega)
#   B = Int. 03 (García Roel x Ahuehuetes / Los Nogales)
#   C = Int. 04 (García Roel x Jesús Cantú Leal / Ricardo Covarrubias)
# con control semafórico de tiempos fijos (caso base) y varias políticas adaptativas;
# la propuesta es la mixta: tiempos fijos, y actuada solo mientras hay pico.
#
# Agentes (uno de cada uno por intersección, salvo los vehículos):
#   Vehiculo     -> reactivo basado en modelos (sigue al de enfrente y respeta el semáforo)
#   Detector     -> sensor de lazo: volumen, ocupación, fila, espera y salidas de su acceso
#   Semaforo     -> muestra el color de un acceso (lo que perciben los vehículos)
#   Controlador  -> recibe los mensajes de sus detectores y el aviso del controlador
#                   vecino, decide y manda a sus semáforos
#
# Lo que una intersección desfoga por García Roel le llega a la siguiente: el
# vehículo que sale de A hacia el este entra al acceso Oeste de B, el que sale
# de B entra a C, y al revés en sentido oeste.
#
# 1 paso = dt segundos (0.5 s por defecto).

import agentpy as ap
import numpy as np


# ----------------------------------------------------------------------------
# 1. Entorno
# ----------------------------------------------------------------------------
# Cada acceso es un carril recto. La posición x de un vehículo es la de su
# defensa delantera, medida desde donde aparece. La línea de alto está en
# x = largo_entrada, el cruce ocupa los siguientes ancho_cruce metros y
# después viene la salida.
#
# Las intersecciones van en línea de oeste a este sobre García Roel (eje EO).
# La salida este de una (100 m) más la entrada oeste de la siguiente (150 m) forman
# la cuadra entre las dos: de línea de alto a línea de alto hay 14 + 100 + 150 = 264 m
# (simplificación: las cuadras reales no miden lo mismo).
#
# Nombres (croquis SEMEX), girados para que cada intersección quede en cruz:
#   Int. 02  Oeste = García Roel desde el SO   Norte = García Roel desde el NO
#            Este  = acceso Este               Sur   = Junco de la Vega
#   Int. 03  Oeste = García Roel desde el O    Este  = García Roel desde el E
#            Norte = Ahuehuetes                Sur   = Los Nogales
#   Int. 04  Oeste = García Roel desde el O    Este  = Ricardo Covarrubias
#            Norte = Jesús Cantú Leal          Sur   = Luis Elizondo / Kiel

ACCESOS = ["Norte", "Sur", "Este", "Oeste"]
EJE = {"Norte": "NS", "Sur": "NS", "Este": "EO", "Oeste": "EO"}
LETRAS = "ABCDEFGH"
CRUCES = ["Int. 02 García Roel × Junco de la Vega",
          "Int. 03 García Roel × Ahuehuetes / Los Nogales",
          "Int. 04 García Roel × Jesús Cantú Leal / Covarrubias"]
CALLES = [
    {"Norte": "García Roel (NO)", "Sur": "Junco de la Vega",
     "Este": "Acceso Este", "Oeste": "García Roel (SO)"},
    {"Norte": "Ahuehuetes", "Sur": "Los Nogales",
     "Este": "García Roel (E)", "Oeste": "García Roel (O)"},
    {"Norte": "Jesús Cantú Leal", "Sur": "Luis Elizondo",
     "Este": "Ricardo Covarrubias", "Oeste": "García Roel (O)"},
]
CALLE = CALLES[0]

# Fases: (grupo con permiso, intervalo). Antes del amarillo va el verde
# intermitente (como se usa en México).
#   por_acceso (como en el corredor real): un solo acceso tiene verde a la vez y
#              puede ir a cualquier lado; el ciclo da vuelta Oeste -> Este -> Norte -> Sur.
#   por_eje    (modelo anterior): Norte y Sur juntos, luego Este y Oeste juntos.
# El ciclo se cuenta desde el primer verde de García Roel (para la onda verde).
GRUPOS_FASE = {
    "por_acceso": [("Oeste",), ("Este",), ("Norte",), ("Sur",)],
    "por_eje": [("Norte", "Sur"), ("Este", "Oeste")],
}
INTERVALOS = ["verde", "intermitente", "amarillo", "todo_rojo"]


def nombre_fase(grupo):
    return {frozenset(("Norte", "Sur")): "NS", frozenset(("Este", "Oeste")): "EO"}.get(frozenset(grupo), grupo[0])


def armar_fases(modo):
    # -> (nombres de las fases, [(fase, intervalo), ...], índice del primer verde de García Roel, {acceso: fase})
    grupos = GRUPOS_FASE[modo]
    nombres = [nombre_fase(g) for g in grupos]
    fases = [(n, i) for n in nombres for i in INTERVALOS]
    inicio = next(k for k, g in enumerate(grupos) if "Oeste" in g) * len(INTERVALOS)
    fase_de = {a: nombre_fase(g) for g in grupos for a in g}
    return nombres, fases, inicio, fase_de


def es_garcia_roel(fase):
    return fase in ["EO", "Este", "Oeste"]


FASES = armar_fases("por_acceso")[1]
FASES_EJE = armar_fases("por_eje")[1]

ESTADOS = ["circulando", "desacelerando", "detenido", "esperando", "cruzando"]
COLORES = ["rojo", "verde", "intermitente", "amarillo"]

PARAMETROS = {
    # simulación
    "dt": 0.5,               # s por paso
    "duracion": 3600,        # s que se miden
    "calentamiento": 300,    # s antes de medir (para que se formen filas)
    "seed": 0,
    "politica": "fija",      # fija | actuada | actuada_perm | split | qlearning | mixta
    "n_cruces": 3,           # intersecciones en línea sobre García Roel
    "demanda": None,         # lista con un dict de veh/h por intersección (ver ESCENARIOS)

    # geometría (m)
    "largo_entrada": 150,
    "ancho_cruce": 14,
    "largo_salida": 100,

    # vehículo (modelo de seguimiento IDM)
    "v_max": 13.9,           # 50 km/h
    "a_max": 1.5,            # aceleración máxima (m/s2)
    "b_conf": 2.0,           # frenado cómodo (m/s2)
    "b_max": 4.5,            # frenado máximo para decidir si para en amarillo
    "s0": 2.0,               # separación mínima detenido (m)
    "T_seg": 1.2,            # tiempo de seguridad con el de enfrente (s)
    "largo_veh": 4.5,        # m
    "giros": "aforos",       # aforos (vueltas con las proporciones de SEMEX) | recto (todos siguen derecho)
    "carriles": "calle",     # calle (los de cada calle, ver CARRILES) | uno (un carril por acceso, modelo anterior)
    "v_giro": 6.0,           # m/s (~20 km/h) con la que se da la vuelta
    "v_espera": 1.0,         # abajo de esta velocidad cuenta como esperando (m/s)

    # semáforo (s)
    "fases": "por_acceso",   # por_acceso (un acceso a la vez, como en la calle) | por_eje (modelo anterior)
    "plan_fijo": "webster",  # webster (con los aforos de la hora pico) | igual (verde_fijo en todas las fases)
    "verde_fijo": 34,        # incluye el verde intermitente (solo con plan_fijo = igual)
    "saturacion": 1200,      # veh/h por carril con verde (para Webster; medido en el modelo con vueltas: 1000-1300)
    "intermitente": 3,
    "amarillo": 3,
    "todo_rojo": 3,
    "g_min": 10,             # tiempo mínimo de seguridad (incluye el intermitente)
    "g_max": 60,

    # coordinación entre intersecciones
    "desfase": 40,           # s entre el verde EO de A y el de B (se eligió con un barrido, ver experimentos)
    "coordinar": True,       # B usa el aviso de A (y A el de B) al repartir el verde

    # detectores
    "pos_detector": 30,      # m antes de la línea de alto
    "largo_detector": 5,     # m
    "ventana": 60,           # s de la ventana de volumen y ocupación
    "Q_ref": 10,             # fila de referencia para normalizar (veh)
    "V_ref": 900,            # volumen de referencia para normalizar (veh/h)

    # política adaptativa (pesos de D_i e umbrales)
    "w_q": 1.0,
    "w_o": 1.0,
    "w_v": 1.0,
    "D_bajo": 1.0,           # abajo: demanda baja
    "D_alto": 1.5,           # arriba: demanda alta
    "brecha": 3.0,           # s sin vehículos en el detector = la fila ya se desfogó

    # política split (ciclo fijo, reparte el verde cada cierto tiempo)
    "permanencia": 300,      # s mínimos entre cambios de plan (lo que pidió SEMEX)
    "umbral_split": 0.15,    # diferencia relativa de demanda abajo de la cual se mantiene el plan
    "paso_split": 10,        # s: lo más que cambia un verde en una decisión
    "regla_split": "objetivo",   # objetivo (por umbral) | incremental (versión de la revisión 2)
    "D_split": 2.5,          # la fase más cargada debe rebasar este umbral para cambiar el plan
    "tolerancia_split": 6,   # s: si el reparto ya está a menos de esto del objetivo, no se toca

    # política B' (actuada con permanencia)
    "ciclos_perm": 2,        # ciclos completos que se mantiene una decisión antes de volver a evaluar

    # política mixta (la propuesta): tiempos fijos, y actuada (B) solo mientras hay pico
    # (D por carril: con 4 fases y carriles reales los valores del pico son ~2-2.5;
    #  con el modelo de 2 fases y un carril se usaba D_pico 3.0 y D_fin_pico 1.0)
    "D_pico": 2.0,           # una calle llega a esta D (promedio del último minuto): hay pico
    "ratio_pico": 0.5,       # ...y la otra calle tiene a lo más esta fracción de esa D
    "D_fin_pico": 0.7,       # todas las calles abajo de esto: se acabó el pico
    "min_pico": 120,         # s mínimos en modo pico antes de regresar a la fija
    "ventana_pico": 60,      # s del promedio de D que se usa para decidir

    # política D (Q-Learning)
    "periodo_rl": 2,         # s entre decisiones del agente
    "alpha_rl": 0.1,         # tasa de aprendizaje
    "gamma_rl": 0.9,         # descuento (horizonte de ~10 decisiones = 20 s)
    "epsilon": 0.0,          # exploración (solo al entrenar)
    "premio_cruce": 0.0,     # recompensa por cada vehículo que cruza la línea de alto
    "castigo_espera": 0.02,  # castigo por cada segundo-vehículo de espera
    "castigo_cambio": 0.2,   # castigo por terminar un verde (se pierden 9 s de cambio)
    "entrenar": False,
    "q_tabla": None,         # arreglo numpy (fase de García Roel, fila mía, fila otra, verde, acción)
}


# Plan de tiempos fijos. No tenemos los tiempos reales de los semáforos, así que
# se calcula como lo haría un ingeniero de tránsito con los aforos: método de
# Webster con la demanda de la hora pico (escenario Alta).
#   y_i = flujo / (carriles * saturación) del acceso más cargado de la fase i
#   Y = suma de y_i, L = tiempo perdido = fases * (amarillo + todo rojo)
#   ciclo C = (1.5 L + 5) / (1 - Y), verde de la fase i = (C - L) * y_i / Y
# Las tres intersecciones usan el mismo ciclo (el más largo) para que la onda
# verde se mantenga; cada una reparte su verde con sus propios y_i.
def plan_webster(p, demanda=None):
    modo = p.get("fases", "por_acceso")
    grupos = GRUPOS_FASE[modo]
    demanda = demanda or ESCENARIOS["Alta"]
    n = len(demanda) if p.get("n_cruces") is None else min(p["n_cruces"], len(demanda))
    perdido = len(grupos) * (p["amarillo"] + p["todo_rojo"])
    ys = []
    for c in range(n):
        tabla = CARRILES[min(c, len(CARRILES) - 1)]
        y = {}
        for g in grupos:
            flujos = []
            for a in g:
                carriles = 1 if p.get("carriles", "calle") == "uno" else tabla[a][0]
                flujos.append(demanda[c].get(a, 0) / (carriles * p["saturacion"]))
            y[nombre_fase(g)] = max(flujos)
        ys.append(y)
    ciclo = 0.0
    for y in ys:
        Y = min(sum(y.values()), 0.9)
        ciclo = max(ciclo, (1.5 * perdido + 5) / (1 - Y))
    ciclo = int(round(min(max(ciclo, 60), 150)))
    planes = []
    for y in ys:
        Y = sum(y.values())
        verdes = {f: (ciclo - perdido) * v / Y for f, v in y.items()}
        planes.append(redondear(acotar(verdes, ciclo - perdido, p), ciclo - perdido))
    return planes


def plan_fijo(p):
    # verde de cada fase (incluye el intermitente), una tabla por intersección
    if p.get("plan_fijo", "webster") == "igual":
        nombres = [nombre_fase(g) for g in GRUPOS_FASE[p.get("fases", "por_acceso")]]
        n = p.get("n_cruces") or 3
        return [{f: p["verde_fijo"] for f in nombres} for _ in range(n)]
    return plan_webster(p)


def ciclo_fijo(p):
    plan = plan_fijo(p)[0]
    return sum(plan.values()) + len(plan) * (p["amarillo"] + p["todo_rojo"])


def viene_de(k, acceso, n):
    # de qué carril llegan los vehículos de este acceso (None = de fuera del corredor)
    if acceso == "Oeste" and k > 0:
        return (k - 1, "Oeste")
    if acceso == "Este" and k < n - 1:
        return (k + 1, "Este")
    return None


# Vueltas. Cada vehículo elige al llegar a una intersección por qué calle sale
# (la salida se nombra como el acceso de esa calle: el que entra por el Norte y
# sigue derecho sale por la calle Sur). Si sale por la calle Este u Oeste hacia
# otra intersección del corredor, entra a ella por el acceso contrario.
OPUESTO = {"Norte": "Sur", "Sur": "Norte", "Este": "Oeste", "Oeste": "Este"}


def sigue_en(k, salida, n):
    # a qué carril pasa el vehículo que sale por esa calle (None = deja el corredor)
    if salida == "Este" and k < n - 1:
        return (k + 1, "Oeste")
    if salida == "Oeste" and k > 0:
        return (k - 1, "Este")
    return None


def va_a(k, acceso, n):
    # a dónde pasa el que sigue derecho
    return sigue_en(k, OPUESTO[acceso], n)


# Proporción de cada movimiento (acceso -> calle de salida), de los aforos SEMEX
# de todo el día (mañana + mediodía + tarde). Números de movimiento del aforo
# (los mismos de las flechas del croquis):
#   Int. 02  Oeste 1 izq (Norte) 2 recto 3 der (Sur) · Sur 4 izq (Oeste) 5 recto 6 der (Este)
#            Este 7 izq (Sur) 8 recto 9 der (Norte) · Norte 10 izq (Este) 11 recto 12 der (Oeste)
#   Int. 03  Oeste 1 (Norte) 2 (Sur) 3 recto · Este 4 recto 5 (Norte) 6 (Sur)
#            Sur/Nogales 7 (Este) 8 (Oeste) 9 (Norte) · Norte/Ahuehuetes 10 (Sur) 11 (Este) 12 (Oeste)
#            (en la 03 las dos calles transversales llegan por el norte, en "Y")
#   Int. 04  Oeste 1 izq 2 recto 3 der · Sur 4 izq 5 recto 6 der 7 a Kiel (0 veh) ·
#            Este 8 izq 9 recto 10 der · Norte 11 izq 12 recto 13 der
MOVIMIENTOS_AFORO = [
    {1: ("Oeste", "Norte"), 2: ("Oeste", "Este"), 3: ("Oeste", "Sur"), 4: ("Sur", "Oeste"),
     5: ("Sur", "Norte"), 6: ("Sur", "Este"), 7: ("Este", "Sur"), 8: ("Este", "Oeste"),
     9: ("Este", "Norte"), 10: ("Norte", "Este"), 11: ("Norte", "Sur"), 12: ("Norte", "Oeste")},
    {1: ("Oeste", "Norte"), 2: ("Oeste", "Sur"), 3: ("Oeste", "Este"), 4: ("Este", "Oeste"),
     5: ("Este", "Norte"), 6: ("Este", "Sur"), 7: ("Sur", "Este"), 8: ("Sur", "Oeste"),
     9: ("Sur", "Norte"), 10: ("Norte", "Sur"), 11: ("Norte", "Este"), 12: ("Norte", "Oeste")},
    {1: ("Oeste", "Norte"), 2: ("Oeste", "Este"), 3: ("Oeste", "Sur"), 4: ("Sur", "Oeste"),
     5: ("Sur", "Norte"), 6: ("Sur", "Este"), 8: ("Este", "Sur"), 9: ("Este", "Oeste"),
     10: ("Este", "Norte"), 11: ("Norte", "Este"), 12: ("Norte", "Sur"), 13: ("Norte", "Oeste")},
]
GIROS = [
    {"Norte": {"Este": 0.486, "Oeste": 0.103, "Sur": 0.411}, "Sur": {"Este": 0.204, "Norte": 0.543, "Oeste": 0.252},
     "Este": {"Norte": 0.595, "Oeste": 0.307, "Sur": 0.098}, "Oeste": {"Este": 0.487, "Norte": 0.198, "Sur": 0.315}},
    {"Norte": {"Este": 0.427, "Oeste": 0.443, "Sur": 0.131}, "Sur": {"Este": 0.388, "Norte": 0.131, "Oeste": 0.481},
     "Este": {"Norte": 0.081, "Oeste": 0.822, "Sur": 0.097}, "Oeste": {"Este": 0.909, "Norte": 0.029, "Sur": 0.063}},
    {"Norte": {"Este": 0.140, "Oeste": 0.213, "Sur": 0.648}, "Sur": {"Este": 0.152, "Norte": 0.497, "Oeste": 0.351},
     "Este": {"Norte": 0.096, "Oeste": 0.643, "Sur": 0.260}, "Oeste": {"Este": 0.713, "Norte": 0.123, "Sur": 0.164}},
]


# Carriles de cada calle: (hacia la intersección, saliendo de ella).
#   García Roel 2 y 2 · Junco de la Vega 2 hacia García Roel y 1 de salida
#   Nogales 1 y 1 · Ahuehuetes 1 hacia García Roel y ninguno de salida (es de un
#   sentido: los pocos vehículos que el aforo cuenta hacia ella se reparten entre las
#   otras salidas de su acceso) · Luis Elizondo 2 y 2
#   Ricardo Covarrubias 2 hacia García Roel y 1 de salida · Jesús Cantú Leal 2 y 2
# En cada acceso el carril 0 es el de adentro (junto al camellón): ahí se forman
# los que dan vuelta a la izquierda, en el de afuera los que dan vuelta a la
# derecha y los que siguen derecho toman el carril con menos vehículos.
CARRILES = [
    {"Norte": (2, 2), "Sur": (2, 1), "Este": (2, 2), "Oeste": (2, 2)},
    {"Norte": (1, 0), "Sur": (1, 1), "Este": (2, 2), "Oeste": (2, 2)},
    {"Norte": (2, 2), "Sur": (2, 2), "Este": (2, 1), "Oeste": (2, 2)},
]
IZQUIERDA = {"Norte": "Este", "Sur": "Oeste", "Este": "Sur", "Oeste": "Norte"}
DERECHA = {"Norte": "Oeste", "Sur": "Este", "Este": "Norte", "Oeste": "Sur"}


class Fantasma:
    # el último vehículo del carril siguiente, visto desde el carril de atrás
    def __init__(self, x, v, a=0.0):
        self.x = x
        self.v = v
        self.a = a


# ----------------------------------------------------------------------------
# 2. Agente vehículo
# ----------------------------------------------------------------------------
# Estado s_i(t) = (x, v, a, intersección, acceso, estado). Percibe:
#   - al vehículo de enfrente (distancia y velocidad), aunque ya esté en la
#     siguiente intersección,
#   - el color de su semáforo y la distancia a la línea de alto,
#   - si hay un vehículo de otra fase dentro del cruce.
# Cada vez que llega a una intersección elige por qué calle va a salir
# (`salida`); si da vuelta, baja a v_giro para cruzar.
# Con eso calcula su aceleración con el modelo IDM, que ya trae las reglas
# "acelera si hay espacio", "frena ante el de enfrente" y "mantén la separación".

class Vehiculo(ap.Agent):

    def setup(self, cruce, acceso, t_llegada, clave=(0, 0, 0), carril=0):
        self.cruce = cruce
        self.origen = (cruce, acceso)
        self.clave = clave               # (intersección, acceso, número de llegada): fija sus vueltas
        self.acceso = acceso
        self.fase = self.model.fase_de[acceso]
        self.salida = self.model.elegir_salida(cruce, acceso, clave)
        self.carril = carril             # carril de la entrada (0 = el de adentro)
        self.carril_sal = None           # carril de la calle de salida (se decide al llegar al frente)
        self.carril_sig = None           # carril de la entrada de la siguiente intersección
        self.t_llegada = t_llegada       # cuando debía entrar (si la entrada estaba llena, esperó afuera)
        self.t_salida = None
        self.x = 0.0
        self.v = 0.0
        self.a = 0.0
        self.alto_en_linea = False
        self.estado = "circulando"
        self.espera = self.model.tiempo - t_llegada
        self.espera_cruce = {cruce: self.espera}
        self.paso_linea = False
        self.vio_detector = False

    def pasar_a(self, cruce, acceso):
        # entra a la siguiente intersección del corredor
        self.cruce = cruce
        self.acceso = acceso
        self.fase = self.model.fase_de[acceso]
        self.salida = self.model.elegir_salida(cruce, acceso, self.clave)
        self.carril, self.carril_sal, self.carril_sig = self.carril_sig, None, None
        self.x -= self.model.fin_ruta
        self.paso_linea = False
        self.vio_detector = False
        self.espera_cruce[cruce] = 0.0

    def gira(self):
        return self.salida != OPUESTO[self.acceso]

    def v_deseada(self):
        # baja a v_giro desde 30 m antes de la línea hasta que sale del cruce
        p = self.p
        if self.gira() and self.x > p.largo_entrada - 30 and self.x - p.largo_veh < p.largo_entrada + p.ancho_cruce:
            return p.v_giro
        return p.v_max

    def acel_idm(self, brecha, v_lider):
        p = self.p
        brecha = max(brecha, 0.1)
        s_deseada = p.s0 + max(0, self.v * p.T_seg + self.v * (self.v - v_lider) / (2 * np.sqrt(p.a_max * p.b_conf)))
        return p.a_max * (1 - (self.v / self.v_deseada()) ** 4 - (s_deseada / brecha) ** 2)

    def hay_lugar_despues(self, lider):
        # no bloquear el cruce: solo entra si al otro lado le cabe el coche completo
        # (si la fila de la siguiente intersección llega hasta aquí, espera en la línea)
        # Solo cuenta si el de enfrente ya pasó la línea. Si está acelerando (sale
        # de una fila), el espacio se abre solo; si no, se estima dónde se detendría
        # (x + v^2 / 2b) y se revisa que detrás de él quepa este coche.
        p = self.p
        if lider is None or lider.x < p.largo_entrada or lider.a > 0.1:
            return True
        x_alto = lider.x + lider.v ** 2 / (2 * p.b_conf)
        return x_alto - p.largo_veh >= p.largo_entrada + p.ancho_cruce + p.largo_veh + p.s0

    def debe_parar(self, lider=None):
        # ya pasó la línea: sigue aunque cambie la luz
        if self.paso_linea:
            return False
        color = self.model.semaforos[(self.cruce, self.acceso)].color
        dist = self.p.largo_entrada - self.x
        if color in ["verde", "intermitente"]:
            # reglas de seguridad: no entra si hay alguien de otra fase en el cruce
            # ni si al otro lado no hay lugar (quedaría parado dentro del cruce)
            return dist < 15 and (self.model.cruce_ocupado(self.cruce, self.fase) or not self.hay_lugar_despues(lider))
        if color == "amarillo":
            # dilema del amarillo: para solo si le alcanza para frenar
            return dist > self.v ** 2 / (2 * self.p.b_max)
        return True

    def decidir(self, lider):
        p = self.p
        a = p.a_max * (1 - (self.v / self.v_deseada()) ** 4)
        por_semaforo = False

        if lider is not None:
            brecha = lider.x - p.largo_veh - self.x
            a = min(a, self.acel_idm(brecha, lider.v))

        self.alto_en_linea = self.debe_parar(lider)
        if self.alto_en_linea:
            a_linea = self.acel_idm(p.largo_entrada - self.x + p.s0 - 0.5, 0)
            if a_linea < a:
                a = a_linea
                por_semaforo = True

        self.a = max(a, -9.0)
        return por_semaforo

    def mover(self, lider, por_semaforo):
        p = self.p
        v_nueva = max(0.0, self.v + self.a * p.dt)
        avance = (self.v + v_nueva) / 2 * p.dt
        # nunca se encima al de enfrente
        if lider is not None:
            avance = min(avance, max(0.0, lider.x - p.largo_veh - 0.5 - self.x))
        # si le toca esperar, nunca rebasa la línea de alto
        if self.alto_en_linea and not self.paso_linea:
            avance = min(avance, max(0.0, p.largo_entrada - 0.01 - self.x))
        self.x += avance
        self.v = v_nueva if avance > 0 else 0.0

        if self.x >= p.largo_entrada and not self.paso_linea:
            self.paso_linea = True
            self.model.cruzaron_paso[self.cruce] += 1
            self.model.salidas_paso[(self.cruce, self.acceso)] += 1

        # estado visible
        if self.paso_linea and self.x - p.largo_veh < p.largo_entrada + p.ancho_cruce:
            self.estado = "cruzando"
        elif self.v <= p.v_espera:
            self.estado = "detenido" if por_semaforo else "esperando"
        elif self.a < -0.5:
            self.estado = "desacelerando"
        else:
            self.estado = "circulando"

        if self.v <= p.v_espera and not self.paso_linea:
            self.espera += p.dt
            self.espera_cruce[self.cruce] += p.dt


# ----------------------------------------------------------------------------
# 3. Agente detector
# ----------------------------------------------------------------------------
# Un detector de lazo por acceso, pos_detector metros antes de la línea.
# Cada paso guarda si estuvo ocupado y cuántos vehículos nuevos lo pisaron.
#   Volumen   q = N / dt  -> con ventana de 60 s:  q (veh/h) = 60 * N
#   Ocupación O = T_ocupado / T_observación * 100
# Además mide la fila del acceso (vehículos detenidos antes de la línea), como
# una cámara que ve todo el carril, y cuántos vehículos salen por la línea de
# alto (detector de salida), que es lo que el controlador le avisa al vecino.

class Detector(ap.Agent):

    def setup(self, cruce, acceso):
        self.cruce = cruce
        self.acceso = acceso
        self.fase = self.model.fase_de[acceso]
        fin = self.p.largo_entrada - self.p.pos_detector
        self.inicio = fin - self.p.largo_detector
        self.fin = fin
        self.ocupado = []      # 1/0 por paso
        self.conteo = []       # vehículos nuevos por paso
        self.salidas = []      # vehículos que pasaron la línea de alto por paso
        self.ocupado_ahora = 0
        self.ultimo_paso = -1e9

    def medir(self):
        # un lazo por carril; el detector junta los del acceso: volumen y fila
        # de todos los carriles, ocupación promedio
        p = self.p
        n_carriles = self.model.n_carriles[(self.cruce, self.acceso)][0]
        ocupados = 0
        nuevos = 0
        fila = 0
        espera = 0.0
        for l in range(n_carriles):
            ocupado_l = 0
            for veh in self.model.carriles[(self.cruce, self.acceso, l)]:
                atras = veh.x - p.largo_veh
                if veh.x >= self.inicio and atras <= self.fin:
                    ocupado_l = 1
                    if not veh.vio_detector:
                        veh.vio_detector = True
                        nuevos += 1
                if not veh.paso_linea:
                    espera += veh.espera_cruce[self.cruce]
                    if veh.v <= p.v_espera:
                        fila += 1
            ocupados += ocupado_l
        ocupado = ocupados / n_carriles
        if ocupado:
            self.ultimo_paso = self.model.tiempo
        self.ocupado.append(ocupado)
        self.conteo.append(nuevos)
        self.salidas.append(self.model.salidas_paso[(self.cruce, self.acceso)])
        self.ocupado_ahora = 1 if ocupados else 0

        n = int(p.ventana / p.dt)
        t_obs = min(len(self.ocupado), n) * p.dt
        volumen = sum(self.conteo[-n:]) / t_obs * 3600 if t_obs > 0 else 0
        ocupacion = sum(self.ocupado[-n:]) * p.dt / t_obs * 100 if t_obs > 0 else 0
        salida = sum(self.salidas[-n:]) / t_obs * 3600 if t_obs > 0 else 0

        # mensaje para el controlador (comunicación explícita)
        return {"acceso": self.acceso, "fase": self.fase, "carriles": n_carriles, "V": volumen, "O": ocupacion,
                "Q": fila, "espera": espera, "brecha": self.model.tiempo - self.ultimo_paso,
                "V_sal": salida}


# ----------------------------------------------------------------------------
# 4. Semáforo (uno por acceso)
# ----------------------------------------------------------------------------
# No decide nada: el controlador le pone el color y los vehículos lo perciben.

class Semaforo(ap.Agent):

    def setup(self, cruce, acceso):
        self.cruce = cruce
        self.acceso = acceso
        self.fase = self.model.fase_de[acceso]
        self.color = "rojo"


# ----------------------------------------------------------------------------
# 5. Heurística de demanda
# ----------------------------------------------------------------------------
# D_i = w_q * Q_i / Q_ref + w_o * O_i / 100 + w_v * V_i / V_ref
# Las tres partes quedan en escalas parecidas (0 a ~1.5) gracias a Q_ref y V_ref.
# La demanda de una fase es la de su acceso más cargado (el acceso crítico).
#
# Aviso entre intersecciones: el controlador de A le dice al de B cuánto está
# desfogando hacia él (volumen de salida) y cuántos tiene formados todavía:
#   D_aviso = w_v * V_sal / V_ref + w_q * Q / Q_ref
# B usa max(D_propio, D_aviso) en ese acceso: se prepara para lo que le va a
# llegar en lugar de esperar a que la fila se le forme.

# Fila y volumen se cuentan por carril (Q_ref y V_ref son de un carril).
def demanda_acceso(m, p):
    n = m.get("carriles", 1)
    return p["w_q"] * m["Q"] / n / p["Q_ref"] + p["w_o"] * m["O"] / 100 + p["w_v"] * m["V"] / n / p["V_ref"]


def demanda_aviso(m, p):
    n = m.get("carriles", 1)
    return p["w_v"] * m["V_sal"] / n / p["V_ref"] + p["w_q"] * m["Q"] / n / p["Q_ref"]


def nivel(D, p):
    if D < p["D_bajo"]:
        return "BAJA"
    if D < p["D_alto"]:
        return "MEDIA"
    return "ALTA"


# Política B (actuada): se revisa en cada paso del verde.
# g = segundos de verde que lleva la fase (contando el intermitente que falta).
def decidir_actuada(g, D_mia, D_otra, brecha_mia, p, base=None):
    # base = verde de esta fase en el plan fijo
    base = p["verde_fijo"] if base is None else base
    if g < p["g_min"]:
        return "MANTENER", "verde mínimo"
    if g >= p["g_max"]:
        return "TERMINAR", "verde máximo"
    if D_mia < p["D_bajo"] and D_otra < p["D_bajo"]:
        # poca demanda en todo: se porta como el plan fijo
        if g >= base:
            return "TERMINAR", "demanda baja: plan base"
        return "MANTENER", "demanda baja: plan base"
    if D_otra >= p["D_bajo"] and (D_mia < p["D_bajo"] or brecha_mia >= p["brecha"]):
        return "TERMINAR", "mi fila ya pasó y la otra espera"
    if D_mia >= p["D_alto"]:
        return "EXTENDER", "demanda alta"
    if g < base:
        return "MANTENER", "verde normal"
    if D_mia > D_otra:
        return "EXTENDER", "más demanda que la otra fase"
    return "TERMINAR", "la otra fase tiene más demanda"


# Política C (split): ciclo fijo; cada `permanencia` s revisa la demanda promedio
# de cada fase y le pasa verde a las que tienen más. El verde que se le quita a una
# fase se le da a otra, así que el ciclo no cambia y las intersecciones siguen
# sincronizadas. El reparto objetivo es proporcional a la demanda de cada fase
# (entre g_min y g_max) y el plan se acerca a él a lo más `paso_split` s por fase
# en cada decisión. Si el reparto ya va con la demanda, se mantiene el plan.

def acotar(verdes, total, p):
    # deja cada verde entre g_min y g_max y hace que sumen `total`
    v = {f: min(max(g, p["g_min"]), p["g_max"]) for f, g in verdes.items()}
    for _ in range(len(v) * 3):
        resto = total - sum(v.values())
        if abs(resto) < 1e-6:
            break
        libres = [f for f in v if (resto > 0 and v[f] < p["g_max"]) or (resto < 0 and v[f] > p["g_min"])]
        if not libres:
            break
        for f in libres:
            v[f] = min(max(v[f] + resto / len(libres), p["g_min"]), p["g_max"])
    return v


def redondear(verdes, total):
    # a segundos enteros sin cambiar la suma
    base = {f: int(np.floor(g + 1e-9)) for f, g in verdes.items()}
    faltan = int(round(total - sum(base.values())))
    for f in sorted(verdes, key=lambda f: verdes[f] - base[f], reverse=True)[:max(faltan, 0)]:
        base[f] += 1
    return base


def acercar(verdes, objetivo, p):
    # avanza del plan actual hacia el objetivo, a lo más paso_split s en cada fase
    total = sum(verdes.values())
    objetivo = acotar(objetivo, total, p)
    cambio = max(abs(objetivo[f] - verdes[f]) for f in verdes)
    k = min(1.0, p["paso_split"] / cambio) if cambio > 0 else 0.0
    return redondear({f: verdes[f] + k * (objetivo[f] - verdes[f]) for f in verdes}, total)


def texto_plan(antes, despues):
    return ", ".join(f"{f} {antes[f]}->{despues[f]} s" for f in antes if antes[f] != despues[f])


def decidir_split(verdes, D_prom, p, base=None):
    # base = plan fijo de la intersección (al que se regresa con poca demanda)
    base = {f: p["verde_fijo"] for f in verdes} if base is None else dict(base)
    total = sum(base.values())
    D_max = max(D_prom.values())
    if D_max < p["D_bajo"]:
        if verdes == base:
            return verdes, "MANTENER", "demanda baja: plan base"
        return base, "REGRESAR", "demanda baja: regreso al plan base"
    if p["regla_split"] == "objetivo":
        if D_max < p["D_alto"] and verdes != base:
            # histéresis: ya no hay demanda alta, se regresa al plan base poco a poco
            nuevos = acercar(verdes, base, p)
            return nuevos, "REGRESAR", "sin demanda alta: " + texto_plan(verdes, nuevos)
        if D_max < p["D_split"]:
            return verdes, "MANTENER", "ninguna fase rebasa D_split"
        suma = sum(max(d, 1e-6) for d in D_prom.values())
        objetivo = acotar({f: total * max(D_prom[f], 1e-6) / suma for f in verdes}, total, p)
        if max(abs(objetivo[f] - verdes[f]) for f in verdes) < p["tolerancia_split"]:
            return verdes, "MANTENER", "el reparto ya va con la demanda"
    else:
        # incremental (revisión 2): cada fase se mueve según qué tanto se aleja de la demanda promedio
        media = sum(D_prom.values()) / len(D_prom)
        if max(abs(d - media) for d in D_prom.values()) / D_max < p["umbral_split"] / 2:
            return verdes, "MANTENER", "demandas parecidas"
        objetivo = {f: verdes[f] + 2 * p["paso_split"] * (D_prom[f] - media) / D_max for f in verdes}
    nuevos = acercar(verdes, objetivo, p)
    if nuevos == verdes:
        return verdes, "MANTENER", "ya está en el límite"
    gana = max(verdes, key=lambda f: nuevos[f] - verdes[f])
    return nuevos, f"ALARGAR {gana}", texto_plan(verdes, nuevos)


# Política D (Q-Learning): MDP con
#   estado  s = (la fase en verde es de García Roel, nivel de fila de la fase en verde,
#                nivel de la fila más larga de las otras fases, nivel de verde)
#   acción  a = 0 MANTENER el verde / 1 TERMINARLO (pasa a la siguiente fase)
#   recompensa r = premio_cruce * (vehículos que cruzaron)
#                  - castigo_espera * (segundos-vehículo de espera en su intersección)
#                  - castigo_cambio * (1 si terminó el verde)
# Q(s, a) <- Q(s, a) + alpha * (r + gamma^tau * max_a' Q(s', a') - Q(s, a))
# donde tau = tiempo entre decisiones / periodo_rl (semi-MDP).
# Los controladores del corredor comparten la misma tabla (aprenden juntos).
# Un "escudo" de seguridad no deja que el agente rompa g_min ni g_max.

LIMITES_FILA = [2, 6, 12]    # 0: 0-2, 1: 3-6, 2: 7-12, 3: más de 12 vehículos
LIMITES_VERDE = [20, 40]     # 0: menos de 20 s, 1: 20-40 s, 2: más de 40 s
FORMA_Q = (2, 4, 4, 3, 2)


def nivel_fila(q):
    return sum(q > lim for lim in LIMITES_FILA)


def estado_rl(fase, fila_mia, fila_otra, g):
    return (1 if es_garcia_roel(fase) else 0, nivel_fila(fila_mia), nivel_fila(fila_otra),
            sum(g >= lim for lim in LIMITES_VERDE))


def tabla_q_vacia():
    return np.zeros(FORMA_Q)


# ----------------------------------------------------------------------------
# 6. Agente controlador (uno por intersección)
# ----------------------------------------------------------------------------
# Estado s_c(t) = (fase_actual, tiempo_fase, V_1..V_4, O_1..O_4) más la fila
# y el aviso del vecino.
# Ciclo percepción -> decisión -> acción:
#   1. lee los mensajes de sus detectores (buzón) y el aviso del vecino,
#   2. decide según la política,
#   3. manda el color a cada semáforo y le avisa al vecino lo que le manda.
# Seguridad: la secuencia de fases es fija (verde -> intermitente -> amarillo ->
# todo rojo -> siguiente fase), así que nunca hay verde para dos fases a la vez,
# y los intervalos de cambio nunca se saltan. La política solo decide CUÁNDO
# termina un verde.
# Sincronía: con las políticas de ciclo fijo (A y C) el ciclo de cada
# intersección empieza `desfase` s después que el de la anterior, contando desde
# el primer verde de García Roel. Así el pelotón que suelta A llega a B en verde.

class Controlador(ap.Agent):

    def setup(self, politica, cruce):
        p = self.p
        self.politica = politica
        self.cruce = cruce
        self.letra = LETRAS[cruce]
        self.nombres, self.fases, self.inicio, _ = armar_fases(p.fases)
        if p.n_cruces == 1:
            self.fase, self.t_fase = 0, 0.0
        else:
            # todo rojo inicial para arrancar con el desfase de la onda verde
            self.fase = (self.inicio - 1) % len(self.fases)
            self.t_fase = p.todo_rojo - (cruce * p.desfase) % ciclo_fijo(p)
        self.buzon = {}
        self.avisos = {}
        self.decision = "MANTENER"
        self.motivo = "inicio"
        self.plan = self.model.plan[cruce]          # plan fijo (Webster)
        self.verdes = dict(self.plan)
        self.ultimo_plan = 0.0
        self.D_acum = {f: [] for f in self.nombres}
        self.verdes_dados = []    # (fase, duración del verde, cuándo empezó) para revisar g_min y g_max
        self.eventos = []
        # B' (actuada con permanencia)
        self.verdes_ciclo = {}    # verdes que se dieron en el ciclo actual
        self.plan_perm = dict(self.plan)
        self.retener = 0          # ciclos que faltan con el plan fijado (0 = este ciclo decide)
        # Q-Learning
        self.q = p.q_tabla if p.q_tabla is not None else tabla_q_vacia()
        self.s_prev = None
        self.a_prev = None
        self.recompensa = 0.0
        self.recompensa_total = 0.0
        self.t_decision = -1e9
        # Mixta: arranca como la fija y solo usa la actuada mientras hay pico.
        # self.politica es la que manda en cada momento ("fija" o "actuada").
        self.mixta = politica == "mixta"
        if self.mixta:
            self.politica = "fija"
        self.modo_desde = 0.0
        self.cambios_modo = 0
        self.t_pico = 0.0

    def revisar_pico(self):
        # Política mixta. Con la D promedio del último minuto de cada eje:
        #   fija -> actuada  si un eje llega a D_pico y el otro tiene a lo más ratio_pico de esa D
        #   actuada -> fija  si los dos bajan de D_fin_pico y ya pasaron min_pico s en modo pico
        # Si los dos ejes están llenos (tráfico parejo) no entra: la fija ya reparte parejo.
        # Con fases por acceso, la D de cada eje es la de su fase más cargada
        # (EO = García Roel: Oeste y Este; NS = las calles transversales: Norte y Sur).
        p = self.p
        n = int(p.ventana_pico / p.dt)
        D_fase = {f: float(np.mean(self.D_acum[f][-n:])) if self.D_acum[f] else 0.0 for f in self.nombres}
        D = {"NS": max([d for f, d in D_fase.items() if not es_garcia_roel(f)], default=0.0),
             "EO": max([d for f, d in D_fase.items() if es_garcia_roel(f)], default=0.0)}
        alta, baja = max(D.values()), min(D.values())
        t = self.model.tiempo
        if self.politica == "fija" and alta >= p.D_pico and baja <= p.ratio_pico * alta:
            self.politica, self.modo_desde = "actuada", t
            self.cambios_modo += 1
            self.retener, self.verdes_ciclo = 0, {}
            self.registrar("MODO PICO", f"D_NS={D['NS']:.2f} D_EO={D['EO']:.2f}: pasa a actuada")
        elif self.politica == "actuada" and alta < p.D_fin_pico and t - self.modo_desde >= p.min_pico:
            self.politica, self.modo_desde = "fija", t
            self.cambios_modo += 1
            self.retener, self.verdes_ciclo = 0, {}
            self.registrar("MODO FIJA", f"D_NS={D['NS']:.2f} D_EO={D['EO']:.2f}: regresa a tiempos fijos")
        if self.politica == "actuada":
            self.t_pico += p.dt

    def recibir(self, mensaje):
        self.buzon[mensaje["acceso"]] = mensaje

    def recibir_aviso(self, acceso, aviso):
        self.avisos[acceso] = aviso

    def aviso_para(self, acceso_vecino):
        # mensaje al vecino: lo que le está mandando por la calle que llega a ese acceso
        # (con vueltas: lo que sale por esa calle, venga del acceso que venga) y la
        # fila del acceso suyo que más le manda (el que sigue derecho hacia él)
        m = self.buzon[acceso_vecino]
        n = int(self.p.ventana / self.p.dt)
        hist = self.model.hist_salida[(self.cruce, OPUESTO[acceso_vecino])][-n:]
        V_sal = sum(hist) / (len(hist) * self.p.dt) * 3600 if hist else 0.0
        aviso = {"V_sal": V_sal, "Q": m["Q"], "carriles": m["carriles"]}
        return {"desde": self.letra, "V_sal": V_sal, "Q": m["Q"], "D": demanda_aviso(aviso, self.p)}

    def usa_avisos(self):
        return self.p.coordinar and self.politica == "split"

    def demanda(self, fase):
        D = []
        for m in self.buzon.values():
            if m["fase"] != fase:
                continue
            d = demanda_acceso(m, self.p)
            if self.usa_avisos() and m["acceso"] in self.avisos:
                d = max(d, self.avisos[m["acceso"]]["D"])
            D.append(d)
        return max(D)

    def otras(self, fase):
        return [f for f in self.nombres if f != fase]

    def demanda_otras(self, fase):
        # la fase que más espera entre las demás
        return max(self.demanda(f) for f in self.otras(fase))

    def registrar(self, tipo, detalle):
        self.eventos.append((round(self.model.tiempo, 1), self.letra, tipo, detalle))

    def duracion(self, intervalo, fase):
        p = self.p
        if intervalo == "intermitente":
            return p.intermitente
        if intervalo == "amarillo":
            return p.amarillo
        if intervalo == "todo_rojo":
            return p.todo_rojo
        if self.politica == "fija":
            return self.plan[fase] - p.intermitente
        if self.politica == "split":
            return self.verdes[fase] - p.intermitente
        if self.politica == "actuada_perm" and self.retener > 0:
            return self.plan_perm[fase] - p.intermitente
        return None  # actuada y qlearning: se decide durante el verde

    def nuevo_ciclo_perm(self):
        # B' (actuada con permanencia): un ciclo decide con la regla actuada y los
        # siguientes `ciclos_perm` ciclos repiten esos verdes sin cambiarlos.
        # Es lo que pidió SEMEX: ya que se tomó una decisión, se mantiene al menos
        # 1 o 2 ciclos completos antes de volver a evaluar.
        p = self.p
        if self.retener > 0:
            self.retener -= 1
            if self.retener == 0:
                self.registrar("EVALUAR", "terminó la permanencia: este ciclo decide con la regla actuada")
        elif len(self.verdes_ciclo) == len(self.nombres):
            self.plan_perm = {f: int(round(g)) for f, g in self.verdes_ciclo.items()}
            self.retener = p.ciclos_perm
            plan = ", ".join(f"{f} {g} s" for f, g in self.plan_perm.items())
            self.registrar("FIJAR", f"{plan} por {p.ciclos_perm} ciclos")
        self.verdes_ciclo = {}

    def step(self):
        p = self.p
        if self.mixta:
            self.revisar_pico()
        self.t_fase += p.dt
        fase, intervalo = self.fases[self.fase]
        for f in self.nombres:
            self.D_acum[f].append(self.demanda(f))

        r = self.model.recompensa_paso[self.cruce]
        self.recompensa += r
        self.recompensa_total += r

        cambiar = False
        if intervalo == "verde" and self.politica == "qlearning":
            cambiar = self.paso_rl(fase)
        elif intervalo == "verde" and self.politica == "actuada_perm" and self.retener > 0:
            cambiar = self.t_fase >= self.duracion(intervalo, fase)
            self.decision = "MANTENER"
            self.motivo = f"permanencia: verde de {self.plan_perm[fase]} s ({self.retener} ciclos más)"
        elif intervalo == "verde" and self.politica in ["actuada", "actuada_perm"]:
            g = self.t_fase + p.intermitente
            mia = [m for m in self.buzon.values() if m["fase"] == fase]
            brecha = min(m["brecha"] for m in mia)
            decision, motivo = decidir_actuada(g, self.demanda(fase), self.demanda_otras(fase), brecha, p, self.plan[fase])
            if decision != self.decision or motivo != self.motivo:
                self.registrar(decision, f"{fase}: {motivo} (g={g:.0f} s)")
            self.decision, self.motivo = decision, motivo
            cambiar = decision == "TERMINAR"
        else:
            cambiar = self.t_fase >= self.duracion(intervalo, fase)

        if cambiar:
            if intervalo == "verde":
                self.verdes_dados.append((fase, self.t_fase + p.intermitente, self.model.tiempo - self.t_fase))
                self.verdes_ciclo[fase] = self.t_fase + p.intermitente
            self.fase = (self.fase + 1) % len(self.fases)
            self.t_fase = 0.0
            nueva_fase, nuevo_intervalo = self.fases[self.fase]
            if self.politica == "actuada_perm" and self.fase == self.inicio:
                self.nuevo_ciclo_perm()
            # la política split solo cambia el plan al iniciar un ciclo (en el verde
            # de García Roel), así el ciclo dura siempre lo mismo y no se pierde el desfase
            if self.politica == "split" and self.fase == self.inicio:
                self.plan_split()
            if nuevo_intervalo == "verde" and self.politica in ["fija", "split"]:
                self.decision, self.motivo = "MANTENER", f"verde de {self.duracion('verde', nueva_fase) + p.intermitente:.0f} s"

        self.mandar_colores()

    def fila_fase(self, fase):
        return max(m["Q"] for m in self.buzon.values() if m["fase"] == fase)

    def paso_rl(self, fase):
        p = self.p
        g = self.t_fase + p.intermitente
        if g < p.g_min:
            self.decision, self.motivo = "MANTENER", "escudo: verde mínimo"
            return False
        forzada = g >= p.g_max
        if not forzada and self.model.tiempo - self.t_decision < p.periodo_rl:
            return False
        s = estado_rl(fase, self.fila_fase(fase), max(self.fila_fase(f) for f in self.otras(fase)), g)
        if p.entrenar and self.s_prev is not None:
            # semi-MDP: después de TERMINAR la siguiente decisión llega varios segundos después,
            # así que el futuro se descuenta por el tiempo real que pasó (gamma^tau)
            tau = (self.model.tiempo - self.t_decision) / p.periodo_rl
            objetivo = self.recompensa + p.gamma_rl ** tau * self.q[s].max()
            self.q[self.s_prev + (self.a_prev,)] += p.alpha_rl * (objetivo - self.q[self.s_prev + (self.a_prev,)])
        if forzada:
            a = 1
        elif p.entrenar and self.model.random.random() < p.epsilon:
            a = self.model.random.randint(0, 1)
        else:
            a = int(np.argmax(self.q[s])) if self.q[s][0] != self.q[s][1] else 0
        self.s_prev, self.a_prev = s, a
        self.recompensa = -p.castigo_cambio if a == 1 else 0.0
        self.t_decision = self.model.tiempo
        decision = "TERMINAR" if a == 1 else "MANTENER"
        motivo = "escudo: verde máximo" if forzada else f"Q={self.q[s][a]:.1f} s={s}"
        if decision == "TERMINAR":
            self.registrar(decision, f"{fase}: {motivo} (g={g:.0f} s)")
        self.decision, self.motivo = decision, motivo
        return a == 1

    def plan_split(self):
        p = self.p
        if self.model.tiempo - self.ultimo_plan < p.permanencia:
            return
        D_prom = {f: float(np.mean(self.D_acum[f])) for f in self.nombres}
        nuevos, accion, detalle = decidir_split(self.verdes, D_prom, p, self.plan)
        avisos = ""
        if self.usa_avisos() and self.avisos:
            avisos = " · aviso " + ", ".join(f"{v['desde']}->{a}: D={v['D']:.2f}" for a, v in self.avisos.items())
        demandas = " ".join(f"D_{f}={d:.2f}" for f, d in D_prom.items())
        self.registrar(accion, f"{demandas}: {detalle}{avisos}")
        self.verdes = nuevos
        self.ultimo_plan = self.model.tiempo
        self.D_acum = {f: [] for f in self.nombres}
        self.decision, self.motivo = accion, detalle

    def plan_vigente(self):
        # verde de cada fase en el orden del ciclo (0 = la política no usa plan)
        p = self.p
        if self.politica == "split":
            return [self.verdes[f] for f in self.nombres]
        if self.politica == "actuada_perm" and self.retener > 0:
            return [self.plan_perm[f] for f in self.nombres]
        if self.politica == "fija":
            return [self.plan[f] for f in self.nombres]
        return [0 for _ in self.nombres]

    def mandar_colores(self):
        fase, intervalo = self.fases[self.fase]
        for a in ACCESOS:
            sem = self.model.semaforos[(self.cruce, a)]
            if sem.fase == fase and intervalo != "todo_rojo":
                sem.color = intervalo
            else:
                sem.color = "rojo"


# ----------------------------------------------------------------------------
# 7. Modelo
# ----------------------------------------------------------------------------

def tramos(demanda_cruce):
    # la demanda de una intersección puede ser fija {acceso: veh/h} o cambiar en
    # el tiempo [(t_inicio, {acceso: veh/h}), ...]
    if isinstance(demanda_cruce, dict):
        return [(0.0, demanda_cruce)]
    return list(demanda_cruce)


def generar_llegadas(demanda, duracion, seed, n_cruces=None):
    # llegadas de Poisson por acceso que viene de fuera del corredor. Solo
    # dependen de la semilla: todas las políticas reciben los mismos vehículos.
    if isinstance(demanda, dict):
        demanda = [demanda]
    n = n_cruces or len(demanda)
    llegadas = {}
    for c in range(n):
        partes = tramos(demanda[c])
        for k, acceso in enumerate(ACCESOS):
            tiempos = []
            if viene_de(c, acceso, n) is None:
                rng = np.random.default_rng([seed, c, k])
                for j, (t0, d) in enumerate(partes):
                    t1 = partes[j + 1][0] if j + 1 < len(partes) else duracion
                    tasa = d.get(acceso, 0) / 3600
                    t = t0
                    while tasa > 0:
                        t += rng.exponential(1 / tasa)
                        if t >= min(t1, duracion):
                            break
                        tiempos.append(t)
            llegadas[(c, acceso)] = tiempos
    return llegadas


class Corredor(ap.Model):

    def setup(self):
        p = self.p
        self.n = p.n_cruces
        self.tiempo = 0.0
        self.total = p.calentamiento + p.duracion
        self.fin_ruta = p.largo_entrada + p.ancho_cruce + p.largo_salida
        self.carriles_id = [(c, a) for c in range(self.n) for a in ACCESOS]
        self.fase_de = armar_fases(p.fases)[3]   # {acceso: fase en la que tiene verde}
        self.llegadas = generar_llegadas(p.demanda, self.total, p.seed, self.n)
        self.sig_llegada = {k: 0 for k in self.carriles_id}
        self.pendientes = {k: [] for k in self.carriles_id}   # llegaron pero la entrada está llena
        # carriles de cada calle: {(intersección, calle): (hacia la intersección, saliendo)}
        self.n_carriles = {(c, a): (1, 1) if p.carriles == "uno" else CARRILES[min(c, len(CARRILES) - 1)][a]
                           for c, a in self.carriles_id}
        # (intersección, acceso, carril) -> vehículos, el primero es el de adelante
        self.carriles = {(c, a, l): [] for c, a in self.carriles_id for l in range(self.n_carriles[(c, a)][0])}
        # calle de salida de cada intersección: ahí se juntan los que siguen derecho y
        # los que dan vuelta hacia ella (pasan cuando su defensa trasera deja el cruce)
        self.tramos_salida = {(c, a, l): [] for c, a in self.carriles_id for l in range(self.n_carriles[(c, a)][1])}
        self.giros = None if p.giros == "recto" else GIROS
        self.salen_paso = {k: 0 for k in self.carriles_id}
        self.hist_salida = {k: [] for k in self.carriles_id}   # vehículos que salen por cada calle, por paso
        self.vehiculos = ap.AgentList(self)
        self.semaforos = {k: Semaforo(self, *k) for k in self.carriles_id}
        self.detectores = ap.AgentList(self, [Detector(self, *k) for k in self.carriles_id])
        self.plan = plan_fijo(p)
        self.controladores = [Controlador(self, p.politica, c) for c in range(self.n)]
        self.controlador = self.controladores[0]
        for c in self.controladores:
            c.mandar_colores()

        # métricas
        self.terminados = []      # (origen, t_llegada, t_salida, espera, espera_por_cruce)
        self.fila_t = []          # fila total por segundo (con los que esperan afuera)
        self.fila_cruce = [[] for _ in range(self.n)]
        self.fila_acceso = {k: [] for k in self.carriles_id}
        self.conflictos = 0       # pasos con vehículos de dos fases distintas en un cruce
        self.encimados = 0        # pasos con dos vehículos encimados
        self.transferidos = 0     # vehículos que pasaron de una intersección a la siguiente
        self.salieron_por = {k: 0 for k in self.carriles_id}   # vehículos que salieron por cada calle
        self.cuadros = []         # para Unity
        self.grabar = p.get("grabar", 0)
        self.cruzaron_paso = [0] * self.n
        self.salidas_paso = {k: 0 for k in self.carriles_id}
        self.recompensa_paso = [0.0] * self.n

    def elegir_salida(self, cruce, acceso, clave):
        # siempre la misma para el mismo vehículo, sin importar la política
        if self.giros is None:
            return OPUESTO[acceso]
        # solo calles con carril de salida (Ahuehuetes es de un sentido)
        reparto = {s: f for s, f in self.giros[min(cruce, len(self.giros) - 1)][acceso].items()
                   if self.n_carriles[(cruce, s)][1] > 0}
        total = sum(reparto.values())
        u = np.random.default_rng([int(self.p.seed), *clave, cruce]).random() * total
        acum = 0.0
        for salida, f in reparto.items():
            acum += f
            if u < acum:
                return salida
        return salida

    def del_acceso(self, cruce, acceso):
        for l in range(self.n_carriles[(cruce, acceso)][0]):
            yield from self.carriles[(cruce, acceso, l)]

    def carril_para(self, cruce, acceso, salida):
        # izquierda: el de adentro; derecha: el de afuera; derecho: el que tiene menos vehículos
        n = self.n_carriles[(cruce, acceso)][0]
        if n == 1:
            return 0
        if salida == IZQUIERDA[acceso]:
            return 0
        if salida == DERECHA[acceso]:
            return n - 1
        return min(range(n), key=lambda l: (len(self.carriles[(cruce, acceso, l)]), l))

    def carril_de_salida(self, veh):
        # se decide una vez, cuando el vehículo queda al frente de su carril:
        #   carril_sal: el de la calle de salida (izquierda -> el de adentro, derecha -> el
        #               de afuera, derecho -> el mismo carril si existe)
        #   carril_sig: si va a otra intersección, el que va a necesitar allá; se cambia
        #               de carril en la cuadra
        if veh.carril_sal is None:
            n_sal = self.n_carriles[(veh.cruce, veh.salida)][1]
            if veh.salida == IZQUIERDA[veh.acceso]:
                veh.carril_sal = 0
            elif veh.salida == DERECHA[veh.acceso]:
                veh.carril_sal = n_sal - 1
            else:
                veh.carril_sal = min(veh.carril, n_sal - 1)
            destino = sigue_en(veh.cruce, veh.salida, self.n)
            if destino:
                veh.carril_sig = self.carril_para(*destino, self.elegir_salida(*destino, veh.clave))
        return veh.carril_sal

    @staticmethod
    def adelante(a, b):
        # True si a va adelante de b (con empate, el del carril de adentro pasa primero)
        return (a.x, -a.carril) > (b.x, -b.carril)

    def en_vehiculos(self):
        for carril in self.carriles.values():
            yield from carril
        for tramo in self.tramos_salida.values():
            yield from tramo

    def en_cruce(self, veh):
        p = self.p
        return veh.x > p.largo_entrada and veh.x - p.largo_veh < p.largo_entrada + p.ancho_cruce

    def cruce_ocupado(self, cruce, mi_fase):
        for acceso in ACCESOS:
            if self.fase_de[acceso] == mi_fase:
                continue
            for veh in self.del_acceso(cruce, acceso):
                if self.en_cruce(veh):
                    return True
        return False

    def crear_vehiculos(self):
        p = self.p
        for k in self.carriles_id:
            tiempos = self.llegadas[k]
            while self.sig_llegada[k] < len(tiempos) and tiempos[self.sig_llegada[k]] <= self.tiempo:
                self.pendientes[k].append((tiempos[self.sig_llegada[k]], self.sig_llegada[k]))
                self.sig_llegada[k] += 1
            if not self.pendientes[k]:
                continue
            # el primero de la fila de afuera entra al carril que le toca según su vuelta
            t, j = self.pendientes[k][0]
            clave = (k[0], ACCESOS.index(k[1]), j)
            l = self.carril_para(*k, self.elegir_salida(*k, clave))
            carril = self.carriles[(*k, l)]
            ultimo = carril[-1] if carril else None
            if ultimo is None or ultimo.x - p.largo_veh >= p.s0 + 3:
                self.pendientes[k].pop(0)
                veh = Vehiculo(self, k[0], k[1], t, clave, l)
                if ultimo is None or ultimo.x - p.largo_veh > 40:
                    veh.v = p.v_max
                else:
                    veh.v = min(p.v_max, ultimo.v)
                carril.append(veh)
                self.vehiculos.append(veh)

    def lider_de(self, lista, i, en_entrada):
        # el de enfrente: en su carril, o el último de la calle por la que va a
        # salir, o el último del carril de la siguiente intersección. Donde dos
        # carriles se juntan en uno (al entrar a la calle de salida o al pasar a la
        # siguiente intersección), el que va atrás le cede el paso al de adelante.
        if i > 0:
            return lista[i - 1]
        veh = lista[0]
        l = self.carril_de_salida(veh)
        candidatos = []
        tramo = self.tramos_salida[(veh.cruce, veh.salida, l)] if en_entrada else []
        if tramo:
            candidatos.append(tramo[-1])
        if en_entrada:
            # los del frente de los otros carriles del acceso que van al mismo carril de salida
            for k in range(self.n_carriles[(veh.cruce, veh.acceso)][0]):
                otro = self.carriles[(veh.cruce, veh.acceso, k)]
                if k != veh.carril and otro and otro[0].salida == veh.salida \
                        and self.carril_de_salida(otro[0]) == l and self.adelante(otro[0], veh):
                    candidatos.append(otro[0])
        destino = sigue_en(veh.cruce, veh.salida, self.n)
        if destino and not tramo:
            # nadie en la calle de salida: ve la fila de la siguiente intersección
            if self.carriles[(*destino, veh.carril_sig)]:
                ultimo = self.carriles[(*destino, veh.carril_sig)][-1]
                candidatos.append(Fantasma(ultimo.x + self.fin_ruta, ultimo.v, ultimo.a))
            if not en_entrada:
                # los del frente de los otros carriles de la calle que van al mismo carril de allá
                for k in range(self.n_carriles[(veh.cruce, veh.salida)][1]):
                    otro = self.tramos_salida[(veh.cruce, veh.salida, k)]
                    if k != l and otro and otro[0].carril_sig == veh.carril_sig and self.adelante(otro[0], veh):
                        candidatos.append(otro[0])
        return min(candidatos, key=lambda c: c.x) if candidatos else None

    def step(self):
        p = self.p
        self.tiempo = self.t * p.dt
        self.cruzaron_paso = [0] * self.n
        self.salidas_paso = {k: 0 for k in self.carriles_id}
        self.crear_vehiculos()

        # vehículos: primero todos perciben y deciden, luego todos se mueven
        decisiones = []
        for listas, en_entrada in [(self.carriles, True), (self.tramos_salida, False)]:
            for lista in listas.values():
                for i, veh in enumerate(lista):
                    lider = self.lider_de(lista, i, en_entrada)
                    decisiones.append((veh, lider, veh.decidir(lider)))
        for veh, lider, por_semaforo in decisiones:
            veh.mover(lider, por_semaforo)

        # al dejar el cruce: pasan a la calle por la que salen
        fin_cruce = p.largo_entrada + p.ancho_cruce
        self.salen_paso = {k: 0 for k in self.carriles_id}
        for carril in self.carriles.values():
            while carril and carril[0].x - p.largo_veh >= fin_cruce:
                veh = carril.pop(0)
                tramo = self.tramos_salida[(veh.cruce, veh.salida, self.carril_de_salida(veh))]
                i = len(tramo)
                while i > 0 and tramo[i - 1].x < veh.x:
                    i -= 1
                tramo.insert(i, veh)
                self.salen_paso[(veh.cruce, veh.salida)] += 1
                self.salieron_por[(veh.cruce, veh.salida)] += 1
        for k in self.carriles_id:
            self.hist_salida[k].append(self.salen_paso[k])
            if len(self.hist_salida[k]) > 4 * int(p.ventana / p.dt):
                del self.hist_salida[k][:-int(p.ventana / p.dt)]

        # al final de la salida: pasan a la siguiente intersección o dejan el corredor
        for (c, salida, _), tramo in self.tramos_salida.items():
            destino = sigue_en(c, salida, self.n)
            if destino:
                while tramo and tramo[0].x >= self.fin_ruta:
                    veh = tramo.pop(0)
                    veh.pasar_a(*destino)
                    self.carriles[(*destino, veh.carril)].append(veh)
                    self.transferidos += 1
            else:
                while tramo and tramo[0].x - p.largo_veh >= self.fin_ruta:
                    veh = tramo.pop(0)
                    veh.t_salida = self.tiempo
                    self.terminados.append((veh.origen, veh.t_llegada, veh.t_salida, veh.espera, dict(veh.espera_cruce)))
                    self.vehiculos.remove(veh)

        # revisiones de seguridad
        for c in range(self.n):
            fases = {self.fase_de[a] for a in ACCESOS for v in self.del_acceso(c, a) if self.en_cruce(v)}
            if len(fases) > 1:
                self.conflictos += 1
        for lista in list(self.carriles.values()) + list(self.tramos_salida.values()):
            for i in range(1, len(lista)):
                if lista[i - 1].x - p.largo_veh - lista[i].x < -0.01:
                    self.encimados += 1

        # recompensa del paso para cada agente que aprende (espera en su intersección)
        for c in range(self.n):
            esperando = 0
            for a in ACCESOS:
                esperando += len(self.pendientes[(c, a)])
                esperando += sum(1 for v in self.del_acceso(c, a) if v.v <= p.v_espera and not v.paso_linea)
            self.recompensa_paso[c] = p.premio_cruce * self.cruzaron_paso[c] - p.castigo_espera * esperando * p.dt

        # detectores -> su controlador (mensajes)
        for det in self.detectores:
            self.controladores[det.cruce].recibir(det.medir())
        # controlador -> controlador vecino (aviso de lo que le va a llegar)
        for c, ctrl in enumerate(self.controladores):
            if c + 1 < self.n:
                self.controladores[c + 1].recibir_aviso("Oeste", ctrl.aviso_para("Oeste"))
            if c > 0:
                self.controladores[c - 1].recibir_aviso("Este", ctrl.aviso_para("Este"))
        # controlador -> semáforos
        for ctrl in self.controladores:
            ctrl.step()

        # métricas cada segundo
        if abs(self.tiempo - round(self.tiempo)) < 1e-9:
            total = 0
            for c, ctrl in enumerate(self.controladores):
                suma = 0
                for a in ACCESOS:
                    q = ctrl.buzon[a]["Q"] + len(self.pendientes[(c, a)])
                    self.fila_acceso[(c, a)].append(q)
                    suma += q
                self.fila_cruce[c].append(suma)
                total += suma
            self.fila_t.append(total)
            if self.tiempo < self.grabar:
                self.grabar_cuadro()

        if self.tiempo + p.dt > self.total:
            self.stop()

    # un cuadro por segundo para reproducirlo en Unity
    def grabar_cuadro(self):
        ids, cru, acc, sal, lat, xs, est = [], [], [], [], [], [], []
        fin_cruce = self.p.largo_entrada + self.p.ancho_cruce
        for veh in self.en_vehiculos():
            # carril, en anchos de carril desde el centro de su lado de la calle (+ = a la derecha)
            if veh.x - self.p.largo_veh < fin_cruce:
                l, n = veh.carril, self.n_carriles[(veh.cruce, veh.acceso)][0]
            else:
                l, n = veh.carril_sal, self.n_carriles[(veh.cruce, veh.salida)][1]
            lat.append(round(l - (n - 1) / 2, 2))
            ids.append(int(veh.id))
            cru.append(veh.cruce)
            acc.append(ACCESOS.index(veh.acceso))
            sal.append(ACCESOS.index(veh.salida))
            xs.append(round(veh.x, 2))
            est.append(ESTADOS.index(veh.estado))
        cruces = []
        for c, ctrl in enumerate(self.controladores):
            fase, intervalo = ctrl.fases[ctrl.fase]
            msgs = [ctrl.buzon[a] for a in ACCESOS]
            cruces.append({
                "luz": [COLORES.index(self.semaforos[(c, a)].color) for a in ACCESOS],
                "fase": fase, "intervalo": intervalo, "tf": round(ctrl.t_fase, 1),
                "dec": ctrl.decision, "motivo": ctrl.motivo,
                "modo": ("pico" if ctrl.politica == "actuada" else "fija") if ctrl.mixta else ctrl.politica,
                "V": [round(m["V"]) for m in msgs],
                "O": [round(m["O"], 1) for m in msgs],
                "Q": [m["Q"] + len(self.pendientes[(c, a)]) for m, a in zip(msgs, ACCESOS)],
                "D": [round(demanda_acceso(m, self.p), 2) for m in msgs],
                "det": [d.ocupado_ahora for d in self.detectores if d.cruce == c],
                "fases": ctrl.nombres,
                "verdes": ctrl.plan_vigente(),
                "aviso": round(max([v["D"] for v in ctrl.avisos.values()], default=0), 2),
                # segundos que faltan para que el split pueda volver a cambiar el plan (-1: no aplica)
                "perm": round(max(0.0, self.p.permanencia - (self.tiempo - ctrl.ultimo_plan)))
                        if ctrl.politica == "split" else -1,
            })
        hechos = self.terminados
        self.cuadros.append({
            "t": round(self.tiempo, 1),
            "ids": ids, "cru": cru, "acc": acc, "sal": sal, "lat": lat, "x": xs, "est": est,
            "cr": cruces,
            "wprom": round(float(np.mean([h[3] for h in hechos])), 1) if hechos else 0.0,
            "proc": len(hechos),
        })

    def end(self):
        r = metricas(self)
        for k, v in r.items():
            self.report(k, v)


Interseccion = Corredor


# ----------------------------------------------------------------------------
# 8. Métricas
# ----------------------------------------------------------------------------
# Solo cuentan los vehículos que llegaron después del calentamiento.
#   W_prom      = espera promedio de los que terminaron (sumando las dos intersecciones)
#   W_todos     = espera promedio contando también a los que siguen adentro o afuera
#   Q_prom/max  = fila total (todos los accesos, en vehículos) promedio y máxima
#   throughput  = vehículos que salieron del corredor / tiempo medido  (veh/h)
#   T_recorrido = promedio de t_salida - t_llegada
#   W_A, W_B    = espera promedio en cada intersección de los que pasaron por ella

def metricas(m):
    p = m.p
    cal = p.calentamiento
    hechos = [h for h in m.terminados if h[1] >= cal]
    salieron = [h for h in m.terminados if h[2] >= cal]
    esperas = [h[3] for h in hechos]
    # los que no terminaron también llevan espera
    sin_terminar = [veh.espera for veh in m.en_vehiculos() if veh.t_llegada >= cal]
    for k in m.carriles_id:
        for t, _ in m.pendientes[k]:
            if t >= cal:
                sin_terminar.append(m.tiempo - t)
    fila = m.fila_t[int(cal):]
    verdes = [v for c in m.controladores for v in c.verdes_dados]
    eventos = [e for c in m.controladores for e in c.eventos]
    r = {
        "llegaron": sum(1 for k in m.carriles_id for t in m.llegadas[k] if t >= cal),
        "terminaron": len(hechos),
        "sin_terminar": len(sin_terminar),
        "W_prom": float(np.mean(esperas)) if esperas else 0.0,
        "W_todos": float(np.mean(esperas + sin_terminar)) if esperas or sin_terminar else 0.0,
        "Q_prom": float(np.mean(fila)),
        "Q_max": int(max(fila)),
        "throughput": len(salieron) / p.duracion * 3600,
        "T_recorrido": float(np.mean([h[2] - h[1] for h in hechos])) if hechos else 0.0,
        "conflictos": m.conflictos,
        "encimados": m.encimados,
        "g_min_real": min(v[1] for v in verdes) if verdes else 0,
        "g_max_real": max(v[1] for v in verdes) if verdes else 0,
        # NS = calles transversales, EO = García Roel (con fases por acceso, el promedio de sus accesos)
        "verde_prom_NS": float(np.mean([v[1] for v in verdes if not es_garcia_roel(v[0])])) if verdes else 0,
        "verde_prom_EO": float(np.mean([v[1] for v in verdes if es_garcia_roel(v[0])])) if verdes else 0,
        "recompensa": float(sum(c.recompensa_total for c in m.controladores)),
        "cambios_plan": sum(1 for e in eventos if e[2].startswith("ALARGAR") or e[2] == "REGRESAR"),
        "transferidos": m.transferidos,
        "cambios_modo": float(np.mean([c.cambios_modo for c in m.controladores])),
        "min_pico": float(np.mean([c.t_pico for c in m.controladores])) / 60,
    }
    # % de ciclos en que el verde de García Roel cambia más de 1 s contra el ciclo anterior
    # (después del calentamiento, juntando los ciclos de las intersecciones)
    cambian = ciclos = 0
    for c in m.controladores:
        primera = c.fases[c.inicio][0]     # primer verde de García Roel ("EO" con fases por eje, "Oeste" por acceso)
        eo = [g for fase, g, t0 in c.verdes_dados if fase == primera and t0 >= cal]
        cambian += sum(abs(a - b) > 1.0 for a, b in zip(eo, eo[1:]))
        ciclos += max(len(eo) - 1, 1)
    r["pct_ciclos_cambian"] = 100 * cambian / ciclos
    for c in range(m.n):
        L = LETRAS[c]
        e = [h[4][c] for h in hechos if c in h[4]]
        r[f"W_{L}"] = float(np.mean(e)) if e else 0.0
        r[f"Q_{L}"] = float(np.mean(m.fila_cruce[c][int(cal):]))
        vd = m.controladores[c].verdes_dados
        r[f"verde_EO_{L}"] = float(np.mean([v[1] for v in vd if es_garcia_roel(v[0])])) if vd else 0
        for a in ACCESOS:
            r[f"Q_{L}_{a}"] = float(np.mean(m.fila_acceso[(c, a)][int(cal):]))
    return r


def correr(parametros):
    parametros = dict(parametros)
    d = parametros["demanda"]
    if isinstance(d, dict):
        parametros["demanda"] = [d]
        parametros["n_cruces"] = 1
    parametros["n_cruces"] = min(parametros["n_cruces"], len(parametros["demanda"]))
    parametros["steps"] = int((parametros["calentamiento"] + parametros["duracion"]) / parametros["dt"])
    modelo = Corredor(parametros)
    modelo.run(display=False)
    return modelo


# ----------------------------------------------------------------------------
# 9. Escenarios (aforos SEMEX, veh/h por acceso)
# ----------------------------------------------------------------------------
# Int. 02, accesos del aforo: 1-3 García Roel SO (Oeste), 4-6 Junco de la Vega
# (Sur), 7-9 Acceso Este (Este), 10-12 García Roel NO (Norte).
# Int. 03, accesos del aforo: 1-3 García Roel desde el O (Oeste), 4-6 García Roel
# desde el E (Este), 7-9 Los Nogales (Sur), 10-12 Ahuehuetes (Norte).
# Int. 04, movimientos del aforo: 1-3 García Roel desde el O (Oeste), 4-7 Luis
# Elizondo / Kiel (Sur), 8-10 Ricardo Covarrubias (Este), 11-13 Jesús Cantú Leal (Norte).
#   Baja:  el intervalo de 15 min más bajo del día de cada intersección (x 4),
#          repartido con las proporciones de la hora promedio.
#   Media: la hora promedio de los 3 periodos (mañana, mediodía y tarde).
#   Alta:  la hora pico real de la tarde (17:30-18:30, 2,051 veh/h en la Int. 02).
#          Desbalanceada: García Roel trae más del doble que cualquier otro acceso.
#   Alta balanceada: el mismo total de la hora pico de la Int. 02 repartido igual
#          en los accesos. Sirve de control: aquí no hay a quién quitarle verde.
# En el corredor, los accesos de García Roel que vienen de otra intersección
# (Oeste de B y C, Este de A y B) no tienen llegadas propias: les llega lo que
# desfoga la vecina. Su valor del aforo se ignora, pero sirve para validar: en
# Media A manda 649 veh/h hacia B, y los aforos miden 640 en B y 648 en C.

ESCENARIOS = {
    "Baja": [{"Norte": 113, "Sur": 60, "Este": 113, "Oeste": 218},
             {"Norte": 66, "Sur": 39, "Este": 295, "Oeste": 376},
             {"Norte": 287, "Sur": 160, "Este": 305, "Oeste": 417}],
    "Media": [{"Norte": 336, "Sur": 179, "Este": 338, "Oeste": 649},
              {"Norte": 113, "Sur": 66, "Este": 503, "Oeste": 640},
              {"Norte": 446, "Sur": 249, "Este": 474, "Oeste": 648}],
    "Alta": [{"Norte": 381, "Sur": 258, "Este": 444, "Oeste": 968},
             {"Norte": 133, "Sur": 48, "Este": 424, "Oeste": 614},
             {"Norte": 458, "Sur": 308, "Este": 410, "Oeste": 809}],
    "Alta balanceada": [{"Norte": 513, "Sur": 513, "Este": 513, "Oeste": 513},
                        {"Norte": 513, "Sur": 513, "Este": 513, "Oeste": 513},
                        {"Norte": 513, "Sur": 513, "Este": 513, "Oeste": 513}],
}

# Guion de la demo que pidió SEMEX (30 min, sin calentamiento):
#   0-10 min  tráfico normal: nada rebasa los umbrales, el plan no cambia.
#   10-20 min sube el volumen en García Roel: el controlador alarga su verde, y
#             B se prepara con el aviso de A. Las secundarias traen 1-2 coches
#             por ciclo y aun así reciben su verde mínimo.
#   20-30 min baja el volumen: después de la permanencia mínima se regresa el
#             tiempo al plan base.
GUION = [
    [(0, ESCENARIOS["Baja"][0]),
     (600, {"Norte": 60, "Sur": 40, "Este": 150, "Oeste": 1050}),
     (1200, ESCENARIOS["Baja"][0])],
    [(0, ESCENARIOS["Baja"][1]),
     (600, {"Norte": 50, "Sur": 30, "Este": 0, "Oeste": 0}),
     (1200, ESCENARIOS["Baja"][1])],
    [(0, ESCENARIOS["Baja"][2]),
     (600, {"Norte": 150, "Sur": 80, "Este": 600, "Oeste": 0}),
     (1200, ESCENARIOS["Baja"][2])],
]
PARAMETROS_GUION = {"calentamiento": 0, "duracion": 1800, "permanencia": 160}

POLITICAS = {"fija": "A. Tiempos fijos", "actuada": "B. Adaptativa actuada",
             "actuada_perm": "B'. Actuada con permanencia",
             "split": "C. Split coordinado", "qlearning": "D. Q-Learning",
             "mixta": "Mixta. Fija + actuada en el pico (propuesta)"}
