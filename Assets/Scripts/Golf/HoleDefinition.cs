using UnityEngine;

/// <summary>Datos de un hoyo del recorrido.</summary>
public class HoleDefinition : MonoBehaviour
{
    public int number = 1;
    public int par = 3;
    public string holeName = "El Encinar";
    public Transform tee;
    public HoleCup cup;

    public float Length => tee != null && cup != null
        ? Vector2.Distance(new Vector2(tee.position.x, tee.position.z), new Vector2(cup.transform.position.x, cup.transform.position.z))
        : 0f;
}
