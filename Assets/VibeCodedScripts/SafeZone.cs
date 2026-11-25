using UnityEngine;

// Put on an empty GameObject with a Box Collider (it is set to trigger automatically).
// UnderFurniture: head inside the box counts as hiding.
// InteriorWall: head inside the box AND crouched low counts as drop, cover and hold.
[RequireComponent(typeof(Collider))]
public class SafeZone : MonoBehaviour
{
    public enum Type { UnderFurniture, InteriorWall }
    public Type type = Type.UnderFurniture;

    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    public bool Contains(Vector3 worldPoint) => col.bounds.Contains(worldPoint);
}
