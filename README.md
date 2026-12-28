<p align="center">
  <img src="Documentation~/images/header.png" alt="Sentinal" width="480">
</p>

<h1 align="center">Sentinal</h1>

<p align="center">
  <b>Layered menus, Back routing, focus, and local-player UI for Unity — on UI Toolkit or uGUI.</b>
</p>

<p align="center">
  <img alt="Unity 6.3+ (UI Toolkit 6.7+)" src="https://img.shields.io/badge/Unity-6.3%2B%20%7C%20UITK%206.7%2B-black?logo=unity">
  <img alt="Input System" src="https://img.shields.io/badge/Input%20System-required-5b6ee1">
  <a href="LICENSE.md"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-lightgrey"></a>
</p>

| UI Toolkit (Unity 6.7+ `PanelRenderer`) | uGUI ([GET RAMMED](https://store.steampowered.com/app/4612760/GET_RAMMED/)) |
| :---: | :---: |
| ![UI Toolkit Options menu powered by Sentinal](Documentation~/images/uitoolkit-showcase.png) | ![GET RAMMED Options menu powered by Sentinal](Documentation~/images/options-menu.png) |

<p align="center"><sub>Same layer rules, Back chain, focus memory, and action-map switching — whether your game uses UI Toolkit or uGUI.</sub></p>

## Why Sentinal

Most menu code ends up re-answering the same questions in every script: *What's on top? What should Back close? Who is allowed to press buttons right now? Which action map should be active?*

Sentinal answers those **once** in **Project Settings › Sentinal**, and every menu inherits the rules:

- **Layers instead of sorting hacks.** Order Global and Player layers top to bottom. Each layer decides whether it hides/closes siblings, whether Back closes it, and whose input switches to UI.
- **Back that follows the hierarchy.** Active edit controls (`EditGatedTextField`, `SpinnerElement`, `TMP_InputField`) cancel first, popups close next, tabs hand Back to their window, and custom prompts plug in with `IBackHandler`.
- **Local multiplayer built in.** Player layers give each local player their own independent menu stack; `UIAuthority` decides who drives shared Global menus.
- **One owner for action maps.** `PlayerInputMaps` batches map switches between gameplay and UI so closing one menu and opening another never flickers back to gameplay.

```csharp
using Sentinal;

pauseMenu.Open();                      // Global layer — driven by the UI authority player
customiseMenu.Open(playerInput);       // Player layer — personal stack for one local player
await pauseMenu.CloseAsync();          // Awaits its transition (VisualElementTransition or CanvasGroupFade)

// Plug custom logic into Back on any view's GameObject:
public sealed class UnsavedChangesBack : MonoBehaviour, IBackHandler
{
    public bool TryHandleBack()
    {
        if (!HasUnsavedChanges) return false;
        confirmDiscardDialog.Open();
        return true;
    }
}
```

## Install

In **Window › Package Manager › + › Install package from git URL**, add **Core** plus whichever UI backend(s) you use:

```text
# Required: UI-framework-agnostic core (Unity 6.3+)
https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal#v8.0.0

# Pick UI Toolkit (Unity 6.7+), uGUI (Unity 6.3+), or both side by side:
https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal.uitoolkit#v8.0.0
https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal.ugui#v8.0.0
```

## Quick Start

1. **Create settings.** Open **Project Settings › Sentinal** and click **Create Sentinal Settings** (added to Preloaded Assets automatically).
2. **Define your layers.** List Global layers top to bottom (`Dialogs`, `Pause`, `Options`, `Main Menu`, `HUD`), pick your UI action map, and set each scene's base map.
3. **Add one view component per menu.** Attach `UIToolkitSentinalView` (next to a `PanelRenderer`) or `UGuiSentinalView` (on a Canvas panel) and assign its layer.
4. **Wire scene input once.** Add `UIAuthority` + `ViewDismissalInputHandler`, register each `PlayerInput` with `PlayerInputMaps.Register`, and open views via `Open()` or `OpenViewOnAction`.

![Project Settings › Sentinal](Documentation~/images/project-settings.png)

## One Component, Both Backends

| Role | UI Toolkit (`com.tirt.sentinal.uitoolkit`) | uGUI (`com.tirt.sentinal.ugui`) |
| --- | --- | --- |
| **View** | `UIToolkitSentinalView` | `UGuiSentinalView` |
| **Transition** | `VisualElementTransition` | `CanvasGroupFade` |
| **Tabs** | `UIToolkitTabbedView` | `TabbedView` |
| **Address Link** | `UIToolkitViewLink` | `ViewLink` |
| **Action Shortcut** | `UIToolkitActionShortcut` | `InputActionButton` / `InputActionButtonHold` |
| **Text / Value Entry** | `EditGatedTextField`, `SpinnerElement` | `PromptedTextField`, `TMP_InputField` |

| `UIToolkitSentinalView` | `UGuiSentinalView` |
| :---: | :---: |
| ![UIToolkitSentinalView Inspector](Documentation~/images/uitoolkit-view-inspector.png) | ![UGuiSentinalView Inspector](Documentation~/images/ugui-view-inspector.png) |

## Live Debugging

Open **Window › Sentinal › Monitor** in Play Mode to inspect the live layer stack, what Back will do right now, every player's active action map, and trigger Back for any player without a controller.

![Sentinal Monitor](Documentation~/images/monitor.png)

## Docs, Samples & Companion Packages

- **[Component Reference](Documentation~/Components.md)** — full guide to layers, Back, tabs, transitions, `UIAuthority`, action maps, and input components.
- **[Upgrading Guide](UPGRADING.md)** — migration steps from 7.x → 8.0 and 5.x → 6.0 ([CHANGELOG.md](CHANGELOG.md)).
- **Samples** (Package Manager › Samples tab): **UI Toolkit Showcase** (`com.tirt.sentinal.uitoolkit`) and **Layers and local players** (`com.tirt.sentinal.ugui`).
- **[UIToolkit-MVVM](https://github.com/Tirtstan/UIToolkit-MVVM)** — optional lightweight Unity 6.7+ `Unity.Properties` ViewModel & presenter companion (`SentinalPanelPresenter<T>` auto-bridges when both are installed).
- **[Input-Hints](https://github.com/Tirtstan/Input-Hints)** — dynamic device-aware input glyphs for UI Toolkit and uGUI.
- **[Compass](https://github.com/Tirtstan/Compass)** — directional stick/D-pad navigation for uGUI.

## License

[MIT](LICENSE.md) © Tirt
