using UnityEngine;
using UnityEngine.Pool;

public class BlastPool : MonoBehaviour
{
    public static BlastPool Instance { get; private set; }

    [SerializeField] private Blast prefab;
    private ObjectPool<Blast> pool;

    private void Awake()
    {
        Instance = this;
        pool = new ObjectPool<Blast>(
            createFunc: () =>
            {
                var b = Instantiate(prefab, transform);
                b.gameObject.SetActive(false);
                b.Init(pool);
                return b;
            },
            actionOnRelease: b => b.gameObject.SetActive(false),
            actionOnDestroy: b => Destroy(b.gameObject),
            defaultCapacity: 16, maxSize: 64);
    }

    public void Spawn(Vector3 position)
    {
        var b = pool.Get();
        b.transform.position = position; // posisi diset saat masih nonaktif
        b.Begin();
    }
}