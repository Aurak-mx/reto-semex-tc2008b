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

**Caso base:** tiempos fijos con 4 fases por cruce, una por acceso (Oeste → Este → Norte → Sur), como funcionan los semáforos del corredor. Como no tenemos los tiempos reales, el plan se calcula con el método de Webster con los aforos de la hora pico: ciclo de 150 s en los 3 cruces (para conservar la onda verde) y cada cruce reparte su verde según su demanda; García Roel hacia el este recibe el verde más largo.

**Nuestra propuesta: política mixta.** Cada cruce trabaja con los tiempos fijos mientras no hay pico. Cuando una calle llega a una demanda D ≥ 2.0 por carril (promedio del último minuto) y la otra calle tiene menos de la mitad, ese cruce pasa a la actuada (B) y ajusta cada verde con los sensores. Regresa a los tiempos fijos cuando las dos calles bajan de D = 0.7, y como mínimo se queda 2 min en modo pico.

Contra ella comparamos también estas políticas:

- **B. Actuada:** usa reglas con el indicador de demanda y decide en cada paso, haya pico o no.
- **B'. Actuada con permanencia:** la misma regla de B, pero sostiene su decisión 2 ciclos completos (lo que pidió SEMEX en la revisión del avance).
- **C. Split coordinado (heurística):** ciclo fijo de 80 s con desfase de 40 s. Cada 5 min reparte el verde según la demanda y usa el **aviso** del vecino.
- **D. Q-Learning (aprendizaje):** aprende con recompensas y castigos; los 3 controladores comparten la tabla Q.

La lógica de los agentes corre en Python (AgentPy) y Unity los dibuja en 3D: arriba la política fija y abajo la adaptativa (por defecto la mixta), con las mismas llegadas.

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
python -m pytest test_simulacion.py -q   # 14 pruebas de seguridad, coordinación y políticas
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
| Q · W · E | política de abajo: B actuada · C split coordinado · Mixta (propuesta, la que abre por defecto) |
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
  - una fila por intersección: fase, plan de verdes, fila, aviso del vecino, decisión con su motivo y los segundos que faltan para cumplir la permanencia;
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

- **A. Tiempos fijos:** 4 fases por cruce, una por acceso (Oeste → Este → Norte → Sur); cada fase = verde (incluye 3 s de intermitente) + 3 amarillo + 3 todo rojo. Los verdes salen del método de Webster con los aforos de la hora pico (ciclo común de 150 s). El primer verde de García Roel de cada intersección empieza `desfase` s después que el de la anterior. Con `fases = "por_eje"` y `plan_fijo = "igual"` se recupera el modelo anterior (2 fases de 34 s, ciclo de 80 s).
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
  - **estado** = (la fase en verde es de García Roel o de una transversal, nivel de fila propia, nivel de la fila más larga de las otras fases, tiempo de verde);
  - **acciones** = mantener o terminar;
  - **recompensa** = −0.02 por segundo-vehículo de espera − 0.2 por cada cambio de fase;
  - **actualización** = `Q ← Q + α[r + γ^τ·max Q(s') − Q]`, con τ = tiempo real entre decisiones (semi-MDP).

  Un escudo de seguridad impone g_min y g_max. Se entrena con 150 episodios del corredor con demanda al azar; los 3 controladores comparten la tabla y la actualizan con su propia experiencia. Las semillas de entrenamiento son distintas a las de evaluación.
- **Mixta (propuesta):** cada controlador arranca con los tiempos fijos (A) y cada 0.5 s revisa el promedio de D de cada eje en los últimos 60 s. Con 4 fases, el eje García Roel toma la D de su fase más cargada (Oeste o Este) y el eje transversal la de Norte o Sur:
  1. Si un eje tiene D ≥ `D_pico` (2.0) y el otro tiene ≤ `ratio_pico` × ese valor (0.5), entra a **modo pico** y usa las reglas de B.
  2. Si los dos ejes bajan de `D_fin_pico` (0.7) y ya pasaron `min_pico` (120 s) en modo pico, regresa a los tiempos fijos.

  Cada cruce decide por su cuenta, así que solo entra a modo pico el cruce que lo necesita. Los umbrales se recalibraron para el modelo de 4 fases: ahí D se mide por carril y en el pico vale ~2–2.5 (con el modelo de 2 fases y un carril se usaba 3.0 y 1.0). Con 2.0 y 0.7, en una primera semilla la mixta no sale peor que la fija en ningún escenario. Con este plan de Webster, en Baja algún cruce puede cargarse de un lado y entrar un rato a modo pico.

### Escenarios (aforos SEMEX, veh/h)

| Escenario | A Norte | A Sur | A Oeste | B Norte | B Sur | C Norte | C Sur | C Este | Justificación |
|---|---|---|---|---|---|---|---|---|---|
| Baja | 113 | 60 | 218 | 66 | 39 | 287 | 160 | 305 | intervalo de 15 min más bajo de cada intersección × 4 |
| Media | 336 | 179 | 649 | 113 | 66 | 446 | 249 | 474 | hora promedio de mañana, mediodía y tarde |
| Alta | 381 | 258 | 968 | 133 | 48 | 458 | 308 | 410 | hora pico de la tarde (17:30–18:30), desbalanceada |
| Alta balanceada | 513 | 513 | 513 | 513 | 513 | 513 | 513 | 513 | todos los accesos iguales (control) |

Los accesos de García Roel que vienen de otra intersección (Oeste de B y C, Este de A y B) no tienen llegadas propias: les llega lo que desfoga la vecina. Sirve para validar el modelo: en Media, A manda unos 649 veh/h hacia el este y los aforos de SEMEX miden 640 en B y 648 en C.

**Guion SEMEX** (30 min, permanencia 160 s): 0–10 min tráfico bajo, 10–20 min García Roel sube a 1,050 veh/h en A y 600 veh/h en C, 20–30 min vuelve a bajar. Es la demo que pidió Rodolfo: con tráfico normal no hay cambios, al subir el volumen se alarga el verde (primero en A, luego en B y C) y al bajar se le regresa el tiempo a las secundarias.

Cada combinación de escenario y política se corre con 10 semillas (0–9). Las llegadas de Poisson dependen solo de la semilla, así que todas las políticas reciben exactamente los mismos vehículos. Cada corrida dura 1 h de medición más 5 min de calentamiento.

### Métricas

- `W_prom`: espera en todo el corredor de los vehículos que llegaron después del calentamiento y terminaron.
- `W_A`, `W_B`, `W_C`: espera en cada intersección de los que pasaron por ella.
- `W_todos`: incluye a los que siguen adentro o esperando afuera.
- `Q_prom` y `Q_max`: fila total de los 12 accesos.
- `throughput`: veh/h que salen del corredor.
- `T_recorrido`: tiempo de recorrido.
- `pct_ciclos_cambian`: % de ciclos en que el verde de García Roel cambia más de 1 s contra el ciclo anterior (estabilidad del plan).
- `cambios_modo` y `min_pico`: cuántas veces la mixta entra o sale del modo pico, y cuántos minutos pasa en él.
- % de mejora contra la política fija.

Revisiones de seguridad que hace cada corrida:

- `conflictos`: veces que hubo vehículos de los dos ejes dentro de un cruce. Siempre 0.
- `encimados`: veces que dos vehículos se encimaron. Siempre 0.

## Resultados

**Caso base:** la política fija (4 fases por acceso, plan de Webster con ciclo de 150 s).
**Cómo se mide:** las 5 métricas del reto, en todo el corredor (los 3 cruces y las 12 calles). Es el promedio de 10 semillas con las mismas llegadas para todas las políticas, con 5 min de calentamiento y 1 h de medición. La espera (`W_prom`) solo cuenta los coches que terminaron su recorrido. La que incluye a los que siguen adentro es `W_todos` y está en `resultados/resumen.csv`. Mejora = (fija − mixta) / fija; en el throughput, más es mejor.

| Métrica | Escenario | Fija (caso base) | Mixta (propuesta) | Mejora |
|---|---|---:|---:|---:|
| Espera promedio por coche (s) | Baja | 19.8 | 19.8 | 0.0 % |
| Espera promedio por coche (s) | Media | 27.8 | 27.0 | +2.7 % |
| Espera promedio por coche (s) | Alta | 161.9 | 79.5 | +50.9 % |
| Espera promedio por coche (s) | Alta balanceada | 21.5 | 21.5 | 0.0 % |
| Fila promedio (coches) | Baja | 6.9 | 6.9 | 0.0 % |
| Fila promedio (coches) | Media | 19.4 | 18.8 | +2.7 % |
| Fila promedio (coches) | Alta | 170.4 | 69.7 | +59.1 % |
| Fila promedio (coches) | Alta balanceada | 24.4 | 24.4 | 0.0 % |
| Fila máxima (coches) | Baja | 25.8 | 25.8 | 0.0 % |
| Fila máxima (coches) | Media | 50.8 | 48.7 | +4.1 % |
| Fila máxima (coches) | Alta | 323.9 | 127.3 | +60.7 % |
| Fila máxima (coches) | Alta balanceada | 57.7 | 57.7 | 0.0 % |
| Throughput (coches/h) | Baja | 1,246.9 | 1,246.9 | 0.0 % |
| Throughput (coches/h) | Media | 2,497.7 | 2,497.1 | 0.0 % |
| Throughput (coches/h) | Alta | 2,676.9 | 2,874.7 | +7.4 % |
| Throughput (coches/h) | Alta balanceada | 4,092.6 | 4,091.8 | 0.0 % |
| Tiempo de recorrido (s) | Baja | 69.6 | 69.6 | 0.0 % |
| Tiempo de recorrido (s) | Media | 83.9 | 82.7 | +1.4 % |
| Tiempo de recorrido (s) | Alta | 217.2 | 148.2 | +31.8 % |
| Tiempo de recorrido (s) | Alta balanceada | 65.7 | 65.7 | +0.1 % |

En Baja y en la Alta balanceada nunca hay pico, así que la mixta da exactamente lo mismo que la fija. En Media un cruce entra a modo pico de vez en cuando; en promedio mejora 3 %, pero en 3 de 10 semillas queda un poco arriba de la fija. En la hora pico real (Alta) la espera baja a la mitad: casi todo el pico está en A (Int. 02), que pasa de 233 s a 76 s. B y C suben (8 → 19 s y 12 → 28 s) porque ahora les llegan más coches desde A.

Espera promedio por coche en el corredor (s), todas las políticas, con la misma medida:

| Política | Baja | Media | Alta | Alta balanceada |
|---|---:|---:|---:|---:|
| Fija | 19.8 | 27.8 | 161.9 | 21.5 |
| C. Split | 19.8 | 26.8 | 121.3 | 21.5 |
| B. Actuada | 19.4 | 24.6 | 60.0 | 26.7 |
| B'. Actuada con permanencia | 21.7 | 44.0 | 93.2 | 42.6 |
| D. Q-Learning | 18.0 | 31.9 | 78.2 | 40.9 |
| Mixta (propuesta) | 19.8 | 27.0 | 79.5 | 21.5 |

B pura espera menos que la mixta en Alta, pero cambia los verdes en casi la mitad de los ciclos aunque no haya pico, y en la Alta balanceada sale 24 % peor que la fija. La mixta nunca sale peor que la fija en promedio. Los CSV completos (con desviación estándar y por intersección) están en `resultados/`: `corridas.csv`, `resumen.csv` y `mejoras.csv`.

## Limitaciones

- Los umbrales de pico (`D_pico` = 2.0, `D_fin_pico` = 0.7) se calibraron con corridas de la simulación. Habría que validarlos con datos reales de los sensores.
- En Media la mixta mejora 3 % en promedio, pero en 3 de las 10 semillas queda un poco peor que la fija.
- En la hora pico, B y C esperan más que con la fija (8 → 19 s y 12 → 28 s), porque ahora les llegan los coches que antes se quedaban atorados en A.
- Las vueltas siguen las proporciones de los aforos y cada calle tiene sus carriles reales, pero no modelamos peatones. Las llegadas son de Poisson con tasa fija dentro de cada escenario.
- No tenemos los tiempos reales de los semáforos: el plan fijo se calcula con Webster.
- No simulamos fallas de sensores.

## Parámetros configurables

Todos están en `PARAMETROS`, en `python/simulacion.py`, con su unidad y para qué sirven:

- tasas de llegada (`demanda`);
- número de intersecciones (`n_cruces`);
- ciclo y verdes (`verde_fijo`, `g_min`, `g_max`, `intermitente`, `amarillo`, `todo_rojo`);
- coordinación (`desfase`, `coordinar`);
- capacidad del carril (`largo_entrada` y `largo_veh`);
- detectores (`pos_detector`, `largo_detector`, `ventana`);
- políticas adaptativas (`w_q`, `w_o`, `w_v`, `D_bajo`, `D_alto`, `brecha`, `permanencia`, `paso_split`, `D_split`, `tolerancia_split`);
- fases y plan fijo (`fases`, `plan_fijo`, `saturacion`), vueltas y carriles (`giros`, `carriles`, `v_giro`);
- política mixta (`D_pico` = 2.0, `ratio_pico` = 0.5, `D_fin_pico` = 0.7, `min_pico` = 120 s, `ventana_pico` = 60 s);
- Q-Learning (`alpha_rl`, `gamma_rl`, `castigo_espera`, `castigo_cambio`);
- duración de la simulación (`duracion`, `calentamiento`, `dt`).
