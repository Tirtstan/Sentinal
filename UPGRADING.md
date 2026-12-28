# Upgrading Sentinal

Migration notes for major Sentinal releases. For the complete list of changes in each release, see [CHANGELOG.md](CHANGELOG.md).

## 7.x → 8.0

8.0 splits Sentinal into Core + symmetric **UI Toolkit** and **uGUI** packages, collapses `SentinalView` + view hosts into single-component inheritance (`UIToolkitSentinalView` / `UGuiSentinalView`), and moves general UI Toolkit MVVM helpers to the standalone [UIToolkit-MVVM](https://github.com/Tirtstan/UIToolkit-MVVM) companion package.

1. **Update package URLs.** Install Core plus the backend package(s) you use:
   ```
   https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal#v8.0.0
   https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal.uitoolkit#v8.0.0
   https://github.com/Tirtstan/Sentinal.git?path=/Packages/com.tirt.sentinal.ugui#v8.0.0
   ```
2. **Swap `SentinalView` to your backend subclass.**
   - **uGUI:** Replace `SentinalView` with `UGuiSentinalView` (`Sentinal.UGui`). `FirstSelected` and `SetFirstSelected` live directly on `UGuiSentinalView`.
   - **UI Toolkit (6.7+):** Replace `SentinalView` + `UIToolkitViewHost` with a single `UIToolkitSentinalView` (`Sentinal.UIToolkit`).
   - Tip: changing `m_Script` on the existing component via `SerializedObject` preserves its `fileID` so all `TabbedView`, `ViewLink`, and script references stay wired.
3. **Edit-gated text fields (UI Toolkit).** Replace raw `TextField` elements that need gamepad submit-to-edit with `<sentinal:EditGatedTextField />` (`require-submit-to-edit` is on by default).
4. **MVVM helpers (UI Toolkit).** `BindableViewModel`, `PanelViewPresenter`, `UssClassBinding`, `ClickCommandBinding`, and `OptionList` moved to [Tirtstan/UIToolkit-MVVM](https://github.com/Tirtstan/UIToolkit-MVVM) (`SentinalPanelPresenter<T>` bridges automatically when both packages are installed).

## 5.x → 6.0

6.0 is a rewrite around layers and local players, with no automatic migration. For each menu:

1. Replace `ViewSelector` with `UGuiSentinalView` (or `UIToolkitSentinalView`).
2. Replace its priority, group, hide-others, root, and `ActionMapGate` settings with a layer in **Project Settings › Sentinal**.
3. Make nested panels children of the view that owns them, and open/close them with `Open()` / `Close()` instead of `SetActive`.
4. Replace `ICloseableView` with `IBackHandler`.
5. Replace `SentinalPlayer`, `ViewInputSystemHandler`, and the old map helpers with `UIAuthority`, `PlayerInputMaps`, and Sentinal's view-scoped input components.
6. Move `SelectionNavigator` to [Compass](https://github.com/Tirtstan/Compass).

Afterwards, check every serialized reference. See [CHANGELOG.md](CHANGELOG.md) for everything removed in 6.0.
