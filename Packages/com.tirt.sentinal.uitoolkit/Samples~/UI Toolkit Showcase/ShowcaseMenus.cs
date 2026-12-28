using System;
using Sentinal;
using Sentinal.InputSystem;
using Sentinal.UIToolkit;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit.Sample
{
    /// <summary>
    /// Self-contained scene controller for the Sentinal UI Toolkit Showcase sample.
    /// Registers SampleSettings for the lifetime of the scene (restoring any host SentinalSettings on destroy),
    /// resolves the scene PlayerInput for UIAuthority, and wires buttons and controls directly in C#.
    /// </summary>
    public sealed class ShowcaseMenus : MonoBehaviour, IPrimaryPlayerResolver
    {
        [Header("Sample Settings")]
        [SerializeField]
        private SentinalSettings sampleSettings;

        [Header("Input")]
        [SerializeField]
        private PlayerInput playerInput;

        [Header("Views")]
        [SerializeField]
        private SentinalView mainMenuView;

        [SerializeField]
        private SentinalView optionsView;

        [SerializeField]
        private SentinalView confirmQuitView;

        private SentinalSettings previousSettings;
        private UIToolkitViewHost mainMenuHost;
        private UIToolkitViewHost optionsHost;
        private UIToolkitViewHost confirmHost;
        private Label statusLabel;

        public event Action Changed;

        public PlayerInput ResolvePrimaryPlayer(int preferredPlayerIndex, Predicate<PlayerInput> isEligible)
        {
            if (playerInput == null || !playerInput.isActiveAndEnabled)
                return null;

            return isEligible == null || isEligible(playerInput) ? playerInput : null;
        }

        private void Awake()
        {
            if (sampleSettings != null)
            {
                previousSettings = SentinalSettings.CurrentOrNull;
                SentinalSettings.Register(sampleSettings);
            }

            if (mainMenuView != null)
                mainMenuView.TryGetComponent(out mainMenuHost);
            if (optionsView != null)
                optionsView.TryGetComponent(out optionsHost);
            if (confirmQuitView != null)
                confirmQuitView.TryGetComponent(out confirmHost);
        }

        private void OnEnable()
        {
            if (playerInput != null)
            {
                PlayerInputMaps.Register(playerInput);
                Changed?.Invoke();
            }

            if (mainMenuHost != null)
            {
                mainMenuHost.RootReloaded += BindMainMenu;
                BindMainMenu(mainMenuHost.RootElement);
            }

            if (optionsHost != null)
            {
                optionsHost.RootReloaded += BindOptions;
                BindOptions(optionsHost.RootElement);
            }

            if (confirmHost != null)
            {
                confirmHost.RootReloaded += BindConfirm;
                BindConfirm(confirmHost.RootElement);
            }
        }

        private void Start()
        {
            if (mainMenuView != null && !mainMenuView.IsOpen)
                mainMenuView.Open();
        }

        private void OnDisable()
        {
            if (mainMenuHost != null)
                mainMenuHost.RootReloaded -= BindMainMenu;
            if (optionsHost != null)
                optionsHost.RootReloaded -= BindOptions;
            if (confirmHost != null)
                confirmHost.RootReloaded -= BindConfirm;

            if (playerInput != null)
            {
                PlayerInputMaps.Unregister(playerInput);
                Changed?.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (sampleSettings != null && SentinalSettings.CurrentOrNull == sampleSettings)
                SentinalSettings.Register(previousSettings);
        }

        private void BindMainMenu(VisualElement root)
        {
            if (root == null)
                return;

            statusLabel = root.Q<Label>("status-label");
            Button playButton = root.Q<Button>("play-button");
            Button optionsButton = root.Q<Button>("options-button");
            Button quitButton = root.Q<Button>("quit-button");

            if (playButton != null)
                playButton.clicked += () => SetStatus("Play clicked.");
            if (optionsButton != null)
                optionsButton.clicked += () =>
                {
                    if (optionsView != null)
                        optionsView.Open();
                };
            if (quitButton != null)
                quitButton.clicked += () =>
                {
                    if (confirmQuitView != null)
                        confirmQuitView.Open();
                };
        }

        private void BindOptions(VisualElement root)
        {
            if (root == null)
                return;

            EditGatedTextField nameField = root.Q<EditGatedTextField>("player-name-field");
            if (nameField != null && string.IsNullOrEmpty(nameField.value))
                nameField.SetValueWithoutNotify("Player 1");

            SpinnerElement qualitySpinner = root.Q<SpinnerElement>("quality-spinner");
            if (qualitySpinner != null)
            {
                qualitySpinner.SetOptions(new[] { "Low", "Medium", "High", "Ultra" });
                qualitySpinner.SetValueWithoutNotify(2);
            }

            SpinnerElement vsyncSpinner = root.Q<SpinnerElement>("vsync-spinner");
            SpinnerElement fpsSpinner = root.Q<SpinnerElement>("fps-cap-spinner");
            if (fpsSpinner != null)
            {
                fpsSpinner.SetOptions(new[] { "30 FPS", "60 FPS", "120 FPS", "Unlimited" });
                fpsSpinner.SetValueWithoutNotify(2);
            }

            if (vsyncSpinner != null)
            {
                vsyncSpinner.SetOptions(new[] { "Off", "On" });
                vsyncSpinner.SetValueWithoutNotify(0);
                vsyncSpinner.RegisterValueChangedCallback(evt =>
                {
                    if (fpsSpinner != null)
                        fpsSpinner.CanEditValue = evt.newValue == 0;
                });
            }

            Button backButton = root.Q<Button>("back-button");
            if (backButton != null)
                backButton.clicked += () =>
                {
                    if (optionsView != null)
                        optionsView.Close();
                };
        }

        private void BindConfirm(VisualElement root)
        {
            if (root == null)
                return;

            Button cancelButton = root.Q<Button>("cancel-button");
            Button confirmButton = root.Q<Button>("confirm-button");

            if (cancelButton != null)
                cancelButton.clicked += () =>
                {
                    if (confirmQuitView != null)
                        confirmQuitView.Close();
                };
            if (confirmButton != null)
                confirmButton.clicked += () =>
                {
                    SetStatus("Quit confirmed.");
                    if (confirmQuitView != null)
                        confirmQuitView.Close();
                };
        }

        private void SetStatus(string text)
        {
            if (statusLabel != null)
                statusLabel.text = text;
        }
    }
}
