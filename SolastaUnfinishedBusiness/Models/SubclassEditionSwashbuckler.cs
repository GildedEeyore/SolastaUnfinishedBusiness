using System.Collections;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Swashbuckler features on the Roguish Swashbuckler definition. Fancy Footwork and Rakish Audacity already match the
// 2024 text, so only Panache (level 9), Dashing Strikes (level 13) and Master Duelist (level 17) are swapped
internal static class SubclassEditionSwashbuckler
{
    private const string Name = "RoguishSwashbuckler";

    private static bool _is2024;

    // Cunning Strike only exists on the Rogue in the 2024 settings. Otherwise, in the 2024 version, the subclass brings it
    // itself, so Goad, Awe, Invigorate and Parrying Stance always have the pool they spend from
    internal static void RefreshStandaloneFeatures()
    {
        if (!DatabaseRepository.GetDatabase<CharacterSubclassDefinition>().TryGetElement(Name, out var subclass))
        {
            return;
        }

        var cunningStrike = Tabletop2024Context._featureSetRogueCunningStrike;

        if (cunningStrike == null)
        {
            return;
        }

        subclass.FeatureUnlocks.RemoveAll(x => x.FeatureDefinition == cunningStrike);

        if (_is2024 && !Main.Settings.EnableRogueCunningStrike2024)
        {
            subclass.FeatureUnlocks.Add(new FeatureUnlockByLevel(cunningStrike, 5));
        }

        subclass.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
    }

    internal static void SetEdition(bool is2024)
    {
        _is2024 = is2024;
        RefreshStandaloneFeatures();
    }

    internal static FeatureDefinition BuildPanache()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}2024Panache")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(Tabletop2024Context.PowerCunningStrikeGoad, Tabletop2024Context.PowerCunningStrikeAwe)
            .AddToDB();
    }

    internal static FeatureDefinition BuildDashingStrikes()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}2024DashingStrikes")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                Tabletop2024Context.PowerCunningStrikeInvigorate, Tabletop2024Context.PowerCunningStrikeParryingStance)
            .AddToDB();
    }

    // Master Duelist: right after the Sneak Attack lands, one more attack against the same target if it is the only
    // creature within 5 feet. Limited to once per turn so the extra attack can't chain
    internal static FeatureDefinition BuildMasterDuelist()
    {
        var feature = FeatureDefinitionBuilder
            .Create($"Feature{Name}2024MasterDuelist")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedByMeMasterDuelist())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}2024MasterDuelist")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(feature)
            .AddToDB();
    }

    private sealed class PhysicalAttackFinishedByMeMasterDuelist : IPhysicalAttackFinishedByMe
    {
        private const string Key = "RoguishSwashbuckler2024MasterDuelist";

        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            // only after the Sneak Attack was used, and never on the attack it grants
            if (!attacker.OncePerTurnIsValid(Key) ||
                (attacker.OncePerTurnIsValid("AdditionalDamageRogueSneakAttack") &&
                 attacker.OncePerTurnIsValid("AdditionalDamageRoguishSwashbucklerRakishAudacity1v1")) ||
                defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.IsWithinRange(defender, 1) ||
                Gui.Battle == null ||
                Gui.Battle.AllContenders.Any(x =>
                    x != attacker && x != defender &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    attacker.IsWithinRange(x, 1)))
            {
                yield break;
            }

            var attackModeMain = attacker.FindActionAttackMode(Id.AttackMain);

            if (attackModeMain == null)
            {
                yield break;
            }

            attacker.IncrementSpecialFeatureUses(Key);
            attacker.MyExecuteActionAttack(Id.AttackFree, defender, attackModeMain, new ActionModifier());
        }
    }
}
