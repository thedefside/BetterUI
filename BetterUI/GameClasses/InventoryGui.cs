using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using BetterUI.Patches;

namespace BetterUI.GameClasses
{
  [HarmonyPatch]
  public static class BetterInventoryGui
  {
    [HarmonyPostfix]
    [HarmonyPatch(typeof(InventoryGui), "UpdateCharacterStats")]
    public static void PatchArmor(InventoryGui __instance)
    {
      if (Main.showCombinedItemStats.Value && InventoryArmorTooltip.tooltip == null)
        InventoryArmorTooltip.Awake(__instance);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(UITooltip), nameof(UITooltip.OnHoverStart))]
    private static void PrepareArmorTooltip(UITooltip __instance)
    {
      if (!ReferenceEquals(__instance, InventoryArmorTooltip.tooltip))
        return;

      Player player = Player.m_localPlayer;
      if (Main.showCombinedItemStats.Value && player != null)
        InventoryArmorTooltip.Update(player);
      else
        __instance.m_text = __instance.m_topic = string.Empty;
    }
  }
}
