using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sentinal.UGui
{
    /// <summary>
    /// Symmetric uGUI presentation adapter for a <see cref="SentinalView"/>. Manages GameObject activation,
    /// <see cref="EventSystem"/> initial/remembered selection, <see cref="TMP_InputField"/> text-editing detection,
    /// and optional <see cref="Canvas.sortingOrder"/> syncing.
    /// </summary>
    [AddComponentMenu("Sentinal/uGUI/uGUI View Host")]
    [RequireComponent(typeof(SentinalView))]
    [DisallowMultipleComponent]
    public sealed class UGuiViewHost : MonoBehaviour, ISentinalViewPresentation
    {
        [Header("Selection")]
        [SerializeField]
        [Tooltip("Selected on EventSystem when this view gains focus. Empty = nothing selected.")]
        private GameObject firstSelected;

        [Header("Sorting")]
        [SerializeField]
        [Tooltip("Sync a Canvas on this view with Sentinal's layer stacking order.")]
        private bool syncCanvasSortingOrder;

        [SerializeField]
        private int baseSortingOrder;

        [SerializeField]
        private int sortingOrderStep = 10;

        private SentinalView view;
        private Canvas targetCanvas;
        private GameObject lastSelected;

        public GameObject FirstSelected
        {
            get => firstSelected;
            set
            {
                firstSelected = value;
                if (view != null && view.IsCurrent() && (!view.RememberLastSelected || lastSelected == null))
                    view.Select();
            }
        }

        public GameObject LastSelected => lastSelected;

        public bool IsPresentationActive => gameObject.activeInHierarchy;

        public bool UsesGameObjectActivation => true;

        public bool HasFocusedElement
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

        public void SetFirstSelected(GameObject target, bool selectImmediately = true)
        {
            if (selectImmediately)
                FirstSelected = target;
            else
                firstSelected = target;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
        }

        public void ApplyFocus(bool rememberLast, bool selectNothing)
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

        public void SaveFocus()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform))
                lastSelected = selected;
        }

        public bool IsEditingText()
        {
            EventSystem eventSystem = EventSystem.current;
            GameObject selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (selected == null || !selected.transform.IsChildOf(transform))
                return false;

            return selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
        }

        public void SetSortOrder(int layerOrder)
        {
            if (!syncCanvasSortingOrder || targetCanvas == null || !targetCanvas.overrideSorting)
                return;

            targetCanvas.sortingOrder = baseSortingOrder + layerOrder * sortingOrderStep;
        }

        private void Awake()
        {
            TryGetComponent(out view);
            TryGetComponent(out targetCanvas);
        }
    }
}
