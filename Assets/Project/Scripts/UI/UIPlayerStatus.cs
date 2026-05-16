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
        healthSlider.value = playerStats.currentHealth;
        hungerSlider.value = playerStats.hunger;
        thirstSlider.value = playerStats.thirst;
    }
}
