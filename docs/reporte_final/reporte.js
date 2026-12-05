// Genera el reporte final (Word) del reto SEMEX.
//   node docs/reporte_final/reporte.js   ->  docs/reporte_final/Equipo02_SEMEX_ReporteFinal.docx
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, ImageRun, Table, TableRow, TableCell, AlignmentType,
  WidthType, BorderStyle, ShadingType, Footer, PageNumber, LevelFormat, VerticalAlign,
} = require("docx");

const AQUI = __dirname;
const FIG = path.join(AQUI, "figuras");
const RES = path.join(AQUI, "..", "..", "resultados");
const FUENTE = "Times New Roman";
const ANCHO = 9360; // contenido en DXA (carta con márgenes de 1 in)

// ---------- texto con formato simple: **negrita**, *cursiva*, _{subíndice}, ^{superíndice}
function runs(texto, base = {}) {
  texto = texto.replace(/ %/g, "\u00A0%").replace(/ s\b/g, "\u00A0s");
  const out = [];
  const re = /(\*\*[^*]+\*\*|\*[^*]+\*|_\{[^}]+\}|\^\{[^}]+\})/g;
  let ultimo = 0;
  let m;
  while ((m = re.exec(texto)) !== null) {
    if (m.index > ultimo) out.push(new TextRun({ text: texto.slice(ultimo, m.index), ...base }));
    const t = m[0];
    if (t.startsWith("**")) out.push(new TextRun({ text: t.slice(2, -2), bold: true, ...base }));
    else if (t.startsWith("_{")) out.push(new TextRun({ text: t.slice(2, -1), subScript: true, ...base }));
    else if (t.startsWith("^{")) out.push(new TextRun({ text: t.slice(2, -1), superScript: true, ...base }));
    else out.push(new TextRun({ text: t.slice(1, -1), italics: true, ...base }));
    ultimo = m.index + t.length;
  }
  if (ultimo < texto.length) out.push(new TextRun({ text: texto.slice(ultimo), ...base }));
  return out;
}

const p = (texto, opt = {}) => new Paragraph({
  children: runs(texto, opt.run || {}),
  alignment: opt.align || AlignmentType.JUSTIFIED,
  spacing: { after: opt.after ?? 100, before: opt.before ?? 0, line: 252 },
  indent: opt.indent,
  keepNext: opt.keepNext,
});
const h1 = (t) => new Paragraph({ children: [new TextRun({ text: t, bold: true, size: 24, font: FUENTE })],
  spacing: { before: 200, after: 80 }, keepNext: true });
const h2 = (t) => new Paragraph({ children: [new TextRun({ text: t, bold: true, italics: true, size: 22, font: FUENTE })],
  spacing: { before: 140, after: 60 }, keepNext: true });
const ecuacion = (texto) => new Paragraph({ children: runs(texto), alignment: AlignmentType.CENTER,
  spacing: { before: 60, after: 80 } });
const vineta = (texto) => new Paragraph({ children: runs(texto), numbering: { reference: "vinetas", level: 0 },
  alignment: AlignmentType.JUSTIFIED, spacing: { after: 40, line: 252 } });
const numerada = (texto) => new Paragraph({ children: runs(texto), numbering: { reference: "reglas", level: 0 },
  alignment: AlignmentType.JUSTIFIED, spacing: { after: 30, line: 252 } });

function figura(archivo, anchoPx, pie) {
  const datos = fs.readFileSync(path.join(FIG, archivo));
  const ancho = datos.readUInt32BE(16), alto = datos.readUInt32BE(20); // cabecera PNG
  return [
    new Paragraph({ children: [new ImageRun({ type: "png", data: datos,
      transformation: { width: anchoPx, height: Math.round(anchoPx * alto / ancho) },
      altText: { title: pie.slice(0, 40), description: pie, name: archivo } })],
      alignment: AlignmentType.CENTER, spacing: { before: 80, after: 40 }, keepNext: true }),
    new Paragraph({ children: runs(pie, { size: 18 }), alignment: AlignmentType.JUSTIFIED, spacing: { after: 140 } }),
  ];
}

const borde = { style: BorderStyle.SINGLE, size: 4, color: "9AA5B5" };
const bordes = { top: borde, bottom: borde, left: borde, right: borde };
function tabla(pie, encabezado, filas, anchos, opt = {}) {
  const total = anchos.reduce((a, b) => a + b, 0);
  const celda = (t, i, esEnc, sombra) => new TableCell({
    borders: bordes, width: { size: anchos[i], type: WidthType.DXA }, verticalAlign: VerticalAlign.CENTER,
    shading: esEnc ? { fill: "2E4A7A", type: ShadingType.CLEAR, color: "auto" }
      : sombra ? { fill: "EEF2F7", type: ShadingType.CLEAR, color: "auto" } : undefined,
    margins: { top: 30, bottom: 30, left: 70, right: 70 },
    children: [new Paragraph({ children: runs(String(t), { size: opt.fs || 17, bold: esEnc, color: esEnc ? "FFFFFF" : undefined }),
      alignment: i === 0 && !opt.centrarTodo ? AlignmentType.LEFT : AlignmentType.CENTER })],
  });
  return [
    new Paragraph({ children: runs(pie, { size: 18 }), alignment: AlignmentType.JUSTIFIED,
      spacing: { before: 100, after: 50 }, keepNext: true }),
    new Table({
      width: { size: total, type: WidthType.DXA }, columnWidths: anchos, alignment: AlignmentType.CENTER,
      rows: [
        new TableRow({ tableHeader: true, cantSplit: true, children: encabezado.map((t, i) => celda(t, i, true)) }),
        ...filas.map((f, k) => new TableRow({ cantSplit: true, children: f.map((t, i) => celda(t, i, false, (opt.sombra || []).includes(k))) })),
      ],
    }),
    new Paragraph({ children: [], spacing: { after: 80 } }),
  ];
}

// ---------- números (todos salen de resultados/corridas.csv)
const csv = fs.readFileSync(path.join(RES, "corridas.csv"), "utf8").trim().split("\n");
const cols = csv[0].split(",");
const filasCsv = csv.slice(1).map((l) => Object.fromEntries(l.split(",").map((v, i) => [cols[i], v])));
function serie(esc, pol, col) { return filasCsv.filter((r) => r.escenario === esc && r.politica === pol).map((r) => +r[col]); }
const media = (a) => a.reduce((x, y) => x + y, 0) / a.length;
const de = (a) => { const m = media(a); return Math.sqrt(a.reduce((s, x) => s + (x - m) ** 2, 0) / (a.length - 1)); };
const f1 = (x) => x.toFixed(1);
const mil = (x) => Math.round(x).toLocaleString("en-US");
const M = (esc, pol, col) => media(serie(esc, pol, col));
const pct = (a, b) => ((b - a) / a) * 100;
const signo = (x) => (x < 0 ? "−" : "+") + Math.abs(x).toFixed(1);

const ESC = ["Baja", "Media", "Alta", "Alta balanceada"];
const POL = [["fija", "A · Fija (caso base)"], ["split", "C · Split coordinado"], ["actuada", "B · Actuada"],
  ["actuada_perm", "B' · Actuada con permanencia"], ["qlearning", "D · Q-Learning"], ["mixta", "Mixta (propuesta)"]];

// ---------- contenido
const hijos = [];
const add = (...xs) => xs.flat().forEach((x) => hijos.push(x));

// Título e información institucional
add(new Paragraph({ children: [new TextRun({ text: "Control semafórico mixto para el corredor García Roel: simulación multiagente de tres intersecciones coordinadas con visualización en Unity", bold: true, size: 30, font: FUENTE })],
  alignment: AlignmentType.CENTER, spacing: { after: 140 } }));
add(p("Marcelo Guillé Martínez · Bruno Chavana · Christopher Evans · Francisco Daniel Mendoza Melo · Mauricio Sánchez", { align: AlignmentType.CENTER, after: 40, run: { size: 21 } }));
add(p("Equipo 2 · TC2008B.306 Modelación de sistemas multiagentes con gráficas computacionales", { align: AlignmentType.CENTER, after: 20, run: { size: 20, italics: true } }));
add(p("Escuela de Ingeniería y Ciencias, Tecnológico de Monterrey, Campus Monterrey · Socio formador: SEMEX", { align: AlignmentType.CENTER, after: 20, run: { size: 20, italics: true } }));
add(p("Profesores: Raúl V. Ramírez Velarde y Alfredo Alan Flores Saldivar · 5 de diciembre de 2026", { align: AlignmentType.CENTER, after: 200, run: { size: 20, italics: true } }));

// Abstract
add(h1("Abstract"));
add(p("Los planes de tiempos fijos no se adaptan a la hora pico. Con los aforos de SEMEX, el acceso de Av. García Roel en la Int. 02 (Monterrey) recibe 968 veh/h en la hora pico, pero su verde de 34 s solo atiende a unos 675 veh/h. Este trabajo modela el corredor de tres intersecciones como un sistema multiagente en AgentPy con cuatro tipos de agente (vehículo, detector, semáforo y controlador) y propone una política mixta: cada controlador conserva el plan fijo vigente y, solo cuando el indicador de demanda de un eje llega a 3.0 y el otro eje tiene menos de la mitad, pasa a un control actuado por reglas con verdes de 10 a 60 s; al bajar la demanda regresa al plan fijo. La propuesta se comparó con el plan fijo y otras cuatro políticas (reparto coordinado, actuada pura, actuada con permanencia y Q-Learning) en cuatro escenarios de demanda, con 10 semillas y llegadas idénticas (240 corridas). En la hora pico, la política mixta reduce 51 % la espera promedio por vehículo (de 161.9 a 79.5 s) y 61 % la fila máxima, y atiende 7.4 % más vehículos por hora; con demanda baja o balanceada prácticamente no modifica el plan actual. Unity 6 reproduce, cuadro por cuadro, las decisiones calculadas en Python. Se concluye que conmutar a control actuado solo durante el pico combina la estabilidad que pide el operador con la mayor parte del beneficio del control adaptativo."));
add(p("**Keywords:** sistemas multiagente; control semafórico adaptativo; control actuado; simulación microscópica de tráfico; Unity.", { after: 160 }));

// 1. Introducción
add(h1("1. Introducción"));
add(p("La congestión en las vialidades urbanas se traduce en tiempo perdido, consumo de combustible y emisiones, y el tiempo asignado a cada fase de un semáforo es una de las pocas variables que un operador puede ajustar sin modificar la infraestructura. Muchas intersecciones semaforizadas, incluidas las del corredor estudiado en este trabajo, operan con planes de tiempos fijos calculados con aforos históricos para un periodo típico del día. Este esquema es predecible y fácil de coordinar, pero no responde cuando la demanda real se aparta de la que se usó para diseñar el plan, que es precisamente lo que ocurre en la hora pico."));
add(p("El cálculo clásico de planes fijos parte del ciclo óptimo de Webster, que reparte el verde en proporción a los flujos críticos de cada fase [1]. El control actuado agrega detectores que permiten extender o terminar un verde entre un mínimo y un máximo según la llegada de vehículos [2], y los sistemas adaptativos centralizados como SCOOT [3] y SCATS [4] ajustan el reparto, el ciclo y el desfase de redes completas a partir de mediciones de volumen y ocupación. En paralelo, la literatura de sistemas multiagente propone tratar a cada controlador como un agente autónomo que percibe su entorno, se comunica con sus vecinos y decide de forma local, lo que facilita la escalabilidad y la tolerancia a fallas [5]."));
add(p("Dentro de este enfoque, el aprendizaje por refuerzo multiagente ha mostrado reducciones importantes de demora en simulación [6], y la revisión de Wei *et al.* [7] reporta una amplia variedad de representaciones de estado, recompensas y esquemas de coordinación. Sin embargo, esa misma revisión señala retos que limitan su adopción por los operadores de tráfico, como la seguridad y la pérdida de desempeño cuando las condiciones de operación se apartan de las de entrenamiento; además, sus decisiones son difíciles de auditar."));
add(p("SEMEX planteó el reto de diseñar una estrategia de control semafórico inteligente y proporcionó aforos de 15 min y croquis de las intersecciones de Av. García Roel [8]. En las sesiones con el socio formador [9] se establecieron cuatro necesidades: usar solo la información que entregan los detectores (volumen y ocupación); respetar los intervalos de seguridad; mantener planes estables, sin cambios ciclo a ciclo; y tratar el corredor como un sistema, porque lo que una intersección desfoga se convierte en la demanda de la siguiente. Con los aforos de la hora pico de la tarde (17:30 a 18:30), el acceso de García Roel de la Int. 02 recibe 968 veh/h, pero un verde de 34 s en un ciclo de 80 s solo da servicio a unos 675 veh/h. La fila crece durante toda la hora y la espera promedio en esa intersección llega a 233 s, mientras que la calle transversal desperdicia parte de su verde. El problema que aborda este trabajo es cómo dar más capacidad al eje saturado durante el pico sin alterar el plan que funciona bien el resto del día y sin trasladar la congestión a las intersecciones siguientes."));
add(p("La solución propuesta es una política mixta. Cada controlador opera con el plan fijo actual y solo conmuta a un modo actuado por reglas cuando sus detectores indican una saturación sostenida y desbalanceada; al desaparecer el pico, regresa al plan fijo. Los objetivos del proyecto fueron: (1) construir un modelo multiagente del corredor de tres intersecciones con los aforos reales de SEMEX; (2) diseñar y comparar varias políticas de control bajo condiciones idénticas de demanda y duración; (3) visualizar el sistema en Unity con una conexión directa al modelo en Python; y (4) cuantificar el efecto con indicadores útiles para el operador. La contribución principal es una regla de conmutación interpretable, con cuatro parámetros, que deja intacto el plan vigente fuera del pico (0 % de ciclos modificados con demanda baja, contra 47 % del control actuado puro) y en el pico conserva cerca de cuatro quintas partes de la reducción de espera del control actuado puro (51 % contra 63 %), evaluada en todo el corredor para verificar si la congestión se reduce o solo se desplaza."));

// 2. Métodos
add(h1("2. Métodos y metodología"));
add(h2("2.1. Modelación del sistema multiagente"));
add(p("**Entorno.** El modelo representa tres intersecciones consecutivas sobre García Roel: A (Int. 02, Junco de la Vega), B (Int. 03, Ahuehuetes / Los Nogales) y C (Int. 04, Jesús Cantú Leal / Ricardo Covarrubias), separadas 264 m entre líneas de alto (Fig. 1). Cada intersección tiene cuatro accesos de un carril con movimiento recto; cada acceso se compone de 150 m de entrada, 14 m de cruce y 100 m de salida. Los vehículos entran al corredor con llegadas de Poisson en los accesos externos, y los accesos de García Roel que provienen de otra intersección no tienen llegadas propias: reciben lo que desfoga la vecina. Esta estructura reproduce los aforos: en el escenario medio, A envía unos 649 veh/h hacia el este, y SEMEX mide 640 y 648 veh/h en ese acceso de B y C. Las arquitecturas de los agentes (reactiva y deliberativa) siguen la clasificación de Wooldridge [10], y el modelo, que avanza en pasos de 0.5 s, se implementó en Python con AgentPy [11]."));
add(figura("fig1_corredor.png", 600, "**Fig. 1.** Esquema del corredor modelado (no a escala). Cada acceso tiene un detector a 30 m de la línea de alto que informa a su controlador; los controladores vecinos intercambian avisos con lo que van a desfogar hacia el otro."));
add(p("**Agentes.** La Tabla 1 resume los cuatro tipos de agente. El vehículo es un agente reactivo basado en modelos que sigue el Intelligent Driver Model (IDM) [12], con aceleración"));
add(ecuacion("*a* = *a*_{max} [1 − (*v*/*v*_{0})^{4} − (*s*^{∗}/*s*)^{2}],     *s*^{∗} = *s*_{0} + *v*·*T* + *v*·Δ*v* / (2√(*a*_{max}·*b*))"));
add(p("donde *v* es su velocidad, *v*_{0} = 13.9 m/s (50 km/h) la velocidad deseada, *s* la distancia al vehículo de enfrente, Δ*v* la diferencia de velocidades, *s*_{0} = 2 m la separación mínima, *T* = 1.2 s el tiempo de seguridad, *a*_{max} = 1.5 m/s² y *b* = 2.0 m/s². Un semáforo en rojo o en amarillo se trata como un líder detenido en la línea de alto; en amarillo, el vehículo solo se detiene si puede hacerlo con una desaceleración de hasta 4.5 m/s². Además, el vehículo percibe al último coche de la intersección siguiente, de modo que una fila que llega hasta la salida bloquea a la intersección anterior, y no entra al cruce si del otro lado no tiene espacio."));
add(tabla("**Tabla 1.** Agentes del sistema, su arquitectura, percepciones y acciones.",
  ["Agente", "Arquitectura", "Percibe", "Decide / actúa"],
  [["Vehículo", "Reactivo basado en modelos (IDM)", "Líder (distancia y velocidad), color de su semáforo, distancia a la línea, cruce ocupado, espacio a la salida", "Acelera, frena, se detiene, cruza y pasa a la siguiente intersección. Estados: circulando, desacelerando, detenido, esperando, cruzando"],
   ["Detector (12)", "Sensor", "Vehículos sobre un lazo virtual de 5 m, fila del carril y salidas por la línea de alto", "Envía a su controlador INFORM {V, O, Q, espera, brecha, V_{sal}}"],
   ["Semáforo (12)", "Actuador", "Orden de su controlador", "Muestra verde, verde intermitente, amarillo o rojo"],
   ["Controlador (3)", "Deliberativo con reglas; modo fijo o modo pico", "Mensajes de sus 4 detectores y avisos de sus vecinos", "Decide cuándo termina cada verde; envía AVISO {V_{sal}, Q, D} a sus vecinos"]],
  [1250, 1900, 3010, 3200]));
add(p("**Detectores y demanda.** Cada acceso tiene un detector de 5 m ubicado a 30 m de la línea de alto. Con una ventana de 60 s mide el volumen *V* = 60·*N* veh/h (cada vehículo se cuenta una vez) y la ocupación *O* = 100·*T*_{ocupado}/*T*_{obs}; además reporta la fila *Q* (vehículos detenidos en los 150 m de entrada), la brecha desde el último vehículo y las salidas por la línea de alto. Con estas medidas se calcula el indicador de demanda de cada acceso"));
add(ecuacion("*D* = *w*_{q}·*Q*/*Q*_{ref} + *w*_{o}·*O*/100 + *w*_{v}·*V*/*V*_{ref}"));
add(p("con *Q*_{ref} = 10 veh, *V*_{ref} = 900 veh/h y pesos unitarios. Se combinan las tres medidas porque una ocupación alta puede corresponder a una fila detenida con volumen bajo, y un volumen alto con fila corta indica que el acceso está desfogando bien. La demanda de una fase es la de su acceso más cargado."));
add(p("**Controlador, coordinación y seguridad.** Hay un controlador por intersección con dos fases: Norte–Sur (calles transversales) y Este–Oeste (García Roel). Todo verde termina con 3 s de verde intermitente, 3 s de amarillo y 3 s de todo rojo. La secuencia de fases es fija y la política solo decide cuándo termina un verde, por lo que por construcción nunca hay verde simultáneo para ejes en conflicto. Los verdes están acotados entre *g*_{min} = 10 s y *g*_{max} = 60 s. El plan base tiene un ciclo de 80 s (34 s de verde por fase) y un desfase de 40 s entre intersecciones consecutivas, elegido con un barrido de 0 a 70 s con el plan fijo (en el escenario medio, la espera pasa de 42 s con el peor desfase a 26 s con el mejor). La interacción entre agentes es de tres tipos: comunicación explícita (detector → controlador, controlador → semáforo y controlador → controlador vecino), percepción del entorno (vehículo → semáforo y vehículo → líder) e interacción indirecta, ya que lo que A deja pasar modifica lo que miden los detectores de B. El cumplimiento de las restricciones se verifica con 14 pruebas automáticas (sin conflictos, *g*_{min} ≤ *g* ≤ *g*_{max}, intervalos completos, mismas llegadas para todas las políticas) y en cada corrida experimental."));

add(h2("2.2. Método computacional"));
add(p("Se implementaron seis políticas; las cinco alternativas sirven para ubicar la propuesta frente a enfoques heurísticos y de aprendizaje [2], [13]."));
add(vineta("**A. Tiempos fijos (caso base):** el plan actual, 34/34 s en un ciclo de 80 s con desfase de 40 s; no consulta los detectores."));
add(vineta("**C. Split coordinado (heurística):** conserva el ciclo y el desfase y cada 300 s redistribuye hasta 10 s de verde entre fases según la demanda promedio; en el acceso que viene de otra intersección usa max(*D*, *D*_{aviso}) para anticipar lo que le enviará la vecina. Solo cambia el plan si una fase supera *D* = 2.5."));
add(vineta("**B. Actuada (reglas):** aplica cada 0.5 s las seis reglas descritas abajo, con o sin pico."));
add(vineta("**B'. Actuada con permanencia:** la misma regla, pero sostiene cada decisión durante dos ciclos completos, como se solicitó en la revisión de avance."));
add(vineta("**D. Q-Learning:** proceso de decisión semi-Markoviano [14] con estado *s* = (eje en verde, nivel de fila propia 0–3, nivel de fila del otro eje 0–3, tiempo en verde 0–2), 96 estados, y acciones MANTENER o TERMINAR cada 2 s. La recompensa es *r* = −0.02·Σ(espera) − 0.2·(cambio de fase), y la actualización es *Q*(*s*,*a*) ← *Q*(*s*,*a*) + α[*r* + γ^{τ} max_{a'} *Q*(*s'*,*a'*) − *Q*(*s*,*a*)], con α = 0.1, γ = 0.9 y τ el tiempo transcurrido entre decisiones [15], [16]. Se entrenó durante 150 episodios de 30 min con demanda aleatoria entre 30 % y 115 % del pico, ε decreciente de 0.3 a 0.02 y una tabla compartida por los tres controladores; las semillas de entrenamiento son distintas a las de evaluación. Un escudo de seguridad impone *g*_{min} y *g*_{max}."));
add(p("**Política mixta (propuesta).** Cada controlador calcula, para cada eje *e* ∈ {NS, EO}, el promedio de la demanda del último minuto, *D̄*_{e}. Con *D̄*_{max} y *D̄*_{min} como el mayor y el menor de los dos ejes, la conmutación entre modos (Fig. 2) es"));
add(ecuacion("fijo → pico  si  *D̄*_{max} ≥ *D*_{pico}  y  *D̄*_{min} ≤ ρ·*D̄*_{max};     pico → fijo  si  *D̄*_{max} < *D*_{fin}  y  *t* − *t*_{on} ≥ *t*_{min}"));
add(p("con *D*_{pico} = 3.0, ρ = 0.5, *D*_{fin} = 1.0 y *t*_{min} = 120 s. En modo pico el controlador aplica, en orden, las reglas del control actuado:"));
add(numerada("Si el verde lleva menos de *g*_{min}, mantener."));
add(numerada("Si el verde llegó a *g*_{max}, terminar."));
add(numerada("Si las dos fases tienen *D* < 1.0, seguir el plan base de 34 s."));
add(numerada("Si la otra fase espera (*D* ≥ 1.0) y la propia ya se desfogó (*D* < 1.0 o 3 s sin vehículos sobre el detector), terminar."));
add(numerada("Si la demanda propia es alta (*D* ≥ 1.5), extender."));
add(numerada("En otro caso, mantener el verde mientras la demanda propia sea mayor que la de la otra fase."));
add(figura("fig2_mixta.png", 560, "**Fig. 2.** Máquina de estados de la política mixta en cada controlador. Las dos transiciones usan umbrales distintos (3.0 y 1.0) y una permanencia mínima de 120 s para evitar oscilaciones."));
add(p("La condición ρ evita entrar al modo pico cuando los dos ejes están saturados por igual: en ese caso el reparto parejo del plan fijo ya es adecuado y alargar un verde solo perjudica al otro eje. La diferencia entre el umbral de entrada y el de salida, junto con la permanencia mínima, introduce histéresis. Se eligió una heurística, y no el controlador aprendido, porque sus decisiones son auditables por el operador, se pueden configurar en controladores actuados existentes y, como se muestra en la Sección 3, en este corredor obtiene un desempeño similar a Q-Learning en el pico sin sus pérdidas fuera de él. Los umbrales se fijaron con las mismas corridas de evaluación: con *D*_{pico} = 2.5 la espera en el pico bajaba a 70.0 s, pero la política empezaba a actuar con tráfico balanceado y quedaba 8 % peor que el plan fijo, por lo que se prefirió 3.0."));

add(h2("2.3. Implementación gráfica y visualización"));
add(p("La visualización se desarrolló en Unity 6 (6000.6.8f1, URP) [17]. La escena reproduce el corredor A–B–C sobre García Roel y el entorno del campus (CIAP, Residencias, E1, Estadio Borregos, Centro Deportivo, Wellness Center y Parque Central), generado por código para que la geometría coincida con la del modelo. Los vehículos son prefabs de tres tipos (sedán, camioneta y pickup) y los semáforos y detectores son prefabs que cambian de color con el estado que reciben."));
add(p("La integración con Python funciona de dos maneras con el mismo formato de datos. En vivo, *agent.py* levanta un servidor HTTP en localhost:8585, basado en el servidor del curso; *AgentController.cs* envía un POST con el escenario y la política, Python avanza un segundo del modelo y responde un JSON con la posición, el acceso y el estado de cada vehículo y, por intersección, el color de sus semáforos, *V*, *O*, *Q* y *D* de sus detectores, la decisión del controlador con su motivo y el modo (FIJO o MODO PICO). Fuera de línea, *experimentos.py* guarda esos mismos cuadros, uno por segundo, en archivos JSON dentro de *StreamingAssets*, y Unity los reproduce interpolando la posición de cada vehículo por su identificador. Unity no contiene lógica de decisión: al regenerar la corrida Alta–mixta con la misma semilla, los 1,799 cuadros coinciden exactamente con el archivo que lee Unity. Esta verificación se incorporó al cuaderno de Colab, que además anima en 2D los mismos cuadros que se ven en Unity."));
add(p("La pantalla se divide en dos bandas que reciben las mismas llegadas: arriba el corredor con tiempos fijos y abajo la política seleccionada (Fig. 3). El color de la carrocería indica el acceso y una luz en el techo el estado del vehículo (verde circulando, amarillo desacelerando, rojo detenido por el semáforo, naranja esperando al de enfrente, azul cruzando). Cada banda muestra una tabla por intersección con la fase, el plan, la fila y la decisión del controlador; la tabla de detectores de la intersección en foco; y la fila apilada de los últimos 5 min. Un panel lateral compara en tiempo real la fila máxima, los vehículos que salieron y la espera promedio de ambas políticas. Con estos elementos, cada cambio de verde que se ve en pantalla se puede relacionar con la medición y la regla que lo causaron. Se aplica View Frustum Culling para dibujar solo los vehículos visibles."));
add(figura("fig3_unity.png", 600, "**Fig. 3.** Simulación en Unity, escenario Alta, minuto 46. Arriba, tiempos fijos (A, B y C en FIJO, 202 vehículos en fila); abajo, la política mixta (los tres cruces en MODO PICO, 45 vehículos en fila). Las tablas muestran la decisión de cada controlador y las mediciones de los detectores de A."));

add(h2("2.4. Diseño experimental"));
add(p("Los escenarios se construyeron con los aforos de 15 min de SEMEX (Tabla 2). Baja usa el intervalo de 15 min más tranquilo de cada intersección; Media, la hora promedio de los periodos de mañana, mediodía y tarde; Alta, la hora pico de la tarde, con demanda desbalanceada a favor de García Roel; y Alta balanceada asigna 513 veh/h a cada acceso, el mismo orden de demanda pero sin un eje dominante, como escenario de control. Además se usó un guion de 30 min solicitado por SEMEX, en el que García Roel pasa de 220 a 1,050 veh/h entre los minutos 10 y 20 y luego regresa."));
add(tabla("**Tabla 2.** Escenarios de demanda. Las llegadas al corredor son el total de vehículos generados por hora en los accesos externos.",
  ["Escenario", "García Roel en A (veh/h)", "Llegadas al corredor (veh/h)", "Característica"],
  [["Baja", "218", mil(M("Baja", "fija", "llegaron")), "Intervalo más tranquilo"],
   ["Media", "649", mil(M("Media", "fija", "llegaron")), "Promedio de los 3 periodos"],
   ["Alta", "968", mil(M("Alta", "fija", "llegaron")), "Pico 17:30–18:30, desbalanceada"],
   ["Alta balanceada", "513", mil(M("Alta balanceada", "fija", "llegaron")), "513 veh/h en cada acceso"],
   ["Guion SEMEX", "220 → 1,050 → 220", "—", "30 min, pico en min 10–20"]],
  [1700, 2100, 2300, 3260]));
add(p("Cada corrida simula 5 min de calentamiento y 60 min de medición. Cada combinación de escenario y política se corrió con 10 semillas (0 a 9), para un total de 240 corridas. Se usaron números aleatorios comunes: las llegadas dependen solo de la semilla, de modo que todas las políticas reciben exactamente los mismos vehículos en los mismos instantes, y las diferencias se deben solo al controlador. Los indicadores son la espera promedio por vehículo que completó su recorrido (suma de lo que esperó en cada intersección), la fila promedio y máxima de las 12 calles, los vehículos que salen del corredor por hora, el tiempo de recorrido, los vehículos que no terminaron, el porcentaje de ciclos en los que el controlador modificó los tiempos y el cumplimiento de las restricciones de seguridad. La mejora se reporta como (*W*_{fija} − *W*)/*W*_{fija}. Todos los parámetros están en *resultados/parametros.json* y los experimentos se reproducen con *python experimentos.py*."));

// 3. Resultados
add(h1("3. Resultados"));
const filasT3 = POL.map(([k, nom]) => [nom, ...ESC.map((e) => `${f1(M(e, k, "W_prom"))} ± ${f1(de(serie(e, k, "W_prom")))}`),
  ESC.map((e) => f1(M(e, k, "pct_ciclos_cambian")).replace(".0", "")).join(" / ")]);
add(tabla("**Tabla 3.** Espera promedio por vehículo en el corredor (s, media ± desviación estándar de 10 semillas) y porcentaje de ciclos en los que el controlador cambió los tiempos (Baja / Media / Alta / Balanceada).",
  ["Política", "Baja", "Media", "Alta", "Balanceada", "% ciclos con cambio"],
  filasT3, [2460, 1200, 1200, 1300, 1300, 1900], { sombra: [5] }));
add(p("La Tabla 3 y la Fig. 4a resumen la comparación. Con demanda baja todas las políticas quedan entre 18 y 22 s, y la mixta no modifica ningún ciclo, igual que el plan fijo. En el escenario medio la mixta queda en 27.0 s contra 27.8 s del plan fijo, una diferencia menor que la variación entre semillas (mejora en 4 semillas, empeora en 3 y en 3 no cambia). En el pico la espera del plan fijo llega a 161.9 s; la mixta la reduce a 79.5 s (51 %), con mejora en las 10 semillas. El control actuado puro obtiene el menor valor (60.0 s) y Q-Learning queda en 78.2 s, pero ambos empeoran con tráfico balanceado (24 % y 90 % más espera que el plan fijo), escenario en el que la mixta permanece en el plan fijo (21.5 s, 1.1 % de ciclos modificados). B' es la política con peor desempeño fuera del pico: 58 % más espera en el escenario medio y 98 % más en el balanceado."));
add(figura("fig4_resultados.png", 600, "**Fig. 4.** (a) Espera promedio del corredor por escenario y política. (b) Espera en cada intersección en el escenario Alta: al aliviar A, B y C reciben más vehículos."));
const A = (k, c) => M("Alta", k, c);
const llegAlta = A("fija", "llegaron");
add(tabla("**Tabla 4.** Indicadores en la hora pico (Alta) para el caso base y la propuesta, promedio de 10 semillas.",
  ["Indicador (todo el corredor)", "Fija (caso base)", "Mixta", "Cambio"],
  [["Espera promedio por vehículo", `${f1(A("fija", "W_prom"))} s`, `${f1(A("mixta", "W_prom"))} s`, `${signo(pct(A("fija", "W_prom"), A("mixta", "W_prom")))} %`],
   ["Fila promedio (12 calles)", `${f1(A("fija", "Q_prom"))} veh`, `${f1(A("mixta", "Q_prom"))} veh`, `${signo(pct(A("fija", "Q_prom"), A("mixta", "Q_prom")))} %`],
   ["Fila máxima (12 calles)", `${f1(A("fija", "Q_max"))} veh`, `${f1(A("mixta", "Q_max"))} veh`, `${signo(pct(A("fija", "Q_max"), A("mixta", "Q_max")))} %`],
   ["Vehículos que salen por hora", mil(A("fija", "throughput")), mil(A("mixta", "throughput")), `${signo(pct(A("fija", "throughput"), A("mixta", "throughput")))} %`],
   ["Tiempo de recorrido", `${f1(A("fija", "T_recorrido"))} s`, `${f1(A("mixta", "T_recorrido"))} s`, `${signo(pct(A("fija", "T_recorrido"), A("mixta", "T_recorrido")))} %`],
   ["Vehículos sin terminar al final", `${f1(100 * A("fija", "sin_terminar") / llegAlta)} %`, `${f1(100 * A("mixta", "sin_terminar") / llegAlta)} %`, "—"],
   ["Espera en A / B / C", `${f1(A("fija", "W_A"))} / ${f1(A("fija", "W_B"))} / ${f1(A("fija", "W_C"))} s`, `${f1(A("mixta", "W_A"))} / ${f1(A("mixta", "W_B"))} / ${f1(A("mixta", "W_C"))} s`, "—"],
   ["Verde promedio de García Roel en A", `${f1(A("fija", "verde_EO_A"))} s`, `${f1(A("mixta", "verde_EO_A"))} s`, "—"],
   ["Conflictos / verdes fuera de [10, 60] s", "0 / 0", "0 / 0", "—"]],
  [3360, 2100, 2100, 1800]));
add(p(`La Tabla 4 muestra que en el pico la mejora se observa en los cinco indicadores del reto: la fila máxima del corredor baja de ${f1(A("fija", "Q_max"))} a ${f1(A("mixta", "Q_max"))} vehículos y la proporción de vehículos que no alcanzan a salir en la hora baja de ${f1(100 * A("fija", "sin_terminar") / llegAlta)} % a ${f1(100 * A("mixta", "sin_terminar") / llegAlta)} %. El verde promedio de García Roel en A sube de 34 a ${f1(A("mixta", "verde_EO_A"))} s. En el escenario Alta, cada controlador pasó en promedio ${f1(M("Alta", "mixta", "min_pico"))} min en modo pico con ${f1(M("Alta", "mixta", "cambios_modo"))} cambios de modo; en el escenario medio, ${f1(M("Media", "mixta", "min_pico"))} min; con tráfico balanceado, ${f1(M("Alta balanceada", "mixta", "min_pico"))} min; y con demanda baja nunca entró. En las 240 corridas no hubo verdes simultáneos en conflicto, ningún verde salió del intervalo de 10 a 60 s y todos los cambios pasaron por intermitente, amarillo y todo rojo.`));
add(figura("guion.png", 470, "**Fig. 5.** Guion SEMEX (semilla 0): llegadas a García Roel en A (arriba), verde de García Roel en A, B y C con el plan fijo y el split (centro) y fila total del corredor con cada política (abajo)."));
add(p("La Fig. 5 muestra la respuesta a un cambio de demanda. Durante los primeros 10 min ni la mixta ni el split modifican el plan. Cuando sube el volumen, la mixta detecta el pico en A en el minuto 13.6, alarga el verde de García Roel y contiene la fila; al bajar la demanda regresa al plan fijo en el minuto 22.6. La fila del plan fijo sigue creciendo hasta el final del pico y tarda varios minutos en desaparecer. En este guion, la espera promedio es de 54.7 s con el plan fijo, 49.4 s con el split y 32.2 s con la mixta."));

// 4. Discusión
add(h1("4. Análisis y discusión"));
add(p("**Cuándo funciona y por qué.** La propuesta funciona mejor cuando la demanda es alta y desbalanceada, que es la condición de la hora pico real. En ese caso el problema es de capacidad: con 34 s de verde, el acceso de García Roel en A recibe más vehículos de los que puede desfogar y la fila crece sin límite. En modo pico, la regla 5 extiende ese verde mientras la demanda se mantiene alta (hasta 60 s) y la regla 4 lo devuelve a la transversal en cuanto el acceso se vacía, de modo que el verde se asigna donde hay vehículos. Con demanda baja o balanceada no existe un eje al que convenga darle más tiempo; ahí cualquier ajuste agrega pérdidas por cambios de fase y rompe el desfase. Por eso la condición de desbalance (ρ) es tan importante como el umbral de entrada: gracias a ella la mixta queda igual al plan fijo con tráfico balanceado, mientras que B y Q-Learning empeoran 24 % y 90 %."));
add(p("**Limitaciones observadas.** En el escenario medio la mejora no es concluyente (27.0 contra 27.8 s, dentro de la variación entre semillas), y la espera en B sube de 8.4 a 12.1 s porque los controladores pasan en promedio 11 min por hora en modo pico y A le envía grupos de vehículos fuera de la coordinación del desfase. En el pico, la mixta deja 19.5 s de espera por encima del control actuado puro, que es el costo de conservar el plan fijo fuera del pico. La detección también tiene un retraso inherente: el promedio de 60 s y la necesidad de que se forme fila hacen que la mixta entre al modo pico 3.6 min después del inicio del pico del guion."));
add(p("**¿Se reduce la congestión o solo se desplaza?** La Fig. 4b muestra que parte del problema se traslada: al liberar A, la espera en B sube de 8.5 a 18.8 s y en C de 12.4 a 27.7 s, porque reciben más vehículos por minuto. Sin embargo, el balance del sistema es claramente positivo: la espera total del corredor baja 51 %, salen 7.4 % más vehículos por hora y B y C se mantienen por debajo de 30 s. Las decisiones locales de A benefician al corredor porque A era el cuello de botella; en un corredor con varias intersecciones saturadas, el aumento de flujo hacia aguas abajo podría generar bloqueos, por lo que el aviso entre vecinos y una regla de contrapresión son el siguiente paso natural. La coordinación sí tiene efecto medible: en el split, el aviso de la intersección vecina reduce la espera del corredor en el pico de 142.5 a 121.3 s."));
add(p("**Efecto de las reglas y los parámetros.** La estabilidad que pidió SEMEX se interpretó de dos formas y los resultados permiten compararlas. Sostener cada decisión durante dos ciclos (B') impide reaccionar cuando el acceso se vacía y empeora todos los escenarios fuera del pico. La alternativa adoptada en la mixta es no tocar el plan mientras no hay pico y, dentro del pico, permitir que el control responda a la fila. En el split, la permanencia también tiene un costo claro: con 30 s entre ajustes la espera en el pico es de unos 85 s y con 600 s sube a 143 s. El umbral *D*_{pico} representa un compromiso entre ganar más en el pico (2.5) y no actuar con tráfico parejo (3.0). Q-Learning aprendió una política que casi siempre mantiene el verde hasta el máximo; funciona en el pico, pero su estado no incluye al vecino ni una regla de inactividad con poca demanda, y por eso pierde fuera de las condiciones de entrenamiento."));
add(p("**Seguridad, escalabilidad y valor para SEMEX.** Las restricciones de seguridad se cumplen por diseño y se verificaron en todas las corridas. La solución es descentralizada: cada controlador usa sus cuatro detectores y el aviso de sus vecinos, con un costo de cálculo constante por paso, por lo que agregar intersecciones aumenta el costo de forma lineal. Para SEMEX, la propuesta tiene tres ventajas prácticas: puede configurarse en controladores actuados existentes con lazos inductivos, su comportamiento se explica con cuatro parámetros y seis reglas, y fuera del pico conserva el plan vigente, que es el respaldo natural ante una falla de detectores."));
add(p("**Supuestos y diferencias con una implementación real.** El modelo usa un carril por acceso, solo movimientos rectos, sin peatones ni transporte público, llegadas de Poisson con tasa constante por hora, un IDM sin calibrar y detectores sin fallas. Los umbrales se eligieron con las mismas corridas de evaluación, por lo que deben validarse con datos independientes. Durante el reto también se exploró una variante con vueltas y cuatro fases; en ella, la mixta sin recalibrar aumentó la espera en el pico de 177 a 200 s, lo que indica que los umbrales dependen de la estructura de fases del cruce y deben ajustarse para cada intersección antes de implementarse."));
add(p("**Retroalimentación incorporada.** En la sesión del 10 de noviembre, SEMEX pidió considerar lo que una intersección desfoga hacia la siguiente; por eso el modelo es un corredor con aviso entre controladores y todas las métricas se reportan para el corredor y por intersección. En la revisión del avance se pidió verificar que nada favoreciera al controlador adaptativo, considerar una permanencia de uno a dos ciclos y presentar conclusiones con porcentajes en varios escenarios. Se respondió con números aleatorios comunes, el mismo caso base para todas las métricas, la política B' y la comparación en cinco escenarios. En la presentación final se recomendó mostrar que los agentes que se ven en Unity son exactamente los del modelo en Python; para atenderlo se agregó al cuaderno de Colab una sección que genera la misma corrida que lee Unity, la compara cuadro por cuadro con el archivo del proyecto (1,799 de 1,799 cuadros idénticos) y la anima en 2D. Quedan como trabajo futuro la validación de umbrales con datos reales, la simulación de fallas de detectores y el cálculo del reparto con el método de Webster."));

// 5. Conclusiones
add(h1("5. Conclusiones"));
add(p("Se cumplieron los cuatro objetivos: se construyó un modelo multiagente del corredor García Roel con los aforos de SEMEX, se compararon seis políticas bajo condiciones idénticas de demanda y duración, se integró una visualización en Unity que reproduce exactamente el estado del modelo y se cuantificó el efecto con los indicadores del reto. La política mixta reduce 51 % la espera promedio en la hora pico (de 161.9 a 79.5 s), 61 % la fila máxima y 32 % el tiempo de recorrido, y atiende 7.4 % más vehículos por hora, con mejora en las 10 semillas. Con demanda baja no modifica ningún ciclo y con tráfico balanceado solo el 1.1 %, y en el promedio de las semillas nunca es peor que el plan actual."));
add(p("La principal contribución es mostrar que no es necesario adaptar los semáforos todo el día para reducir la congestión de la hora pico: el control actuado puro gana más en el pico, pero cambia los tiempos en casi la mitad de los ciclos sin pico y empeora con tráfico balanceado; Q-Learning tiene el mismo problema y es más difícil de auditar. La mixta ofrece un punto intermedio estable, interpretable y compatible con la infraestructura actual. Sus limitaciones son una mejora no significativa con demanda media, el traslado parcial de la espera a las intersecciones siguientes y umbrales que dependen de la geometría del cruce. Como trabajo futuro se propone validar los umbrales con datos de detectores reales, incluir vueltas, varios carriles y peatones, simular fallas de sensores, agregar contrapresión entre intersecciones y calcular el reparto de verdes con el método de Webster."));

// Declaración de uso de IA
add(h1("Declaración de uso de inteligencia artificial"));
add(p("En el proyecto se utilizó un asistente de inteligencia artificial generativa (Claude, de Anthropic) como apoyo en la programación, la redacción y la revisión de este documento. El equipo definió el modelo, las políticas de control y el diseño experimental, y revisó y validó el código, los resultados y el texto final."));

// Referencias
add(h1("Referencias"));
const refs = [
  "F. V. Webster, *Traffic Signal Settings*, Road Research Technical Paper no. 39. London, U.K.: HMSO, 1958.",
  "P. Koonce *et al.*, *Traffic Signal Timing Manual*, Rep. FHWA-HOP-08-024. Washington, DC, USA: Federal Highway Administration, 2008.",
  "P. B. Hunt, D. I. Robertson, R. D. Bretherton, and R. I. Winton, “SCOOT: A traffic responsive method of coordinating signals,” Transport and Road Research Laboratory, Crowthorne, U.K., Lab. Rep. 1014, 1981.",
  "A. G. Sims and K. W. Dobinson, “The Sydney coordinated adaptive traffic (SCAT) system philosophy and benefits,” *IEEE Trans. Veh. Technol.*, vol. 29, no. 2, pp. 130–137, 1980.",
  "A. L. C. Bazzan, “Opportunities for multiagent systems and multiagent reinforcement learning in traffic control,” *Auton. Agents Multi-Agent Syst.*, vol. 18, no. 3, pp. 342–375, 2009.",
  "M. Wiering, “Multi-agent reinforcement learning for traffic light control,” in *Proc. 17th Int. Conf. Mach. Learn. (ICML)*, 2000, pp. 1151–1158.",
  "H. Wei, G. Zheng, V. Gayah, and Z. Li, “A survey on traffic signal control methods,” arXiv:1904.08117, 2019.",
  "SEMEX, “Aforos vehiculares de 15 minutos y croquis de las intersecciones de Av. García Roel,” material del reto, TC2008B.306, Tecnológico de Monterrey, 2026.",
  "R. Betanzos (SEMEX), sesiones con el socio formador del 10 y 26 de noviembre de 2026, TC2008B.306, Tecnológico de Monterrey.",
  "M. Wooldridge, *An Introduction to MultiAgent Systems*, 2nd ed. Chichester, U.K.: Wiley, 2009.",
  "J. Foramitti, “AgentPy: A package for agent-based modeling in Python,” *J. Open Source Softw.*, vol. 6, no. 62, p. 3065, 2021.",
  "M. Treiber, A. Hennecke, and D. Helbing, “Congested traffic states in empirical observations and microscopic simulations,” *Phys. Rev. E*, vol. 62, no. 2, pp. 1805–1824, 2000.",
  "C. J. C. H. Watkins and P. Dayan, “Q-learning,” *Mach. Learn.*, vol. 8, no. 3–4, pp. 279–292, 1992.",
  "S. J. Bradtke and M. O. Duff, “Reinforcement learning methods for continuous-time Markov decision problems,” in *Adv. Neural Inf. Process. Syst. 7*, 1995, pp. 393–400.",
  "R. S. Sutton and A. G. Barto, *Reinforcement Learning: An Introduction*, 2nd ed. Cambridge, MA, USA: MIT Press, 2018.",
  "D. Bertsekas, *Dynamic Programming and Optimal Control*, vol. 1, 4th ed. Belmont, MA, USA: Athena Scientific, 2017.",
  "Unity Technologies, “Unity 6 User Manual,” 2025. [Online]. Available: https://docs.unity3d.com/Manual/",
];
refs.forEach((r, i) => add(new Paragraph({ children: [new TextRun({ text: `[${i + 1}]`, size: 18, font: FUENTE }), new TextRun({ text: "\t", size: 18 }), ...runs(r, { size: 18 })],
  tabStops: [{ type: "left", position: 480 }], indent: { left: 480, hanging: 480 }, spacing: { after: 30 }, alignment: AlignmentType.LEFT })));

const doc = new Document({
  creator: "Equipo 2",
  title: "Control semafórico mixto para el corredor García Roel",
  description: "Reporte final del reto SEMEX, TC2008B.306",
  styles: { default: { document: { run: { font: FUENTE, size: 22 } } } },
  numbering: { config: [
    { reference: "vinetas", levels: [{ level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT,
      style: { paragraph: { indent: { left: 360, hanging: 240 } } } }] },
    { reference: "reglas", levels: [{ level: 0, format: LevelFormat.DECIMAL, text: "%1.", alignment: AlignmentType.LEFT,
      style: { paragraph: { indent: { left: 480, hanging: 300 } } } }] },
  ] },
  sections: [{
    properties: { page: { size: { width: 12240, height: 15840 }, margin: { top: 1300, bottom: 1300, left: 1440, right: 1440 } } },
    footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER,
      children: [new TextRun({ children: [PageNumber.CURRENT], size: 18, font: FUENTE })] })] }) },
    children: hijos,
  }],
});

Packer.toBuffer(doc).then((buf) => {
  const salida = path.join(AQUI, "Equipo02_SEMEX_ReporteFinal.docx");
  fs.writeFileSync(salida, buf);
  console.log(salida);
});
