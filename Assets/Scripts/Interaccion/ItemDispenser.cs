using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dispensador con OBJECT POOLING: crea todos los objetos una sola vez al empezar (desactivados)
/// y los reutiliza. Cuando se acaban, recicla el más antiguo que no tenga el jugador en la mano.
/// Mover un objeto que ya existe es mucho más barato que instanciar uno nuevo.
/// Lo usan la barra de los bares (refrescos) y, por herencia, las cestas de bolas (BallDispenser).
/// </summary>
public class ItemDispenser : MonoBehaviour, IInteractable
{
    public Grabbable itemPrefab;
    public Transform spawnPoint;
    public int poolSize = 6;
    [Tooltip("Verbo de la acción, p. ej. \"pedir un refresco\"")]
    public string actionText = "sacar objeto";

    readonly Queue<Grabbable> available = new Queue<Grabbable>();
    readonly List<Grabbable> active = new List<Grabbable>();

    public int AvailableCount => available.Count;

    protected virtual void Awake()
    {
        if (itemPrefab == null) return;
        Transform poolRoot = new GameObject("Pool_" + name).transform;
        for (int i = 0; i < poolSize; i++)
        {
            Grabbable item = Instantiate(itemPrefab, poolRoot);
            item.name = itemPrefab.name + "_" + i;
            item.owner = this;
            OnCreated(item);
            item.gameObject.SetActive(false);
            available.Enqueue(item);
        }
    }

    /// <summary>Punto de extensión para las clases hijas.</summary>
    protected virtual void OnCreated(Grabbable item) { }

    public virtual string Prompt => $"E: {actionText}  ({available.Count}/{poolSize} libres)";
    public virtual bool CanInteract(PlayerInteractor player) => player.Held == null && itemPrefab != null;
    public virtual void Interact(PlayerInteractor player) => Spawn();

    public Grabbable Spawn()
    {
        Transform point = spawnPoint != null ? spawnPoint : transform;
        Vector3 jitter = new Vector3(Random.Range(-0.04f, 0.04f), 0f, Random.Range(-0.04f, 0.04f));
        return SpawnAt(point.position + jitter, point.rotation);
    }

    /// <summary>Saca un objeto del pool y lo deja en un sitio concreto (p. ej. donde lo sirve el camarero).</summary>
    public Grabbable SpawnAt(Vector3 position, Quaternion rotation)
    {
        Grabbable item = available.Count > 0 ? available.Dequeue() : TakeOldest();
        if (item == null) return null;

        active.Add(item);
        item.gameObject.SetActive(true);
        item.ResetAt(position, rotation);
        return item;
    }

    Grabbable TakeOldest()
    {
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i].IsHeld) continue;
            Grabbable item = active[i];
            active.RemoveAt(i);
            return item;
        }
        return null;
    }

    public void Recycle(Grabbable item)
    {
        if (!active.Remove(item)) return;
        item.gameObject.SetActive(false);
        available.Enqueue(item);
    }
}
