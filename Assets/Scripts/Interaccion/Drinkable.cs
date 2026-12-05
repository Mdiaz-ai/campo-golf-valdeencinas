using UnityEngine;

/// <summary>
/// Bebida que se puede coger y beber a sorbos (F o clic derecho con ella en la mano).
/// Hereda de Grabbable: se coge, se suelta y se lanza igual que cualquier objeto.
/// Al acabarla queda vacía y se puede tirar a una papelera.
/// </summary>
public class Drinkable : Grabbable, IUsableItem
{
    public int sips = 3;
    public string emptyName = "lata vacía";
    [Tooltip("Lo que sube al beber (líquido del vaso). Se va vaciando sorbo a sorbo.")]
    public Transform liquid;
    [TextArea(1, 3)] public string[] reactions = { "¡Qué fresquito!", "Ahhh, cómo entra.", "Justo lo que hacía falta." };

    int left;
    string fullName;
    Vector3 liquidScale, liquidPos;

    public bool IsEmpty => left <= 0;

    protected override void Awake()
    {
        base.Awake();
        fullName = displayName;
        left = sips;
        if (liquid != null) { liquidScale = liquid.localScale; liquidPos = liquid.localPosition; }
    }

    public string UseVerb => left > 0 ? "beber" : null;

    public void Use(PlayerInteractor player)
    {
        if (left <= 0) return;
        left--;
        GameAudio.Play(GameAudio.Sfx.Sip, transform.position, 0.7f, Random.Range(0.9f, 1.1f));
        FirstPersonController.Instance?.Kick(6f);   // echas la cabeza un poco hacia atrás al beber
        UpdateLiquid();
        if (left == 0)
        {
            displayName = emptyName;
            HUD.Instance?.Toast("Te lo has terminado. El envase vacío va a la papelera.", 2.5f);
        }
        else if (reactions.Length > 0)
        {
            HUD.Instance?.Toast(reactions[Random.Range(0, reactions.Length)], 1.6f);
        }
    }

    void UpdateLiquid()
    {
        if (liquid == null) return;
        float k = sips > 0 ? left / (float)sips : 0f;
        liquid.gameObject.SetActive(k > 0f);
        liquid.localScale = new Vector3(liquidScale.x, liquidScale.y * k, liquidScale.z);
        liquid.localPosition = liquidPos - Vector3.up * liquidScale.y * (1f - k);
    }

    public override void ResetAt(Vector3 position, Quaternion rotation)
    {
        base.ResetAt(position, rotation);
        left = sips;
        displayName = fullName;
        UpdateLiquid();
    }
}
