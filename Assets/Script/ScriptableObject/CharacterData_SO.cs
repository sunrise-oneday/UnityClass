using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Character Data", menuName = "CharacterStats/Data")]
public class CharacterData_SO : ScriptableObject
{

    [Header("StatsInfo")]
    public int maxHealth;
    public int currentHealth;
    public int maxStrength;
    public int currentStrength;
    public int baseDefence;
    public int currentDefence;

}
