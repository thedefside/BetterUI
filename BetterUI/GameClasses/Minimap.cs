using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterUI.GameClasses
{
  [HarmonyPatch]
  public static class BetterMinimap
  {
    private static TMP_Text? coordinates;
    private static Vector2Int? heightPosition;
    private static float cursorHeight;
    private static float originalPinSizeLarge;
    private static float originalPinSizeSmall;
    private static float pinScale;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minimap), "Awake")]
    private static void ScalePins(Minimap __instance)
    {
      originalPinSizeLarge = __instance.m_pinSizeLarge;
      originalPinSizeSmall = __instance.m_pinSizeSmall;
      ApplyPinScale(__instance);
    }

    private static void ApplyPinScale(Minimap minimap)
    {
      pinScale = Main.mapPinScaleSize.Value;
      minimap.m_pinSizeLarge = originalPinSizeLarge * pinScale;
      minimap.m_pinSizeSmall = originalPinSizeSmall * pinScale;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minimap), "Update")]
    private static void UpdateCoordinates(Minimap __instance)
    {
      if (pinScale != Main.mapPinScaleSize.Value) ApplyPinScale(__instance);
      if (!Main.showMapCoordinates.Value || !Minimap.IsOpen() || Player.m_localPlayer == null)
      {
        if (coordinates != null) coordinates.gameObject.SetActive(false);
        return;
      }

      if (coordinates == null)
      {
        if (Hud.instance == null || Hud.instance.m_pieceDescription == null || __instance.m_mapImageLarge == null) return;
        coordinates = UnityEngine.Object.Instantiate(Hud.instance.m_pieceDescription, __instance.m_mapImageLarge.transform);
        coordinates.name = "BetterUI Map Coordinates";
        RectTransform rect = coordinates.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(12f, -12f);
        rect.sizeDelta = new Vector2(600f, 60f);
        rect.localScale = Vector3.one;
        coordinates.alignment = TextAlignmentOptions.TopLeft;
        coordinates.fontSize = 18f;
        coordinates.enableAutoSizing = true;
        coordinates.fontSizeMin = 12f;
        coordinates.fontSizeMax = 18f;
        coordinates.enableWordWrapping = false;
        coordinates.raycastTarget = false;
      }

      Vector3 screenPoint = ZInput.IsMouseActive() || ZInput.IsTouchPressedDown()
        ? ZInput.pointerPosition
        : new Vector3(Screen.width / 2f, Screen.height / 2f);
      Vector3 cursor = __instance.ScreenToWorldPoint(screenPoint);
      Vector3 player = Player.m_localPlayer.transform.position;
      Vector2Int position = new Vector2Int(Mathf.RoundToInt(cursor.x), Mathf.RoundToInt(cursor.z));
      string height = "?";
      if (WorldGenerator.instance != null)
      {
        if (heightPosition != position)
        {
          cursorHeight = WorldGenerator.instance.GetHeight(cursor.x, cursor.z);
          heightPosition = position;
        }
        height = cursorHeight.ToString("0");
      }
      coordinates.rectTransform.sizeDelta = new Vector2(
        Mathf.Min(600f, Mathf.Max(1f, __instance.m_mapImageLarge.rectTransform.rect.width - 24f)), 60f);
      coordinates.text = $"Player: x: {player.x:0}, z: {player.z:0}, y: {player.y:0}\nCursor: x: {cursor.x:0}, z: {cursor.z:0}, y: {height}";
      coordinates.gameObject.SetActive(true);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minimap), "OnDestroy")]
    private static void ClearCoordinates()
    {
      if (coordinates != null) UnityEngine.Object.Destroy(coordinates.gameObject);
      coordinates = null;
      heightPosition = null;
    }
  }
}