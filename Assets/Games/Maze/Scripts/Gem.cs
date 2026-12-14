using UnityEngine;

public class Gem : MonoBehaviour
{
    [SerializeField] private int points = 10;

    public void Collect()
    {
        GameManager.Instance.AddScore(points);
        Destroy(gameObject);
    }
}