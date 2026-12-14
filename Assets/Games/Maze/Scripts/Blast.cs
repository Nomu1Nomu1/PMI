using UnityEngine;
using UnityEngine.Pool;

public class Blast : MonoBehaviour
{
    [SerializeField] private ParticleSystem fx;
    [SerializeField] private float lifetime = 0.4f;

    private IObjectPool<Blast> pool;
    private float timer;

    public void Init(IObjectPool<Blast> owner) => pool = owner;

    public void Begin()
    {
        timer = lifetime;
        gameObject.SetActive(true);
        fx.Clear();
        fx.Play();
    }

    private void Update()
{
    timer -= Time.deltaTime;
    if (timer > 0f) return;

    if (pool != null) pool.Release(this);
    else gameObject.SetActive(false); // objek bukan hasil pool: matikan saja
}
}