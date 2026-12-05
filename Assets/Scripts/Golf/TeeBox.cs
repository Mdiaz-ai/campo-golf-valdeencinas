using UnityEngine;

/// <summary>
/// Marcas de salida de un hoyo. Con E colocas tu bola sobre el tee y empieza el hoyo.
/// </summary>
public class TeeBox : MonoBehaviour, IInteractable
{
    public int holeIndex;

    HoleDefinition Hole => GolfManager.Instance != null ? GolfManager.Instance.holes[holeIndex] : null;

    public string Prompt
    {
        get
        {
            HoleDefinition h = Hole;
            if (h == null) return "";
            bool replay = GolfManager.Instance.CurrentHole == holeIndex || GolfManager.Instance.IsHoleDone(holeIndex);
            return $"E: {(replay ? "repetir" : "empezar")} Hoyo {h.number} «{h.holeName}» (par {h.par}, {h.Length:0} m)";
        }
    }

    public bool CanInteract(PlayerInteractor player) => Hole != null && player.Held == null;

    public void Interact(PlayerInteractor player) => GolfManager.Instance.StartHole(holeIndex);
}
