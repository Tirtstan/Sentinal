using System;
using Sentinal.Editor;
using UnityEditor;
using UnityEngine;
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

    [CustomEditor(typeof(UGuiViewHost)), CanEditMultipleObjects]
    public sealed class UGuiViewHostEditor : SentinalComponentEditor
    {
        protected override Action CreateStatus(VisualElement strip, StatusFact state)
        {
            var first = new StatusFact(strip, "First");
            return () =>
            {
                var host = (UGuiViewHost)target;
                first.Set(host.FirstSelected != null ? null : "None", target: host.FirstSelected);
            };
        }
    }
}
