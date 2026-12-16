using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    
    public Slider healthSlider;
    public TMP_Text healthText;
    private bool _isDead;

    private void CheckDeath()
    {
        if (_isDead || StatsManager.Instance.currentHealth > 0) return;
        _isDead = true;
        if (GameStateController.Instance != null)
            GameStateController.Instance.TriggerGameOver();
        else
            gameObject.SetActive(false);
    }

    void Start()
    {
        if (StatsManager.Instance == null)
        {
            return;
        }

        StatsManager.Instance.currentHealth = Mathf.Clamp(
            StatsManager.Instance.currentHealth,
            0,
            StatsManager.Instance.maxHealth);
        UpdateHealthUI();
        CheckDeath();
    }
    public void ChangeHealth(int amount)
    {
        if (StatsManager.Instance == null || _isDead || GameStateController.GameplayBlocked)
        {
            return;
        }

        StatsManager.Instance.currentHealth = Mathf.Clamp(
            StatsManager.Instance.currentHealth + amount,
            0,
            StatsManager.Instance.maxHealth);
        UpdateHealthUI();
        CheckDeath();
    }

    private void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = StatsManager.Instance.maxHealth;
            healthSlider.value = StatsManager.Instance.currentHealth;
        }

        if (healthText != null)
        {
            healthText.text = "Health: " + StatsManager.Instance.currentHealth + " / " + StatsManager.Instance.maxHealth;
        }
    }
}