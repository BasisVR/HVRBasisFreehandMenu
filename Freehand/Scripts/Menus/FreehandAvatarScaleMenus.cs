// Avatar > Custom Scale: the size of the avatar that is worn, kept for each avatar (BasisPerAvatarCustomScale). Built through the same API as the other menus of ours
// (Menus/FreehandOwnMenus.cs, which this is a part of). Its height slider moves in metres, finer than 1% (FreehandOwnSlider.SetFraction).

using System;
using Basis.BasisUI;
using UnityEngine;
using static HVR.Freehand.Internal.FreehandBookmarkBar;
using static HVR.Freehand.Internal.FreehandNavigation;
using static HVR.Freehand.Internal.FreehandPropHost;
using static HVR.Freehand.Internal.FreehandTranslations;

namespace HVR.Freehand.Internal
{
    internal sealed partial class FreehandOwnMenus
    {
        internal const float AvatarHeightMin = 0.1f;
        internal const float AvatarHeightMax = 5f;
        internal readonly FreehandOwnMenu AvatarScale = new FreehandOwnMenu { Key = KeyAvatarScale, TitleText = T_CustomScale, ParentKind = KindAvatar };

        private void BuildAvatarScale()
        {
            FreehandOwnMenu height = FineSlider("/height", T_AvatarHeight, AvatarScale,
                () => BasisSettingsDefaults.SelectedScale.RawValue,
                v => BasisSettingsDefaults.SelectedScale.SetValue(v),
                AvatarHeightMin, AvatarHeightMax,
                () => BasisSettingsDefaults.SelectedScale.ResetToDefault(),
                Metres);
            AvatarScale.Count = h => BasisSettingsDefaults.CustomScale.RawValue ? 2 : 1;
            Register(AvatarScale, FreehandLayout.Settings, new[]
            {
                BindingRow("enabled", T_CustomScale, BasisSettingsDefaults.CustomScale),
                ValueRow("height", T_AvatarHeight, height, () => Metres(BasisSettingsDefaults.SelectedScale.RawValue)),
            });
            AddOwn(AvatarScale);
            AddOwn(height);
        }

        private float _metresShown = float.NaN;
        private string _metresText = "";

        // As Basis' metre sliders write it ("1.63 m"); the text is made again only when the value changes.
        private string Metres(float metres)
        {
            if (metres != _metresShown)
            {
                _metresShown = metres;
                _metresText = metres.ToString("0.##") + " m";
            }
            return _metresText;
        }

        // A row with the value as text, which opens its slider page.
        private FreehandItemSpec ValueRow(string id, int textKey, FreehandOwnMenu slider, Func<string> value)
        {
            return Item(id, new FreehandOwnItem
            {
                Text = textKey,
                Value = (h, i) => _menu._strings.Join(value(), SubIcon),
                Opens = slider,
            });
        }

        // A slider page for a value between two numbers, moved in steps finer than 1% and applied when the drag ends; its one item is the value as text (format), the one under the aim while dragging.
        private FreehandOwnMenu FineSlider(string key, int title, FreehandOwnMenu parent, Func<float> get, Action<float> set, float min, float max, Action reset, Func<float, string> format)
        {
            FreehandOwnMenu own = new FreehandOwnMenu { Key = KeyAvatarScale + key, TitleText = title, Parent = parent };
            own.Slider = new FreehandOwnSlider
            {
                Get = () => Mathf.RoundToInt(Mathf.Clamp01(Mathf.InverseLerp(min, max, get())) * 100f),
                Set = v => set(Mathf.Lerp(min, max, Mathf.Clamp(v, 0, 100) / 100f)),
                GetFraction = () => Mathf.Clamp01(Mathf.InverseLerp(min, max, get())),
                SetFraction = f => set(Mathf.Lerp(min, max, Mathf.Clamp01(f))),
                Reset = reset,
                ApplyOnRelease = true,
            };
            FreehandItemSpec value = Item("value", new FreehandOwnItem
            {
                Label = (h, i) => format(_menu._input[h].Drag == 1 ? Mathf.Lerp(min, max, _menu._input[h].DragFrac) : get()),
                TextKey = (h, i) => -1,
            }, FlagNoClick);
            Register(own, FreehandLayout.Horizontal, new[] { value });
            return own;
        }
    }
}
