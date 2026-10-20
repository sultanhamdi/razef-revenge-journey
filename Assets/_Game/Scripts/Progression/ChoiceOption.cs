using Razef.Localization;
using Razef.Stats;
using UnityEngine;

namespace Razef.Progression
{
    public enum ChoiceKind
    {
        NewWeapon,
        Buff,
        KeepUnarmed,
    }

    /// <summary>One card (or the keep-unarmed button) offered by the Safe Room or a MathGate.</summary>
    public sealed class ChoiceOption
    {
        public ChoiceKind Kind { get; }
        public WeaponDefinition Weapon { get; }
        public BuffDefinition Buff { get; }

        public ChoiceOption(WeaponDefinition weapon) { Kind = ChoiceKind.NewWeapon; Weapon = weapon; }
        public ChoiceOption(BuffDefinition buff) { Kind = ChoiceKind.Buff; Buff = buff; }
        public ChoiceOption(ChoiceKind kind) { Kind = kind; }

        public Sprite Icon => Kind switch
        {
            ChoiceKind.NewWeapon => Weapon != null ? Weapon.icon : null,
            ChoiceKind.Buff => Buff != null ? Buff.icon : null,
            _ => null,
        };

        public string DisplayName => Kind switch
        {
            ChoiceKind.NewWeapon => Loc.WeaponName(Weapon),
            ChoiceKind.Buff => Loc.BuffName(Buff),
            _ => Loc.T("choice.keep"),
        };
    }
}
