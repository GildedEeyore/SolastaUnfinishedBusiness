using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.CustomUI;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using Resources = SolastaUnfinishedBusiness.Properties.Resources;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Mage Hand

    internal const string MageHandName = "MageHand";
    internal const string MageHandLegerdemianName = "MageHandLegerdemian";
    private const string MageHandProxyName = $"Proxy{MageHandName}";
    private const string MageHandLegerdemianProxyName = $"Proxy{MageHandLegerdemianName}";

    // the Mage Hand the character controls, if it is on the battlefield
    internal static GameLocationCharacter GetMageHand(RulesetCharacter caster)
    {
        var proxy = caster?.ControlledEffectProxies.FirstOrDefault(x =>
            x.EffectProxyDefinition.Name is MageHandProxyName or MageHandLegerdemianProxyName);

        return proxy == null ? null : GameLocationCharacter.GetFromActor(proxy);
    }

    // The hand is an effect proxy placed at a point you choose. It can't attack. As an action you move it up to 30 feet,
    // and casting the spell again relocates it, as in the rules (the hand vanishes if you cast the spell again).
    // The Legerdemian version is only granted by the Arcane Trickster: it is cast as a Bonus Action
    internal static SpellDefinition BuildMageHand(bool legerdemian = false)
    {
        var name = legerdemian ? MageHandLegerdemianName : MageHandName;
        var sprite = Sprites.GetSprite(MageHandName, Resources.MageHand, 128);

        // the hand is moved as an action, up to 30 feet, see ExtraActionId.ProxyMageHand
        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyDaylight, $"Proxy{name}")
            .SetGuiPresentation(Category.Proxy, Gui.NoLocalization, sprite)
            .SetPortrait(sprite)
            .SetActionId(ExtraActionId.ProxyMageHand)
            .SetCanMove()
            .SetAdditionalFeatures(FeatureDefinitionMoveModes.MoveModeFly6)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(0)
            .SetCastingTime(legerdemian ? ActivationTime.BonusAction : ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetUniqueInstance()
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(ArcaneSword.EffectDescription)
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(proxy)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(SkipEffectRemovalOnLocationChange.Always)
            .AddToDB();

        ForceGlobalUniqueEffects.AddToGroup(ForceGlobalUniqueEffects.Group.MageHand, spell);

        return spell;
    }

    #endregion
}
