# Notes for Claude

## New subclasses: check the name before shipping a build

Subclass names have come out wrong in game more than once: the Arcana Domain and the Undead patron both showed raw keys like `Subclass/&PatronUndeadTitle` instead of their names. Both times the build had embedded an old copy of the translations. Before you package any build that adds or renames a subclass:

1. Give the subclass a clean title in `SolastaUnfinishedBusiness/Translations/en/SubClasses/<Name>-en.txt`:
   - `Subclass/&<Name>Title=` and `Subclass/&<Name>Description=`, where `<Name>` is exactly the name passed to `CharacterSubclassDefinitionBuilder.Create(...)`.
   - Use the name the user asked for, matching the class's existing style. Warlock patrons are "The <Patron>" (The Celestial, The Undead). Cleric domains use the bare domain name (Grave, Arcana). For other classes, copy the style of that class's existing titles.
   - Never use the internal code name (`PatronUndead`) as the title.
2. Build with the `Release Workflow` configuration. That configuration rezips `Translations/` into `Resources/Translations.zip`, and the csproj then deletes the cached `.resources` file so the new zip is always embedded.
3. Run the check on the built DLL. It reads the text embedded in the DLL, not the source files:

   ```
   python3 Scripts/checkSubclassNames.py SolastaFiles/Mods/SolastaUnfinishedBusiness/SolastaUnfinishedBusiness.dll
   ```

   Don't package the build unless it prints `OK`.
4. When you report the build, tell the user the exact in-game title. It is shown on both the subclass selection screen and the mod's settings toggle.

## New items: show the copyright marker in the mod manager

Every new feat, subclass, spell, invocation, race, subrace or similar item added in this fork must show the © symbol after its name in the mod manager, unless the user says otherwise for that item. The mod manager adds the symbol to every definition whose name is in `ModUi.TabletopDefinitionNames` (`SolastaUnfinishedBusiness/Displays/_ModUi.cs`), so add the item's definition name there, in alphabetical order. Never put © in the translation title or description, because those show in game.

Use the name of the definition the mod manager lists, which is not always the item itself:
- Feats with ability or damage choices are listed by their group: `FeatGroup<Name>`, not `Feat<Name>Int`.
- Subclasses use the name passed to `CharacterSubclassDefinitionBuilder.Create(...)`. For Theurgy that is the settings toggle `WizardTheurgy`.
- Changes to vanilla races or spells (Dragonborn, High Elf, Spare the Dying) have no mod manager entry, so they need nothing.

## Feature selection screens: check the text before shipping

Raw keys such as `UI/&CustomFeatureSelectionTooltipTypePsionicDiscipline` have appeared on the feature selection screen. For any new custom invocation pool (`InvocationPoolTypeCustom.Register("<Pool>")`) or other selection feature, make sure the English translations contain every key the screen builds from the pool name:

- `Screen/&InvocationPool<Pool>Header`
- `UI/&CustomFeatureSelectionTooltipType<Pool>` (the tooltip sub-title; this one was missed for Psion disciplines)
- `Feature/&InvocationPool<Pool>Learn{Title,Description}`, the `Learn1`/`Learn2`/... variants for each level where picks are granted, and the `Unlearn` pair if the pool has one
- `Title` and `Description` for every selectable `CustomInvocation<Name>` and for the feature it grants

Search the translations for each key before building, and mention this check in the report.

## Pre-build check: run it before every build

`Scripts/preBuildCheck.py` catches the mistakes that crashed a build at launch (a definition created twice, such as a helper called once per slot level with a fixed name) and raw-key text in game. It needs no game files, takes about 20 seconds, and also runs automatically as the `PreBuildCheck` target of the csproj, so a build fails when it finds something new:

```
python3 Scripts/preBuildCheck.py --warnings
```

It checks for: (1) duplicate definition names, `Create(...)` names that don't use the loop variable, and fixed-name helpers called in a loop or twice; (2) base-game DLC lookups without `TryGetDefinition`; (3) lookups and spell-name lists (`Spells2024`, `Spells2014`, `PsionClass.ModSpellNames`, the © list) that match no real definition, plus warnings for lookups of mod definitions that depend on creation order; (4) definitions with `SetGuiPresentation(Category.X)` that lack a Title or Description key (for files changed against `origin/release`, or every file with `--all`) and translation lines that can't be parsed.

Findings that existed before the script are in `Scripts/preBuildCheck-baseline.txt` and don't fail it. Fix a new finding rather than adding it to the baseline, unless it is a false positive: say so in the report. Pass `-p:SkipPreBuildCheck=true` only to build something already known to be broken.

## Subclass art: grey/silver medallions only (recurring failure)

New subclass art has repeatedly come out in full color, as a square picture, while the existing subclass icons are grey/silver round medallions with a silver rim. Every file in `SolastaUnfinishedBusiness/Resources/Subclasses/` must match them:

- 256x256 PNG, round medallion with the silver rim used by the existing icons (e.g. `DomainWar.png`, `OathOfTheHoly.png`), transparent corners, no color.
- Before saving new art, open two or three existing subclass icons next to it and compare.
- Convert generated art with `python3 Scripts/silverSubclassArt.py SolastaUnfinishedBusiness/Resources/Subclasses <Name> [<Name>...]`. It makes the picture grey and puts it inside the reference rim.
- Check before reporting: `python3 Scripts/silverSubclassArt.py --check SolastaUnfinishedBusiness/Resources/Subclasses`. It lists icons that still have color. Some older vanilla-style icons are tinted and show up there, so only your new files must be clean.
