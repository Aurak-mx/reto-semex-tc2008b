# Diagramas del backend (Python + AgentPy)

Diagramas del modelo multiagente que corre en `python/`. Unity solo dibuja lo que manda este backend.

1. [Diagrama de clases](#1-diagrama-de-clases)
2. [Protocolo de interacción en cada paso](#2-protocolo-de-interacción-en-cada-paso)
3. [Protocolo Python ↔ Unity](#3-protocolo-python--unity)
4. [Estados del controlador](#4-estados-del-controlador)
5. [Política C: split coordinado](#5-política-c-split-coordinado)

---

## 1. Diagrama de clases

```mermaid
classDiagram
    direction LR

    class Corredor {
        <<ap.Model · entorno>>
        +n : int
        +tiempo : float
        +llegadas : dict
        +pendientes : dict
        +carriles : dict
        +semaforos : dict
        +detectores : AgentList
        +controladores : list
        +cuadros : list
        +setup()
        +crear_vehiculos()
        +lider_de(k, carril, i)
        +en_cruce(veh) bool
        +cruce_ocupado(cruce, eje) bool
        +step()
        +grabar_cuadro()
        +end()
    }

    class Vehiculo {
        <<ap.Agent · reactivo con modelo IDM>>
        +cruce : int
        +acceso : str
        +eje : str
        +x : float
        +v : float
        +a : float
        +estado : str
        +espera : float
        +espera_cruce : dict
        +t_llegada : float
        +t_salida : float
        +acel_idm(brecha, v_lider) float
        +hay_lugar_despues(lider) bool
        +debe_parar(lider) bool
        +decidir(lider) bool
        +mover(lider, por_semaforo)
        +pasar_a(cruce, acceso)
    }

    class Fantasma {
        <<líder virtual>>
        +x : float
        +v : float
        +a : float
    }

    class Detector {
        <<ap.Agent · sensor>>
        +cruce : int
        +acceso : str
        +inicio : float
        +fin : float
        +ocupado : list
        +conteo : list
        +salidas : list
        +medir() dict
    }

    class Semaforo {
        <<ap.Agent · actuador>>
        +cruce : int
        +acceso : str
        +eje : str
        +color : str
    }

    class Controlador {
        <<ap.Agent · deliberativo / aprende>>
        +politica : str
        +cruce : int
        +letra : str
        +fase : int
        +t_fase : float
        +buzon : dict
        +avisos : dict
        +verdes : dict
        +plan_perm : dict
        +retener : int
        +q : ndarray
        +mixta : bool
        +eventos : list
        +recibir(mensaje)
        +recibir_aviso(acceso, aviso)
        +aviso_para(acceso) dict
        +demanda(eje) float
        +step()
        +paso_rl(eje) bool
        +plan_split()
        +nuevo_ciclo_perm()
        +revisar_pico()
        +mandar_colores()
    }

    class Server {
        <<agent.py · BaseHTTPRequestHandler>>
        +do_GET()
        +do_POST()
    }

    Corredor "1" *-- "0..*" Vehiculo
    Corredor "1" *-- "4 por cruce" Detector
    Corredor "1" *-- "4 por cruce" Semaforo
    Corredor "1" *-- "1 por cruce" Controlador
    Vehiculo ..> Fantasma : líder en el siguiente cruce
    Vehiculo ..> Vehiculo : percibe al líder
    Vehiculo ..> Semaforo : percibe el color
    Detector ..> Vehiculo : mide
    Detector ..> Controlador : INFORM
    Controlador ..> Controlador : AVISO al vecino
    Controlador ..> Semaforo : pone el color
    Server ..> Corredor : crea 2 modelos y los avanza
```

## 2. Protocolo de interacción en cada paso

Un paso de `Corredor.step()` dura 0.5 s. Primero todos los vehículos perciben y deciden, y después todos se mueven.

```mermaid
sequenceDiagram
    autonumber
    participant M as Corredor (entorno)
    participant V as Vehiculo
    participant S as Semaforo
    participant D as Detector
    participant A as Controlador A
    participant B as Controlador B (vecino)

    Note over M: cada paso de 0.5 s
    M->>M: crear_vehiculos() con llegadas Poisson (misma semilla para todas las políticas)

    loop cada vehículo: percibir y decidir
        V->>M: ¿quién es mi líder? (mismo carril o Fantasma del siguiente cruce)
        V->>S: lee el color
        V->>M: ¿cruce ocupado por el otro eje?
        V->>V: a = IDM(brecha, v_lider) o alto en la línea
    end

    loop cada vehículo: actuar
        V->>M: mueve x
        M->>M: al terminar la salida: pasar_a(siguiente cruce) o sale del corredor
    end

    M->>M: revisa conflictos y vehículos encimados, calcula recompensa_paso

    D->>M: mide ocupación, conteo, fila y salidas
    D-)A: INFORM {V, O, Q, espera, brecha, V_sal}
    A-)B: AVISO {desde, V_sal, Q, D_aviso}
    B-)A: AVISO {desde, V_sal, Q, D_aviso}

    A->>A: D = w_q·Q/Q_ref + w_o·O/100 + w_v·V/V_ref
    Note over A: solo split usa max(D, D_aviso)

    alt fija
        A->>A: cambia al cumplirse el tiempo del plan
    else actuada
        A->>A: decidir_actuada() → MANTENER / EXTENDER / TERMINAR
    else actuada_perm
        A->>A: repite el plan fijado o decide con la regla actuada
    else split
        A->>A: al iniciar ciclo, plan_split() reparte el verde
    else qlearning
        A->>A: paso_rl(): argmax Q(s, a) y actualiza Q si entrena
    else mixta
        A->>A: revisar_pico() elige fija o actuada
    end

    A->>S: mandar_colores()
    M->>M: cada segundo: métricas y grabar_cuadro()
```

## 3. Protocolo Python ↔ Unity

Estrategia pull en red: Unity pide, Python avanza y responde.

```mermaid
sequenceDiagram
    autonumber
    participant U as Unity (AgentController.cs)
    participant H as agent.py (Server :8585)
    participant F as Corredor fija
    participant P as Corredor adaptativa

    U->>H: POST {paso: 0, escenario, politica, cuantos}
    alt paso = 0 o cambió escenario/política
        H->>F: crear_modelo(escenario, "fija")
        H->>P: crear_modelo(escenario, politica)
        Note over H,P: qlearning carga resultados/q_tabla.json
    end

    loop cuantos segundos (máx. 30)
        H->>F: avanzar() hasta un cuadro nuevo
        H->>P: avanzar() hasta un cuadro nuevo
    end

    H-->>U: JSON {paso, fin, fija: Replay, adaptativa: Replay}
    U->>U: crea, mueve o quita coches y cambia semáforos

    loop mientras no fin
        U->>H: POST {paso, escenario, politica, cuantos}
        H-->>U: JSON con los cuadros nuevos
    end

    alt agent.py no responde
        U->>U: fallo = true, usa los replays de StreamingAssets
    end
```

## 4. Estados del controlador

La secuencia de fases es fija, así que nunca hay verde para los dos ejes. La política solo decide cuándo termina un verde.

```mermaid
stateDiagram-v2
    direction TB
    [*] --> NS_todo_rojo: arranca aquí con el desfase de la onda verde

    EO_verde --> EO_intermitente: la política termina el verde (g_min ≤ g ≤ g_max)
    EO_intermitente --> EO_amarillo: 3 s
    EO_amarillo --> EO_todo_rojo: 3 s
    EO_todo_rojo --> NS_verde: 3 s

    NS_verde --> NS_intermitente: la política termina el verde (g_min ≤ g ≤ g_max)
    NS_intermitente --> NS_amarillo: 3 s
    NS_amarillo --> NS_todo_rojo: 3 s
    NS_todo_rojo --> EO_verde: 3 s · nuevo ciclo

    note right of EO_verde
        El ciclo cuenta desde el verde de García Roel.
        B empieza 40 s después que A.
        split y actuada_perm cambian el plan aquí.
    end note
```

## 5. Política C: split coordinado

Ciclo fijo de 80 s. El verde que se le quita a una fase se le da a la otra, así que el desfase entre intersecciones no se pierde.

```mermaid
flowchart TD
    I([Inicio de ciclo<br/>verde de García Roel]) --> P{"¿pasaron 300 s<br/>desde el último plan?"}
    P -- no --> K([sigue el plan actual])
    P -- sí --> D["D_prom por eje<br/>D de cada acceso = max(D propio, D_aviso del vecino)"]
    D --> B{"D_NS y D_EO<br/>< D_bajo?"}
    B -- sí --> R1[REGRESAR / MANTENER<br/>plan base 34 s - 34 s]
    B -- no --> H{"max D < D_alto y<br/>plan ≠ base?"}
    H -- sí --> R2[REGRESAR<br/>hasta 10 s hacia el plan base]
    H -- no --> S{"max D < D_split?"}
    S -- sí --> M1[MANTENER]
    S -- no --> OBJ["objetivo NS = disponible · D_NS / (D_NS + D_EO)<br/>limitado a g_min y g_max"]
    OBJ --> TOL{"|objetivo − verde NS|<br/>< 6 s?"}
    TOL -- sí --> M2[MANTENER<br/>el reparto ya va con la demanda]
    TOL -- no --> CH[ALARGAR NS o ALARGAR EO<br/>cambio de máx. 10 s]
    R1 --> F([registrar evento y reiniciar D_acum])
    R2 --> F
    M1 --> F
    M2 --> F
    CH --> F
```