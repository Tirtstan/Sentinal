# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [8.0.0] - 2026-12-28

A clean architectural split into UI-framework-agnostic Core plus symmetric **UI Toolkit** and **uGUI** packages, versioned in lockstep inside one monorepo (`?path=/Packages/com.tirt.sentinal*`), with single-component view inheritance (`UIToolkitSentinalView` and `UGuiSentinalView`).

### Added

- **Symmetric package split:**
  - `Packages/com.tirt.sentinal` (`com.tirt.sentinal`, Unity 6.3+): UI-framework-agnostic core (`SentinalView`, `SentinalViewRouter`, layers, Back chains, `UIAuthority`, `PlayerInputMaps`, `ViewDismissalInputHandler`, `OpenViewOnAction`, `ISentinalTabContainer`, Monitor & unified `SentinalViewEditor`) with zero uGUI/TextMeshPro/Addressables hard dependencies.
  - `Packages/com.tirt.sentinal.uitoolkit` (`com.tirt.sentinal.uitoolkit`, Unity 6.7+): single-component `UIToolkitSentinalView : SentinalView`, `UIToolkitFocusScope`, `PanelEventSystemBridge`, `VisualElementTransition`, `UIToolkitTabbedView`, `UIToolkitActionShortcut`, `UIToolkitViewLink`, `IEditModeElement`, `EditGatedTextField`, `SpinnerElement`, and the **UI Toolkit Showcase** sample (`Samples~/UI Toolkit Showcase`).
  - `Packages/com.tirt.sentinal.ugui` (`com.tirt.sentinal.ugui`, Unity 6.3+): single-component `UGuiSentinalView : SentinalView`, `CanvasGroupFade`, `TabbedView`, `ViewLink`, `InputActionButton`, `DisplayInputString`, `PromptedTextField`, and the **Layers and local players** sample (`Samples~/Polish`).
- `EditGatedTextField` (`[UxmlElement]` logic-only `TextField` implementing `IEditModeElement`) owning submit-to-edit, full-selection entry, single-owner Enter confirm, and Back cancel/revert without host tree crawling.
- Structural per-layer focus isolation for UI Toolkit: views on dedicated `PanelSettings` isolate navigation cleanly via `PanelEventHandler` without rewriting `focusable` on background elements; shared-panel sub-views continue to suppress background containers automatically.
- `ISentinalTabContainer` implemented by both `TabbedView` and `UIToolkitTabbedView` so Sentinal Monitor and inspectors display tab strips identically across both backends.
- Unified `SentinalViewEditor` (`editorForChildClasses: true`) with subclass status hooks (`UGuiSentinalViewEditor`, `UIToolkitSentinalViewEditor`) and actionable warnings when a bare `SentinalView` sits under a `Canvas` or alongside a `PanelRenderer`.
- `SentinalSettings.CurrentOrNull` for non-logging settings inspection (fixes test fixtures in projects without preloaded settings).

### Changed

- Collapsed `SentinalView` + view hosts into single-component inheritance (`SentinalView` base class with `protected virtual` lifecycle and presentation hooks; sealed `UGuiSentinalView` and `UIToolkitSentinalView` subclasses). Removed `ISentinalViewPresentation`.
- Split UI Toolkit presentation into focused units (`UIToolkitSentinalView`, `UIToolkitFocusScope`, `PanelEventSystemBridge`), removing `TextField` crawling, frame-count timing hacks, and hardcoded keyboard checks.
- Simplified `SpinnerElement` (`BaseField<int>`, `IEditModeElement`) around `value` + `ChangeEvent<int>` + `OptionsList` / `Choices` / `SetOptions`, with configurable `PrevText`/`NextText` attributes and pending-index preservation.
- Removed `GameObject firstSelected` and direct `EventSystem` code from base `SentinalView` (owned by `UGuiSentinalView`).

### Fixed

- Added `"Unity.Addressables"` and `"Unity.ResourceManager"` assembly references to `tirt.sentinal.asmdef` so projects with `com.unity.addressables` installed compile cleanly when `SENTINAL_ADDRESSABLES` is defined.
- Fixed `"Unity.ugui"` typo to `"UnityEngine.UI"` in `tirt.sentinal.InputSystem.asmdef` for `SENTINAL_EVENTSYSTEM`.

### Removed

- Removed general MVVM helpers (`BindableViewModel`, `UIToolkitViewPresenter`, `ClickCommandBinding`, `UssClassBinding`, `OptionList`) from Sentinal — moved to the standalone [Tirtstan/UIToolkit-MVVM](https://github.com/Tirtstan/UIToolkit-MVVM) companion package so Sentinal stays focused on layered view routing, focus, Back, tabs, transitions, action maps, and UI authority.

## [7.0.0] - 2026-12-26

### Added

- **Unity 6.7+ UI Toolkit backend** (`Sentinal.UIToolkit` runtime assembly) built on `PanelRenderer` and `VersionedUIReloadCallback`:
  - `UIToolkitViewHost` with `DisplayStyle` / `DocumentEnable` visibility modes, shared-panel sub-views, `sortingOrder` sync, `PanelEventHandler` `EventSystem` selection routing, background-view focus suppression, focus memory and navigate-to-recover, modal focus trapping, and submit-to-edit `TextField` confirm/discard handling (enabled by default).
  - `VisualElementTransition` for unscaled-time opacity/scale/translate animations (`UsageHints.DynamicTransform | DynamicColor`).
  - `UIToolkitTabbedView` (non-focusable tab buttons by default with `PreviousTab`/`NextTab` shortcuts), `UIToolkitActionShortcut`, and `UIToolkitViewLink`.
  - `[UxmlElement]` `SpinnerElement` supporting `Horizontal`, `Vertical`, and `Both` orientations, wrapping by default, numeric ranges, and optional `RequireSubmitToEdit`.
  - Native `Unity.Properties` MVVM helpers: `BindableViewModel`, `UIToolkitViewPresenter<TViewModel>`, `OptionList<T>`, `ClickCommandBinding`, `UssClassBinding`, `VisualElementActivationHandle`, and `VisualElementReferenceTracker`.
- `ISentinalViewPresentation` interface and virtual `ViewTransition.Progress` to decouple core view presentation and transitions from uGUI.

### Changed

- Sentinal now targets Unity 6.7 or later (`"unity": "6000.7"`).
- Default `ViewAddress` folder moved outside `Resources/`.
- Added `[NoAutoStaticsCleanup]` attributes for Unity 6.7 lifecycle analyzer compliance (`UAL0010`/`UAL0013`).

### Fixed

- Reopening a closed view for the same player now restarts `InputDelay` and blocks held presses.
- `SentinalView.OpenAsync` cancels cleanly on destroy and eliminates a synchronous `CancellationTokenSource` disposal race during mid-flight transition reversals.
- Fixed Player-layer owner transfer, `WouldTakeFocus(view, player)`, `SetAuthorityPlayer` destroyed-object handling, `CanvasGroupFade` scale/duration guards, `ViewAddressRegistry` retention for closed scene views, and `SentinalLayerUsage` virtual package scene/prefab override handling.

## [6.1.0] - 2026-12-12

### Changed

- Sentinal now requires Unity 6.3 or later. Object identity in the editor windows, inspectors and missing-action-map reports uses `EntityId` instead of the instance IDs Unity 6.7 rejects.

## [6.0.1] - 2026-11-27

### Added

- `TabbedView.SetTabAvailable(panel, available)` and `IsTabAvailable(index)` hide a tab at runtime. A tab whose toggle GameObject is inactive is skipped by the next/previous tab actions and the default tab, and `SelectTab` refuses it.

### Changed

- `OpenViewOnAction` takes a list of **Actions**, so one opener covers a shortcut that exists in several action maps (e.g. open from gameplay, close from UI). Its single **Action** field is gone; re-assign it in the list.

### Fixed

- `ViewInputComponent` no longer samples the Editor's stale `InputState.currentTime` when activating before Play Mode's first non-Editor input update (such as a pre-placed `PlayerInput` on initial scene load), which previously rejected fresh presses until Play Mode caught up to the Editor clock.
- Suppressed the CS0414 warning for the serialized next-layer ID counter, which the settings editor reads and increments through Unity's serialized-property API.

## [6.0.0] - 2026-11-10

A rewrite around layers and local players. This is a breaking release with no automatic 5.x migration; see **Upgrading from 5.x** in the README.

### Added

- Global and Player **layers** in Project Settings › Sentinal. Each layer sets what happens to other views on it, what Back does, and whose input moves to UI. Expanding a layer lists its source assignments, grouping inherited prefab copies and nested tabs.
- **Input Delay** on each top-level view ignores input for its configured number of unscaled seconds whenever it or a nested panel gets input back. Views on the same layer can use different delays.
- `SentinalView` with explicit Closed, Opening, Open, Closing and Hidden states, `OpenAsync`/`CloseAsync`, and `Open(owner)` for per-player views.
- `IBackHandler` for custom Back. `SentinalViewRouter.PreviewBack()` returns a `BackPreview` describing what Back would do now.
- `UIAuthority` (Primary player, Dynamic most recent, Explicit authority request, Device class priority) and `PlayerInputMaps`, the single owner of action-map switching with always-on maps and per-scene base maps.
- `ViewDismissalInputHandler` routes each player's Back to their own chain. An optional always-on Back (e.g. Escape) works in gameplay and opens the `OpenViewOnAction` marked **Opens On Unhandled Back** when there is nothing to close.
- `OpenViewOnAction` opens a view from an action and can close it on a second press.
- Input components follow their nearest view's player, with **Active when** (View focused / View open). Presses held before a view regains input never fire.
- `ViewTransition` and `CanvasGroupFade` with cancellable, reversible transitions.
- Sentinal Monitor (**Window › Sentinal › Monitor**): the live view stack, Back outcome, player maps, and buttons to send Back as any player.
- The **Layers and local players** sample.

### Changed

- `ViewSelector` is now `SentinalView`. Nested views belong to their nearest parent view.
- Compact, consistently themed status panels on every component Inspector. View panels include their layer description; clicking it opens that layer in Project Settings.
- `TabbedView` owns its next/previous tab actions.
- Directional selection navigation (`SelectionNavigator`) moved to the separate Compass package.
- Requires Unity 6.0 or later and declares its Input System and uGUI dependencies.
- New README with screenshots and a full component reference in `Documentation~/Components.md`.

### Removed

- Per-view priorities, view groups, hide modes, root views and `ActionMapGate`. Use layers instead.
- `ICloseableView`, `SentinalPlayer`, `ViewInputSystemHandler`, `TabbedViewInputHandler` and the 5.x input and map helpers.
- The old Examples sample.

## [5.2.0] - 2026-10-09

### Added

- `InputActionSelector.FindAction(InputActionAsset)` resolves actions without enabling them, including ID-based references in cloned assets.
- `ViewSelector.FocusParent` declares focus ownership independently of Transform parenting. `FocusWindow` resolves the owning window.
- `SentinalViewRouter.CurrentWindow` exposes the focused window while `CurrentView` identifies its focused panel. `IsFocusWithin(ViewSelector)` checks whether focus belongs to a view or one of its owned panels.
- `HandlerInputMode.FocusWithin` keeps shared menu input enabled while an owned panel is focused and suspends it when an independent modal takes focus.
- `TabbedView.FocusOwner` binds panel ownership before activation. Panel lists validate their owner, matching toggles, unique tracked panels, conflicting ownership, and cycles.
- `TabbedView.SelectTab(ViewSelector)` selects an authored panel through the existing toggle lifecycle and can be wired directly to UGUI button events. Missing or unregistered panels fail before selection changes.
- `ActionMapGate.Current` exposes the enabled gate inherited through the focused ownership chain. Editor focus indicators and router diagnostics display ownership.

### Changed

- Routing selects an independent window first, then its focused owned panel. Panel priorities apply within their owner, and registration order between a window and its panels no longer decides their focus relationship.
- Action-map gates use one coordinated focus subscription and release the previous gate before applying the next. Switching panels that inherit the same gate retains its map session; closing nested gates unwinds their owners' saved states.
- Back/Cancel resolves the nearest `ICloseableView` through explicit focus ownership. Root protection, group filtering, bulk close, and hide operations use the owning window.
- `TabbedViewInputHandler` uses its assigned input handler's focus policy instead of maintaining a separate tab-panel focus list. The tabbed-view sample and component documentation use explicit ownership.

### Fixed

- Press-triggered dismissal now observes Cancel releases, so closing a modal does not swallow the next Back press on its backing menu.
- Owned panels receive focus and input on the first menu opening, regardless of whether the window or panel registers first.
- Background tracked views cannot overwrite EventSystem selection while another view holds focus.
- Disabling a `ViewInputSystemHandler` disables its input in every mode.
- Gate handoffs no longer depend on individual component subscription order or allow background gates to overwrite a focused modal's action map.

### Migration

- Assign each panel-based `TabbedView` an authored, tracked **Focus Owner**. It assigns its panels' `FocusParent` at runtime; independent windows leave `FocusParent` unset.
- Set shared window input to **FocusWithin** and keep panel-specific input on **GlobalFocus**. Existing input-mode enum values retain their serialized numbers.
- Replace the removed `TabbedViewInputHandler.IncludeTabPanelsInFocus` property and Inspector option with **FocusWithin** on its assigned `ViewInputSystemHandler`.
- Author focus ownership for child views that delegate Back/Cancel to a parent handler. Transform ancestry and child-component searches no longer determine dismissal ownership.
- Use `CurrentWindow` for window-wide decisions, `CurrentView` for the focused panel, and `ActionMapGate.Current` to resolve the gate controlling that focus.

## [5.1.0] - 2026-10-05

### Added

- `ViewSelector.SetFirstSelected(GameObject, bool)` can update the fallback selection target without moving current EventSystem focus. The existing one-argument method retains its behavior.
- `TabbedViewInputHandler` can keep tab-switch input active while its menu or one of `TabbedView`'s panels has focus. Unrelated overlays suspend it, and replacing tabs updates the focus set automatically.

### Fixed

- Input action buttons ignore presses and deferred clicks while their Unity Button is disabled or non-interactable, including when pointer events are disabled.
- `SentinalViewRouter.CloseCurrentView()` now resolves `ICloseableView` on the current view, then its parents and children, matching Back/Cancel dismissal. A focused child tab can delegate closing to its parent menu.
- Deferred Back/Cancel dismissal leaves a view open if another view takes focus before the deferred close runs.

## [5.0.0] - 2026-09-05

### Added

- **`ActionMapGate` restore timing**: enabling **Restore Previous Action Map State** now shows a **Restore Timing** dropdown. **OnDisable** (default) keeps the previous stack-unwinding behavior; **OnFocusLost** restores as soon as the view loses focus so the next view captures a clean base.
- **`SelectionNavigator`** provides allocation-free, mask-aware spatial navigation for UGUI controls, including runtime-created controls, ordered preferred targets, per-direction search angles, individually enabled diagonal directions, and opt-in auto-wrapping along sibling lists.
- **View group editing** now supports persistent append and rename operations, with guarded removal of only the final unused group after scanning prefabs, ScriptableObjects, and scenes.
- **`ViewAddress` prefab sources** support scene-only, direct-prefab, and optional Addressable-prefab view creation. Use `SentinalViewRouter.OpenViewAsync` for Addressable views.
- Added focused Edit Mode and Play Mode tests for mask contracts, direction resolution, runtime registration, originating EventSystem selection, and preferred-target order.

### Changed

- Selection moves use the EventSystem associated with the incoming move event's input module instead of `EventSystem.current`, allowing multiple EventSystems to remain isolated.
- UGUI `Selectable.navigation` is forced to `None` while `SelectionNavigator` owns navigation. Removing the navigator will leave it at `None` (you may change it back).
- Runtime configuration across routing, input handlers, action maps, tabs, input labels, and prompted text fields is exposed through public properties and mutation methods that apply lifecycle side effects immediately.
- `ViewGroupConfig.Groups` and other mutable serialized collections are now read-only to callers; use the provided mutation APIs.
- Router wildcard matching now requires exactly `ViewGroupMask.Everything`. `ViewGroupMask.Nothing` matches nothing.
- Automatic selection scores every candidate from the source's facing edge to the candidate's center with one uniform measurement, so differently sized or slightly overlapping controls resolve to the adjacent target instead of skipping to a farther one.

### Fixed

- Mixed `ViewGroupMask` XOR operators now perform XOR instead of AND.
- Direct Input Action references now notify handlers correctly when resolved.
- `TabbedView` replaces anonymous listeners with removable callbacks when tabs are reconfigured.
- Scene-view navigation links inside an open prefab stage now search that menu's own buttons instead of unrelated open scenes.

### Migration

- Set existing `ViewAddress` fallback assets to **Direct Prefab**. Their new **Prefab Source** defaults to **None**.
- `ActionMapGate` can snapshot and restore action-map state per gate via **Restore Previous Action Map State** (defaults to off). Snapshots survive refocusing and restore only when the owning gate is disabled while current, so nested views unwind like a stack.
- Replace direct writes to Sentinal configuration fields and lists with their public properties or mutation methods.

## [4.1.2] - 2026-08-25

### Added

- **`InputActionButtonBase.selectButtonOnInputAction`** (default: `true`) controls whether an input action selects the button after triggering it.

### Fixed

- **`InputActionButtonBase`** input-triggered clicks now update EventSystem selection, so the previously selected button receives its deselect event and no longer keeps selected visuals.

## [4.1.1] - 2026-07-03

### Added

- **`InputFreshPressGate`** — shared helper for ignoring in-progress presses when input handlers arm (on subscribe or view switch).
- **`ViewDismissalInputHandler.requireFreshPress`** — (default: `true`) requires Cancel to be released after the current view changes before dismissing, preventing the same press from closing a newly focused view (e.g. overlay → parent screen).

### Changed

- **`InputActionButtonBase`** — fresh-press filtering now delegates to `InputFreshPressGate` instead of inline state.

## [4.1.0] - 2026-07-02

### Added

- **Input action buttons (**`InputActionButtonBase`**)**:
    - `deferExecution` — (default: `true`) defers click handling to the next frame so input does not carry over to newly activated views.
    - `requireFreshPress` — (default: `true`) ignores held inputs when the component becomes active, preventing input bleeding from the previous view.
    - `ValidateFreshPress` helper integrated into `InputActionButton` and `InputActionButtonHold`.
- **Prompted text field (**`PromptedTextField`**)**:
    - Optional `captionText` with caption/value visibility toggling based on whether a value is set.
    - Same-frame re-open guard after a prompt is dismissed.

### Changed

- **PromptedTextField** — `emptyDisplayText` and the stored value are now runtime-managed; empty display text is seeded from `captionText` on awake.

## [4.0.1] - 2026-06-28

### Fixed

- **ViewDismissalInputHandler** — `ICloseableView` resolution now uses `TryGetComponent` with cleaner parent/children fallback when closing a view.

## [4.0.0] - 2026-06-27

### 🚀 Highlights

- **Decoupled Address-Based View Routing (**`ViewAddress` **&** `ViewLink`**)**:
    - **Never drag scene references between scripts again!** Define lightweight `ViewAddress` ScriptableObject keys to represent your UI screens (e.g. `SettingsAddress`, `InventoryAddress`, `PauseMenuAddress`).
    - Trigger `SentinalViewRouter.OpenView(address)` from anywhere in your codebase — if the panel is already in the scene, Sentinal brings it to focus; if it's missing, Sentinal dynamically instantiates its fallback prefab on the fly!
    - Attach a `ViewLink` component to any standard UGUI Button to make it open an address on click automatically with zero code.
- **Dynamic Multiplayer Role Mapping (**`SentinalPlayer`**)**:
    - Built for local multiplayer, split-screen, and couch co-op! Centralize controller assignments via `SentinalPlayer.SetPrimaryPlayer()` or assign specific role keys (`Player 1`, `Player 2`, etc.).
    - Action map gates, tab controls, and back-button cancel handlers automatically adapt live when players join, leave, or rebind gamepads.
- **Managerless Stack Architecture & Fast Play Mode**:
    - Replaced the scene-bound `SentinalManager` singleton with static `SentinalViewRouter`.
    - Views register dynamically on enable/disable, **removing the mandatory manager GameObject from your scenes.**
    - Fully supports Unity's **Fast Play Mode** (Domain Reload Disabled). Unity 2021.3 LTS through Unity 6.5 ready.
- **Strongly Typed View Grouping (**`ViewGroupMask`**)**:
    - Multi-layered UI control! Isolate gameplay HUD overlays, party feeds, and full-screen menus into distinct group channels using bitmasks (`ViewGroupMask`).
    - Integrated `ViewGroupMask` into `ViewDismissalInputHandler` so cancel/back actions can be filtered to only dismiss matching UI groups.
    - Features a one-click Editor generator for `SentinalViewGroups.asset` in `Assets/Resources`.
- **Modular Asynchronous Text Input Gateway**:
    - Prompt players for text (character naming, room codes, bug reports) using `ITextInputGateway` and `TextInputPrompt`.
    - Includes `PromptedTextField` component for seamless TextMeshPro integration.

### Changed

- **Core architecture**:
    - Replaced scene-bound `SentinalManager` singleton with static global `SentinalViewRouter`.
    - Routing lifecycle now relies directly on `ViewSelector` enable/disable registration flow, removing mandatory manager scene objects.
    - Full support for Unity Fast Play Mode (Domain Reload disabled).
- **View Grouping & Editor Tools**:
    - Replaced raw integer/attribute mask fields with strongly typed `ViewGroupMask` struct supporting bitwise operations (`&`, `|`, `^`, `~`) and `ViewGroupMask.Everything` / `ViewGroupMask.Nothing` presets.
    - Enhanced `ViewGroupMaskDrawer` and `ViewGroupConfig` for full cross-platform compatibility and zero console warnings across Unity 2021.3 LTS through Unity 6.5.
    - Improved missing view groups configuration UI in the Inspector with standard `EditorGUI.PrefixLabel` alignment and one-click asset creation.
- **Documentation**:
    - Refreshed `README.md` for 4.0.0.

### Added

- **Address-based view routing**:
    - Added `ViewAddress` ScriptableObject asset for decoupled view targeting and fallback prefab instantiation.
    - Added `ViewAddressRegistry` for runtime registration and resolution.
    - Added `ViewLink` component for zero-code UGUI button address binding.
    - Added `SentinalViewRouter.OpenView(ViewAddress)` API.
- **Player role mapping utility (**`SentinalPlayer`**)**:
    - Added `SentinalPlayer` static registry API (`SetPlayer`, `GetPlayer`, `TryGetPlayer`, `SetPrimaryPlayer`).
    - Added event-driven `OnPlayerChanged` callbacks to `ViewInputSystemHandler`, `ActionMapGate`, and `ViewDismissalInputHandler` for real-time input re-binding.
    - Added fallback resolution to primary player (`key 0`) or `PlayerInput.all[0]`.
- **View Dismissal Group Filtering**:
    - Added `ViewGroupMask` property to `ViewDismissalInputHandler` for group-filtered cancel/back action handling.
- **Text Input Gateway System**:
    - Added `ITextInputGateway` interface and `TextInputGateway` implementation for modal text prompts.
    - Added `TextInputPrompt` request struct (title, placeholder, initial text, submission callback).
    - Added `PromptedTextField` component and `PromptedTextFieldEditor` for TextMeshPro input field integration.

### Breaking

- `SentinalManager` public API and event subscriptions must be migrated to `SentinalViewRouter`.
- Existing project setup that depended on a manager GameObject should be updated to the router-based workflow.

### Migration Notes

If upgrading from 3.x:

- Replace `SentinalManager.Instance` usages with `SentinalViewRouter`.
- Remove scene dependencies that only existed to host `SentinalManager`.
- Update custom scripts/events to subscribe to `SentinalViewRouter` static events.
- If needed, adopt `ViewAddress` for decoupled open calls.
- Replace old action map manager/overlay setup with per-view `ActionMapGate`.
- Use `SentinalViewRouter.Refresh()` to refresh all views to reapply action maps and input handlers (e.g. `PlayerInput` created during runtime).

## [3.2.4] - 2026-02-27

### Fixed

- **ActionMapManager**:
    - Fixed default action maps overriding the current view's handler when returning to a root view.
    - `OnViewSwitch` no longer calls `CheckAndApplyDefaults()` when a handler was just applied — the view manages its own action maps.
    - `CheckAndApplyDefaults()` now skips applying defaults when the current view has an active handler with a snapshot, even if the view is a root view.
    - Stopped aggressively removing temporarily hidden (inactive) views from `handlerCache` during iteration in `AnyViewsWithInputHandlersOpen()` and `AnyNonRootViewsWithInputHandlersOpen()`. Cache cleanup now only happens in `OnViewRemoved()`.
    - `OnViewSwitch` now always restores the previous view's handler, even if the new view has no handler.
    - Added `ReapplyHandler()` to re-apply action maps for views becoming current again without overwriting their original snapshot.
- **SentinalManager**:
    - Replaced flat `hiddenViews` list with a `Stack<(ViewSelector, List<ViewSelector>)>` to correctly support nested `hideOtherViews` calls.
    - `RestoreHiddenViews(ViewSelector owner)` now pops only the entry matching the owner, preventing nested hides from corrupting each other.

### Changed

- **ActionMapManager**:
    - `ApplyDefaultActionMaps()` no longer clears `handlerSnapshots` — those belong to individual view handlers and must be preserved.

## [3.2.3] - 2026-02-20

### Fixed

- **ActionMapManager**:
    - Fixed multi-view action map switching bug where disabled (inactive) views were still cached as valid, preventing default action maps from applying.
    - Now checks `gameObject.activeSelf` when evaluating active views and automatically cleans up inactive entries from the handler cache.
    - Removed redundant re-application of handlers in `OnViewRemoved()` that was corrupting snapshot chains with multiple views.

### Changed

- **ActionMapManager**:
    - Converted `ActionMapSnapshot` from class to struct for improved performance.
    - Updated struct properties to PascalCase (`PlayerInput`, `State`) and added explicit constructor.

## [3.2.2] - 2026-02-19

### Fixed

- **ActionMapManager**:
    - Now bootstraps handler cache at `Start()` with any views already open in the scene using `GetViewHistory()`, preventing premature default action map application.
    - Deferred `CheckAndApplyDefaults()` by one frame in `OnViewRemoved()` to allow `OnViewAdded()` to complete the add-remove-add sequence atomically before evaluating defaults.

### Added

- **ActionMapManager**:
    - Added `defaultsRequireAllViewsGone` toggle to control default action map behavior:
        - When false (default): Defaults apply only when non-root views with handlers are gone (root views don't block defaults).
        - When true: Defaults apply only when ALL views with input handlers are gone (including root views).

## [3.2.1] - 2026-02-14

## Changed

- **ActionMapManager**:
    - Removed all action map history tracking. _Was just causing so many conflicting issues, rather use_ `ViewSelector`_'s_ `onEnabledActionMaps` _and_ `onDisabledActionMaps` _to configure action maps._
- **ViewInputSystemHandler**:
    - When one action map is counted, it is treated as exclusive and toggles the affected `PlayerInput`s' action map(s). e.g If action map "UI" is the only enabled action map, every other action map will be disabled on `PlayerInput`(s).

## [3.2.0] - 2026-02-13

### Added

- **Grouping!** - Added view grouping system to filter exclusive/hide behaviors.
    - **SentinalViewGroups (ViewGroupConfig)**: New ScriptableObject asset (auto-created at `Assets/Resources/SentinalViewGroups.asset`) for managing view groups. Also creatable via `Assets > Create > Sentinal > View Groups`.
    - **ViewSelector Grouping**: Added "Grouping" header section to `ViewSelector` with:
        - `groupMask` field: Bitmask selection (similar to Unity's LayerMask) for choosing which groups this view belongs to.
        - `exclusiveView` and `hideOtherViews` toggles moved under "Grouping" header.
    - **Grouping inspector UX**:
        - Group mask dropdown pulls names from the shared `SentinalViewGroups` asset.
        - If the asset is missing, it is auto-created; if still unavailable, the group mask field is hidden.
        - The mask can be set to "Nothing" to opt out of grouping for that view (does not participate in group-based hide/close).
    - **Group-filtered behavior**:
        - `exclusiveView` now only closes views within the same group(s) when a non-negative group mask is provided; a mask of `0` (Nothing) will not close any other groups.
        - `hideOtherViews` now only hides views within the same group(s) when grouping is configured; a mask of `0` (Nothing) will not hide any other groups.

### Changed

- **ViewSelector**:
    - `exclusiveView` and `hideOtherViews` toggles moved to the new "Grouping" header section.
    - Uses the shared `SentinalViewGroups` asset for group names.
- **SentinalManager**:
    - `CloseAllViews()` now has an overload `CloseAllViews(int groupMask, bool excludeRootViews = false)` for group filtering.
    - `HideAllViews(ViewSelector excludeView)` now filters by groups based on the view's `GroupMask`.
- **IViewSelector**: Added `GroupMask` property to interface.

## [3.1.4] - 2026-02-12

### Fixed

- **SentinalManager**: Fixed an issue with the hidden view causing a collection modification exception. Now creates a new instance of hidden views when restoring.

### Added

- **SentinalManager**: Will now `TrySelectCurrentView()` as soon as an `EventSystem` is available. This fixes no UI elements being selected if no already existing player(s) are available (joined in later).

## [3.1.3] - 2026-02-12

### Fixed

- **ViewDismissalInputHandler**: Closing the current view is now delayed to the next frame. This avoids `IndexOutOfRangeException` errors in `InputSystemUIInputModule` when `UI/Cancel` is bound to `Esc` and closing a view changes action maps.
- **ActionMapManager**:
    - After any view switch, default action maps are checked and applied again. This makes sure `defaultActionMaps` are used when the last non-root view in a menu chain is closed.
    - `CheckAndApplyDefaults()` now uses `SentinalManager.AnyNonRootViewsOpen` to decide when defaults should be active. Defaults are applied whenever there are no non-root views open.

## [3.1.2] - 2026-02-06

### Fixed

- **ActionMapManager**: `PlayerInput` action maps will no longer be modified when switching to a view that does not have a `ViewInputSystemHandler`. _This was causing an issue where_ `ViewSelector`_s without a_ `ViewInputSystemHandler` _were disabling all action maps on affected_ `PlayerInput`_s._

### Changed

- **SentinalManager**: Updated `ToString()` to show the priority of listed views as well.

## [3.1.1] - 2026-02-05

### Fixed

- **SentinalManager**: `OnDestroy` no longer nulls static events (`OnAdd`, `OnRemove`, `OnSwitch`). Only `Instance` is cleared. This fixes view events not firing for persistent subscribers (e.g. `ActionMapManager` on a DontDestroyOnLoad object) after loading a new scene, where the previous scene’s `SentinalManager` was destroyed and had cleared the event delegates.
- **ActionMapManager**: Re-subscribes to `SentinalManager` view events in `OnSceneLoaded`, so when used with DontDestroyOnLoad it continues to receive `OnSwitch` / `OnAdd` / `OnRemove` from the new scene’s `SentinalManager` after a scene load.

### Changed

- **ActionMapManager**:
    - History is now **per view selector (source)** instead of a fixed-size list: same selector overwrites its previous entry. No maximum entry count.
    - Extracted `SubscribeToViewEvents` / `UnsubscribeFromViewEvents` and call `ResubscribeToViewEvents()` after `ClearStateForNewScene()` on scene load.
- **ActionMapManagerEditor**:
    - History foldout shows “Action maps per view (N)”, one row per source, sorted by source name; elapsed-time display removed.

## [3.1.0] - 2026-02-03

### Changed

- **Terminology**: Renamed PreventDismissal back to **RootView** (`rootView` / `RootView`).
    - `IViewSelector.PreventDismissal` → `IViewSelector.RootView`.
    - `ViewSelector` inspector and serialized field now use "Root View"; behaviour unchanged (view that does not get auto-closed, has special permissions around being closed, can still be hidden).
    - `CloseAllViews(bool excludePreventDismissalViews)` → `CloseAllViews(bool excludeRootViews)`.
- **ActionMapManager**:
    - `ActionMapHistoryEntry.action` changed from `string` to `ActionMapAction` enum for type safety.
    - History display now uses enum comparison instead of string comparison.
- **ViewInputSystemHandler**:
    - Replaced `enableActionMaps` / `disableActionMaps` (string arrays) with `onEnabledActionMaps` / `onDisabledActionMaps` (`ActionMapConfig[]` arrays).
    - `onEnabledActionMaps` configures action maps when the handler is **enabled** (view is active).
    - `onDisabledActionMaps` configures action maps when the handler is **disabled** (view is inactive).
    - Each `ActionMapConfig` specifies both the action map name and whether it should be enabled or disabled.
    - Methods renamed: `GetEnableActionMaps()` → `GetOnEnabledActionMaps()`, `GetDisableActionMaps()` → `GetOnDisabledActionMaps()`.

### Added

- **SentinalManager**: Added `AnyNonRootViewsOpen` – returns whether any open views are not root views (useful e.g. to decide when to enable gameplay input when only root views like main menu are open).
- **ActionMapManager**:
    - Added `ActionMapAction` enum (`Enable`, `Disable`, `Restore`) for type-safe action map history entries.
    - Added `useDefaultActionMaps` toggle to control whether default action maps are applied.
    - Added `defaultActionMaps` field (`ActionMapConfig[]`) to configure action maps when no non-root views are open.
    - Automatically applies/restores default action maps based on `SentinalManager.AnyNonRootViewsOpen` state.
    - Editor now displays default action maps configuration in inspector (even when not playing).
- **Input System Backend Support**:
    - Added support for both **C# Events** (`InvokeCSharpEvents`) and **Unity Events** (`InvokeUnityEvents`) notification behaviors on `PlayerInput`.
    - `InputActionSelector` and `ViewInputSystemComponent` now automatically detect and support both event systems.
    - If `PlayerInput.notificationBehavior` is set to unsupported modes (`SendMessages`/`BroadcastMessages`), it will be automatically changed to `InvokeCSharpEvents` at runtime with a warning logged, prompting users to update the setting in the inspector.
    - `ViewInputSystemComponent` now subscribes to `onControlsChanged` (C# events) or `controlsChangedEvent` (Unity Events) based on the notification behavior.

### Documentation

- **README.md**: Updated features, API descriptions, and best practices to use Root View terminology.

## [3.0.0] - 2026-01-18

### Added

- **Priority-based focus selection**:
    - Added `priority` to `ViewSelector`.
    - `SentinalManager.CurrentView` is now determined by highest priority (tie-breaker: recency).
- **View metadata accessors**:
    - Added `Priority`, `PreventDismissal`, `ExclusiveView`, `HideOtherViews`, `TrackView`, `PreventSelection`,
      `AutoSelectOnEnable`, `RememberLastSelected`, `IsActive` to `IViewSelector`.
    - Added `SentinalManager.MostRecentView`.
- **New Input System pipeline** (requires Unity Input System / `ENABLE_INPUT_SYSTEM`):
    - Added `ViewDismissalInputHandler` (Cancel/Back closes current view, Focus re-selects current view).
    - Added `ViewInputSystemHandler` for per-view input gating (optionally following a `ViewSelector`) and per-view action map config.
    - Added `ActionMapManager` for action map overlay management and restoration.
    - Added Input System utility/components: `InputActionSelector`, `ViewInputSystemComponent`, `ViewInputActionHandler`,
      `DisplayInputString`, `InputActionButton`, `InputActionButtonHold`, `TabbedView`, `TabbedViewInputHandler`.
- **Editor improvements**:
    - Updated `SentinalManager` inspector debug UI (current vs most-recent, priority display, input enabled display).
    - Added convenience buttons to add recommended Input System components (`ViewDismissalInputHandler`, `ActionMapManager`).

### Changed

- **View dismissal model**:
    - Replaced the old “root view” concept with **dismissal-protection** (`preventDismissal`).
    - `CloseAllViews(...)` now rather supports excluding dismissal-protected views.
- **Package metadata**:
    - Unity requirement updated to **2021.3**.
    - `changelogUrl` now points to `CHANGELOG.md` (instead of latest GitHub release).
    - Keywords updated and the `Samples/Components` sample was removed from `package.json`.
- **Samples**:
    - Removed the old `Samples/Components` sample set; examples are now centered around `Samples/Examples`.

### Removed

- Removed legacy runtime components:
    - `InputSystemHandler`
    - `InputActionSwitcher`
- Removed old editor:
    - `SentinalViewSelectorEditor`
