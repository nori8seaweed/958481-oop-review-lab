using UnityEngine;

public class HealthLabel : MonoBehaviour
{
    [SerializeField] Health health;

    void OnEnable()
    {
        if (health != null)
            health.Changed += Show;
    }

    void OnDisable()
    {
        if (health != null)
            health.Changed -= Show;
    }

    void Show(int value)
    {
    }
}
