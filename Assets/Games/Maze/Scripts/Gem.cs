using UnityEngine;

public class Gem : MonoBehaviour
{
    [SerializeField] private int points = 10;
    [SerializeField] private AudioClip collectSound; // diisi per prefab: oranye dan biru beda suara

    public void Collect()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(collectSound);
        GameManager.Instance.AddScore(points);
        GameManager.Instance.GemCollected();
        Destroy(gameObject);
    }
}