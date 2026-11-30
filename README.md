# Reto SEMEX · Corredor García Roel con control semafórico adaptativo

**TC2008B.306 · Modelación de sistemas multiagentes con gráficas computacionales · Tec de Monterrey**
Socio formador: SEMEX · Marcelo Guillé Martínez (A01723485)

Simulamos **tres intersecciones en línea sobre Av. García Roel** (Monterrey) con los aforos reales de SEMEX:

| | Intersección | Cruce |
|---|---|---|
| A | Int. 02 | García Roel × Junco de la Vega |
| B | Int. 03 | García Roel × Ahuehuetes / Los Nogales |
| C | Int. 04 | García Roel × Jesús Cantú Leal / Ricardo Covarrubias |

Lo que una intersección desfoga por García Roel le llega a la siguiente, como pidió Rodolfo Betanzos (SEMEX) en la sesión del 10 de noviembre: *"desfogo la A, y cómo trato ahora la intersección B con lo que me está llegando de A"*.

La simulación compara una política de **tiempos fijos** contra **tres políticas adaptativas**:

- **B. Actuada:** usa reglas con el indicador de demanda; decide en cada paso.
- **C. Split coordinado (nuestra propuesta, heurística):** ciclo fijo de 80 s con desfase de 40 s entre intersecciones, permanencia mínima de 5 min, cambia el reparto solo si una fase rebasa el umbral, y cada controlador usa el **aviso** del vecino (lo que le va a mandar).
- **D. Q-Learning (aprendizaje):** aprende con recompensas y castigos; los 3 controladores comparten la tabla Q.
- **B'. Actuada con permanencia:** la misma regla de B, pero ya que decide mantiene esos verdes 2 ciclos completos antes de volver a evaluar (lo que pidió SEMEX en la revisión del avance).

La lógica de los agentes corre en Python (AgentPy) y Unity los dibuja en 3D: arriba la política fija y abajo la adaptativa, con las mismas llegadas.

**Conexión Python ↔ Unity (como en clase, pull en red):** `python/agent.py` crea los agentes y prende un servidor en `localhost:8585` (basado en `tc2008B_server.py`). En Unity, `AgentController.cs` le pide un paso con un `POST`, Python avanza el modelo un segundo y responde en JSON, y Unity crea, mueve o quita los coches (prefab `Assets/Prefabs/Coche.prefab`) y cambia los semáforos (prefab `Semaforo.prefab`). Si `agent.py` no está corriendo, Unity usa los replays guardados en `StreamingAssets`.

```bash
cd python && python agent.py      # 1. prender el backend (VS Code)
# 2. en Unity: abrir Assets/Scenes/Interseccion.unity y dar Play
```

El entorno de la escena es el del Tec alrededor del corredor: CIAP, Residencias III, E1, Estadio Borregos, Centro Deportivo, Wellness Center y Parque Central (`Assets/Scripts/EntornoTec.cs`).

![Unity](docs/capturas/unity_alta.png)

## Para el equipo (empieza aquí)

**Equipo:** Marcelo Guillé, Bruno, Christopher Evans, Daniel Mendoza y Mauricio.

**Qué es:** simulación multiagente (Python + AgentPy) de 3 semáforos coordinados sobre Av. García Roel con los aforos de SEMEX, y su visualización en 3D en Unity.

**Correr la simulación**
- En Colab: sube `python/Reto_SEMEX_Corredor_COMPLETO.ipynb` (trae todo el código en celdas) y dale *Ejecutar todo*.
- En tu compu: ver [Instalación](#instalación-desde-cero) y luego `cd python && python -m pytest -q && python experimentos.py --rapido`.

**Abrir Unity:** instala **Unity 6000.6.8f1** en Unity Hub → *Add project from disk* → `unity/InterseccionSEMEX` → abre `Assets/Scenes/Interseccion.unity` → Play. La primera vez tarda (Unity regenera `Library/`, que no se sube).
Los replays de las corridas ya vienen en `Assets/StreamingAssets/`.

**Cómo colaborar**
1. Acepta la invitación que te llega por correo / en github.com/notifications.
2. `git clone <url-del-repo>` (una sola vez).
3. Antes de trabajar: `git checkout main && git pull`.
4. Crea tu rama: `git checkout -b tu-nombre/lo-que-haces`.
5. `git add .` → `git commit -m "qué cambiaste"` → `git push -u origin tu-nombre/lo-que-haces`.
6. En GitHub abre un **Pull Request** hacia `main`; alguien más lo revisa y le da *Merge*.

Reglas: no trabajen directo en `main`; en Unity no editen la misma escena dos personas a la vez (avisen en el grupo); no suban `Library/`, `Build/` ni videos de más de 50 MB.

## Estructura

```
python/
  agent.py            backend: crea los agentes y prende el servidor al que se conecta Unity
  simulacion.py       modelo: Vehiculo, Detector, Semaforo, Controlador, Corredor + políticas + métricas
  aprendizaje.py      entrena la política D (Q-Learning) y guarda la tabla Q
  experimentos.py     escenarios × políticas × semillas, gráficas, sensibilidad, replays JSON para Unity
  test_simulacion.py  pruebas de seguridad (sin conflictos, g_min ≤ g ≤ g_max, mismas llegadas, ...)
  Reto_SEMEX_Corredor.ipynb  recorrido del modelo paso a paso (para Colab / Jupyter)
  requirements.txt
resultados/           CSV, gráficas PNG, tabla Q, bitácoras de eventos del controlador, replays JSON
unity/InterseccionSEMEX/      proyecto de Unity 6 (escena Assets/Scenes/Interseccion.unity, scripts Corredor3D y DemoSEMEX)
unity/InterseccionSEMEX.unitypackage
docs/                 diagramas (clases, protocolos, estados), reporte técnico, presentación, capturas
material/             aforos SEMEX de 15 min y croquis (datos de entrada)
```

## Instalación desde cero

Requisitos: Python 3.10 o más nuevo, y Unity **6000.6.8f1** instalado con Unity Hub.

```bash
git clone <url-del-repo> reto-semex && cd reto-semex
python3 -m venv .venv
source .venv/bin/activate          # en Windows: .venv\Scripts\activate
pip install -r python/requirements.txt
```

## Ejecución

### 1. Simulación y experimentos (Python)

```bash
cd python
python -m pytest test_simulacion.py -q   # 12 pruebas de seguridad, coordinación y políticas
python aprendizaje.py                    # entrena Q-Learning en el corredor (~4 min), deja resultados/q_tabla.json
python experimentos.py                   # todo el análisis (~15 min con 8 núcleos)
python experimentos.py --rapido          # versión con 3 semillas
```

`experimentos.py` deja en `resultados/` lo siguiente:

- `corridas.csv`: una fila por corrida.
- `resumen.csv`: media y desviación por escenario y política.
- `mejoras.csv`: % de mejora contra la política fija (en el corredor y en cada intersección).
- `coordinacion.csv`: split con aviso contra split sin aviso.
- `espera_por_interseccion.png`: lo que se desfoga en A le llega a B y C.
- `guion_semex.png`, `guion.csv`, `eventos_guion_*.csv`: la demo que pidió SEMEX (normal → sube → baja).
- `espera.png`, `fila_promedio.png`, `fila_maxima.png`, `throughput.png`, `recorrido.png`.
- `tiempo_media.png` y `tiempo_alta.png`: fila y verde de García Roel en el tiempo.
- `curva_demanda.png`: espera contra la demanda.
- `sensibilidad.png`: permanencia, umbral D_split, desfase, g_max y brecha.
- `eventos_*.csv`: bitácora de decisiones del controlador.
- `replays/*.json`: una corrida de 30 min por escenario (incluido el guion) y política, que se copia sola a `unity/InterseccionSEMEX/Assets/StreamingAssets/`.

Para correr una sola simulación desde Python:

```python
import simulacion as sim
m = sim.correr(dict(sim.PARAMETROS, politica="split", demanda=sim.ESCENARIOS["Alta"], seed=0))
print(sim.metricas(m))          # W_prom del corredor y W_A, W_B, W_C por intersección

# una sola intersección (la Int. 02): pasa un dict en lugar de la lista
m = sim.correr(dict(sim.PARAMETROS, politica="split", demanda=sim.ESCENARIOS["Alta"][0], seed=0))
```

### 2. Visualización (Unity)

**Opción A: app compilada (macOS).** La app (`unity/Build/`) no se sube al repo; se genera con el comando de abajo. Si macOS la bloquea por no estar firmada, usa clic derecho → Abrir.

**Opción B: Editor.** En Unity Hub elige *Add project from disk*, selecciona `unity/InterseccionSEMEX`, abre `Assets/Scenes/Interseccion.unity` y presiona Play.
Si la escena no existe, el menú **SEMEX → 1. Construir escena** la crea.

**Opción C: Unity Package.** En un proyecto 3D nuevo usa *Assets → Import Package → Custom Package*, elige `unity/InterseccionSEMEX.unitypackage`, abre la escena `Interseccion` y presiona Play.

También se puede armar todo sin clics (escena, paquete y app):

```bash
/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity -batchmode -quit \
  -projectPath unity/InterseccionSEMEX -executeMethod ConstruirEscena.Todo -logFile unity/build.log
```

Controles en la simulación:

| Tecla | Acción |
|---|---|
| 1 · 2 · 3 · 4 · 5 | escenario baja · media · alta (pico real) · alta balanceada · guion SEMEX |
| Q · W · E | política de abajo: B actuada · C split coordinado · D Q-Learning |
| Tab | intersección en foco (A, B, C): su tabla de detectores y las vistas cercanas |
| Espacio | pausa |
| + / − | velocidad ×1, ×2, ×5, ×10, ×20 |
| ← / → | regresar / adelantar 60 s |
| V | cambiar vista (corredor, cenital, intersección en foco, nivel de calle) |
| rueda del mouse | zoom |
| R | reiniciar |

En la pantalla se ve lo siguiente:

- **Coches:** el color de la carrocería indica el acceso. La luz del techo indica el estado (verde circulando, amarillo desacelerando, rojo detenido por el semáforo, naranja esperando al de enfrente, azul cruzando). Las luces de freno se encienden al frenar.
- **Semáforos:** tienen verde, verde intermitente, amarillo y rojo.
- **Detectores:** el rectángulo se ilumina cuando está ocupado.
- **Cada banda (fija arriba, adaptativa abajo):**
  - una fila por intersección: fase, plan NS/EO, fila, aviso del vecino, decisión con su motivo y los segundos que faltan para cumplir la permanencia;
  - detectores de la intersección en foco: volumen, ocupación, fila e indicador D;
  - espera promedio, vehículos que salieron y fila total;
  - gráfica de la fila de los últimos 5 min, apilada por intersección;
  - coches dibujados tras el *View Frustum Culling*.
- **Arriba a la derecha:** espera de la fija contra la adaptativa y su % de mejora.

## Modelo multiagente

| Agente | Tipo | Percibe | Decide / hace |
|---|---|---|---|
| Vehículo | reactivo basado en modelos (IDM) | líder (distancia y velocidad), color de su semáforo, distancia a la línea, cruce ocupado, lugar al otro lado del cruce (no lo bloquea) | acelera, frena, se detiene, pasa a la siguiente intersección o sale. Estado: circulando, desacelerando, detenido, esperando o cruzando |
| Detector | sensor | vehículos en su zona de 5 m (a 30 m de la línea), fila del carril y salidas por la línea de alto | manda a su controlador `INFORM {V veh/h, O %, Q, espera, brecha, V_sal}` |
| Semáforo | actuador | orden del controlador | muestra el color, que los vehículos perciben |
| Controlador (uno por intersección) | deliberativo con reglas (B, C) o que aprende (D) | mensajes de sus 4 detectores y el aviso de sus vecinos | decide cuándo termina cada verde; siempre respeta verde intermitente, amarillo y todo rojo, y g_min ≤ g ≤ g_max; le avisa al vecino `AVISO {V_sal, Q, D}` |

Las interacciones son de tres tipos:

- **Comunicación explícita:** detector → controlador, controlador → semáforo y controlador → controlador vecino (aviso).
- **Percepción del entorno:** vehículo → semáforo y vehículo → líder.
- **Interacción indirecta:** el vehículo cambia su posición, eso cambia lo que miden los detectores y eso cambia lo que decide el controlador. Lo que A deja pasar se vuelve la demanda de B.

Los diagramas están en `docs/diagramas/` (en formato `.mmd` y `.png`).

### Políticas

- **A. Tiempos fijos:** ciclo de 80 s = 34 verde (incluye 3 de intermitente) + 3 amarillo + 3 todo rojo, por cada fase. El verde de García Roel de cada intersección empieza 40 s después que el de la anterior (desfase elegido con un barrido de 0 a 70 s).
- **B. Actuada:** usa el indicador de demanda `D_i = w_q·Q/Q_ref + w_o·O/100 + w_v·V/V_ref` del acceso más cargado de cada fase. Se revisa cada 0.5 s con estas reglas, en orden:
  1. Si `g < g_min`, mantener.
  2. Si `g ≥ g_max`, terminar.
  3. Si las dos fases tienen demanda baja, seguir el plan base (así no cambia nada con poco tráfico).
  4. Si la otra fase espera y la mía ya se desfogó (demanda baja o brecha ≥ 3 s), terminar.
  5. Si mi demanda es alta, extender.
  6. Si no, comparar las dos demandas.
- **C. Split coordinado:** el ciclo de 80 s y el desfase no cambian (así las intersecciones siguen sincronizadas). Cada 300 s (la permanencia mínima que pidió SEMEX) calcula la demanda promedio de cada fase, donde el acceso que viene de otra intersección usa `max(D propio, D_aviso)`:
  1. Las dos fases con D < 1.0 → plan base (con poco tráfico no cambia nada).
  2. Ninguna fase con D ≥ 1.5 y el plan no es el base → le regresa hasta 10 s a la otra fase.
  3. Ninguna fase rebasa `D_split` = 2.5 → mantiene.
  4. Si no, mueve hasta 10 s hacia el reparto proporcional a la demanda (el verde que le quita a una fase se lo da a la otra); si ya está a menos de 6 s, mantiene.

  `D_aviso = w_v·V_sal/V_ref + w_q·Q/Q_ref`: lo que la vecina está desfogando hacia esta intersección más lo que todavía tiene formado.
- **D. Q-Learning:** es un MDP:
  - **estado** = (eje en verde, nivel de fila propia, nivel de fila del otro eje, tiempo de verde);
  - **acciones** = mantener o terminar;
  - **recompensa** = −0.02 por segundo-vehículo de espera − 0.2 por cada cambio de fase;
  - **actualización** = `Q ← Q + α[r + γ^τ·max Q(s') − Q]`, con τ = tiempo real entre decisiones (semi-MDP).

  Un escudo de seguridad impone g_min y g_max. Se entrena con 150 episodios del corredor con demanda al azar; los 3 controladores comparten la tabla y la actualizan con su propia experiencia. Las semillas de entrenamiento son distintas a las de evaluación.

### Escenarios (aforos SEMEX, veh/h)

| Escenario | A Norte | A Sur | A Oeste | B Norte | B Sur | C Norte | C Sur | C Este | Justificación |
|---|---|---|---|---|---|---|---|---|---|
| Baja | 113 | 60 | 218 | 66 | 39 | 287 | 160 | 305 | intervalo de 15 min más bajo de cada intersección × 4 |
| Media | 336 | 179 | 649 | 113 | 66 | 446 | 249 | 474 | hora promedio de mañana, mediodía y tarde |
| Alta | 381 | 258 | 968 | 133 | 48 | 458 | 308 | 410 | hora pico de la tarde (17:30–18:30), desbalanceada |
| Alta balanceada | 513 | 513 | 513 | 513 | 513 | 513 | 513 | 513 | todos los accesos iguales (control) |

Los accesos de García Roel que vienen de otra intersección (Oeste de B y C, Este de A y B) no tienen llegadas propias: les llega lo que desfoga la vecina. Sirve para validar el modelo: en Media, A manda unos 649 veh/h hacia el este y los aforos de SEMEX miden 640 en B y 648 en C.

**Guion SEMEX** (30 min, permanencia 160 s): 0–10 min tráfico bajo, 10–20 min García Roel sube a 1,050 veh/h en A y 600 veh/h en C, 20–30 min vuelve a bajar. Es la demo que pidió Rodolfo: con tráfico normal no hay cambios, al subir el volumen se alarga el verde (primero en A, luego en B y C) y al bajar se le regresa el tiempo a las secundarias.

Cada combinación de escenario y política se corre con 10 semillas (0–9). Las llegadas de Poisson dependen solo de la semilla, así que las cuatro políticas reciben exactamente los mismos vehículos. Cada corrida dura 1 h de medición más 5 min de calentamiento.

### Métricas

- `W_prom`: espera en todo el corredor de los vehículos que llegaron después del calentamiento y terminaron.
- `W_A`, `W_B`, `W_C`: espera en cada intersección de los que pasaron por ella.
- `W_todos`: incluye a los que siguen adentro o esperando afuera.
- `Q_prom` y `Q_max`: fila total de los 12 accesos.
- `throughput`: veh/h que salen del corredor.
- `T_recorrido`: tiempo de recorrido.
- % de mejora contra la política fija.

Revisiones de seguridad que hace cada corrida:

- `conflictos`: veces que hubo vehículos de los dos ejes dentro de un cruce. Siempre 0.
- `encimados`: veces que dos vehículos se encimaron. Siempre 0.

## Resultados

Ver `resultados/mejoras.csv` y el reporte técnico en `docs/`.

## Parámetros configurables

Todos están en `PARAMETROS`, en `python/simulacion.py`, con su unidad y para qué sirven:

- tasas de llegada (`demanda`);
- número de intersecciones (`n_cruces`);
- ciclo y verdes (`verde_fijo`, `g_min`, `g_max`, `intermitente`, `amarillo`, `todo_rojo`);
- coordinación (`desfase`, `coordinar`);
- capacidad del carril (`largo_entrada` y `largo_veh`);
- detectores (`pos_detector`, `largo_detector`, `ventana`);
- políticas adaptativas (`w_q`, `w_o`, `w_v`, `D_bajo`, `D_alto`, `brecha`, `permanencia`, `paso_split`, `D_split`, `tolerancia_split`);
- Q-Learning (`alpha_rl`, `gamma_rl`, `castigo_espera`, `castigo_cambio`);
- duración de la simulación (`duracion`, `calentamiento`, `dt`).
