using System;
using Sentinal.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit.Editor
{
    [CustomEditor(typeof(UIToolkitViewHost)), CanEditMultipleObjects]
    public sealed class UIToolkitViewHostEditor : SentinalComponentEditor
    {
        protected override Action CreateStatus(VisualElement strip, StatusFact state)
        {
            var panel = new StatusFact(strip, "Panel");
            var focus = new StatusFact(strip, "Focus");
            return () =>
            {
                var host = (UIToolkitViewHost)target;
                PanelRenderer renderer = host.PanelRenderer;
                panel.Set(renderer != null ? null : "Missing", target: renderer);
                if (renderer == null)
                {
                    state.Set("Missing PanelRenderer", SentinalTone.Warning);
                    panel.tooltip =
                        "Expected a PanelRenderer assigned or on the same GameObject; actual: none.";
                }

                focus.EnableInClassList("sentinal-hidden", !Application.isPlaying);
                if (!Application.isPlaying)
                    return;

                if (host.HasActiveEdit)
                    focus.Set("Editing", SentinalTone.Focus);
                else if (host.HasFocusedElement)
                    focus.Set(host.LastFocusedElement?.name ?? "Focused", SentinalTone.Open);
                else
                    focus.Set("None", SentinalTone.Idle);
            };
        }
    }
}
