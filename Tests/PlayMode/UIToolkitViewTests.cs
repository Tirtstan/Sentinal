#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using System;
using System.Collections;
using NUnit.Framework;
using Sentinal.UIToolkit;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sentinal.Tests
{
    public sealed class UIToolkitViewTests : SentinalInputFixture
    {
        private const int GlobalHide = 104;

        private PanelSettings panelSettings;

        public override void Setup()
        {
            base.Setup();
            panelSettings = Track(ScriptableObject.CreateInstance<PanelSettings>());
            panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            panelSettings.referenceDpi = 96f;

            // Add a Global HideUntilThisCloses layer to test hide/unhide + focus memory on UI Toolkit views.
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
            PanelRenderer panelA = CreatePanel(
                "MenuA",
                GlobalHide,
                firstSelectedName: "primary-btn",
                out SentinalView viewA,
                out UIToolkitViewHost hostA
            );
            PanelRenderer panelB = CreatePanel(
                "MenuB",
                GlobalHide,
                firstSelectedName: "secondary-btn",
                out SentinalView viewB,
                out UIToolkitViewHost hostB
            );
            yield return WaitForRoots(hostA, hostB);

            VisualElement rootA = hostA.RootElement;
            VisualElement rootB = hostB.RootElement;
            var markerA = new Button { name = "primary-btn", text = "Play" };
            rootA.Add(markerA);
            rootB.Add(new Button { name = "secondary-btn", text = "Options" });

            Assert.That(viewA.State, Is.EqualTo(ViewState.Closed));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.None));

            Assert.That(viewA.Open(), Is.True);
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Open));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(hostA.RootElement.Q<Button>("primary-btn"), Is.SameAs(markerA));

            Assert.That(viewB.Open(), Is.True);
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Hidden));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.None));

            viewB.Close();
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Open));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(
                hostA.RootElement.Q<Button>("primary-btn"),
                Is.SameAs(markerA),
                "DisplayStyle visibility should preserve the original VisualElement instance."
            );

            viewA.Close();
            yield return null;

            Assert.That(viewA.State, Is.EqualTo(ViewState.Closed));
            Assert.That(rootA.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(panelA.gameObject.activeSelf, Is.True, "DisplayStyle host keeps its GameObject active.");
        }

        [UnityTest]
        public IEnumerator SharedPanelSubViewBackClosesPopupBeforeParent()
        {
            PanelRenderer panel = CreatePanel(
                "SharedMenu",
                Low,
                firstSelectedName: "main-btn",
                out SentinalView parentView,
                out UIToolkitViewHost parentHost
            );
            yield return WaitForRoots(parentHost);

            VisualElement root = parentHost.RootElement;
            var mainButton = new Button { name = "main-btn", text = "Open Popup" };
            var popupContainer = new VisualElement { name = "popup-container" };
            var confirmButton = new Button { name = "confirm-btn", text = "Confirm" };
            popupContainer.Add(confirmButton);
            root.Add(mainButton);
            root.Add(popupContainer);

            GameObject popupObject = Track(new GameObject("PopupView"));
            popupObject.transform.SetParent(panel.transform, false);
            SentinalView popupView = AttachUIToolkitView(
                popupObject,
                panel,
                0,
                containerName: "popup-container",
                firstSelectedName: "confirm-btn",
                out UIToolkitViewHost popupHost
            );
            yield return WaitForRoots(popupHost);

            Assert.That(parentView.Open(), Is.True);
            yield return null;
            Assert.That(popupContainer.style.display.value, Is.EqualTo(DisplayStyle.None));

            Assert.That(popupView.Open(), Is.True);
            yield return null;
            Assert.That(popupView.State, Is.EqualTo(ViewState.Open));
            Assert.That(popupContainer.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(SentinalViewRouter.CurrentView, Is.EqualTo(popupView));

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;

            Assert.That(popupView.State, Is.EqualTo(ViewState.Closed));
            Assert.That(popupContainer.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(parentView.State, Is.EqualTo(ViewState.Open));
            Assert.That(SentinalViewRouter.CurrentView, Is.EqualTo(parentView));
        }

        [UnityTest]
        public IEnumerator FocusAppliesFirstSelectedRemembersLastAndRespectsSelectNothing()
        {
            CreatePanel(
                "FocusMenu",
                GlobalHide,
                firstSelectedName: "first-btn",
                out SentinalView view,
                out UIToolkitViewHost host
            );
            CreatePanel(
                "CoverMenu",
                GlobalHide,
                firstSelectedName: "cover-btn",
                out SentinalView coverView,
                out UIToolkitViewHost coverHost
            );
            yield return WaitForRoots(host, coverHost);

            VisualElement root = host.RootElement;
            var firstBtn = new Button { name = "first-btn", text = "First" };
            var secondBtn = new Button { name = "second-btn", text = "Second" };
            root.Add(firstBtn);
            root.Add(secondBtn);
            coverHost.RootElement.Add(new Button { name = "cover-btn", text = "Cover" });

            Assert.That(view.Open(), Is.True);
            yield return null;
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(firstBtn));

            secondBtn.Focus();
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));

            // Cover hides the first view and should remember secondBtn on restore.
            Assert.That(coverView.Open(), Is.True);
            yield return null;
            coverView.Close();
            yield return null;
            yield return null;

            Assert.That(
                root.panel.focusController.focusedElement,
                Is.EqualTo(secondBtn),
                "RememberLastSelected should restore focus to the previously focused VisualElement."
            );

            view.SelectNothing = true;
            yield return null;
            Assert.That(
                root.panel.focusController.focusedElement,
                Is.Not.EqualTo(secondBtn),
                "SelectNothing should blur focus inside the view."
            );
        }

        [UnityTest]
        public IEnumerator KeyboardNavigationAndSubmitRouteThroughPanelEventHandler()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel(
                "NavMenu",
                Low,
                firstSelectedName: "first-btn",
                out SentinalView view,
                out UIToolkitViewHost host
            );
            yield return WaitForRoots(host);

            VisualElement root = host.RootElement;
            bool secondClicked = false;
            var firstBtn = new Button { name = "first-btn", text = "First" };
            var secondBtn = new Button(() => secondClicked = true) { name = "second-btn", text = "Second" };
            root.Add(firstBtn);
            root.Add(secondBtn);

            Assert.That(view.Open(), Is.True);
            float deadline = Time.realtimeSinceStartup + 1f;
            while (es.currentSelectedGameObject == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null; // Let UI Toolkit run its layout pass after display:None -> Flex.

            Assert.That(
                es.currentSelectedGameObject,
                Is.Not.Null,
                "UIToolkitViewHost must select the panel's PanelEventHandler on EventSystem so keyboard/gamepad Move and Submit route without needing a mouse click first."
            );
            Assert.That(
                es.currentSelectedGameObject.GetComponent<PanelEventHandler>(),
                Is.Not.Null,
                "EventSystem selected object must be the panel's PanelEventHandler."
            );

            var moveDown = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, moveDown, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));

            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(
                secondClicked,
                Is.True,
                "Submit through EventSystem must invoke the focused UI Toolkit button."
            );
        }

        [UnityTest]
        public IEnumerator NavigateRestoresLastFocusedElementWhenNothingIsFocused()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel(
                "RecoverMenu",
                Low,
                firstSelectedName: "first-btn",
                out SentinalView view,
                out UIToolkitViewHost host
            );
            yield return WaitForRoots(host);

            VisualElement root = host.RootElement;
            var firstBtn = new Button { name = "first-btn", text = "First" };
            var secondBtn = new Button { name = "second-btn", text = "Second" };
            root.Add(firstBtn);
            root.Add(secondBtn);

            Assert.That(view.Open(), Is.True);
            float deadline = Time.realtimeSinceStartup + 1f;
            while (es.currentSelectedGameObject == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;

            secondBtn.Focus();
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));

            // Simulate clicking empty background: panel loses focus and EventSystem clears selection.
            secondBtn.Blur();
            es.SetSelectedGameObject(null);
            yield return null;
            Assert.That(SentinalViewRouter.HasCurrentSelection(), Is.False);

            // Recovery restores the remembered element (secondBtn) and EventSystem selection.
            Assert.That(SentinalViewRouter.TryRecoverSelection(), Is.True);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(secondBtn));
            Assert.That(es.currentSelectedGameObject, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator SpinnerElementSupportsHorizontalVerticalAndBothOrientations()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel(
                "SpinnerMenu",
                Low,
                firstSelectedName: "horiz-spinner",
                out SentinalView view,
                out UIToolkitViewHost host
            );
            yield return WaitForRoots(host);

            VisualElement root = host.RootElement;
            var horiz = new SpinnerElement { name = "horiz-spinner", Orientation = SpinnerOrientation.Horizontal };
            Assert.That(horiz.Wrap, Is.True, "SpinnerElement should wrap options by default.");
            horiz.SetOptions(new[] { "OFF", "STP", "FSR" }, initialIndex: 0);

            var vert = new SpinnerElement
            {
                name = "vert-spinner",
                Orientation = SpinnerOrientation.Vertical,
                Wrap = false,
            };
            vert.SetNumericRange(0, 100, 50, initialValue: 50, format: "{0}%");

            var both = new SpinnerElement
            {
                name = "both-spinner",
                Orientation = SpinnerOrientation.Both,
                Wrap = true,
            };
            both.SetOptions(new[] { "A", "B", "C" }, initialIndex: 0);

            root.Add(horiz);
            root.Add(vert);
            root.Add(both);

            Assert.That(view.Open(), Is.True);
            float deadline = Time.realtimeSinceStartup + 1f;
            while (es.currentSelectedGameObject == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;

            // Horizontal: Left from index 0 wraps to last ("FSR"); Right wraps back to "OFF" then steps to "STP" without losing focus.
            var left = new AxisEventData(es) { moveDir = MoveDirection.Left, moveVector = Vector2.left };
            ExecuteEvents.Execute(es.currentSelectedGameObject, left, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(horiz.CurrentValue, Is.EqualTo("FSR"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(horiz));

            var right = new AxisEventData(es) { moveDir = MoveDirection.Right, moveVector = Vector2.right };
            ExecuteEvents.Execute(es.currentSelectedGameObject, right, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(horiz.CurrentValue, Is.EqualTo("OFF"));
            ExecuteEvents.Execute(es.currentSelectedGameObject, right, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(horiz.CurrentValue, Is.EqualTo("STP"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(horiz));

            var down = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(vert));

            // Vertical: Down steps value forward (50% -> 100%), clamped without wrap.
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(vert.CurrentValue, Is.EqualTo("100%"));
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(vert.CurrentValue, Is.EqualTo("100%"));

            // Both: Up steps backward with wrap (A -> C), Right steps forward (C -> A).
            both.Focus();
            yield return null;
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(both));
            var up = new AxisEventData(es) { moveDir = MoveDirection.Up, moveVector = Vector2.up };
            ExecuteEvents.Execute(es.currentSelectedGameObject, up, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(both.CurrentValue, Is.EqualTo("C"));
            ExecuteEvents.Execute(es.currentSelectedGameObject, right, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(both.CurrentValue, Is.EqualTo("A"));

            // Disabled spinner ignores steps.
            both.SetEnabled(false);
            Assert.That(both.Next(), Is.False);
            Assert.That(both.CurrentValue, Is.EqualTo("A"));
        }

        [UnityTest]
        public IEnumerator SpinnerElementRequireSubmitToEditTogglesEditMode()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel(
                "SubmitSpinnerMenu",
                Low,
                firstSelectedName: "locked-spinner",
                out SentinalView view,
                out UIToolkitViewHost host
            );
            yield return WaitForRoots(host);

            VisualElement root = host.RootElement;
            var locked = new SpinnerElement
            {
                name = "locked-spinner",
                Orientation = SpinnerOrientation.Both,
                RequireSubmitToEdit = true,
                Wrap = true,
            };
            locked.SetOptions(new[] { "ONE", "TWO", "THREE" }, initialIndex: 0);
            var nextBtn = new Button { name = "next-btn", text = "Next" };
            root.Add(locked);
            root.Add(nextBtn);

            Assert.That(view.Open(), Is.True);
            float deadline = Time.realtimeSinceStartup + 1f;
            while (es.currentSelectedGameObject == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;

            Assert.That(locked.IsEditing, Is.False);

            // Before Submit, Down navigates freely past the Both spinner without changing its value.
            var down = new AxisEventData(es) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(locked.CurrentValue, Is.EqualTo("ONE"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(nextBtn));

            // Focus spinner and press Submit to enter edit mode.
            locked.Focus();
            yield return null;
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(locked.IsEditing, Is.True);
            Assert.That(locked.ClassListContains(SpinnerElement.EditingUssClassName), Is.True);

            // While editing, Down steps value and keeps focus on the spinner.
            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(locked.CurrentValue, Is.EqualTo("TWO"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(locked));

            // Pressing Submit again exits edit mode so Down navigates away again.
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(locked.IsEditing, Is.False);
            Assert.That(locked.ClassListContains(SpinnerElement.EditingUssClassName), Is.False);

            ExecuteEvents.Execute(es.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            yield return null;
            Assert.That(locked.CurrentValue, Is.EqualTo("TWO"));
            Assert.That(root.panel.focusController.focusedElement, Is.EqualTo(nextBtn));
        }

        [UnityTest]
        public IEnumerator IsEditingTextDetectsFocusedTextFieldAndIgnoresReadOnlyLabel()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            CreatePanel("TextMenu", Low, firstSelectedName: "", out SentinalView view, out UIToolkitViewHost host);
            yield return WaitForRoots(host);

            VisualElement root = host.RootElement;
            var readOnlyLabel = new Label("Title") { focusable = true };
            var nameField = new TextField("Name") { name = "name-field", value = "Goat" };
            root.Add(readOnlyLabel);
            root.Add(nameField);

            Assert.That(view.Open(), Is.True);
            float deadline = Time.realtimeSinceStartup + 1f;
            while (es.currentSelectedGameObject == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;

            readOnlyLabel.Focus();
            yield return null;
            Assert.That(view.IsEditingText, Is.False);

            // Submit-to-edit is ON by default: focusing TextField does not edit or select text until Submit.
            nameField.Focus();
            yield return null;
            Assert.That(host.RequireSubmitToEditTextFields, Is.True);
            Assert.That(nameField.isReadOnly, Is.True);
            Assert.That(view.IsEditingText, Is.False);
            Assert.That(
                nameField.selectIndex,
                Is.EqualTo(nameField.cursorIndex),
                "Focused-only TextField must not highlight text."
            );

            // Pressing Submit enters editing mode with full text selection.
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(nameField.isReadOnly, Is.False);
            Assert.That(view.IsEditingText, Is.True);
            Assert.That(nameField.ClassListContains(UIToolkitViewHost.TextFieldEditingClassName), Is.True);
            Assert.That(
                Mathf.Abs(nameField.selectIndex - nameField.cursorIndex),
                Is.EqualTo("Goat".Length),
                "Entering edit mode must keep full selection."
            );

            // Typing and pressing Submit confirms the edit and exits editing mode.
            nameField.value = "Billy";
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(view.IsEditingText, Is.False);
            Assert.That(nameField.isReadOnly, Is.True);
            Assert.That(nameField.value, Is.EqualTo("Billy"), "Submit must confirm the edited value.");

            // Enter edit mode again, change value, then Back discards and reverts without closing the view.
            ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return null;
            Assert.That(view.IsEditingText, Is.True);
            nameField.value = "Discarded";

            Assert.That(SentinalViewRouter.HandleBack(), Is.True);
            yield return null;
            Assert.That(view.IsOpen, Is.True, "First Back must exit TextField editing without closing the view.");
            Assert.That(view.IsEditingText, Is.False);
            Assert.That(nameField.isReadOnly, Is.True);
            Assert.That(
                nameField.value,
                Is.EqualTo("Billy"),
                "Back must discard unconfirmed edits and restore the prior value."
            );

            // Second Back closes the view normally.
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
                PanelRenderer panel = CreatePanel(
                    "FadeMenu",
                    Low,
                    firstSelectedName: "ok-btn",
                    out SentinalView view,
                    out UIToolkitViewHost host
                );
                yield return WaitForRoots(host);

                VisualElement root = host.RootElement;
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
                Assert.That(root.style.opacity.value, Is.EqualTo(1f).Within(0.01f));

                view.Close();
                Assert.That(view.State, Is.EqualTo(ViewState.Closing));
                yield return null;

                // Reverse mid-flight back to Open.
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
        public IEnumerator UIToolkitTabbedViewSwitchesTabsAndBackPassesThroughToWindow()
        {
            PanelRenderer panel = CreatePanel(
                "TabbedMenu",
                Low,
                firstSelectedName: "",
                out SentinalView windowView,
                out UIToolkitViewHost windowHost
            );
            yield return WaitForRoots(windowHost);

            VisualElement root = windowHost.RootElement;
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
            SentinalView generalView = AttachUIToolkitView(
                generalObj,
                panel,
                0,
                containerName: "panel-general",
                firstSelectedName: "",
                out UIToolkitViewHost generalHost
            );

            GameObject audioObj = Track(new GameObject("AudioTab"));
            audioObj.transform.SetParent(panel.transform, false);
            SentinalView audioView = AttachUIToolkitView(
                audioObj,
                panel,
                0,
                containerName: "panel-audio",
                firstSelectedName: "",
                out UIToolkitViewHost audioHost
            );
            yield return WaitForRoots(generalHost, audioHost);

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

            Assert.That(tabbed.AllowTabNavigationFocus, Is.False);
            Assert.That(tabGeneral.focusable, Is.False, "Tab buttons should not be navigation-focusable by default.");
            Assert.That(tabAudio.focusable, Is.False, "Tab buttons should not be navigation-focusable by default.");
            Assert.That(tabbed.ActiveIndex, Is.EqualTo(0));
            Assert.That(generalView.State, Is.EqualTo(ViewState.Open));
            Assert.That(audioView.State, Is.EqualTo(ViewState.Closed));
            Assert.That(tabGeneral.ClassListContains("sentinal-tab--active"), Is.True);

            Assert.That(tabbed.SelectTab(1), Is.True);
            yield return null;

            Assert.That(tabbed.ActiveIndex, Is.EqualTo(1));
            Assert.That(audioView.State, Is.EqualTo(ViewState.Open));
            Assert.That(generalView.State, Is.EqualTo(ViewState.Closed));
            Assert.That(tabAudio.ClassListContains("sentinal-tab--active"), Is.True);
            Assert.That(tabGeneral.ClassListContains("sentinal-tab--active"), Is.False);

            // Back must pass through the tab panel and close the owning window.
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
            Assert.That(
                view.CanProcessInput(submit),
                Is.False,
                "InputDelay should block immediately after first open."
            );

            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(view.CanProcessInput(submit), Is.True, "Input should become ready after InputDelay.");

            // Close and reopen for the exact same player while holding Submit (regression test for S1).
            view.Close();
            yield return null;

            Press(FirstPad.buttonSouth);
            UnityEngine.InputSystem.InputSystem.Update();

            Assert.That(view.Open(), Is.True);
            yield return null;

            Assert.That(
                view.IsInputReady,
                Is.False,
                "Reopening a closed view for the same player must restart InputDelay."
            );
            Assert.That(
                view.CanProcessInput(submit),
                Is.False,
                "Held button on reopen must be blocked until released after InputDelay."
            );

            yield return new WaitForSecondsRealtime(0.25f);

            Assert.That(
                view.CanProcessInput(submit),
                Is.False,
                "Button still held across reopen must remain blocked until neutral."
            );

            Release(FirstPad.buttonSouth);
            UnityEngine.InputSystem.InputSystem.Update();
            Assert.That(view.CanProcessInput(submit), Is.False, "Release clears blockedActions.");
            Assert.That(view.CanProcessInput(submit), Is.True, "Next fresh press after neutral is accepted.");
        }

        [Unity.Properties.GeneratePropertyBag]
        private sealed class TestBindingsViewModel : BindableViewModel
        {
            private readonly OptionList<string> choices = OptionList<string>.FromValues(
                new[] { "OFF", "STP", "FSR" },
                s => s
            );
            private readonly OptionList<int> volumeOptions = OptionList<int>.NumericRange(0, 100, 10, "{0}%");
            private int upscalerIndex = 2;
            private int volume = 85; // Deliberately off-grid (snaps to 80% for display without mutating model).
            private bool isReady;
            private bool isHighlighted;
            private bool canEditVolume = true;
            private bool canInvokeCommand = true;

            public int CommandClicks { get; private set; }
            public int VolumeWrites { get; private set; }

            [Unity.Properties.CreateProperty]
            public System.Collections.Generic.IReadOnlyList<string> Choices => choices.Labels;

            [Unity.Properties.CreateProperty]
            public System.Collections.Generic.IReadOnlyList<string> VolumeOptions => volumeOptions.Labels;

            [Unity.Properties.CreateProperty]
            public int UpscalerIndex
            {
                get => upscalerIndex;
                set => SetProperty(ref upscalerIndex, value);
            }

            [Unity.Properties.CreateProperty]
            public int VolumeIndex
            {
                get => Mathf.Max(0, volumeOptions.IndexOf(volume, allowNearest: true));
                set
                {
                    if (!volumeOptions.TryGetValue(value, out int next) || volume == next)
                        return;

                    volume = next;
                    VolumeWrites++;
                    Notify();
                }
            }

            public int RawVolume => volume;

            [Unity.Properties.CreateProperty]
            public bool IsReady
            {
                get => isReady;
                set => SetProperty(ref isReady, value);
            }

            [Unity.Properties.CreateProperty]
            public bool IsHighlighted
            {
                get => isHighlighted;
                set => SetProperty(ref isHighlighted, value);
            }

            [Unity.Properties.CreateProperty]
            public bool CanEditVolume
            {
                get => canEditVolume;
                set => SetProperty(ref canEditVolume, value);
            }

            [Unity.Properties.CreateProperty]
            public bool CanInvokeCommand
            {
                get => canInvokeCommand;
                set => SetProperty(ref canInvokeCommand, value);
            }

            [Unity.Properties.CreateProperty]
            public Action ActionCommand { get; }

            public TestBindingsViewModel()
            {
                ActionCommand = () => CommandClicks++;
            }
        }

        [UnityTest]
        public IEnumerator SpinnerElementAndCustomBindingsSyncTwoWayWithBindableViewModel()
        {
            CreatePanel(
                "BindingsMenu",
                Low,
                firstSelectedName: "vol-spinner",
                out SentinalView view,
                out UIToolkitViewHost host
            );
            yield return WaitForRoots(host);

            VisualElement root = host.RootElement;
            var vm = new TestBindingsViewModel();
            root.dataSource = vm;

            // Intentionally bind value BEFORE OptionsList to verify pending index survives binding order without clobbering VM.
            var upscalerSpinner = new SpinnerElement { name = "upscaler-spinner" };
            upscalerSpinner.SetBinding(
                nameof(SpinnerElement.value),
                new DataBinding
                {
                    dataSourcePath = new Unity.Properties.PropertyPath(nameof(TestBindingsViewModel.UpscalerIndex)),
                    bindingMode = BindingMode.TwoWay,
                }
            );
            upscalerSpinner.SetBinding(
                nameof(SpinnerElement.OptionsList),
                new DataBinding
                {
                    dataSourcePath = new Unity.Properties.PropertyPath(nameof(TestBindingsViewModel.Choices)),
                    bindingMode = BindingMode.ToTarget,
                }
            );

            var volumeSpinner = new SpinnerElement { name = "vol-spinner" };
            volumeSpinner.SetBinding(
                nameof(SpinnerElement.OptionsList),
                new DataBinding
                {
                    dataSourcePath = new Unity.Properties.PropertyPath(nameof(TestBindingsViewModel.VolumeOptions)),
                    bindingMode = BindingMode.ToTarget,
                }
            );
            volumeSpinner.SetBinding(
                nameof(SpinnerElement.value),
                new DataBinding
                {
                    dataSourcePath = new Unity.Properties.PropertyPath(nameof(TestBindingsViewModel.VolumeIndex)),
                    bindingMode = BindingMode.TwoWay,
                }
            );
            volumeSpinner.SetBinding(
                nameof(SpinnerElement.CanEditValue),
                new DataBinding
                {
                    dataSourcePath = new Unity.Properties.PropertyPath(nameof(TestBindingsViewModel.CanEditVolume)),
                    bindingMode = BindingMode.ToTarget,
                }
            );

            // Attach two UssClassBindings with distinct property ids on one element.
            var readyDot = new VisualElement { name = "ready-dot" };
            readyDot.SetBinding(
                "uss-class:ready-dot--active",
                new UssClassBinding
                {
                    DataSourcePathString = nameof(TestBindingsViewModel.IsReady),
                    ClassName = "ready-dot--active",
                }
            );
            readyDot.SetBinding(
                "uss-class:ready-dot--highlight",
                new UssClassBinding
                {
                    DataSourcePathString = nameof(TestBindingsViewModel.IsHighlighted),
                    ClassName = "ready-dot--highlight",
                }
            );

            var actionBtn = new Button { name = "action-btn", text = "GO" };
            actionBtn.SetBinding(
                nameof(VisualElement.enabledSelf),
                new DataBinding
                {
                    dataSourcePath = new Unity.Properties.PropertyPath(nameof(TestBindingsViewModel.CanInvokeCommand)),
                    bindingMode = BindingMode.ToTarget,
                }
            );
            actionBtn.SetBinding(
                "command",
                new ClickCommandBinding { DataSourcePathString = nameof(TestBindingsViewModel.ActionCommand) }
            );

            root.Add(upscalerSpinner);
            root.Add(volumeSpinner);
            root.Add(readyDot);
            root.Add(actionBtn);

            Assert.That(view.Open(), Is.True);
            yield return null;
            yield return null;

            // Source -> UI initial sync: value-before-options preserved index 2 ("FSR"), off-grid 85 displays "80%" without mutating model.
            Assert.That(
                vm.UpscalerIndex,
                Is.EqualTo(2),
                "Binding value before OptionsList must not clobber VM index to 0."
            );
            Assert.That(upscalerSpinner.CurrentValue, Is.EqualTo("FSR"));
            Assert.That(volumeSpinner.CurrentValue, Is.EqualTo("80%"));
            Assert.That(vm.RawVolume, Is.EqualTo(85), "Off-grid value must not be silently written back on open.");
            Assert.That(vm.VolumeWrites, Is.EqualTo(0));
            Assert.That(readyDot.ClassListContains("ready-dot--active"), Is.False);
            Assert.That(readyDot.ClassListContains("ready-dot--highlight"), Is.False);

            // UI -> Source two-way sync via SpinnerElement.Next() (wraps FSR -> OFF; steps 80% -> 90%).
            Assert.That(upscalerSpinner.Next(), Is.True);
            Assert.That(volumeSpinner.Next(), Is.True);
            yield return null;
            Assert.That(vm.UpscalerIndex, Is.EqualTo(0));
            Assert.That(vm.RawVolume, Is.EqualTo(90));

            // Source -> UI reactive updates, multiple USS classes, CanEditValue dimming while focusable, and enabledSelf command gating.
            vm.IsReady = true;
            vm.IsHighlighted = true;
            vm.CanEditVolume = false;
            vm.CanInvokeCommand = false;
            yield return null;
            Assert.That(readyDot.ClassListContains("ready-dot--active"), Is.True);
            Assert.That(readyDot.ClassListContains("ready-dot--highlight"), Is.True);
            Assert.That(volumeSpinner.ClassListContains(SpinnerElement.UnavailableUssClassName), Is.True);
            Assert.That(volumeSpinner.focusable, Is.True, "Dimmed spinner must stay focusable on gamepad.");
            Assert.That(volumeSpinner.Next(), Is.False, "Locked spinner must ignore steps.");
            Assert.That(actionBtn.enabledSelf, Is.False);

            // Clearing dataSource cleans up applied USS classes.
            root.dataSource = null;
            yield return null;
            Assert.That(readyDot.ClassListContains("ready-dot--active"), Is.False);
            Assert.That(readyDot.ClassListContains("ready-dot--highlight"), Is.False);

            // Re-attaching dataSource and re-enabling command invokes Action on ViewModel.
            root.dataSource = vm;
            vm.CanInvokeCommand = true;
            yield return null;
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = actionBtn;
                actionBtn.SendEvent(submit);
            }

            yield return null;
            Assert.That(vm.CommandClicks, Is.EqualTo(1));
        }

        private PanelRenderer CreatePanel(
            string name,
            int layerId,
            string firstSelectedName,
            out SentinalView view,
            out UIToolkitViewHost host
        )
        {
            GameObject go = CreateObject(name);
            PanelRenderer renderer = go.AddComponent<PanelRenderer>();
            renderer.panelSettings = panelSettings;
            view = go.AddComponent<SentinalView>();
            host = go.AddComponent<UIToolkitViewHost>();

            if (layerId != 0)
            {
                using var so = new SerializedObject(view);
                so.FindProperty("layer").FindPropertyRelative("id").intValue = layerId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            host.Configure(renderer, "", UIToolkitVisibilityMode.DisplayStyle, firstSelectedName);
            go.SetActive(true);
            return renderer;
        }

        private SentinalView AttachUIToolkitView(
            GameObject go,
            PanelRenderer renderer,
            int layerId,
            string containerName,
            string firstSelectedName,
            out UIToolkitViewHost host
        )
        {
            bool wasActive = go.activeSelf;
            go.SetActive(false);
            SentinalView view = go.GetComponent<SentinalView>() ?? go.AddComponent<SentinalView>();
            host = go.GetComponent<UIToolkitViewHost>() ?? go.AddComponent<UIToolkitViewHost>();

            if (layerId != 0)
            {
                using var so = new SerializedObject(view);
                so.FindProperty("layer").FindPropertyRelative("id").intValue = layerId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            host.Configure(renderer, containerName, UIToolkitVisibilityMode.DisplayStyle, firstSelectedName);
            go.SetActive(wasActive);
            return view;
        }

        private static IEnumerator WaitForRoots(params UIToolkitViewHost[] hosts)
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline)
            {
                bool allReady = true;
                for (int i = 0; i < hosts.Length; i++)
                {
                    if (hosts[i].RootElement == null)
                    {
                        allReady = false;
                        break;
                    }
                }

                if (allReady)
                    yield break;

                yield return null;
            }

            Assert.Fail("Timed out waiting for PanelRenderer.RegisterUIReloadCallback to provide root VisualElements.");
        }
    }
}
#endif
