// Clases que reflejan el JSON que exporta Python (experimentos.py -> replay()).
// Un Replay es una corrida completa del corredor; cada Cuadro es el estado del
// sistema en un segundo, con un EstadoCruce por intersección.
using System;

[Serializable]
public class EstadoCruce
{
    public int[] luz;        // color de cada semáforo (0 rojo, 1 verde, 2 verde intermitente, 3 amarillo)
    public string fase;      // fase con permiso (un acceso: Oeste / Este / Norte / Sur; con fases por eje: NS / EO)
    public string[] fases;   // fases del ciclo, en orden
    public string intervalo; // verde, intermitente, amarillo, todo_rojo
    public float tf;         // tiempo en el intervalo actual
    public string dec;       // última decisión del controlador
    public string motivo;    // por qué la tomó
    public float[] V;        // volumen de cada detector (veh/h)
    public float[] O;        // ocupación de cada detector (%)
    public int[] Q;          // fila de cada acceso (veh)
    public float[] D;        // indicador de demanda D_i
    public int[] det;        // 1 si el detector está ocupado en este segundo
    public int[] verdes;     // plan vigente: verde de cada fase del ciclo (s); 0 si la política no usa plan
    public float aviso;      // D_aviso más alto que le mandó un vecino
    public int perm;         // s para que el split pueda volver a cambiar el plan (-1: no aplica)
    public string modo;      // fija o pico en la mixta; si no, el nombre de la política
}

[Serializable]
public class Cuadro
{
    public float t;          // segundo de simulación
    public int[] ids;        // id de cada vehículo
    public int[] cru;        // intersección en la que va cada vehículo (0 A, 1 B, 2 C)
    public int[] acc;        // acceso de cada vehículo (0 Norte, 1 Sur, 2 Este, 3 Oeste)
    public int[] sal;        // calle por la que sale de esa intersección (mismo índice); vacío en replays viejos = derecho
    public float[] lat;      // carril, en anchos de carril desde el centro de su lado de la calle (+ = a la derecha)
    public float[] x;        // posición de la defensa delantera sobre su carril (m)
    public int[] est;        // estado (0 circulando, 1 desacelerando, 2 detenido, 3 esperando, 4 cruzando)
    public EstadoCruce[] cr; // una entrada por intersección
    public float wprom;      // espera promedio de los que ya salieron del corredor (s)
    public int proc;         // vehículos que ya salieron
}

[Serializable]
public class Replay
{
    public string escenario;
    public string politica;
    public string nombre_politica;
    public int n_cruces;
    public float separacion;        // m entre los centros de dos intersecciones seguidas
    public float desfase;
    public float permanencia;
    public string[] cruces;
    public string[] accesos;
    public int[] carriles;   // carriles hacia la intersección de cada acceso (cruce * 4 + acceso); vacío = 1
    public string[] calles;         // n_cruces * 4, en el orden de accesos
    public float[] demanda;         // veh/h que llegan de fuera; -1 si le llega lo de la vecina
    public float largo_entrada;
    public float ancho_cruce;
    public float largo_salida;
    public float largo_veh;
    public float pos_detector;
    public float largo_detector;
    public float W_final;           // resultados de la hora completa (semilla 0)
    public float Q_prom_final;
    public float throughput_final;
    public Cuadro[] cuadros;
}
