# agent.py — backend del Reto SEMEX (se corre en VS Code: python agent.py)
#
# Aquí se crean los agentes (vehículos, detectores, semáforos y controladores)
# con AgentPy y Unity solo los dibuja. Estrategia "pull en red", como en clase:
#   1. Unity manda un POST pidiendo el siguiente paso.
#   2. Python avanza el modelo un segundo (sim_step).
#   3. Python responde en JSON con cada vehículo y cada semáforo.
#   4. Unity crea, mueve o quita los coches según lo que llegó.
# El servidor está basado en tc2008B_server.py (visto en clase).
#
# Corren DOS modelos con las mismas llegadas: tiempos fijos (arriba en Unity)
# y la política adaptativa que se elija en Unity (abajo).
#
# Unity también dice qué modelo de semáforos usar (botón F):
#   fases = 2 -> simulacion.py         (NS / EO, el modelo del equipo)
#   fases = 4 -> simulacion_4fases.py  (un verde por acceso, con vueltas y carriles)

from http.server import BaseHTTPRequestHandler, HTTPServer
import logging
import json

import os

import numpy as np

import simulacion
import simulacion_4fases
import aprendizaje

MODELOS = {2: simulacion, 4: simulacion_4fases}
# cada modelo tiene su propia tabla Q (su estado no significa lo mismo)
TABLA_Q_4FASES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "resultados", "q_tabla_4fases.json")


def tabla_q(fases):
    if fases == 2:
        return aprendizaje.cargar()
    with open(TABLA_Q_4FASES) as f:
        return np.array(json.load(f)["q"])

PUERTO = 8585

# nombre que manda Unity -> nombre del escenario en simulacion.py
NOMBRES = {"baja": "Baja", "media": "Media", "alta": "Alta",
           "alta_balanceada": "Alta balanceada", "guion_semex": "Guion SEMEX"}


# ----------------------------------------------------------------------------
# 1. Crear un modelo y avanzarlo paso a paso
# ----------------------------------------------------------------------------

def crear_modelo(escenario, politica, fases=2):
    """Crea el corredor con sus agentes (del modelo de 2 o 4 fases) y lo deja listo en t = 0."""
    sim = MODELOS[fases]
    nombre = NOMBRES[escenario]
    if nombre == "Guion SEMEX":
        parametros = dict(sim.PARAMETROS, **sim.PARAMETROS_GUION, demanda=sim.GUION)
    else:
        parametros = dict(sim.PARAMETROS, demanda=sim.ESCENARIOS[nombre])
    parametros["politica"] = politica
    parametros["seed"] = 0
    parametros["grabar"] = float("inf")     # que guarde el estado de cada segundo
    if politica == "qlearning":
        parametros["q_tabla"] = tabla_q(fases)
    parametros["steps"] = int((parametros["calentamiento"] + parametros["duracion"]) / parametros["dt"])

    modelo = sim.Corredor(parametros)
    modelo.sim_setup()
    modelo.escenario = nombre
    modelo.sim = sim
    return modelo


def avanzar(modelo):
    """Avanza el modelo un segundo y regresa el estado de ese segundo."""
    antes = len(modelo.cuadros)
    while len(modelo.cuadros) == antes and modelo.running:
        modelo.sim_step()
    if len(modelo.cuadros) == antes:        # ya se acabó la hora
        return None
    return modelo.cuadros.pop()


def estado(modelo, cuadros):
    """Lo que se le manda a Unity de un modelo: datos del corredor + los segundos nuevos."""
    p = modelo.p
    sim = modelo.sim
    demanda = p.demanda
    if modelo.escenario == "Guion SEMEX":
        demanda = [d[1][1] for d in demanda]
    datos = {
        "escenario": modelo.escenario,
        "politica": p.politica,
        "nombre_politica": sim.POLITICAS[p.politica],
        "n_cruces": modelo.n,
        "separacion": modelo.fin_ruta,
        "desfase": p.desfase,
        "permanencia": p.permanencia,
        "cruces": sim.CRUCES[:modelo.n],
        "accesos": sim.ACCESOS,
        "calles": [sim.CALLES[c][a] for c in range(modelo.n) for a in sim.ACCESOS],
        "demanda": [round(demanda[c].get(a, 0)) if sim.viene_de(c, a, modelo.n) is None else -1
                    for c in range(modelo.n) for a in sim.ACCESOS],
        "largo_entrada": p.largo_entrada,
        "ancho_cruce": p.ancho_cruce,
        "largo_salida": p.largo_salida,
        "largo_veh": p.largo_veh,
        "pos_detector": p.pos_detector,
        "largo_detector": p.largo_detector,
        "cuadros": cuadros,
    }
    if hasattr(modelo, "n_carriles"):    # solo el modelo de 4 fases tiene carriles por acceso
        datos["carriles"] = [modelo.n_carriles[(c, a)][0] for c in range(modelo.n) for a in sim.ACCESOS]
    return datos


# ----------------------------------------------------------------------------
# 2. Servidor (basado en tc2008B_server.py)
# ----------------------------------------------------------------------------

modelos = {"fija": None, "adaptativa": None, "escenario": None, "politica": None, "fases": None}


def paso_de_simulacion(peticion):
    """Recibe lo que mandó Unity y regresa la respuesta (diccionarios)."""
    escenario = peticion.get("escenario", "alta")
    politica = peticion.get("politica", "mixta")
    cuantos = max(1, min(int(peticion.get("cuantos", 1)), 30))
    fases = 4 if int(peticion.get("fases", 2)) == 4 else 2

    # primer paso, o cambiaron el escenario, la política o el modelo en Unity: modelos nuevos
    nuevo = (peticion.get("paso", 0) == 0 or escenario != modelos["escenario"]
             or politica != modelos["politica"] or fases != modelos["fases"])
    if nuevo:
        modelos["fija"] = crear_modelo(escenario, "fija", fases)
        modelos["adaptativa"] = crear_modelo(escenario, politica, fases)
        modelos["escenario"] = escenario
        modelos["politica"] = politica
        modelos["fases"] = fases
        logging.info("Modelos nuevos (%d fases): %s, fija vs %s", fases, NOMBRES[escenario], politica)

    fija, adaptativa = [], []
    for _ in range(cuantos):
        a = avanzar(modelos["fija"])
        b = avanzar(modelos["adaptativa"])
        if a is None or b is None:
            break
        fija.append(a)
        adaptativa.append(b)

    return {
        "paso": int(modelos["fija"].tiempo),
        "fin": len(fija) == 0,
        "fija": estado(modelos["fija"], fija),
        "adaptativa": estado(modelos["adaptativa"], adaptativa),
    }


class Server(BaseHTTPRequestHandler):

    def _set_response(self):
        self.send_response(200)
        self.send_header('Content-type', 'application/json')
        self.end_headers()

    def do_GET(self):
        self._set_response()
        self.wfile.write("Servidor del Reto SEMEX funcionando".encode('utf-8'))

    def do_POST(self):
        content_length = int(self.headers['Content-Length'])
        post_data = json.loads(self.rfile.read(content_length))

        respuesta = paso_de_simulacion(post_data)
        texto = json.dumps(respuesta, ensure_ascii=False)

        self._set_response()
        self.wfile.write(texto.encode('utf-8'))

        # cada minuto de simulación, un renglón para ver que sigue vivo
        if respuesta["paso"] % 60 == 0 and not respuesta["fin"]:
            ultimo = respuesta["fija"]["cuadros"][-1]
            logging.info("t = %4d s   vehículos (fija) = %3d   Unity pidió: %s",
                         respuesta["paso"], len(ultimo["ids"]), json.dumps(post_data))

    def log_message(self, format, *args):
        # para que solo salgan nuestros mensajes
        pass


def run(server_class=HTTPServer, handler_class=Server, port=PUERTO):
    logging.basicConfig(level=logging.INFO, format="%(message)s")
    server_address = ('', port)
    httpd = server_class(server_address, handler_class)
    logging.info("Servidor del Reto SEMEX en el puerto %d. Dale Play en Unity.", port)
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:   # Ctrl + C para detenerlo
        pass
    httpd.server_close()
    logging.info("Servidor detenido.")


if __name__ == '__main__':
    run()
