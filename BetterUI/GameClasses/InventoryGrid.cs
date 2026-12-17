using BetterUI.Patches;
using HarmonyLib;
using System.Collections.Generic;

namespace BetterUI.GameClasses
{
    [HarmonyPatch]
    public static class BetterInventoryGrid
    {
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateGui))]
        private static IEnumerable<CodeInstruction> ResetColorTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return DurabilityBar.ResetColorTranspiler(Stars.QualityTextTranspiler(instructions));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateGui))]
        private static void PatchInventory(ref InventoryGrid __instance, ref Player player, ItemDrop.ItemData dragItem)
        {
            int width = __instance.m_inventory.GetWidth();
            InventoryElement element;
            int index;

            foreach (ItemDrop.ItemData itemData in __instance.m_inventory.GetAllItems())
            {
                index = itemData.m_gridPos.y * width + itemData.m_gridPos.x;
                element = null;

                if (index >= 0 && index < __instance.m_elements.Count)
                {
                    element = __instance.m_elements[index];
                }

                if (element == null)
                {
                    continue;
                }

                ItemIconUpdater.Ensure(element.m_icon);

                ElementHelper.UpdateElement(element.m_durability, element.m_icon, itemData);

                // Change item quality info (HotKeyBar doesn't do this, so we don't add it to UpdateElement)
                if (Main.showItemStars.Value)
                {
                    if (itemData.m_shared.m_maxQuality > 1)
                    {
                        Stars.Draw(element, itemData.m_quality);
                    }
                }
            }
        }
    }
}
