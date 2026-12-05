using UnityEngine;

/// <summary>
/// Cuenta del bar (estática: la comparten los dos bares). Los camareros apuntan lo que pides
/// y en la caja registradora se paga.
/// </summary>
public static class BarTab
{
    public static float Owed { get; private set; }
    public static float Paid { get; private set; }
    public static int Items { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Owed = 0f; Paid = 0f; Items = 0; }

    public static void Add(float price) { Owed += price; Items++; }
    public static float Settle() { float p = Owed; Paid += p; Owed = 0f; return p; }
    // Formato español (coma decimal) sin depender de la globalización, que en WebGL va recortada
    public static string Money(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " €";
}

/// <summary>Caja registradora: pagas la cuenta (cajón que se abre, "ding" y ticket en pantalla).</summary>
public class CashRegister : MonoBehaviour, IInteractable
{
    public Transform drawer;
    public UnityEngine.UI.Text display;

    float drawerOpenUntil;
    Vector3 drawerClosed;

    void Awake()
    {
        if (drawer != null) drawerClosed = drawer.localPosition;
    }

    public string Prompt => BarTab.Owed > 0.001f ? $"E: pagar la cuenta ({BarTab.Money(BarTab.Owed)})" : "Caja registradora (no debes nada)";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        GameAudio.Play(GameAudio.Sfx.Register, transform.position, 0.8f);
        drawerOpenUntil = Time.time + 1.4f;
        if (BarTab.Owed > 0.001f)
        {
            float p = BarTab.Settle();
            HUD.Instance?.ShowInfo("Ticket · Bar Hoyo 19",
                $"Consumiciones: {BarTab.Items}\nTotal pagado: {BarTab.Money(p)}\n\n¡Gracias por su visita! Vuelva pronto.\n(Es dinero de mentira, no sufras.)");
        }
        else HUD.Instance?.Toast(BarTab.Paid > 0 ? "Ya está todo pagado. ¡Gracias!" : "Aún no has pedido nada. Habla con el camarero.", 2.2f);
    }

    void Update()
    {
        if (display != null) display.text = BarTab.Money(BarTab.Owed);
        if (drawer == null) return;
        Vector3 target = drawerClosed + (Time.time < drawerOpenUntil ? new Vector3(0f, 0f, -0.18f) : Vector3.zero);
        drawer.localPosition = Vector3.Lerp(drawer.localPosition, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }
}
