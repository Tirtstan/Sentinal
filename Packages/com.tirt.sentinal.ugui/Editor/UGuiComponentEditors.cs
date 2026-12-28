using System;
using Sentinal.Editor;
using UnityEditor;
using UnityEngine.UIElements;

namespace Sentinal.UGui.Editor
{
    [CustomEditor(typeof(ViewLink), true), CanEditMultipleObjects]
    public sealed class ViewLinkEditor : SentinalComponentEditor
    {
        protected override Action CreateStatus(VisualElement strip, StatusFact state)
        {
            var address = new StatusFact(strip, "Opens");
            return () =>
            {
                var link = (ViewLink)target;
                address.Set(link.TargetAddress != null ? null : "No address", target: link.TargetAddress);
                if (link.TargetAddress == null)
                {
                    state.Set("Missing address", SentinalTone.Warning);
                    address.tooltip = "Expected a target view address; actual: none. Assign Target Address below.";
                }
            };
        }
    }

    [CustomEditor(typeof(UGuiSentinalView)), CanEditMultipleObjects]
    public sealed class UGuiSentinalViewEditor : SentinalViewEditor
    {
        protected override Action CreateExtraStatus(VisualElement strip)
        {
            var first = new StatusFact(strip, "First");
            return () =>
            {
                if (target == null || serializedObject.isEditingMultipleObjects)
                {
                    first.EnableInClassList("sentinal-hidden", true);
                    return;
                }

                first.EnableInClassList("sentinal-hidden", false);
                var view = (UGuiSentinalView)target;
                first.Set(view.FirstSelected != null ? null : "None", target: view.FirstSelected);
            };
        }
    }
}
