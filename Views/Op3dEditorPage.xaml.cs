using HotelDusk.Op3dEditor.Services;
using HotelDusk.Op3dEditor.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace HotelDusk.Op3dEditor.Views;

public sealed partial class Op3dEditorPage : Page
{
    private readonly BitmapLoaderService _bitmapLoader = new();
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _basketTimer;
    private readonly Dictionary<uint, LoadedTexture?> _basketTextureCache = [];
    private LoadedTexture? _loadedTexture;
    private bool _uiReady;
    private bool _basketPreviewMode;

    public Op3dEditorViewModel ViewModel { get; } = new();

    public Op3dEditorPage()
    {
        // XAML controls may fire ValueChanged/SelectionChanged while
        // InitializeComponent() is still constructing the visual tree.
        // At that point named elements declared later in the XAML (such as
        // DsPreview) are still null, so all UI event handlers are gated by
        // _uiReady until the Page has finished loading.
        InitializeComponent();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / 60.0)
        };
        _timer.Tick += Timer_Tick;

        _basketTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / 60.0)
        };
        _basketTimer.Tick += BasketTimer_Tick;

        DataContext = ViewModel;
        Loaded += Op3dEditorPage_Loaded;
    }

    private void Op3dEditorPage_Loaded(object sender, RoutedEventArgs e)
    {
        if (_uiReady)
            return;

        _uiReady = true;

        // Select the default orientation only after every x:Name field,
        // including DsPreview, has been initialized.
        if (RotationCombo.SelectedIndex < 0)
            RotationCombo.SelectedIndex = 0;

        DsPreview.SetRotation(0);
        SetNumberVisibility(false);

        if (BasketGameRotationCombo.SelectedIndex < 0)
            BasketGameRotationCombo.SelectedIndex = 2;

        if (BasketTextureRotationCombo.SelectedIndex < 0)
            BasketTextureRotationCombo.SelectedIndex = 0;

        SetBasketPreviewMode(false);
        ResetPlayback();
        ResetBasketPlayback();
        UpdateBasketCount();
        RenderPreview();
    }

    private IntPtr GetMainWindowHandle()
    {
        var window = AppWindowLocator.FindWindow();
        return window is null
            ? IntPtr.Zero
            : WindowNative.GetWindowHandle(window);
    }

    private async void OpenArm9_Click(
        object sender,
        RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(
            picker,
            GetMainWindowHandle());

        picker.FileTypeFilter.Add(".bin");
        picker.FileTypeFilter.Add(".out");
        picker.FileTypeFilter.Add("*");

        var file = await picker.PickSingleFileAsync();

        if (file is null)
            return;

        try
        {
            ViewModel.OpenArm9(file.Path);

            if (TableComboBox.SelectedItem is null &&
                ViewModel.Tables.Count > 0)
            {
                TableComboBox.SelectedIndex = 0;
            }
            else if (TableComboBox.SelectedItem is Models.Op3dAnimationTable table)
            {
                ViewModel.LoadTable(table);
            }

            await RefreshSelectedTextureAsync();

            _basketTextureCache.Clear();
            UpdateBasketCount();
            ResetBasketPlayback();
            await RefreshBasketPreviewAsync();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex.Message);
        }
    }

    private async void OpenTextures_Click(
        object sender,
        RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        InitializeWithWindow.Initialize(
            picker,
            GetMainWindowHandle());

        picker.FileTypeFilter.Add("*");

        var folder = await picker.PickSingleFolderAsync();

        if (folder is null)
            return;

        ViewModel.SetTexturesFolder(folder.Path);

        if (ViewModel.SelectedTable is not null &&
            ViewModel.HasArm9)
        {
            ViewModel.LoadTable(ViewModel.SelectedTable);
        }

        await RefreshSelectedTextureAsync();

        _basketTextureCache.Clear();
        await RefreshBasketPreviewAsync();
    }

    private async void SaveAs_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!ViewModel.HasArm9)
        {
            await ShowErrorAsync("Open an ARM9 first.");
            return;
        }

        var picker = new FileSavePicker();
        InitializeWithWindow.Initialize(
            picker,
            GetMainWindowHandle());

        picker.SuggestedFileName = "arm9_patched.bin.out";
        picker.FileTypeChoices.Add(
            "ARM9 binary",
            [".out", ".bin"]);

        var file = await picker.PickSaveFileAsync();

        if (file is null)
            return;

        try
        {
            ViewModel.SaveAs(file.Path);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex.Message);
        }
    }

    private async void TableComboBox_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!ViewModel.HasArm9 ||
            TableComboBox.SelectedItem is not Models.Op3dAnimationTable table)
        {
            return;
        }

        try
        {
            ViewModel.LoadTable(table);
            ResetPlayback();

            EntryList.SelectedIndex =
                ViewModel.Entries.Count > 0 ? 0 : -1;

            await RefreshSelectedTextureAsync();
            await RefreshBasketPreviewAsync();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex.Message);
        }
    }

    private async void EntryList_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_uiReady)
            return;

        ResetPlayback();
        await RefreshSelectedTextureAsync();
    }

    private async Task RefreshSelectedTextureAsync()
    {
        _loadedTexture = await _bitmapLoader.LoadAsync(
            ViewModel.SelectedEntry?.TexturePath);

        CutEditor.SetContext(
            ViewModel.SelectedEntry,
            _loadedTexture);

        FrameSlider.Maximum = Math.Max(
            180,
            ViewModel.SelectedEntry?.EstimatedDurationFrames ?? 180);

        RenderPreview();
    }

    private void CutEditor_CutChanged(
        object? sender,
        Controls.CutChangedEventArgs e)
    {
        ViewModel.SetCut(e.Index, e.Value);
        RenderPreview();
        RenderBasketPreview();
    }


    private void EntryProperty_ValueChanged(
        NumberBox sender,
        NumberBoxValueChangedEventArgs args)
    {
        if (!_uiReady)
            return;

        ViewModel.RebuildSegments();
        FrameSlider.Maximum = Math.Max(
            180,
            ViewModel.SelectedEntry?.EstimatedDurationFrames ?? 180);

        CutEditor.Refresh();
        RenderPreview();
        RenderBasketPreview();
    }

    private void CutNumberBox_ValueChanged(
        NumberBox sender,
        NumberBoxValueChangedEventArgs args)
    {
        if (!_uiReady)
            return;

        ViewModel.RebuildSegments();
        CutEditor.Refresh();
        RenderPreview();
        RenderBasketPreview();
    }

    private void FrameSlider_ValueChanged(
        object sender,
        Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (!_uiReady)
            return;

        RenderPreview();
    }

    private void RotationCombo_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_uiReady)
            return;

        if (RotationCombo.SelectedItem is ComboBoxItem item &&
            int.TryParse(item.Tag?.ToString(), out int degrees))
        {
            DsPreview.SetRotation(degrees);
        }
    }

    private void ShowNumbersCheckBox_Changed(
        object sender,
        RoutedEventArgs e)
    {
        if (!_uiReady)
            return;

        SetNumberVisibility(ShowNumbersCheckBox.IsChecked == true);
    }

    private void SetNumberVisibility(bool show)
    {
        CutEditor?.SetShowLabels(show);
        DsPreview?.SetShowLabels(show);
    }

    private void ResetPlayback()
    {
        if (_timer.IsEnabled)
            _timer.Stop();

        if (PlayButton is not null)
            PlayButton.Content = "▶ Play";

        if (FrameSlider is not null)
            FrameSlider.Value = 0;
    }

    private void StartDelayEarlier_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!_uiReady || ViewModel.SelectedEntry is null)
            return;

        ViewModel.AdjustSelectedStartDelay(-5);

        FrameSlider.Maximum = Math.Max(
            180,
            ViewModel.SelectedEntry.EstimatedDurationFrames);

        ResetPlayback();
        RenderPreview();
        RenderBasketPreview();
    }

    private void StartDelayLater_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!_uiReady || ViewModel.SelectedEntry is null)
            return;

        ViewModel.AdjustSelectedStartDelay(+5);

        FrameSlider.Maximum = Math.Max(
            180,
            ViewModel.SelectedEntry.EstimatedDurationFrames);

        ResetPlayback();
        RenderPreview();
        RenderBasketPreview();
    }

    private void SuggestTiming_Click(
        object sender,
        RoutedEventArgs e)
    {
        ViewModel.SuggestTiming(180);
        FrameSlider.Maximum = Math.Max(
            180,
            ViewModel.SelectedEntry?.EstimatedDurationFrames ?? 180);

        RenderPreview();
        RenderBasketPreview();
    }

    private void PlayButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_timer.IsEnabled)
        {
            _timer.Stop();
            PlayButton.Content = "▶ Play";
        }
        else
        {
            if (FrameSlider.Value >= FrameSlider.Maximum)
                FrameSlider.Value = 0;

            _timer.Start();
            PlayButton.Content = "⏸ Pause";
        }
    }

    private void Timer_Tick(
        object? sender,
        object e)
    {
        if (FrameSlider.Value >= FrameSlider.Maximum)
        {
            _timer.Stop();
            PlayButton.Content = "▶ Play";
            return;
        }

        FrameSlider.Value += 1;
    }

    private void RenderPreview()
    {
        if (!_uiReady ||
            DsPreview is null ||
            FrameSlider is null ||
            CutEditor is null)
        {
            return;
        }

        DsPreview.Render(
            ViewModel.SelectedEntry,
            (int)Math.Round(FrameSlider.Value));

        CutEditor.Refresh();
    }

    private async void AddSelectedToBasket_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!ViewModel.AddSelectedToBasket())
            return;

        UpdateBasketCount();
        await RefreshBasketPreviewAsync();
    }

    private async void AddTableToBasket_Click(
        object sender,
        RoutedEventArgs e)
    {
        int added =
            ViewModel.AddCurrentTableToBasket();

        if (added <= 0)
            return;

        UpdateBasketCount();
        await RefreshBasketPreviewAsync();
    }

    private void BasketSideCombo_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_uiReady ||
            sender is not ComboBox combo ||
            combo.Tag is not Models.AnimationBasketItem item ||
            combo.SelectedItem is not ComboBoxItem selected)
        {
            return;
        }

        var side =
            string.Equals(
                selected.Tag?.ToString(),
                "Right",
                StringComparison.OrdinalIgnoreCase)
                ? Models.BasketScreenSide.Right
                : Models.BasketScreenSide.Left;

        ViewModel.SetBasketItemSide(
            item,
            side);

        RenderBasketPreview();
    }

    private async void RemoveBasketItem_Click(
        object sender,
        RoutedEventArgs e)
    {
        ViewModel.RemoveFromBasket(
            BasketList.SelectedItem
                as Models.AnimationBasketItem);

        UpdateBasketCount();
        ResetBasketPlayback();
        await RefreshBasketPreviewAsync();
    }

    private async void ClearBasket_Click(
        object sender,
        RoutedEventArgs e)
    {
        ViewModel.ClearBasket();
        _basketTextureCache.Clear();

        UpdateBasketCount();
        ResetBasketPlayback();
        await RefreshBasketPreviewAsync();
    }

    private void SelectedPreviewModeButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        SetBasketPreviewMode(false);
    }

    private async void BasketPreviewModeButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        SetBasketPreviewMode(true);
        await RefreshBasketPreviewAsync();
    }

    private void SetBasketPreviewMode(bool basketMode)
    {
        _basketPreviewMode = basketMode;

        if (basketMode)
        {
            if (_timer.IsEnabled)
                _timer.Stop();

            PlayButton.Content = "▶ Play";

            SelectedPlaybackPanel.Visibility =
                Visibility.Collapsed;

            BasketPlaybackPanel.Visibility =
                Visibility.Visible;

            CutEditor.Visibility =
                Visibility.Collapsed;

            TextureEditorRow.Height =
                new GridLength(0);

            PreviewRow.Height =
                new GridLength(1, GridUnitType.Star);

            DsPreview.Visibility =
                Visibility.Collapsed;

            BasketPreview.Visibility =
                Visibility.Visible;
        }
        else
        {
            if (_basketTimer.IsEnabled)
                _basketTimer.Stop();

            BasketPlayButton.Content =
                "▶ Play basket";

            BasketPlaybackPanel.Visibility =
                Visibility.Collapsed;

            SelectedPlaybackPanel.Visibility =
                Visibility.Visible;

            CutEditor.Visibility =
                Visibility.Visible;

            TextureEditorRow.Height =
                new GridLength(1, GridUnitType.Star);

            PreviewRow.Height =
                new GridLength(1, GridUnitType.Star);

            BasketPreview.Visibility =
                Visibility.Collapsed;

            DsPreview.Visibility =
                Visibility.Visible;
        }
    }

    private void UpdateBasketCount()
    {
        if (BasketCountText is not null)
        {
            BasketCountText.Text =
                $"{ViewModel.BasketItems.Count} item(s)";
        }
    }

    private async Task RefreshBasketPreviewAsync(
        bool forceReload = false)
    {
        if (!_uiReady)
            return;

        var entries =
            ViewModel.ResolveBasketEntries();

        if (forceReload)
            _basketTextureCache.Clear();

        foreach (var entry in entries)
        {
            if (_basketTextureCache.ContainsKey(
                    entry.RuntimeAddress))
            {
                continue;
            }

            _basketTextureCache[
                entry.RuntimeAddress] =
                await _bitmapLoader.LoadAsync(
                    entry.TexturePath);
        }

        int maxFrame =
            entries.Count == 0
                ? 180
                : Math.Max(
                    180,
                    entries.Max(
                        e => e.EstimatedDurationFrames));

        BasketFrameSlider.Maximum =
            maxFrame;

        if (BasketFrameSlider.Value >
            BasketFrameSlider.Maximum)
        {
            BasketFrameSlider.Value = 0;
        }

        RenderBasketPreview();
    }

    private void RenderBasketPreview()
    {
        if (!_uiReady ||
            BasketPreview is null ||
            BasketFrameSlider is null)
        {
            return;
        }

        var entries =
            ViewModel.ResolveBasketEntries();

        var items =
            entries
                .Select(entry =>
                {
                    _basketTextureCache.TryGetValue(
                        entry.RuntimeAddress,
                        out var texture);

                    var basketItem =
                        ViewModel.BasketItems.First(
                            x => x.RuntimeAddress ==
                                 entry.RuntimeAddress);

                    return new Controls.BasketPreviewItem(
                        entry,
                        texture,
                        basketItem.ScreenSide);
                })
                .ToList();

        BasketPreview.Render(
            items,
            (int)Math.Round(
                BasketFrameSlider.Value));
    }

    private void BasketPlayButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_basketTimer.IsEnabled)
        {
            _basketTimer.Stop();
            BasketPlayButton.Content =
                "▶ Play basket";
            return;
        }

        if (ViewModel.BasketItems.Count == 0)
            return;

        if (BasketFrameSlider.Value >=
            BasketFrameSlider.Maximum)
        {
            BasketFrameSlider.Value = 0;
        }

        _basketTimer.Start();
        BasketPlayButton.Content =
            "⏸ Pause basket";
    }

    private void BasketTimer_Tick(
        object? sender,
        object e)
    {
        if (BasketFrameSlider.Value >=
            BasketFrameSlider.Maximum)
        {
            _basketTimer.Stop();
            BasketPlayButton.Content =
                "▶ Play basket";
            return;
        }

        BasketFrameSlider.Value += 1;
    }

    private void ResetBasketPlayback()
    {
        if (_basketTimer.IsEnabled)
            _basketTimer.Stop();

        if (BasketPlayButton is not null)
            BasketPlayButton.Content =
                "▶ Play basket";

        if (BasketFrameSlider is not null)
            BasketFrameSlider.Value = 0;
    }

    private void BasketFrameSlider_ValueChanged(
        object sender,
        Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (!_uiReady)
            return;

        RenderBasketPreview();
    }

    private void BasketGameRotationCombo_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_uiReady)
            return;

        if (BasketGameRotationCombo.SelectedItem
                is ComboBoxItem item &&
            int.TryParse(
                item.Tag?.ToString(),
                out int degrees))
        {
            BasketPreview.SetGameRotation(
                degrees);

            RenderBasketPreview();
        }
    }

    private void BasketTextureRotationCombo_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_uiReady)
            return;

        if (BasketTextureRotationCombo.SelectedItem
                is ComboBoxItem item &&
            int.TryParse(
                item.Tag?.ToString(),
                out int degrees))
        {
            BasketPreview.SetVerticalTextureRotation(
                degrees);

            RenderBasketPreview();
        }
    }

    private void ShowBasketNamesCheckBox_Changed(
        object sender,
        RoutedEventArgs e)
    {
        if (!_uiReady)
            return;

        BasketPreview.SetShowNames(
            ShowBasketNamesCheckBox.IsChecked == true);

        RenderBasketPreview();
    }

    private async void ReloadBasketTextures_Click(
        object sender,
        RoutedEventArgs e)
    {
        await RefreshBasketPreviewAsync(
            forceReload: true);
    }

    private async Task ShowErrorAsync(string message)
    {
        var dialog = new ContentDialog
        {
            Title = "OP3D Editor",
            Content = message,
            CloseButtonText = "OK",
            XamlRoot = XamlRoot
        };

        await dialog.ShowAsync();
    }
}

// Small helper that locates the active top-level WinUI window without
// coupling the editor page to MainWindow.
internal static class AppWindowLocator
{
    public static Window? FindWindow()
    {
        // For this single-window tool, the first top-level Window is the app window.
        // MainWindow registers itself below through WindowRegistry.
        return WindowRegistry.Current;
    }
}

internal static class WindowRegistry
{
    public static Window? Current { get; set; }
}

