using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sentinal.Input
{
    /// <summary>
    /// Global access point for modal text entry. A persistent presenter registers itself at startup.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class TextInputGateway
    {
        public static ITextInputGateway Instance { get; private set; }

        public static bool IsAvailable => IsAlive(Instance);
        public static bool IsShowing => IsAvailable && Instance.IsShowing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static void Register(ITextInputGateway gateway) => Instance = IsAlive(gateway) ? gateway : null;

        public static void Unregister(ITextInputGateway gateway)
        {
            if (ReferenceEquals(Instance, gateway))
                Instance = null;
        }

        public static void Show(TextInputPrompt prompt, Action<string> onConfirmed, Action onCancelled = null)
        {
            if (!IsAvailable)
            {
                Instance = null;
                Debug.LogWarning($"{nameof(TextInputGateway)}: no presenter is registered.");
                onCancelled?.Invoke();
                return;
            }

            Instance.Show(prompt, onConfirmed, onCancelled);
        }

        private static bool IsAlive(ITextInputGateway gateway)
        {
            if (gateway is UnityEngine.Object unityObject)
                return unityObject != null;
            return gateway != null;
        }
    }
}
