# UI Toolkit Showcase

Import this sample from Package Manager (`com.tirt.sentinal.uitoolkit`) and open `UIToolkitShowcase.unity`.

## What It Demonstrates

- **Per-layer `PanelSettings` focus isolation:** `MainMenuPanel` and `OptionsPanel` share `ScreenPanelSettings` (sort order 10 / 20), while `ConfirmQuitPanel` runs on its own `DialogPanelSettings` (sort order 30). Focus stays trapped in the dialog structurally via `PanelEventHandler` without mutating `focusable` on background views.
- **Unity 6.7 `PanelRenderer` + `UIToolkitViewHost` + `VisualElementTransition`:** Smooth unscaled-time open/close transitions and focus memory across views.
- **`EditGatedTextField` (`IEditModeElement`):** Submit-to-edit on by default. Press Enter/Submit to edit, Enter to confirm, or Back/Escape to cancel and revert without closing the Options view.
- **`SpinnerElement` (`BaseField<int>`, `IEditModeElement`):** Wraps by default; toggling VSync to On dims Frame Rate Cap (`CanEditValue = false`) while keeping it focusable and navigable on gamepad.
- **Layer Back rules:** `Main Menu` ignores Back; `Options` and `Dialog` close on Back.

`ShowcaseMenus` registers `SampleSettings.asset` while the scene is loaded and restores any existing `SentinalSettings` on destroy so it can be tested safely inside an existing project. All sample layers use `InputWhileOpen: NoChange` so host action maps are untouched.
