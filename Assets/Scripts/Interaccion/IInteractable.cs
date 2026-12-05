/// <summary>
/// Todo lo que el jugador puede usar con la tecla E: puertas, carteles, NPCs, objetos...
/// (Convención de C#: las interfaces empiezan por I mayúscula.)
/// </summary>
public interface IInteractable
{
    /// <summary>Texto que se muestra al mirar el objeto, p. ej. "E: abrir puerta".</summary>
    string Prompt { get; }

    bool CanInteract(PlayerInteractor player);

    void Interact(PlayerInteractor player);
}
