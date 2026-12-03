// Un punto de una Ruta. Muévelo en la Scene view para que el carril siga la calle.
// Curva: solo da forma. Alto / FinCruce: anclas que coinciden con la línea de alto y el fin
// del cruce de Python (ver Ruta.cs).
using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    public enum Tipo { Curva, Alto, FinCruce }
    public Tipo tipo;
}
