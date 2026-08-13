using UnityEngine;
using Afterlight.Player;

public class PlayerStats : MonoBehaviour
{
    private PlayerContext playerContext;
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Survival")]
    public float hunger = 100f;
    public float thirst = 100f;

    [Header("Decay Settings")]
    public float hungerDecayRate = 2f;
    public float thirstDecayRate = 3f;

    [Header("Carry Weight")]
    public float maxCarryWeight = 100f;     // maximale Traglast
    [SerializeField] private float currentWeight = 0f;  // aktuelles Gewicht

    // Property für Zugriff durch andere Systeme (z. B. BuildingManager)
    public float CurrentWeight => currentWeight;

    void Awake()
    {
        playerContext = GetComponent<PlayerContext>();
    }

    void Start()
    {
        currentHealth = maxHealth;
    }

    void Update()
    {
        if (playerContext == null || !playerContext.IsConfigured || !playerContext.HasServerAuthority)
            return;

        UpdateSurvival();
        ClampValues();
    }

    // -------------------
    // 🧠 SURVIVAL LOGIK
    // -------------------
    void UpdateSurvival()
    {
        hunger -= Time.deltaTime * hungerDecayRate;
        thirst -= Time.deltaTime * thirstDecayRate;

        if (hunger <= 0 || thirst <= 0)
            TakeDamage(Time.deltaTime * 5f);

        if (currentHealth <= 0)
            Die();
    }

    void ClampValues()
    {
        hunger = Mathf.Clamp(hunger, 0, 100);
        thirst = Mathf.Clamp(thirst, 0, 100);
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
    }

    // -------------------
    // 🧱 GEWICHTSLOGIK
    // -------------------
    public void SetWeight(float newWeight)
    {
        currentWeight = Mathf.Max(0f, newWeight);
    }

    public bool IsOverencumbered()
    {
        return currentWeight > maxCarryWeight;
    }

    // -------------------
    // 🍖 EFFEKTE
    // -------------------
    public void RestoreHunger(float amount)
    {
        hunger = Mathf.Min(hunger + amount, 100f);
    }

    public void RestoreThirst(float amount)
    {
        thirst = Mathf.Min(thirst + amount, 100f);
    }

    public void ApplyEffect(ConsumableEffect effect, int value)
    {
        switch (effect)
        {
            case ConsumableEffect.RestoreHunger:
                RestoreHunger(value);
                Debug.Log($"Hunger wiederhergestellt: +{value}");
                break;

            case ConsumableEffect.RestoreThirst:
                RestoreThirst(value);
                Debug.Log($"Durst wiederhergestellt: +{value}");
                break;

            default:
                Debug.Log("Consumable ohne Effekt benutzt.");
                break;
        }
    }

    // -------------------
    // ⚔️ SCHADEN / TOD
    // -------------------
    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
    }

    void Die()
    {
        Debug.Log("☠️ Player died.");
        // TODO: Respawn / Game Over Logic
    }
}
