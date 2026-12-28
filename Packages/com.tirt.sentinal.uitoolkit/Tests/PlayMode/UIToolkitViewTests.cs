#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Sentinal.Tests;
using Sentinal.UIToolkit;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit.Tests
{
    public sealed class UIToolkitViewTests : SentinalInputFixture
    {
        private const int GlobalHide = 104;

        private PanelSettings sharedPanelSettings;

        public override void Setup()
        {
            base.Setup();
            sharedPanelSettings = CreatePanelSettings();

            SentinalSettings settings = SentinalSettings.Instance;
            using var data = new SerializedObject(settings);
            SerializedProperty globalLayers = data.FindProperty("globalLayers");
            int index = globalLayers.arraySize++;
            SerializedProperty layer = globalLayers.GetArrayElementAtIndex(index);
            layer.FindPropertyRelative("id").intValue = GlobalHide;
            layer.FindPropertyRelative("name").stringValue = "GlobalHide";
            layer.FindPropertyRelative("others").intValue = (int)LayerOthers.HideUntilThisCloses;
            layer.FindPropertyRelative("back").intValue = (int)LayerBack.ClosesTheView;
            layer.FindPropertyRelative("inputWhileOpen").intValue = (int)LayerInput.EveryoneToUI;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [UnityTest]
        public IEnumerator DisplayStylePreservesVisualTreeAcrossOpenCloseAndHide()
        {
            PanelRenderer panelA = CreatePanel("MenuA", GlobalHide, firstSelectedName: "primary-btn", out UIToolkitSentinalView viewA);
            PanelRenderer panelB = CreatePanel("MenuB", GlobalHide, firstSelectedName: "secondary-btn", out UIToolkitSentinalView viewB);
            yield return WaitForRoots(viewA, viewB);

            VisualElement rootA = viewA.RootElement;
            VisualElement rootB = viewB.RootElement;
            var markerA = new Button { name = "primary-btn", text = "Play" };
            rootA.Add(markerA);
            rootB.Add(new Button { name = "secondary-btn", text = "Options" });

            Assert.That(viewA.State, Is.EqualTo(ViewState.Closed));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.None));

            Assert.That(viewA.Open(), Is.True);
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Open));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(viewA.RootElement.Q<Button>("primary-btn"), Is.SameAs(markerA));

            Assert.That(viewB.Open(), Is.True);
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Hidden));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.None));

            viewB.Close();
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Open));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(viewA.RootElement.Q<Button>("primary-btn"), Is.SameAs(markerA));

            viewA.Close();
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Closed));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(panelA.gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator PerLayerDedicatedPanelSettingsIsolateFocusWithoutRewritingFocusable()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            PanelSettings baseLayerSettings = CreatePanelSettings(sortOrder: 0f);
            PanelSettings modalLayerSettings = CreatePanelSettings(sortOrder: 10f);

            CreatePanel("MainMenu", Low, firstSelectedName: "play-btn", out UIToolkitSentinalView menuView, settings: baseLayerSettings);
            CreatePanel("ConfirmModal", High, firstSelectedName: "cancel-btn", out UIToolkitSentinalView modalView, settings: modalLayerSettings);
            yield return WaitForRoots(menuView, modalView);

            var playBtn = new Button { name = "play-btn", text = "Play" };
            var quitBtn = new Button { name = "quit-btn", text = "Quit" };
            menuView.RootElement.Add(playBtn);
            menuView.RootElement.Add(quitBtn);

            bool okClicked = false;
            var cancelBtn = new Button { name = "cancel-btn", text = "Cancel" };
            var okBtn = new Button(() => okClicked = true) { name = "ok-btn", text = "OK" };
            modalView.RootElement.Add(cancelBtn);
            modalView.RootElement.Add(okBtn);

            Assert.That(menuView.Open(), Is.True);
            yield return WaitForEventSystemSelection(es);
            yield return null;
            Assert.That(menuView.RootElement.panel.focusController.focusedElement, Is.EqualTo(playBtn));

            Assert.That(modalView.Open(), Is.True);
            yield return null;
            yield return null;

            Assert.That(
                playBtn.focusable,
                Is.True,
                "Dedicated per-layer PanelSettings should isolate focus structurally without rewriting background focusable flags."
            );
            Assert.That(modalView.RootElement.panel.focusController.focusedElement, Is.EqualTo(cancelBtn));

            var down = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(modalView.RootElement.panel.focusController.focusedElement, Is.EqualTo(okBtn));

            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(okClicked, Is.True);

            modalView.Close();
            yield return null;
            yield return null;
            Assert.That(menuView.RootElement.panel.focusController.focusedElement, Is.EqualTo(playBtn));
        }

        [UnityTest]
        public IEnumerator SharedPanelSubViewSuppressesBackgroundAndBackClosesPopupBeforeParent()
        {
            PanelRenderer panel = CreatePanel("SharedMenu", Low, firstSelectedName: "main-btn", out UIToolkitSentinalView parentView);
            yield return WaitForRoots(parentView);

            VisualElement root = parentView.RootElement;
            var mainButton = new Button { name = "main-btn", text = "Open Popup" };
            var popupContainer = new VisualElement { name = "confirm-popup" };
            var confirmButton = new Button { name = "confirm-btn", text = "Confirm" };
            popupContainer.Add(confirmButton);
            root.Add(mainButton);
            root.Add(popupContainer);

            GameObject childObj = Track(new GameObject("PopupView"));
            childObj.transform.SetParent(panel.transform, false);
            UIToolkitSentinalView popupView = AttachUIToolkitView(
                childObj,
                panel,
                layerId: 0,
                containerName: "confirm-popup",
                firstSelectedName: "confirm-btn"
            );
            yield return WaitForRoots(popupView);

            Assert.That(parentView.Open(), Is.True);
            yield return null;
            Assert.That(popupContainer.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(mainButton.focusable, Is.True);

            Assert.That(popupView.Open(), Is.True);
            yield return null;
            Assert.That(popupContainer.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(SentinalViewRouter.CurrentView, Is.EqualTo(popupView));
            Assert.That(mainButton.focusable, Is.False, "Shared-panel background view must be suppressed.");

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(popupView.State, Is.EqualTo(ViewState.Closed));
            Assert.That(parentView.State, Is.EqualTo(ViewState.Open));
            Assert.That(mainButton.focusable, Is.True, "Closing popup must restore shared-panel background focusability.");

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(parentView.State, Is.EqualTo(ViewState.Closed));
        }

        [UnityTest]
        public IEnumerator FocusAppliesFirstSelectedRemembersLastAndRespectsSelectNothing()
        {
            CreatePanel("FocusMenu", GlobalHide, firstSelectedName: "first-btn", out UIToolkitSentinalView view);
            CreatePanel("CoverMenu", GlobalHide, firstSelectedName: "", out UIToolkitSentinalView coverView);
            yield return WaitForRoots(view, coverView);

            VisualElement root = view.RootElement;
            var firstBtn = new Button { name = "first-btn", text = "First" };
            var secondBtn = new Button { name = "second-btn", text = "Second" };
            root.Add(firstBtn);
            root.Add(secondBtn);

            Assert.That(view.Open(), Is.True);
            yield return null;
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(firstBtn));

            secondBtn.Focus();
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));

            Assert.That(coverView.Open(), Is.True);
            yield return null;
            coverView.Close();
            yield return null;
            yield return null;

            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));

            view.SelectNothing = true;
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.Not.EqualTo(secondBtn));
        }

        [UnityTest]
        public IEnumerator KeyboardNavigationAndSubmitRouteThroughPanelEventSystemBridge()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel("NavMenu", Low, firstSelectedName: "first-btn", out UIToolkitSentinalView view);
            yield return WaitForRoots(view);

            VisualElement root = view.RootElement;
            bool secondClicked = false;
            var firstBtn = new Button { name = "first-btn", text = "First" };
            var secondBtn = new Button(() => secondClicked = true) { name = "second-btn", text = "Second" };
            root.Add(firstBtn);
            root.Add(secondBtn);

            Assert.That(view.Open(), Is.True);
            yield return WaitForEventSystemSelection(es);
            yield return null;

            Assert.That(es.currentSelectedGameObject, Is.Not.Null);
            Assert.That(es.currentSelectedGameObject.GetComponent<PanelEventHandler>(), Is.Not.Null);

            var moveDown = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, moveDown, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));

            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(secondClicked, Is.True);
        }

        [UnityTest]
        public IEnumerator NavigateRestoresLastFocusedElementWhenNothingIsFocused()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel("RecoverMenu", Low, firstSelectedName: "first-btn", out UIToolkitSentinalView view);
            yield return WaitForRoots(view);

            VisualElement root = view.RootElement;
            var firstBtn = new Button { name = "first-btn", text = "First" };
            var secondBtn = new Button { name = "second-btn", text = "Second" };
            root.Add(firstBtn);
            root.Add(secondBtn);

            Assert.That(view.Open(), Is.True);
            yield return WaitForEventSystemSelection(es);
            yield return null;

            secondBtn.Focus();
            yield return null;
            secondBtn.Blur();
            es.SetSelectedGameObject(null);
            yield return null;
            Assert.That(SentinalViewRouter.HasCurrentSelection(), Is.False);

            Assert.That(SentinalViewRouter.TryRecoverSelection(), Is.True);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));
            Assert.That(es.currentSelectedGameObject, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator SpinnerElementWrapsByDefaultSupportsAllOrientationsAndBaseFieldEvents()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel("SpinnerMenu", Low, firstSelectedName: "horiz-spinner", out UIToolkitSentinalView view);
            yield return WaitForRoots(view);

            VisualElement root = view.RootElement;
            int lastNotifiedValue = -1;
            var horiz = new SpinnerElement { name = "horiz-spinner", Orientation = SpinnerOrientation.Horizontal };
            Assert.That(horiz.Wrap, Is.True, "SpinnerElement should wrap by default.");
            horiz.SetOptions(new[] { "OFF", "STP", "FSR" }, initialIndex: 0);
            horiz.RegisterValueChangedCallback(evt => lastNotifiedValue = evt.newValue);

            var vert = new SpinnerElement { name = "vert-spinner", Orientation = SpinnerOrientation.Vertical, Wrap = false };
            vert.SetOptions(new[] { "0%", "50%", "100%" }, initialIndex: 1);

            var both = new SpinnerElement { name = "both-spinner", Orientation = SpinnerOrientation.Both };
            both.SetOptions(new[] { "A", "B", "C" }, initialIndex: 0);

            root.Add(horiz);
            root.Add(vert);
            root.Add(both);

            Assert.That(view.Open(), Is.True);
            yield return WaitForEventSystemSelection(es);
            yield return null;

            var left = new AxisEventData(es) { moveDir = MoveDirection.Left, moveVector = Vector2.left };
            ExecuteEvents.Execute(es.currentSelectedGameObject, left, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(horiz.CurrentValue, Is.EqualTo("FSR"));
            Assert.That(horiz.value, Is.EqualTo(2));
            Assert.That(lastNotifiedValue, Is.EqualTo(2));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(horiz));

            var right = new AxisEventData(es) { moveDir = MoveDirection.Right, moveVector = Vector2.right };
            ExecuteEvents.Execute(es.currentSelectedGameObject, right, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(horiz.CurrentValue, Is.EqualTo("OFF"));

            var down = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(vert));

            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(vert.CurrentValue, Is.EqualTo("100%"));
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(vert.CurrentValue, Is.EqualTo("100%"));

            both.Focus();
            yield return null;
            var up = new AxisEventData(es) { moveDir = MoveDirection.Up, moveVector = Vector2.up };
            ExecuteEvents.Execute(es.currentSelectedGameObject, up, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(both.CurrentValue, Is.EqualTo("C"));
            ExecuteEvents.Execute(es.currentSelectedGameObject, right, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(both.CurrentValue, Is.EqualTo("A"));
        }

        [UnityTest]
        public IEnumerator SpinnerElementRequireSubmitToEditCancelsThroughSentinalBack()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel("SubmitSpinnerMenu", Low, firstSelectedName: "locked-spinner", out UIToolkitSentinalView view);
            yield return WaitForRoots(view);

            VisualElement root = view.RootElement;
            var locked = new SpinnerElement
            {
                name = "locked-spinner",
                Orientation = SpinnerOrientation.Both,
                RequireSubmitToEdit = true,
            };
            locked.SetOptions(new[] { "ONE", "TWO", "THREE" }, initialIndex: 0);
            var nextBtn = new Button { name = "next-btn", text = "Next" };
            root.Add(locked);
            root.Add(nextBtn);

            Assert.That(view.Open(), Is.True);
            yield return WaitForEventSystemSelection(es);
            yield return null;

            var down = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(locked.CurrentValue, Is.EqualTo("ONE"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(nextBtn));

            locked.Focus();
            yield return null;
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(locked.IsEditing, Is.True);
            Assert.That(view.HasActiveEdit, Is.True);

            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(locked.CurrentValue, Is.EqualTo("TWO"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(locked));

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(locked.IsEditing, Is.False);
            Assert.That(view.IsOpen, Is.True);

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(view.State, Is.EqualTo(ViewState.Closed));
        }

        [UnityTest]
        public IEnumerator EditGatedTextFieldOwnsSubmitToEditSelectionConfirmAndBackRevert()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel("TextMenu", Low, firstSelectedName: "name-field", out UIToolkitSentinalView view);
            yield return WaitForRoots(view);

            VisualElement root = view.RootElement;
            var nameField = new EditGatedTextField { name = "name-field", label = "Name", value = "Goat" };
            var nextBtn = new Button { name = "next-btn", text = "Next" };
            root.Add(nameField);
            root.Add(nextBtn);

            Assert.That(view.Open(), Is.True);
            yield return WaitForEventSystemSelection(es);
            yield return null;

            Assert.That(nameField.RequireSubmitToEdit, Is.True);
            Assert.That(nameField.IsEditing, Is.False);
            Assert.That(nameField.isReadOnly, Is.True);
            Assert.That(view.IsEditingText, Is.False);
            Assert.That(nameField.selectIndex, Is.EqualTo(nameField.cursorIndex));

            var down = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(nextBtn));

            nameField.Focus();
            yield return null;
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(nameField.IsEditing, Is.True);
            Assert.That(nameField.isReadOnly, Is.False);
            Assert.That(view.IsEditingText, Is.True);
            Assert.That(nameField.ClassListContains(EditGatedTextField.EditingUssClassName), Is.True);
            Assert.That(Mathf.Abs(nameField.selectIndex - nameField.cursorIndex), Is.EqualTo("Goat".Length));

            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(nameField.IsEditing, Is.True);

            nameField.value = "Billy";
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(nameField.IsEditing, Is.False);
            Assert.That(nameField.isReadOnly, Is.True);
            Assert.That(nameField.value, Is.EqualTo("Billy"));

            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(nameField.IsEditing, Is.True);
            nameField.value = "Discarded";

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(view.IsOpen, Is.True);
            Assert.That(nameField.IsEditing, Is.False);
            Assert.That(nameField.value, Is.EqualTo("Billy"));

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(view.State, Is.EqualTo(ViewState.Closed));
        }

        [UnityTest]
        public IEnumerator VisualElementTransitionAnimatesAtZeroTimeScaleAndReversesCleanly()
        {
            float previousScale = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                PanelRenderer panel = CreatePanel("FadeMenu", Low, firstSelectedName: "ok-btn", out UIToolkitSentinalView view);
                yield return WaitForRoots(view);

                VisualElement root = view.RootElement;
                root.Add(new Button { name = "ok-btn", text = "OK" });

                VisualElementTransition transition = panel.gameObject.AddComponent<VisualElementTransition>();
                transition.Duration = 0.05f;
                transition.HiddenScale = 0.9f;
                transition.HiddenOffset = new Vector2(0f, 16f);

                Assert.That(view.Open(), Is.True);
                Assert.That(view.State, Is.EqualTo(ViewState.Opening));

                float deadline = Time.realtimeSinceStartup + 2f;
                while (view.State == ViewState.Opening && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(view.State, Is.EqualTo(ViewState.Open));
                Assert.That(transition.Progress, Is.EqualTo(1f).Within(0.01f));

                view.Close();
                Assert.That(view.State, Is.EqualTo(ViewState.Closing));
                yield return null;

                Assert.That(view.Open(), Is.True);
                deadline = Time.realtimeSinceStartup + 2f;
                while (view.State == ViewState.Opening && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(view.State, Is.EqualTo(ViewState.Open));
                Assert.That(transition.Progress, Is.EqualTo(1f).Within(0.01f));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator UIToolkitTabbedViewImplementsTabContainerAndPassesBackThroughToWindow()
        {
            PanelRenderer panel = CreatePanel("TabbedMenu", Low, firstSelectedName: "", out UIToolkitSentinalView windowView);
            yield return WaitForRoots(windowView);

            VisualElement root = windowView.RootElement;
            var tabGeneral = new Button { name = "tab-general", text = "General" };
            var tabAudio = new Button { name = "tab-audio", text = "Audio" };
            var panelGeneral = new VisualElement { name = "panel-general" };
            var panelAudio = new VisualElement { name = "panel-audio" };
            root.Add(tabGeneral);
            root.Add(tabAudio);
            root.Add(panelGeneral);
            root.Add(panelAudio);

            GameObject generalObj = Track(new GameObject("GeneralTab"));
            generalObj.transform.SetParent(panel.transform, false);
            UIToolkitSentinalView generalView = AttachUIToolkitView(
                generalObj,
                panel,
                0,
                containerName: "panel-general",
                firstSelectedName: ""
            );

            GameObject audioObj = Track(new GameObject("AudioTab"));
            audioObj.transform.SetParent(panel.transform, false);
            UIToolkitSentinalView audioView = AttachUIToolkitView(
                audioObj,
                panel,
                0,
                containerName: "panel-audio",
                firstSelectedName: ""
            );
            yield return WaitForRoots(generalView, audioView);

            UIToolkitTabbedView tabbed = panel.gameObject.AddComponent<UIToolkitTabbedView>();
            tabbed.ConfigureTabs(
                new[]
                {
                    new UIToolkitTabbedView.TabBinding { TabElementName = "tab-general", Panel = generalView },
                    new UIToolkitTabbedView.TabBinding { TabElementName = "tab-audio", Panel = audioView },
                }
            );

            Assert.That(windowView.Open(), Is.True);
            yield return null;

            ISentinalTabContainer container = tabbed;
            Assert.That(container.Owner, Is.EqualTo(windowView));
            Assert.That(container.TabPanels.Count, Is.EqualTo(2));
            Assert.That(container.CurrentTabIndex, Is.EqualTo(0));
            Assert.That(tabbed.AllowTabNavigationFocus, Is.False);
            Assert.That(tabGeneral.focusable, Is.False);
            Assert.That(tabAudio.focusable, Is.False);

            Assert.That(tabbed.SelectTab(1), Is.True);
            yield return null;
            Assert.That(container.CurrentTabIndex, Is.EqualTo(1));
            Assert.That(audioView.State, Is.EqualTo(ViewState.Open));
            Assert.That(generalView.State, Is.EqualTo(ViewState.Closed));

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(windowView.State, Is.EqualTo(ViewState.Closed));
            Assert.That(audioView.State, Is.EqualTo(ViewState.Closed));
        }

        [UnityTest]
        public IEnumerator CloseAndReopenSamePlayerRestartsInputDelayAndBlocksHeldPress()
        {
            First.actions.Enable();
            SentinalView view = CreateView(Low);
            view.InputDelay = 0.2f;

            Assert.That(view.Open(), Is.True);
            yield return null;

            InputAction submit = First.actions.FindAction("UI/Submit", throwIfNotFound: true);
            Assert.That(view.CanProcessInput(submit), Is.False);

            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(view.CanProcessInput(submit), Is.True);

            view.Close();
            yield return null;

            Press(FirstPad.buttonSouth);
            UnityEngine.InputSystem.InputSystem.Update();

            Assert.That(view.Open(), Is.True);
            yield return null;

            Assert.That(view.CanProcessInput(submit), Is.False);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(view.CanProcessInput(submit), Is.False);

            Release(FirstPad.buttonSouth);
            UnityEngine.InputSystem.InputSystem.Update();
            Assert.That(view.CanProcessInput(submit), Is.False);
            Assert.That(view.CanProcessInput(submit), Is.True);
        }

        private PanelSettings CreatePanelSettings(float sortOrder = 0f)
        {
            PanelSettings settings = Track(ScriptableObject.CreateInstance<PanelSettings>());
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.referenceDpi = 96f;
            settings.sortingOrder = sortOrder;
            return settings;
        }

        private PanelRenderer CreatePanel(
            string name,
            int layerId,
            string firstSelectedName,
            out UIToolkitSentinalView view,
            PanelSettings settings = null
        )
        {
            GameObject obj = Track(new GameObject(name));
            PanelRenderer panel = obj.AddComponent<PanelRenderer>();
            panel.panelSettings = settings != null ? settings : sharedPanelSettings;
            view = AttachUIToolkitView(obj, panel, layerId, "", firstSelectedName);
            return panel;
        }

        private UIToolkitSentinalView AttachUIToolkitView(
            GameObject obj,
            PanelRenderer panel,
            int layerId,
            string containerName,
            string firstSelectedName
        )
        {
            bool previousActive = obj.activeSelf;
            obj.SetActive(false);
            UIToolkitSentinalView view = obj.AddComponent<UIToolkitSentinalView>();
            if (layerId != 0)
                SetLayer(view, layerId);

            view.Configure(panel, containerName, UIToolkitVisibilityMode.DisplayStyle, firstSelectedName);
            obj.SetActive(previousActive);
            return view;
        }

        private static IEnumerator WaitForRoots(params UIToolkitSentinalView[] views)
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline)
            {
                bool ready = true;
                for (int i = 0; i < views.Length; i++)
                {
                    if (views[i].RootElement == null)
                    {
                        ready = false;
                        break;
                    }
                }

                if (ready)
                    yield break;

                yield return null;
            }

            Assert.Fail("Timed out waiting for PanelRenderer roots to initialize.");
        }

        private static IEnumerator WaitForEventSystemSelection(EventSystem es)
        {
            float deadline = Time.realtimeSinceStartup + 1f;
            while (es.currentSelectedGameObject == null && Time.realtimeSinceStartup < deadline)
                yield return null;
        }
    }
}
#endif
