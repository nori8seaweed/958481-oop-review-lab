using UnityEngine;

public class BadGameManager : MonoBehaviour
{
    public static BadGameManager Instance;
    public int playerHealth = 100;
    public int score;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (playerHealth <= 0)
            score += 0;
    }
}
