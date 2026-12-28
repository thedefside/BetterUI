using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using BetterUI.Patches;
using HarmonyLib;

namespace BetterUI.GameClasses
{
  [HarmonyPatch]
  static class BetterContainer
  {
    private sealed class ContentsCache
    {
      public string BaseText = "";
      public string Text = "";
      public int Count;
      public int Capacity;
      public int Language;
      public bool Valid;

      public ContentsCache(Inventory inventory)
      {
        inventory.m_onChanged += () => Valid = false;
      }
    }

    private static readonly ConditionalWeakTable<Inventory, ContentsCache> contentsCache = new();
    private static readonly ConditionalWeakTable<Inventory, ContentsCache>.CreateValueCallback createCache =
      inventory => new ContentsCache(inventory);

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
      if (inventory == null)
        return;
      int count = inventory.NrOfItems();
      if (count == 0)
        return;

      int capacity = inventory.GetWidth() * inventory.GetHeight();
      int language = LocalizationRevision.Value;
      ContentsCache cache = contentsCache.GetValue(inventory, createCache);
      if (cache.Valid && cache.Count == count && cache.Capacity == capacity &&
          cache.Language == language && cache.BaseText == __result)
      {
        __result = cache.Text;
        return;
      }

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
      contents.Append("\n<color=#FFFFAAFF>").Append(count).Append('/').Append(capacity).Append("</color>");
      foreach (var item in groups)
        contents.Append("\n<color=#FFFFAAFF>").Append(item.Amount)
          .Append("</color> <color=#AAFFAAFF>").Append(item.Name).Append("</color>");
      cache.BaseText = __result;
      cache.Count = count;
      cache.Capacity = capacity;
      cache.Language = language;
      cache.Text = __result = contents.ToString();
      cache.Valid = true;
    }
  }
}
