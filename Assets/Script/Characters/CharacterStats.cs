using System;
using UnityEngine;

public class CharacterStats : MonoBehaviour, IDamageable
{
    [HideInInspector] public CharacterData_SO characterData;
    [HideInInspector] public AttackData_SO attackData;

    public event Action OnTakeDamage;
    public event Action OnDeath;

    private int currentHealth;
    private int currentDefence;

    public void Init(CharacterData_SO charData, AttackData_SO atkData)
    {
        characterData = charData;
        attackData = atkData;
        ResetToInitial();
    }

    public void ResetToInitial()
    {
        if (characterData != null)
        {
            currentHealth = characterData.maxHealth;
            currentDefence = characterData.baseDefence;
        }
    }

    public void TakeDamage(int damage)
    {
        int actualDamage = Mathf.Max(0, damage - currentDefence);
        currentHealth = Mathf.Max(0, currentHealth - actualDamage);

        OnTakeDamage?.Invoke();

        if (currentHealth <= 0)
        {
            OnDeath?.Invoke();
        }
    }

    public bool IsDead()
    {
        return currentHealth <= 0;
    }

    public int CurrentHealth => currentHealth;
    public int MaxHealth => characterData != null ? characterData.maxHealth : 0;
    public int CurrentDefence => currentDefence;
    public float AttackRange => attackData != null ? attackData.attackRange : 0f;
    public float SkillRange => attackData != null ? attackData.skillRange : 0f;
    public float CoolDown => attackData != null ? attackData.coolDown : 0f;
    public float SkillCoolDown => attackData != null ? attackData.skillCoolDown : 0f;
}
