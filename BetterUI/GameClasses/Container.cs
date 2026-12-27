using System.Linq;
using System.Text;
using HarmonyLib;

namespace BetterUI.GameClasses
{
  [HarmonyPatch]
  static class BetterContainer
  {
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Container), "GetHoverText")]
    private static void GetHoverText(Container __instance, ref string __result)
    {
      if (!Main.showContainerContents.Value ||
          (__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, false, false)))
        return;

      if (Game.instance == null || !__instance.CheckAccess(Game.instance.GetPlayerProfile().GetPlayerID()))
        return;

      Inventory inventory = __instance.GetInventory();
      if (inventory == null || inventory.NrOfItems() == 0)
        return;

      var groups = inventory.GetAllItems()
        .GroupBy(item => item.m_shared.m_name)
        .Select(group => new
        {
          Name = Localization.instance.Localize(group.Key),
          Amount = group.Sum(item => item.m_stack),
          Value = group.Max(item => item.m_shared.m_value)
        })
        .OrderByDescending(item => item.Value)
        .ThenBy(item => item.Name);

      var contents = new StringBuilder(__result);
      contents.Append("\n<color=#FFFFAAFF>").Append(inventory.NrOfItems()).Append('/')
        .Append(inventory.GetWidth() * inventory.GetHeight()).Append("</color>");
      foreach (var item in groups)
        contents.Append("\n<color=#FFFFAAFF>").Append(item.Amount)
          .Append("</color> <color=#AAFFAAFF>").Append(item.Name).Append("</color>");
      __result = contents.ToString();
    }
  }
}
