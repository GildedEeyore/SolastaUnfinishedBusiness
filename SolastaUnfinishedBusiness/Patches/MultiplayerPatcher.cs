using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.Helpers;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class MultiplayerPatcher
{
    //BUGFIX: counts a hit reaction once per lockstep tick instead of once per rendered frame, so a computer whose frame
    //takes longer than a tick (under 20 FPS or a stutter) counts the same hits as the others, which otherwise ended
    //attacks and spells at different times on different computers (MULTIPLAYER)
    [HarmonyPatch]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class CharacterDamageReceivedAsync_Patch
    {
        private static int FrameCount()
        {
            return Global.IsMultiplayer &&
                   ServiceRepository.GetService<INetworkingService>() is NetworkingManager networking
                ? (int)networking.tick.LocalTick
                : UnityEngine.Time.frameCount;
        }

        [UsedImplicitly]
        public static MethodBase TargetMethod()
        {
            // the coroutine's state machine
            return AccessTools.Method(
                typeof(GameLocationActionManager).GetNestedTypes(BindingFlags.NonPublic)
                    .First(x => x.Name.StartsWith("<CharacterDamageReceivedAsync>")),
                "MoveNext");
        }

        [UsedImplicitly]
        public static IEnumerable<CodeInstruction> Transpiler([NotNull] IEnumerable<CodeInstruction> instructions)
        {
            var frameCountMethod = typeof(UnityEngine.Time).GetProperty(nameof(UnityEngine.Time.frameCount))!
                .GetGetMethod();
            var myFrameCountMethod = new Func<int>(FrameCount).Method;

            return instructions.ReplaceCalls(frameCountMethod,
                "GameLocationActionManager.CharacterDamageReceivedAsync",
                new CodeInstruction(OpCodes.Call, myFrameCountMethod));
        }
    }
}
