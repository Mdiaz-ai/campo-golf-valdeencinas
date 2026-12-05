using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Acciones del Input System nuevo (Unity 6) definidas por código.
/// Igual que el "Move" que se vio en clase, pero sin depender de un asset .inputactions:
/// cada acción tiene un nombre y uno o varios bindings.
/// </summary>
public static class GameInput
{
    public static InputAction Move { get; private set; }
    public static InputAction Look { get; private set; }
    public static InputAction Jump { get; private set; }
    public static InputAction Sprint { get; private set; }
    public static InputAction Interact { get; private set; }
    public static InputAction Fire { get; private set; }
    public static InputAction Scorecard { get; private set; }
    public static InputAction Help { get; private set; }
    public static InputAction Pause { get; private set; }
    public static InputAction GoToBall { get; private set; }
    public static InputAction Quit { get; private set; }
    public static InputAction Map { get; private set; }
    public static InputAction Use { get; private set; }
    public static InputAction[] Travel { get; private set; }

    static bool initialized;

    // Si se desactiva el "domain reload" al entrar en Play, las estáticas sobreviven: las reiniciamos.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => initialized = false;

    public static void Init()
    {
        if (initialized) return;
        initialized = true;

        Move = new InputAction("Move", InputActionType.Value);
        Move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        Move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        Move.Enable();

        Look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
        Look.Enable();

        Jump = Button("Jump", "<Keyboard>/space");
        Sprint = Button("Sprint", "<Keyboard>/leftShift");
        Interact = Button("Interact", "<Keyboard>/e");
        Fire = Button("Fire", "<Mouse>/leftButton");
        Scorecard = Button("Scorecard", "<Keyboard>/tab");
        Help = Button("Help", "<Keyboard>/h");
        Pause = Button("Pause", "<Keyboard>/escape");
        GoToBall = Button("GoToBall", "<Keyboard>/b");
        Quit = Button("Quit", "<Keyboard>/q");
        Map = Button("Map", "<Keyboard>/m");
        // Usar lo que llevas en la mano (beber...): F o clic derecho
        Use = new InputAction("Use", InputActionType.Button, "<Keyboard>/f");
        Use.AddBinding("<Mouse>/rightButton");
        Use.Enable();

        Travel = new InputAction[7];
        for (int i = 0; i < Travel.Length; i++)
            Travel[i] = Button("Travel" + (i + 1), "<Keyboard>/" + (i + 1));
    }

    static InputAction Button(string name, string binding)
    {
        var action = new InputAction(name, InputActionType.Button, binding);
        action.Enable();
        return action;
    }
}
