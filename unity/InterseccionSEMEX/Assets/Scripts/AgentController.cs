// Cliente en C# basado en AgentController.cs de clase.
// Le pide a Python (agent.py) el siguiente paso con un POST (pull) y le pasa a cada
// corredor lo que llegó en el JSON: ahí se crean, se mueven o se quitan los coches.
//   Unity -> Python: {"paso": 12, "escenario": "alta", "politica": "split", "cuantos": 1}
//   Python -> Unity: {"paso": 13, "fin": false, "fija": {...}, "adaptativa": {...}}
// "fija" y "adaptativa" tienen la forma de la clase Replay (DatosReplay.cs) y traen
// en "cuadros" los segundos nuevos.

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class PeticionData
{
    public int paso;
    public string escenario;
    public string politica;
    public int cuantos;      // cuántos segundos de simulación se piden (más de 1 cuando va en cámara rápida)
    public int fases;        // modelo de semáforos: 2 (simulacion.py) o 4 (simulacion_4fases.py)
}

[Serializable]
public class PasoData
{
    public int paso;
    public bool fin;         // ya se acabó la hora de simulación
    public Replay fija;
    public Replay adaptativa;
}

public class AgentController : MonoBehaviour
{
    public string url = "http://localhost:8585";
    public Corredor3D arriba;   // tiempos fijos
    public Corredor3D abajo;    // política adaptativa

    [NonSerialized] public bool listo;    // ya llegó el primer paso de esta corrida
    [NonSerialized] public bool fallo;    // no se pudo conectar con Python
    [NonSerialized] public float hasta;   // segundo de simulación hasta el que hacen falta datos

    string escenario, politica;
    int fases = 2;
    Paleta paleta;
    Camera camArriba, camAbajo;
    int paso = 0;
    int corrida = 0;
    bool esperando = false;
    bool fin = false;

    void Start()
    {
        // para que siga pidiendo pasos aunque la ventana de Unity no tenga el foco
        Application.runInBackground = true;
    }

    // empieza una corrida nueva (al dar Play o al cambiar de escenario o de política)
    public void Iniciar(string escenario, string politica, int fases, Paleta paleta, Camera camArriba, Camera camAbajo)
    {
        this.escenario = escenario;
        this.politica = politica;
        this.fases = fases;
        this.paleta = paleta;
        this.camArriba = camArriba;
        this.camAbajo = camAbajo;
        paso = 0;
        corrida++;
        listo = false;
        fin = false;
        esperando = false;
    }

    void Update()
    {
        if (escenario == null || fallo || fin || esperando) return;
        if (!listo || arriba.NumCuadros < hasta) StartCoroutine(PedirPaso());
    }

    IEnumerator PedirPaso()
    {
        esperando = true;
        int miCorrida = corrida;
        PeticionData peticion = new PeticionData();
        peticion.paso = paso;
        peticion.escenario = escenario;
        peticion.politica = politica;
        peticion.fases = fases;
        peticion.cuantos = listo ? Mathf.Clamp(Mathf.CeilToInt(hasta - arriba.NumCuadros), 1, 30) : 1;
        string json = JsonUtility.ToJson(peticion);
        if (paso % 60 == 0) Debug.Log("Unity -> Python: " + json);

        using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.timeout = 5;

            yield return www.SendWebRequest();

            // si mientras tanto cambiaron de escenario, esta respuesta ya no sirve
            if (miCorrida != corrida) yield break;

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("No se pudo conectar con agent.py (" + url + "): " + www.error);
                fallo = true;
            }
            else
            {
                PasoData datos = JsonUtility.FromJson<PasoData>(www.downloadHandler.text);
                if (paso % 60 == 0)
                    Debug.Log("Python -> Unity: paso " + datos.paso + ", " + datos.fija.cuadros[0].ids.Length + " vehículos (fija)");
                Recibir(datos);
            }
        }

        esperando = false;
    }

    void Recibir(PasoData datos)
    {
        paso = datos.paso;
        fin = datos.fin;
        if (datos.fin) return;

        if (!listo)
        {
            // primer paso: datos del corredor (calles, demanda, política) y coches desde cero
            arriba.Usar(datos.fija, paleta, camArriba);
            abajo.Usar(datos.adaptativa, paleta, camAbajo);
            listo = true;
        }
        else
        {
            arriba.Agregar(datos.fija.cuadros);
            abajo.Agregar(datos.adaptativa.cuadros);
        }
    }
}
