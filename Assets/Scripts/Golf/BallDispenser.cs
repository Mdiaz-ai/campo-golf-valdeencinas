using UnityEngine;

/// <summary>
/// Cesta de bolas de prácticas. Hereda el object pooling de ItemDispenser y solo cambia
/// lo que hace con cada objeto creado (override de OnCreated): marcar la bola como de prácticas.
/// </summary>
public class BallDispenser : ItemDispenser
{
    protected override void OnCreated(Grabbable item)
    {
        if (item is GolfBall ball) ball.isPractice = true;
    }

    public override string Prompt => $"E: sacar bola de prácticas  ({AvailableCount}/{poolSize} en la cesta)";
}
