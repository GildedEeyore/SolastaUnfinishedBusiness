using System.Linq;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Subclasses.Builders;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 swaps for the subclasses that used to be pending: Wild Heart, Battle Master, Eldritch Knight, Psi Warrior,
// Warrior of the Open Hand and Thief
internal static partial class SubclassEditionContext
{
    // the unlock of a feature with exactly this name
    private static FeatureUnlockByLevel FindUnlockExact(CharacterSubclassDefinition subclass, string featureName)
    {
        var unlock = subclass.FeatureUnlocks.FirstOrDefault(x => x.FeatureDefinition.Name == featureName);

        if (unlock == null)
        {
            Main.Error($"SubclassEdition: {subclass.Name} has no feature named '{featureName}'.");
        }

        return unlock;
    }

    // the 2014 feature is hidden in the 2024 modes and the 2024 feature takes its level
    private static void ReplaceUnlock(
        FeatureSwap swap, CharacterSubclassDefinition subclass, string featureName2014, FeatureDefinition feature2024)
    {
        var unlock = FindUnlockExact(subclass, featureName2014);

        if (unlock == null)
        {
            return;
        }

        swap.Only2014.Add(unlock);
        swap.Only2024.Add(new FeatureUnlockByLevel(feature2024, unlock.Level));
    }

    private static void RemoveUnlock(FeatureSwap swap, CharacterSubclassDefinition subclass, string featureName2014)
    {
        var unlock = FindUnlockExact(subclass, featureName2014);

        if (unlock != null)
        {
            swap.Only2014.Add(unlock);
        }
    }

    private static void BuildMartialSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        // Path of the Wild Heart (the Totem Warrior)
        if (subclassDb.TryGetElement("PathOfTheSpirits", out var spirits))
        {
            var swap = GetOrCreateSwap(spirits);

            ReplaceUnlock(swap, spirits, "FeatureSetPathOfTheSpiritsSpiritSeeker",
                SubclassEditionBarbarian.BuildAnimalSpeaker());
            ReplaceUnlock(swap, spirits, "FeatureSetPathOfTheSpiritsAnimalSpiritChoices",
                SubclassEditionBarbarian.BuildRageOfTheWilds());
            ReplaceUnlock(swap, spirits, "FeatureSetPathOfTheSpiritsAnimalAspectChoices",
                SubclassEditionBarbarian.BuildAspectOfTheWilds());
            ReplaceUnlock(swap, spirits, "FeatureSetPathOfTheSpiritsSpiritWalker",
                SubclassEditionBarbarian.BuildNatureSpeaker());
            ReplaceUnlock(swap, spirits, "FeatureSetPathOfTheSpiritsHonedAnimalAspectChoices",
                SubclassEditionBarbarian.BuildPowerOfTheWilds());

            // the Totem Warrior is called Wild Heart in 2024
            var title2014 = spirits.GuiPresentation.Title;
            var description2014 = spirits.GuiPresentation.Description;

            swap.Extra = is2024 =>
            {
                spirits.GuiPresentation.title = is2024 ? "Subclass/&PathOfTheSpiritsWildHeartTitle" : title2014;
                spirits.GuiPresentation.description =
                    is2024 ? "Subclass/&PathOfTheSpiritsWildHeartDescription" : description2014;
            };
        }

        // Battle Master: 4, 5 and 6 Superiority Dice (no extra dice at level 10), 2 more maneuvers at level 10,
        // Student of War, Know Your Enemy and Relentless
        if (subclassDb.TryGetElement("MartialTactician", out var tactician))
        {
            var swap = GetOrCreateSwap(tactician);

            ReplaceUnlock(swap, tactician, "FeatureSetTacticianSharpMind",
                SubclassEditionFighter.BuildStudentOfWar());
            RemoveUnlock(swap, tactician, "PowerUseModifierTacticianGambitPoolImproviseStrategy");
            RemoveUnlock(swap, tactician, "FeatureSetTacticianTacticalAwareness");

            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionFighter.BuildKnowYourEnemy(), 7));
            swap.Only2024.Add(new FeatureUnlockByLevel(GambitsBuilders.Learn2Gambit, 10));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionFighter.BuildRelentless(), 15));
        }

        // Eldritch Knight: War Magic only replaces an attack with a cantrip, Arcane Charge and Improved War Magic
        // replace Arcane Deflection and Protective Barrier
        if (subclassDb.TryGetElement("MartialSpellShield", out var eldritchKnight))
        {
            var swap = GetOrCreateSwap(eldritchKnight);

            RemoveUnlock(swap, eldritchKnight, "PowerCasterFightingWarMagic");
            ReplaceUnlock(swap, eldritchKnight, "PowerSpellShieldArcaneDeflection",
                SubclassEditionFighter.BuildArcaneCharge());
            ReplaceUnlock(swap, eldritchKnight, "ActionAffinitySpellShieldRangedDefense",
                SubclassEditionFighter.BuildImprovedWarMagic());

            // Eldritch Strike is the mod's Blade Weaving
            swap.Extra = is2024 =>
            {
                foreach (var name in new[] { "MagicAffinitySpellShieldCombatMagicVigor" })
                {
                    SubclassEditionInventor.SwapTitle(SubclassEditionInventor.Find<FeatureDefinition>(name), is2024);
                }

                SubclassEditionInventor.SwapTitle(
                    SubclassEditionInventor.Find<ConditionDefinition>("ConditionSpellShieldBladeWeaving"), is2024);
            };
        }

        // Psi Warrior: the 2024 Psionic Energy Dice table and Guarded Mind
        if (subclassDb.TryGetElement("MartialForceKnight", out var psiWarrior))
        {
            var swap = GetOrCreateSwap(psiWarrior);

            foreach (var unlock in psiWarrior.FeatureUnlocks
                         .Where(x => x.FeatureDefinition.Name.StartsWith(
                             "PowerUseModifierMartialForceKnightPsionicInitiate"))
                         .ToArray())
            {
                swap.Only2014.Add(unlock);
            }

            var pool = SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerMartialForceKnightPsionicInitiate");
            var levels = SubclassEditionFighter.PsionicEnergyDiceLevels2024;
            var modifiers = SubclassEditionFighter.BuildPsionicEnergyDice(pool);

            for (var i = 0; i < modifiers.Length; i++)
            {
                swap.Only2024.Add(new FeatureUnlockByLevel(modifiers[i], levels[i]));
            }

            ReplaceUnlock(swap, psiWarrior, "FeatureMartialForceKnightForceOfWill",
                SubclassEditionFighter.BuildGuardedMind());

            // Protective Field replaces Kinetic Barrier and Force Drive, Psi-Powered Leap has no Disengage, the
            // Telekinetic Thrust moves a target 10 feet instead of 15 and several features take the PHB names
            var protectiveField = SubclassEditionFighter.BuildProtectiveField(pool);
            var telekineticMovement = SubclassEditionFighter.BuildTelekineticMovement(pool);

            swap.Extra = is2024 =>
            {
                var push = SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerMartialForceKnightPsionicAdeptPush");

                if (!push)
                {
                    return;
                }

                foreach (var form in push.EffectDescription.EffectForms
                             .Where(x => x.FormType == EffectForm.EffectFormType.Motion))
                {
                    form.MotionForm.distance = is2024 ? 2 : 3;
                }

                // level 3: Protective Field instead of Kinetic Barrier and Force Drive
                var initiate = SubclassEditionInventor.Find<FeatureDefinitionFeatureSet>(
                    "FeatureSetMartialForceKnightPsionicInitiate");

                if (initiate)
                {
                    foreach (var name in new[]
                             {
                                 "PowerMartialForceKnightKineticBarrier", "PowerMartialForceKnightForceDrive",
                                 "PowerMartialForceKnightForceDriveOncePerShort"
                             })
                    {
                        var feature = SubclassEditionInventor.Find<FeatureDefinitionPower>(name);

                        if (!feature)
                        {
                            continue;
                        }

                        initiate.FeatureSet.Remove(feature);

                        if (!is2024)
                        {
                            initiate.FeatureSet.Add(feature);
                        }
                    }

                    initiate.FeatureSet.Remove(protectiveField);
                    initiate.FeatureSet.Remove(telekineticMovement);

                    if (is2024)
                    {
                        initiate.FeatureSet.Add(protectiveField);
                        initiate.FeatureSet.Add(telekineticMovement);
                    }
                }

                // level 7: Psi-Powered Leap doesn't prevent Opportunity Attacks
                for (var i = 2; i <= 18; i += 2)
                {
                    var leap = SubclassEditionInventor.Find<ConditionDefinition>(
                        $"ConditionMartialForceKnightPsionicPropulsion{i}");

                    if (!leap)
                    {
                        continue;
                    }

                    leap.Features.Remove(FeatureDefinitionCombatAffinitys.CombatAffinityDisengaging);

                    if (!is2024)
                    {
                        leap.Features.Add(FeatureDefinitionCombatAffinitys.CombatAffinityDisengaging);
                    }
                }

                foreach (var name in new[]
                         {
                             "FeatureSetMartialForceKnightPsionicInitiate", "PowerMartialForceKnightPsionicInitiate",
                             "FeatureSetMartialForceKnightPsionicAdept", "PowerMartialForceKnightPsionicAdeptPush",
                             "FeatureSetMartialForceKnightPsionicPropulsion", "PowerMartialForceKnightPsionicPropulsion",
                             "PowerMartialForceKnightPsionicPropulsionOncePerShort",
                             "FeatureSetMartialForceKnightForceBulwark", "PowerMartialForceKnightForceBulwark",
                             "PowerMartialForceKnightForceBulwarkOncePerLong",
                             "FeatureSetMartialForceKnightTelekineticGrasp", "PowerMartialForceKnightTelekineticGrasp",
                             "PowerMartialForceKnightTelekineticGraspOncePerLong"
                         })
                {
                    var definition = SubclassEditionInventor.Find<FeatureDefinition>(name);

                    SubclassEditionInventor.SwapDescription(definition, is2024);

                    // the PHB names
                    SubclassEditionInventor.SwapTitle(definition, is2024);
                }
            };
        }

        // Warrior of the Open Hand: Addle, 2024 Wholeness of Body, Fleet Step instead of Tranquility, 2024 Quivering Palm
        if (subclassDb.TryGetElement("TraditionOpenHand", out var openHand))
        {
            var swap = GetOrCreateSwap(openHand);
            var technique = openHand.FeatureUnlocks.FirstOrDefault(x =>
                x.FeatureDefinition is FeatureDefinitionFeatureSet &&
                x.FeatureDefinition.Name.Contains("OpenHandTechnique"));

            if (technique != null)
            {
                swap.Only2014.Add(technique);
                swap.Only2024.Add(new FeatureUnlockByLevel(
                    SubclassEditionMonk.BuildOpenHandTechnique((FeatureDefinitionFeatureSet)technique.FeatureDefinition),
                    technique.Level));
            }
            else
            {
                Main.Error("SubclassEdition: TraditionOpenHand has no Open Hand Technique.");
            }

            var wholeness = FindUnlock(openHand, "WholenessOfBody");

            if (wholeness != null)
            {
                swap.Only2014.Add(wholeness);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionMonk.BuildWholenessOfBody(), wholeness.Level));
            }

            var tranquility = FindUnlock(openHand, "Tranquility");

            if (tranquility != null)
            {
                swap.Only2014.Add(tranquility);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionMonk.BuildFleetStep(), tranquility.Level));
            }

            swap.Extra = SubclassEditionMonk.ApplyQuiveringPalm;
        }

        // Arcane Archer: the 2024 version replaces everything from level 3 on except the lore and the cantrip
        if (subclassDb.TryGetElement("MartialArcaneArcher", out var archer))
        {
            var swap = GetOrCreateSwap(archer);

            foreach (var unlock in archer.FeatureUnlocks.ToList().Where(x =>
                         x.FeatureDefinition.Name is not
                             ("FeatureSetMartialArcaneArcherArcaneLore" or "CastSpellMartialArcaneArcherArcaneMagic")))
            {
                swap.Only2014.Add(unlock);
            }

            swap.Only2024.AddRange(Subclasses.MartialArcaneArcher2024.Build());
        }

        // Thief: Use Magic Device
        if (subclassDb.TryGetElement("RoguishThief", out var thief))
        {
            GetOrCreateSwap(thief).Only2024.Add(
                new FeatureUnlockByLevel(SubclassEditionMonk.BuildUseMagicDevice(), 13));
        }
    }
}
