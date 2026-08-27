using CommunityToolkit.Mvvm.ComponentModel;

namespace HotelDusk.Op3dEditor.Models;

public enum BasketScreenSide
{
    Left,
    Right
}

public sealed class AnimationBasketItem : ObservableObject
{
    private BasketScreenSide _screenSide;

    public uint RuntimeAddress { get; init; }
    public string TextureName { get; init; } = string.Empty;
    public string TableName { get; init; } = string.Empty;

    public BasketScreenSide ScreenSide
    {
        get => _screenSide;
        set
        {
            if (SetProperty(ref _screenSide, value))
                OnPropertyChanged(nameof(ScreenSideLabel));
        }
    }

    public string ScreenSideLabel =>
        ScreenSide == BasketScreenSide.Left ? "Left" : "Right";

    public string DisplayName =>
        $"{TextureName} — {TableName}";

    public string AddressLabel =>
        $"0x{RuntimeAddress:X8}";
}
