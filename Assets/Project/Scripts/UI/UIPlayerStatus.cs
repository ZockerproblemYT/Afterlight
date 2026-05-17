using UnityEngine;
using UnityEngine.UI;

public class UIPlayerStatus : MonoBehaviour
{
    public Slider healthSlider;
    public Slider hungerSlider;
    public Slider thirstSlider;

    public PlayerStats playerStats;

    void Update()
    {
        if (playerStats == null)
            return;

        if (healthSlider != null)
            healthSlider.value = playerStats.currentHealth;

        if (hungerSlider != null)
            hungerSlider.value = playerStats.hunger;

        if (thirstSlider != null)
            thirstSlider.value = playerStats.thirst;
    }
}
