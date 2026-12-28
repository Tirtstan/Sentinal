<p align="center">
  <img src="Documentation~/images/header.png" alt="Sentinal" width="520">
</p>

<h1 align="center">Sentinal</h1>

<p align="center">
  <b>Menus, dialogs and local-player UI for Unity, sorted into layers.</b><br>
Back follows the view hierarchy, focus follows the layers, and each local player can open their own menus.
</p>

<p align="center">
  <img alt="Unity 6.3+" src="https://img.shields.io/badge/Unity-6.3%2B-black?logo=unity">
  <img alt="Version 8.0.0" src="https://img.shields.io/badge/version-8.0.0-2f8f83">
  <img alt="Input System" src="https://img.shields.io/badge/Input%20System-required-5b6ee1">
  <a href="LICENSE.md"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-lightgrey"></a>
</p>

![Options menu in GET RAMMED on the Options & Collection layer, with six tabs](Documentation~/images/options-menu.png)

<sub>The Options menu in [GET RAMMED](https://store.steampowered.com/app/4612760/GET_RAMMED/). It uses the Options & Collection layer and holds six tabs. Sentinal handles tab switching, Back, focus and player ownership. This capture shows keyboard prompts; paired controllers use their own bindings.</sub>

## Why Sentinal

Most menu code ends up answering the same questions over and over. What's on top? What does Back close? Who is allowed to press buttons right now? Sentinal answers them once, in **Project Settings**, so your menus don't have to.

- **Layers instead of priorities.** List layers such as Dialogs, Pause, Main menu and Match HUD top to bottom, front to back. Each layer decides what happens to other views on that same layer, what Back does, and whose input moves to UI.
- **Core + symmetric adapters.** Core (`com.tirt.sentinal`) is UI-framework-agnostic. Pick `com.tirt.sentinal.uitoolkit` (Unity 6.7+) or `com.tirt.sentinal.ugui` (Unity 6.3+), or install both side by side.
- **One component per menu.** Add a `SentinalView`, choose a layer, and pair it with a `UIToolkitViewHost` or `UGuiViewHost` for presentation and focus. Set Input Delay on the individual view when it needs protection from button presses as it opens.
- **Back that follows the hierarchy.** Popups close first, active edit controls cancel before closing a view, tabs hand Back to their window, and windows close or ignore Back based on their layer. Custom logic plugs in with `IBackHandler`.
- **Local multiplayer.** Player layers give every local player their own menu stack. `UIAuthority` decides which player drives the shared menus.
- **One owner for action maps.** `PlayerInputMaps` moves players between gameplay and UI maps based on what's open.
- **Async open and close.** `OpenAsync` / `CloseAsync` with cancellable transitions (`VisualElementTransition` for UI Toolkit, `CanvasGroupFade` for uGUI).
- **A live Monitor.** See every open view, its layer, what Back will do, and which map each player is on.

## Install

Sentinal is split into three lockstep UPM packages in this repository:

| Package | Unity | Purpose |
| --- | --- | --- |
| `com.tirt.sentinal` | 6.3+ | UI-framework-agnostic core: `SentinalView`, `SentinalViewRouter`, layers, Back chains, `UIAuthority`, `PlayerInputMaps`, `OpenViewOnAction`, `ViewDismissalInputHandler`, Monitor. |
| `com.tirt.sentinal.uitoolkit` | 6.7+ | UI Toolkit presentation (`UIToolkitViewHost`, `VisualElementTransition`, `UIToolkitTabbedView`, `UIToolkitActionShortcut`, `UIToolkitViewLink`) and edit-gated controls (`SpinnerElement`, `EditGatedTextField`, `IEditModeElement`). |
| `com.tirt.sentinal.ugui` | 6.3+ | uGUI presentation (`UGuiViewHost`, `CanvasGroupFade`, `TabbedView`, `ViewLink`, `InputActionButton*`, `DisplayInputString`, `PromptedTextField`). |

In **Window › Package Manager**, click **+ › Install package from git URL** and add Core plus the adapter package(s) you use:

```
https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal#v8.0.0
https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal.uitoolkit#v8.0.0
https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal.ugui#v8.0.0
```

## UI Toolkit (Unity 6.7+)

- **Per-layer `PanelSettings` (recommended):** Put each Sentinal layer (e.g. Main/Screen, Dialog, Overlay) on its own `PanelSettings` + `PanelRenderer`. Focus is isolated structurally by `PanelEventHandler` without mutating `focusable` on background views. Multiple sub-views sharing one `PanelSettings` are also supported automatically.
- **`UIToolkitViewHost`:** Owns root resolution, visibility, sorting, focus memory/recovery (`UIToolkitFocusScope`), and EventSystem selection (`PanelEventSystemBridge`).
- **Edit-gated controls (`IEditModeElement`):** `EditGatedTextField` (submit-to-edit on by default, Enter confirms, Back cancels via Sentinal without closing the view) and `SpinnerElement` (`BaseField<int>`, wraps by default, optional `require-submit-to-edit`). Both own their edit state and USS classes; styling stays in your USS.

## Quick start

1. **Create settings.** Open **Project Settings › Sentinal** and click **Create Sentinal Settings**. Sentinal adds the asset to Preloaded Assets for you.
2. **Define your layers.** Add Global layers top to bottom, the way they stack on screen. Pick the UI action map and a base map for each scene.
3. **Add a view.** Put a `SentinalView` on each screen or panel, and pick a layer for the top-level ones.
4. **Open it.** Call `view.Open()` from a button, or add `OpenViewOnAction` to bind it to an input action.
5. **Add the input owners once per scene.** Add one `UIAuthority` and one `ViewDismissalInputHandler`, and register each `PlayerInput` with `PlayerInputMaps`.

![Project Settings › Sentinal with eight Global layers and the World menus Player layer expanded to show its source assignment](Documentation~/images/project-settings.png)

Each layer has three settings. Expand a row to find where its assignments are authored. Nested tabs and inherited prefab copies share their source entry; hovering an entry shows its full path.

| Setting | What it decides |
| --- | --- |
| **Others on this layer** | What happens to a view already open on this layer: it stays visible, hides until the new one closes, closes, or refuses the new one. |
| **Back** | Whether Back closes a top-level view on this layer, or is ignored, as on a main menu. |
| **Input while open** | No change, everyone to UI, or only the owner to UI. |

## Views

![SentinalView Inspector: Back and Input summary above Address, Layer, Input Delay and Selection](Documentation~/images/sentinal-view.png)

The compact status panel shows what Back does here, whose input the view takes, and its layer's behaviour. Click the layer description, Back or Input to edit that layer in Project Settings. In Play Mode, the same panel adds the live state and focus, with Open, Close and Focus controls below it.

A view has these fields:

- **Layer**, for top-level views. Nested views belong to the nearest view above them in the hierarchy.
- **Input Delay**, for top-level views that can pop up while players are still pressing buttons, like a menu you walk into. It ignores input for that many seconds each time the view gets input back. Nested views use their window's delay.
- **First Selected**, chosen when the view gains focus. Leave it empty to select nothing.
- **Remember Last Selected**, which returns to the previous selection instead.
- **Address**, which is optional. It lets other prefabs find and open the view through `ViewAddressRegistry` or `ViewLink`.

Closing a view also closes everything inside it. `Opened` and `Closed` fire once per open, even when a parent closes the view or the scene unloads.

![A World menus view with its own 0.25-second Input Delay and an Owner to UI summary](Documentation~/images/sentinal-view-world-menu.png)

This world menu waits 0.25 seconds whenever it gets input back. Another view on the same layer can use a different delay. Nested panels use their top-level window's delay, and the timer still runs while the game is paused.

## Tabs

![TabbedView Inspector with six toggles, six panel views and LB/RB tab actions](Documentation~/images/tabbed-view.png)

`TabbedView` pairs toggles with panel views nested under the same window. It handles next and previous tab actions, wrapping, the default tab and **Remember Last Tab**. Tabs keep switching while focus is on a tab. A popup inside the window blocks switching until it closes.

## Input that follows its view

![OpenViewOnAction on the Pause canvas: Global/Pause opens PauseMenu and closes it when pressed again](Documentation~/images/open-view-on-action.png)

Input components find their player from the nearest view, so you never wire a player into a button. **Active when** chooses whether they listen while the view is **focused** (tabs count, popups don't) or whenever it's **open**. A button held before a view gets input back never fires; the player has to press it again.

Their status panels share the view Inspector's styling. They show the input rule, nearest view and player source; in Play Mode they show the resolved player and whether the component is listening. View names are links that select the referenced object. Tabs also show the selected panel.

| Component | Use it for |
| --- | --- |
| `OpenViewOnAction` | Opening a view from an action, like Pause on Start/Escape. It can close the view on a second press and open it when Back has nothing to close. |
| `InputActionButton` | Clicking a uGUI `Button` from an action, like X for Apply. |
| `InputActionButtonHold` | Holding to confirm, with start, cancel and complete events. |
| `DisplayInputString` | Showing the current binding for the player's device. |
| `PromptedTextField` | Sending text entry to your own prompt UI, such as a Steam Deck keyboard. |

## Local players

![UIAuthority Inspector set to Device Class Priority with a Request action](Documentation~/images/ui-authority.png)

**Global** layers are shared: the player with **UI authority** drives them. **Player** layers are personal: open them with `view.Open(playerInput)`, and that player's menus never block anyone else's. When a Global menu moves everyone to UI, Player menus pause and come back exactly where they were.

`UIAuthority` has four ways to pick the authority player:

- **Primary player**: always the player your game names as primary.
- **Dynamic most recent**: whoever last used an input.
- **Explicit authority request**: only a dedicated Request action changes it.
- **Device class priority**: each device class (keyboard, gamepad…) has one representative player, and using that class gives them the UI. Request makes a different player the representative.

## Sentinal Monitor

![Sentinal Monitor showing OptionsMenu on the Options & Collection layer above MainMenu Home on the Main menu layer](Documentation~/images/monitor.png)

**Window › Sentinal › Monitor** shows the live view stack front to back. For each view you see its layer, what Back does, and the maps each player is on. You can also send Back as any player from there.

## Scripting

```csharp
using Sentinal;

[SerializeField] private SentinalView pause;
[SerializeField] private SentinalView customise;

pause.Open();                       // Global layer, driven by the UI authority player
customise.Open(playerInput);        // Player layer, owned by one player
await pause.CloseAsync();           // waits for its transition

pause.Closed += OnPauseClosed;
SentinalView top = SentinalViewRouter.CurrentView;
BackPreview back = SentinalViewRouter.PreviewBack(); // what Back would do right now
```

To run your own logic on Back, implement `IBackHandler` on the view's GameObject. Return `true` to consume the press:

```csharp
public class UnsavedChangesBack : MonoBehaviour, IBackHandler
{
    [SerializeField] private SentinalView confirmDiscard;

    public bool TryHandleBack()
    {
        if (!HasUnsavedChanges)
            return false;    // let the view close normally

        confirmDiscard.Open();
        return true;
    }
}
```

For a custom transition, derive from `ViewTransition` and implement `PlayAsync(show, token)` and `Snap(show)`.

## Learn more

- **[Component reference](Documentation~/Components.md)** covers every component, setting and rule in detail.
- **The sample**: import **Layers and local players** from the Package Manager's Samples tab. It has a screen, a dialog, tabs, two local player menus and a fade, in one scene with no game code.
- **Directional navigation** (stick and D-pad between buttons) lives in the separate [Compass](https://github.com/Tirtstan/Compass) package.

## Upgrading from 7.x to 8.0

8.0 splits Sentinal into Core + symmetric uGUI / UI Toolkit packages and removes MVVM glue from Sentinal:

1. Update your git URLs to install `?path=/Packages/com.tirt.sentinal` plus `?path=/Packages/com.tirt.sentinal.uitoolkit` and/or `?path=/Packages/com.tirt.sentinal.ugui`.
2. **uGUI views:** Add `UGuiViewHost` alongside each `SentinalView` and move `First Selected` / `Remember Last Selected` onto `UGuiViewHost`.
3. **UI Toolkit views:** Replace raw `TextField` elements that need gamepad submit-to-edit with `<sentinal:EditGatedTextField />`. General MVVM helpers (`BindableViewModel`, `UIToolkitViewPresenter`, `ClickCommandBinding`, `UssClassBinding`, `OptionList`) were removed from Sentinal — use Unity 6.7's native `Unity.Properties` runtime data binding directly or your own MVVM layer.

See the [changelog](CHANGELOG.md) for the complete 8.0.0 breakdown.

## Upgrading from 5.x

6.0 is a breaking release, and there's no automatic migration. For each menu:

1. Replace `ViewSelector` with `SentinalView`.
2. Replace its priority, group, hide-others, root and `ActionMapGate` settings with a layer that has the same behaviour.
3. Make nested panels children of the view that owns them, and open and close them with `Open()` / `Close()` instead of `SetActive`.
4. Replace `ICloseableView` with `IBackHandler`.
5. Replace `SentinalPlayer`, `ViewInputSystemHandler` and the old map helpers with `UIAuthority`, `PlayerInputMaps` and the input components above.
6. Move `SelectionNavigator` to Compass.

Afterwards, check every serialized reference. The [changelog](CHANGELOG.md) lists everything that was removed.

## License

[MIT](LICENSE.md) © Tirt
