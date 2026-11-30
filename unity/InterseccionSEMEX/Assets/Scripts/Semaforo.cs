// Componente del prefab Semaforo (Assets/Prefabs/Semaforo.prefab).
// Es el agente Semaforo de Python: solo muestra el color que manda su controlador.
using UnityEngine;

public class Semaforo : MonoBehaviour
{
    // focos del prefab (se asignan en el Inspector)
    public Renderer rojo;
    public Renderer amarillo;
    public Renderer verde;

    // luz: 0 rojo, 1 verde, 2 verde intermitente, 3 amarillo
    public void Poner(int luz, bool parpadeo, Paleta paleta)
    {
        rojo.sharedMaterial = paleta.Unlit(luz == 0 ? new Color(1f, 0.1f, 0.1f) : new Color(0.25f, 0.05f, 0.05f));
        amarillo.sharedMaterial = paleta.Unlit(luz == 3 ? new Color(1f, 0.8f, 0.05f) : new Color(0.25f, 0.2f, 0.03f));
        bool prendido = luz == 1 || (luz == 2 && parpadeo);
        verde.sharedMaterial = paleta.Unlit(prendido ? new Color(0.1f, 1f, 0.3f) : new Color(0.03f, 0.22f, 0.08f));
    }
}
