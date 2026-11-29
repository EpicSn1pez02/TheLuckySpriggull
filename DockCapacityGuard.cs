using Alta.Inventory;
using HarmonyLib;

namespace LuckySpriggull
{
    /// <summary>
    /// Some servers run mods that cap every dock's stack size (AllPouchGatherer caps non-bank docks at 1,000).
    /// The machine's own docks carry numbers well over that (the paytable and result codes, and big wins), so for
    /// those docks a "Full" from such a mod is replaced by the game's own capacity rule. Coin In keeps the server's cap.
    /// </summary>
    [HarmonyPatch(typeof(PickupDock), nameof(PickupDock.CheckAllowed),
        new[] { typeof(Interactor), typeof(Pickup), typeof(int), typeof(PickupDock) },
        new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out })]
    internal static class DockCapacityGuard
    {
        private static bool loggedOverride;

        [HarmonyPriority(Priority.Last)]
        private static void Postfix(PickupDock __instance, int quantity, ref PickupDock finalDock, ref PickupDock.AllowedResult __result)
        {
            if (__result != PickupDock.AllowedResult.Full || __instance == null) return;
            string name = __instance.gameObject.name;
            if (!name.EndsWith(SlotDocks.OutName) && !name.EndsWith(SlotDocks.BetName) && !name.EndsWith(SlotDocks.SignalName)) return;

            // The game's own rule: an empty dock takes any amount; otherwise up to its stack size times its stack count.
            if (__instance.HasDockedPickup && __instance.Settings.MaxContainedStacks > -1)
            {
                long max = (long)__instance.DockedPickup.Item.DockedStackSize * __instance.Settings.MaxContainedStacks;
                if (quantity + (long)__instance.QuantityStored > max) return;
            }
            __result = PickupDock.AllowedResult.Ok;
            if (finalDock == null) finalDock = __instance;
            if (!loggedOverride)
            {
                loggedOverride = true;
                MelonLoader.MelonLogger.Msg($"Another mod capped the slot machine's '{name}' dock and refused {quantity} coin(s) as Full; " +
                                            "using the game's own capacity for the machine's docks instead.");
            }
        }
    }
}
