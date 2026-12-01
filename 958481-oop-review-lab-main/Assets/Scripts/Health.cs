using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHealth = 100;
    public int Current { get; private set; }
    public bool IsDead => Current <= 0;
    public event Action Died;
    public event Action<int> Changed;

    void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(DamageInfo hit)
    {
        if (IsDead || hit.Amount <= 0)
            return;
        Current = Mathf.Max(0, Current - hit.Amount);
        Changed?.Invoke(Current);
        if (IsDead)
            Died?.Invoke();
    }
}
