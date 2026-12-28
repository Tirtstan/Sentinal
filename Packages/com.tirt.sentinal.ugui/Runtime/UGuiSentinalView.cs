using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sentinal.UGui
{
    /// <summary>
    /// uGUI <see cref="SentinalView"/> subclass. Manages GameObject activation, <see cref="EventSystem"/>
    /// initial/remembered selection, <see cref="TMP_InputField"/> text-editing detection, and optional
    /// <see cref="Canvas.sortingOrder"/> syncing — all in one component.
    /// </summary>
    [AddComponentMenu("Sentinal/uGUI/uGUI Sentinal View")]
    public sealed class UGuiSentinalView : SentinalView
    {
        [Header("uGUI Selection")]
        [SerializeField]
        [Tooltip("Selected on EventSystem when this view gains focus. Empty = nothing selected.")]
        private GameObject firstSelected;

        [Header("Canvas Sorting")]
        [SerializeField]
        [Tooltip("Sync a Canvas on this view with Sentinal's layer stacking order.")]
        private bool syncCanvasSortingOrder;

        [SerializeField]
        private int baseSortingOrder;

        [SerializeField]
        private int sortingOrderStep = 10;

        private Canvas targetCanvas;
        private GameObject lastSelected;

        public GameObject FirstSelected
        {
            get => firstSelected;
            set
            {
                firstSelected = value;
                if (IsCurrent() && (!RememberLastSelected || lastSelected == null))
                    Select();
            }
        }

        public GameObject LastSelected => lastSelected;

        public override bool HasFocusedElement
        {
            get
            {
                EventSystem eventSystem = EventSystem.current;
                if (eventSystem == null)
                    return false;

                GameObject selected = eventSystem.currentSelectedGameObject;
                return selected != null && selected.transform.IsChildOf(transform);
            }
        }

        public override bool IsEditingText
        {
            get
            {
                EventSystem eventSystem = EventSystem.current;
                GameObject selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
                if (selected == null || !selected.transform.IsChildOf(transform))
                    return false;

                return selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
            }
        }

        public void SetFirstSelected(GameObject target, bool selectImmediately = true)
        {
            if (selectImmediately)
                FirstSelected = target;
            else
                firstSelected = target;
        }

        protected override void ApplyFocus(bool rememberLast, bool selectNothing)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            GameObject target =
                rememberLast && lastSelected != null && lastSelected.activeInHierarchy ? lastSelected : firstSelected;

            if (selectNothing || target == null)
            {
                eventSystem.SetSelectedGameObject(null);
                return;
            }

            if (target.activeInHierarchy && eventSystem.currentSelectedGameObject != target)
                eventSystem.SetSelectedGameObject(target);
        }

        protected override void SaveFocus()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform))
                lastSelected = selected;
        }

        protected override void OnApplySortOrder(int layerOrder)
        {
            if (!syncCanvasSortingOrder || targetCanvas == null || !targetCanvas.overrideSorting)
                return;

            targetCanvas.sortingOrder = baseSortingOrder + layerOrder * sortingOrderStep;
        }

        protected override void Awake()
        {
            TryGetComponent(out targetCanvas);
            base.Awake();
        }
    }
}
