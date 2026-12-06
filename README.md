# Reto SEMEX · Control semafórico mixto en el corredor García Roel

**TC2008B.306 · Modelación de sistemas multiagentes con gráficas computacionales · Tecnológico de Monterrey, Campus Monterrey**
Socio formador: **SEMEX** · Profesores: Raúl V. Ramírez Velarde y Alfredo Alan Flores Saldivar · Diciembre de 2026

**Equipo 2**

Marcelo Guillé Martínez · Bruno Chavana · Christopher Evans · Francisco Daniel Mendoza Melo · Mauricio Sánchez

## Entregables

| | Archivo |
|---|---|
| Reporte final (PDF, 10 páginas) | [`docs/reporte_final/Equipo02_SEMEX_ReporteFinal.pdf`](docs/reporte_final/Equipo02_SEMEX_ReporteFinal.pdf) |
| Presentación final ante SEMEX | [`Equipo02_SEMEX_Presentacion.pdf`](docs/presentacion/Equipo02_SEMEX_Presentacion.pdf) |
| Video de la simulación en Unity (hora pico, fija contra mixta) | [`docs/video/Video_Unity_SEMEX.mp4`](docs/video/Video_Unity_SEMEX.mp4) |
| Video de instalación y ejecución | [`docs/video/Reto_SEMEX_instalacion_y_ejecucion.mp4`](docs/video/Reto_SEMEX_instalacion_y_ejecucion.mp4) |
| Notebook completo (todo el código en celdas, con el 2D y la comparación con Unity) | [`python/Reto_SEMEX_Corredor_COMPLETO.ipynb`](python/Reto_SEMEX_Corredor_COMPLETO.ipynb) · [![Abrir en Colab](https://colab.research.google.com/assets/colab-badge.svg)](https://colab.research.google.com/github/Aurak-mx/reto-semex-tc2008b/blob/main/python/Reto_SEMEX_Corredor_COMPLETO.ipynb) |
| Unity Package | [`unity/InterseccionSEMEX.unitypackage`](unity/InterseccionSEMEX.unitypackage) |
| Resultados (CSV, gráficas, tabla Q, bitácoras) | [`resultados/`](resultados/) |

## Descripción

Simulamos **tres intersecciones en línea sobre Av. García Roel** (Monterrey) con los aforos reales de SEMEX:

| | Intersección | Cruce |
|---|---|---|
| A | Int. 02 | García Roel × Junco de la Vega |
| B | Int. 03 | García Roel × Ahuehuetes / Los Nogales |
| C | Int. 04 | García Roel × Jesús Cantú Leal / Ricardo Covarrubias |

Lo que una intersección desfoga por García Roel le llega a la siguiente, como pidió Rodolfo Betanzos (SEMEX) en la sesión del 10 de noviembre: *"desfogo la A, y cómo trato ahora la intersección B con lo que me está llegando de A"*.

**Caso base:** los tiempos fijos de hoy (ciclo de 80 s, 34 s de verde por eje, desfase de 40 s entre cruces).

**Nuestra propuesta: política mixta.** Cada cruce trabaja con los tiempos fijos mientras no hay pico. Cuando una calle llega a una demanda D ≥ 3.0 (promedio del último minuto) y la otra calle tiene menos de la mitad, ese cruce pasa a la actuada (B) y ajusta cada verde con los sensores (entre 10 y 60 s). Regresa a los tiempos fijos cuando las dos calles bajan de D = 1.0, y como mínimo se queda 2 min en modo pico.

**Resultado principal (10 semillas, mismas llegadas para todas las políticas):** en la hora pico la espera promedio por coche baja de 161.9 s a 79.5 s (−51 %), la fila máxima baja 61 % y salen 7.4 % más coches por hora. Con demanda baja o balanceada la mixta no cambia ningún ciclo y queda igual que hoy.

Contra ella comparamos también estas políticas:

- **B. Actuada:** usa reglas con el indicador de demanda y decide en cada paso, haya pico o no.
- **B'. Actuada con permanencia:** la misma regla de B, pero sostiene su decisión 2 ciclos completos (lo que pidió SEMEX en la revisión del avance).
- **C. Split coordinado (heurística):** ciclo fijo de 80 s con desfase de 40 s. Cada 5 min reparte el verde según la demanda y usa el **aviso** del vecino.
- **D. Q-Learning (aprendizaje):** aprende con recompensas y castigos; los 3 controladores comparten la tabla Q.

La lógica de los agentes corre en Python (AgentPy) y Unity los dibuja en 3D: arriba la política fija y abajo la adaptativa (por defecto la mixta), con las mismas llegadas.

![Unity](docs/reporte_final/figuras/fig3_unity.png)

### Python decide, Unity dibuja

Unity no tiene lógica de decisión. Hay dos formas de conectarlo, con el mismo formato de datos:

- **En vivo (pull en red, como en clase):** `python/agent.py` crea los agentes y prende un servidor en `localhost:8585` (basado en `tc2008B_server.py`). En Unity, `AgentController.cs` le pide un paso con un `POST`, Python avanza el modelo un segundo y responde en JSON, y Unity crea, mueve o quita los coches (prefab `Assets/Prefabs/Coche.prefab`) y cambia los semáforos (prefab `Semaforo.prefab`).
- **Replays:** `python/experimentos.py` guarda cada corrida como un JSON con un cuadro por segundo en `unity/InterseccionSEMEX/Assets/StreamingAssets/`. Si `agent.py` no está corriendo, Unity usa esos archivos.

En la sección **4.1 del notebook completo** se corre la misma corrida que ve Unity (Alta, semilla 0), se compara cuadro por cuadro con `alta_mixta.json` de `StreamingAssets` (1,799 de 1,799 cuadros idénticos) y se anima en 2D: los coches se mueven igual que en el video.

El mismo replay que lee Unity, dibujado en 2D (hora pico, minutos 8 a 28; arriba tiempos fijos, abajo la mixta). Rojo = coche detenido, azul = avanzando; los puntos de cada cruce son los semáforos y el texto es la decisión de cada controlador:

![Corredor en 2D: tiempos fijos contra mixta](docs/img/corredor_2d_fija_vs_mixta.gif)

Para correrlo: [![Abrir en Colab](https://colab.research.google.com/assets/colab-badge.svg)](https://colab.research.google.com/github/Aurak-mx/reto-semex-tc2008b/blob/main/python/Reto_SEMEX_Corredor_COMPLETO.ipynb) → *Entorno de ejecución → Ejecutar todo*. El GIF se genera con `python docs/gif_2d.py`.

```bash
cd python && python agent.py      # 1. prender el backend
# 2. en Unity: abrir Assets/Scenes/Interseccion.unity y dar Play
```

El entorno de la escena es el del Tec alrededor del corredor: CIAP, Residencias III, E1, Estadio Borregos, Centro Deportivo, Wellness Center y Parque Central (`Assets/Scripts/EntornoTec.cs`).

## Estructura

```
python/
  agent.py            backend en vivo: crea los agentes y prende el servidor al que se conecta Unity
  simulacion.py       modelo: Vehiculo, Detector, Semaforo, Controlador, Corredor + políticas + métricas
  aprendizaje.py      entrena la política D (Q-Learning) y guarda la tabla Q
  experimentos.py     escenarios × políticas × semillas, gráficas, sensibilidad, replays JSON para Unity
  test_simulacion.py  pruebas de seguridad (sin conflictos, g_min ≤ g ≤ g_max, mismas llegadas, ...)
  Reto_SEMEX_Corredor_COMPLETO.ipynb  todo el código en celdas, con la animación 2D y la comparación con Unity
  Reto_SEMEX_Corredor.ipynb           recorrido del modelo paso a paso
  requirements.txt
resultados/           CSV, gráficas PNG, parámetros, tabla Q y bitácoras de eventos del controlador
unity/InterseccionSEMEX/      proyecto de Unity 6 (escena Assets/Scenes/Interseccion.unity)
unity/InterseccionSEMEX.unitypackage
docs/
  reporte_final/      reporte en PDF y Word, sus figuras y los scripts que lo generan
  presentacion/       presentación final ante SEMEX
  video/              video de la simulación y video de instalación
  diagramas/          clases, protocolos y estados (.mmd y .png)
  capturas/           capturas de Unity
  img/                GIF del corredor en 2D (fija contra mixta)
  como_decide_el_corredor.html   explicación interactiva de las reglas y los resultados
  hacer_colab_completo.py        arma el notebook completo a partir de simulacion.py
  gif_2d.py                      arma el GIF 2D con los mismos JSON que lee Unity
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
- **Mixta (propuesta):** cada controlador arranca con los tiempos fijos (A) y cada 0.5 s revisa el promedio de D de cada eje en los últimos 60 s:
  1. Si un eje tiene D ≥ `D_pico` (3.0) y el otro tiene ≤ `ratio_pico` × ese valor (0.5), entra a **modo pico** y usa las reglas de B.
  2. Si las dos fases bajan de `D_fin_pico` (1.0) y ya pasaron `min_pico` (120 s) en modo pico, regresa a los tiempos fijos.

  Cada cruce decide por su cuenta, así que solo entra a modo pico el cruce que lo necesita. El umbral 3.0 lo elegimos con estas mismas corridas: con 2.5 la espera en Alta baja más (70 s), pero la Alta balanceada empeora 8 %; con 3.0 ningún escenario sale peor que la fija en promedio.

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

**Caso base:** la política fija de hoy (ciclo de 80 s, 34 s de verde por eje, desfase de 40 s).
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

En Baja y en la Alta balanceada nunca hay pico, así que la mixta da exactamente lo mismo que la fija. En Media un cruce entra a modo pico de vez en cuando; en promedio mejora 3 %: en 4 semillas mejora, en 3 queda un poco arriba de la fija y en 3 da lo mismo. En la hora pico real (Alta) la espera baja a la mitad: casi todo el pico está en A (Int. 02), que pasa de 233 s a 76 s. B y C suben (8 → 19 s y 12 → 28 s) porque ahora les llegan más coches desde A.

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

- El umbral de pico `D_pico` = 3.0 lo elegimos con estas mismas corridas (con 2.5 gana más en Alta pero empeora la Alta balanceada). Habría que validarlo con datos reales de los sensores.
- En Media la mixta mejora 3 % en promedio, pero en 3 de las 10 semillas queda un poco peor que la fija (la diferencia está dentro de la variación entre semillas).
- En la hora pico, B y C esperan más que con la fija (8 → 19 s y 12 → 28 s), porque ahora les llegan los coches que antes se quedaban atorados en A.
- Cada acceso es un solo carril recto: no modelamos vueltas, varios carriles ni peatones. Las llegadas son de Poisson con tasa fija dentro de cada escenario.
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
- política mixta (`D_pico` = 3.0, `ratio_pico` = 0.5, `D_fin_pico` = 1.0, `min_pico` = 120 s, `ventana_pico` = 60 s);
- Q-Learning (`alpha_rl`, `gamma_rl`, `castigo_espera`, `castigo_cambio`);
- duración de la simulación (`duracion`, `calentamiento`, `dt`).

## Uso de inteligencia artificial

Se usó un asistente de IA generativa (Claude, de Anthropic) como apoyo en la programación y en la redacción del reporte. El equipo definió el modelo, las políticas y los experimentos, y revisó y validó el código, los resultados y el texto final.
