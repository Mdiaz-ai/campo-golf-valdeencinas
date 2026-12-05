/// <summary>
/// Objeto que, mientras lo llevas en la mano, tiene una acción propia (F o clic derecho):
/// beberse un refresco, un café, una caña...
/// </summary>
public interface IUsableItem
{
    /// <summary>Verbo que se muestra ("beber"). Null si ahora no se puede usar.</summary>
    string UseVerb { get; }
    void Use(PlayerInteractor player);
}

/// <summary>
/// Algo que acepta el objeto que llevas en la mano al pulsar E mirándolo
/// (la papelera se traga la lata, el camarero recoge el vaso...).
/// </summary>
public interface IItemReceiver
{
    bool CanReceive(Grabbable item);
    /// <summary>Texto de la acción, p. ej. "tirar la lata a la papelera".</summary>
    string ReceivePrompt(Grabbable item);
    void Receive(Grabbable item, PlayerInteractor player);
}
