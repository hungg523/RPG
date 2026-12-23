using System.Numerics;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Combat;

/// <summary>
/// Authoritative combatant interface (`02` §4.4, `03` §4.2, `24` N-8, `00` D-T05 / X46).
/// </summary>
public interface ICombatant
{
    Guid Id { get; }
    string Name { get; }
    CombatantKind Kind { get; }
    int Level { get; }
    Vector2 Position { get; set; }
    bool IsAlive { get; }
    bool IsImmuneToDamage { get; }
    bool IsStunned { get; }
    bool IsFrozen { get; }

    float Health { get; set; }
    float MaxHealth { get; }
    float Mana { get; set; }
    float MaxMana { get; }
    float Energy { get; set; }
    float MaxEnergy { get; }
    float EnergyShield { get; set; }
    float MaxEnergyShield { get; }

    float Accuracy { get; }
    float Evasion { get; }
    float Armour { get; }
    float CritChance { get; }
    float CritMultiplier { get; }
    float CritAvoidance { get; }
    float BlockChance { get; }
    float BlockEffectiveness { get; }

    float GetResistance(DamageType damageType);
    float GetPenetration(DamageType damageType);
    IReadOnlyList<Modifier> GetActiveModifiers();

    void ApplyDamage(float amount);
    void Heal(float amount);
    void MarkCombatAction(double gameClockSeconds);
}
