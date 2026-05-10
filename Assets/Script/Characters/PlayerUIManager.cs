using UnityEngine;
using UnityEngine.UI;

public class PlayerUIManager : MonoBehaviour
{
    [SerializeField] private RawImage healthBar;
    [SerializeField] private Image strengthBar;

    private static readonly int CurrentHP = Shader.PropertyToID("_CurrentHP");

    public void UpdateHealthBar(int currentHealth, int maxHealth)
    {
        if (healthBar == null || maxHealth <= 0) return;

        float normalizedHealth = Mathf.Clamp01((float)currentHealth / maxHealth);
        healthBar.material.SetFloat(CurrentHP, normalizedHealth);
    }

    public void UpdateStrengthBar(int currentStrength, int maxStrength)
    {
        if (maxStrength > 0 && strengthBar != null)
        {
            strengthBar.fillAmount = (float)currentStrength / maxStrength;
        }
    }
}
