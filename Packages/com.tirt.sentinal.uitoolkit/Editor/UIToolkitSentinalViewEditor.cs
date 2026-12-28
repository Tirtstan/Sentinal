using System;
using Sentinal.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit.Editor
{
    [CustomEditor(typeof(UIToolkitSentinalView)), CanEditMultipleObjects]
    public sealed class UIToolkitSentinalViewEditor : SentinalViewEditor
    {
        protected override Action CreateExtraStatus(VisualElement strip)
        {
            var panel = new StatusFact(strip, "Panel");
            var focus = new StatusFact(strip, "Focus");
            return () =>
            {
                if (target == null || serializedObject.isEditingMultipleObjects)
                {
                    panel.EnableInClassList("sentinal-hidden", true);
                    focus.EnableInClassList("sentinal-hidden", true);
                    return;
                }

                var view = (UIToolkitSentinalView)target;
                panel.EnableInClassList("sentinal-hidden", false);
                PanelRenderer renderer = view.PanelRenderer;
                panel.Set(
                    renderer != null ? null : "Missing",
                    renderer != null ? SentinalTone.Idle : SentinalTone.Warning,
                    target: renderer
                );
                panel.tooltip =
                    renderer == null
                        ? "Expected a PanelRenderer assigned or on the same GameObject; actual: none."
                        : null;

                focus.EnableInClassList("sentinal-hidden", !Application.isPlaying);
                if (!Application.isPlaying)
                    return;

                if (view.HasActiveEdit)
                    focus.Set("Editing", SentinalTone.Focus);
                else if (view.HasFocusedElement)
                    focus.Set(view.LastFocusedElement?.name ?? "Focused", SentinalTone.Open);
                else
                    focus.Set("None", SentinalTone.Idle);
            };
        }
    }
}
