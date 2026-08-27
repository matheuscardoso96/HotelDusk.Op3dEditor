# v2.5 XAML startup fix

The previous build could throw `XamlParseException` while creating
`Op3dEditorPage`.

Root cause:

- `RotationCombo` had `IsSelected="True"` directly in XAML.
- WinUI fires `SelectionChanged` while `InitializeComponent()` is still
  constructing controls in markup order.
- `DsPreview` is declared later in the XAML and therefore its generated
  `x:Name` field was still null.
- `RotationCombo_SelectionChanged` called `DsPreview.SetRotation(...)`,
  causing the page constructor to fail; WinUI wrapped that exception in
  `XamlParseException: Cannot create instance of type Op3dEditorPage`.

Fix:

- Removed `IsSelected="True"` from the XAML.
- Added `_uiReady` initialization guard.
- Default rotation is selected in the Page `Loaded` event.
- `FrameSlider_ValueChanged`, `RotationCombo_SelectionChanged`, and NumberBox
  handlers ignore construction-time events.
- `RenderPreview()` also has defensive null/ready guards.
