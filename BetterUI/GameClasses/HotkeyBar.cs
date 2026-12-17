using BetterUI.Patches;
using HarmonyLib;
using System.Collections.Generic;

namespace BetterUI.GameClasses
{
    [HarmonyPatch]
    public static class BetterHotkeyBar
    {
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
        private static IEnumerable<CodeInstruction> ResetColorTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return DurabilityBar.ResetColorTranspiler(instructions);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
        private static void PatchHotkeyBar(ref HotkeyBar __instance, ref Player player)
        {
            if (!player || player.IsDead())
            {
                return;
            }

            HotkeyBar.ElementData element;
            float xPos;

            foreach (ItemDrop.ItemData itemData in __instance.m_items)
            {
                element = null;
                xPos = itemData.m_gridPos.x;

                if (xPos >= 0 && xPos < __instance.m_elements.Count)
                {
                    element = __instance.m_elements[itemData.m_gridPos.x];
                }

                if (element == null)
                {
                    continue;
                }

                ItemIconUpdater.Ensure(element.m_icon);

                ElementHelper.UpdateElement(element.m_durability, element.m_icon, itemData);
            }
        }
    }
}