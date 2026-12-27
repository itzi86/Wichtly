namespace Wichtly.Mobile;

internal sealed class NavigationItem : VerticalStackLayout
{
    private readonly string label;
    private readonly string iconName;
    private readonly Image icon;
    private readonly Border iconBackground;
    private readonly Label caption;

    public NavigationItem(string label, string iconName, Action tapped)
    {
        this.label = label;
        this.iconName = iconName;
        Spacing = 2;
        Padding = new Thickness(0, 3);
        VerticalOptions = LayoutOptions.Center;
        icon = new Image { WidthRequest = 22, HeightRequest = 22, Aspect = Aspect.AspectFit };
        iconBackground = new Border
        {
            WidthRequest = 40, HeightRequest = 26, Padding = 1,
            HorizontalOptions = LayoutOptions.Center,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
            Content = icon
        };
        caption = new Label { Text = label, FontSize = 11, HorizontalTextAlignment = TextAlignment.Center };
        Children.Add(iconBackground);
        Children.Add(caption);
        var gesture = new TapGestureRecognizer();
        gesture.Tapped += (_, _) => tapped();
        GestureRecognizers.Add(gesture);
        SetActive(false);
    }

    public void SetActive(bool active)
    {
        icon.Source = $"nav_{iconName}{(active ? "_active" : "")}.png";
        iconBackground.BackgroundColor = active ? Color.FromArgb("#372B49") : Colors.Transparent;
        caption.TextColor = Color.FromArgb(active ? "#BB91FF" : "#B7ADBF");
        caption.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
        SemanticProperties.SetDescription(this, active ? $"{label}, ausgewählt" : label);
    }
}
