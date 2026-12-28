using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Smooth unscaled-time opacity, scale, and slide transition for a <see cref="UIToolkitSentinalView"/>.
    /// Uses Unity 6.7 <see cref="UsageHints"/> during animation so transforms stay GPU-friendly and continue
    /// working when <see cref="Time.timeScale"/> is zero (for example in Pause menus).
    /// </summary>
    [AddComponentMenu("Sentinal/UI Toolkit/Visual Element Transition")]
    [RequireComponent(typeof(UIToolkitSentinalView))]
    [DisallowMultipleComponent]
    public sealed class VisualElementTransition : ViewTransition
    {
        [Header("Target")]
        [SerializeField]
        [Tooltip(
            "Optional Unity 6.7 VisualElementReference to animate instead of the host's root element. Takes precedence over Animated Element Name."
        )]
        private VisualElementReference animatedElement = new();

        [SerializeField]
        [Tooltip(
            "Optional child element name to animate instead of the host's root element (e.g. a modal card inside a backdrop)."
        )]
        private string animatedElementName = "";

        [Header("Animation")]
        [SerializeField]
        [Min(0.01f)]
        [Tooltip("Seconds for a full open or close transition in unscaled time.")]
        private float duration = 0.15f;

        [SerializeField]
        [Range(0.5f, 1.2f)]
        [Tooltip("Uniform scale while hidden. 1 = no scale animation.")]
        private float hiddenScale = 0.96f;

        [SerializeField]
        [Tooltip("Pixel offset while hidden. Zero = no slide animation.")]
        private Vector2 hiddenOffset = Vector2.zero;

        [Header("USS Class (Optional)")]
        [SerializeField]
        [Tooltip("Optional USS class added while shown and removed while hidden.")]
        private string openClassName = "";

        private readonly VisualElementReferenceTracker animatedRefTracker = new();
        private UIToolkitSentinalView view;
        private float progress = 1f;
        private int activePlayCount;
        private UsageHints savedHints;

        public override float Progress => progress;

        public float Duration
        {
            get => duration;
            set => duration = Mathf.Max(0.01f, value);
        }

        public float HiddenScale
        {
            get => hiddenScale;
            set => hiddenScale = value;
        }

        public Vector2 HiddenOffset
        {
            get => hiddenOffset;
            set => hiddenOffset = value;
        }

        public override async Awaitable PlayAsync(bool show, CancellationToken token)
        {
            VisualElement target = ResolveTargetElement();
            if (target == null)
                return;

            float destination = show ? 1f : 0f;
            float stepDuration = Mathf.Max(0.0001f, duration);
            if (activePlayCount++ == 0)
                savedHints = target.usageHints;
            target.usageHints = savedHints | UsageHints.DynamicTransform | UsageHints.DynamicColor;
            ApplyClass(target, show);

            try
            {
                while (!Mathf.Approximately(progress, destination))
                {
                    await Awaitable.NextFrameAsync(token);
                    float dt = Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : 1f / 60f;
                    progress = Mathf.MoveTowards(progress, destination, dt / stepDuration);
                    ApplyVisual(target);
                }
            }
            finally
            {
                if (--activePlayCount <= 0)
                {
                    activePlayCount = 0;
                    target.usageHints = savedHints;
                }
            }
        }

        public override void Snap(bool show)
        {
            VisualElement target = ResolveTargetElement();
            if (target == null)
                return;

            progress = show ? 1f : 0f;
            ApplyClass(target, show);
            ApplyVisual(target);
        }

        private VisualElement ResolveTargetElement()
        {
            if (VisualElementReferenceTracker.IsAssigned(animatedElement))
                return animatedRefTracker.Resolved;

            if (view == null)
                TryGetComponent(out view);

            VisualElement root = view != null ? view.RootElement : null;
            if (root == null)
                return null;

            return string.IsNullOrEmpty(animatedElementName) ? root : root.Q<VisualElement>(animatedElementName);
        }

        private void ApplyVisual(VisualElement target)
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            target.style.opacity = eased;

            if (!Mathf.Approximately(hiddenScale, 1f))
            {
                float s = Mathf.Lerp(hiddenScale, 1f, eased);
                target.style.scale = new StyleScale(new Scale(new Vector3(s, s, 1f)));
            }

            if (hiddenOffset != Vector2.zero)
            {
                Vector2 offset = Vector2.Lerp(hiddenOffset, Vector2.zero, eased);
                target.style.translate = new StyleTranslate(
                    new Translate(Length.Pixels(offset.x), Length.Pixels(offset.y))
                );
            }
        }

        private void ApplyClass(VisualElement target, bool show)
        {
            if (!string.IsNullOrEmpty(openClassName))
                target.EnableInClassList(openClassName, show);
        }

        private void Awake() => TryGetComponent(out view);

        private void OnEnable() => animatedRefTracker.Bind(animatedElement);

        private void OnDisable() => animatedRefTracker.Unbind();
    }
}
