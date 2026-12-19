using System;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUI.Patches;

internal class ItemIconUpdater : MonoBehaviour
{
    private Vector3 origScale;
    private Image? icon;
    private EventHandler? settingChanged;

    // Called for every visible item each frame, so avoid GetComponent's allocation-prone lookup.
    public static void Ensure(Image icon)
    {
        if (!icon.TryGetComponent(out ItemIconUpdater _))
        {
            icon.gameObject.AddComponent<ItemIconUpdater>().Setup(icon);
        }
    }

    public void Setup(Image icon)
    {
        this.icon = icon;
        this.origScale = icon.transform.localScale;
        IconScaleSize_SettingChanged();

        settingChanged = (_, _) => IconScaleSize_SettingChanged();
        Main.iconScaleSize.SettingChanged += settingChanged;
    }

    private void OnDestroy()
    {
        if (settingChanged != null)
        {
            Main.iconScaleSize.SettingChanged -= settingChanged;
        }
    }

    private void IconScaleSize_SettingChanged()
    {
        if (icon)
        {
            icon.transform.localScale = origScale * Mathf.Max(Main.iconScaleSize.Value, 0.1f);
        }
    }
}
