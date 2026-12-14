using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PresenterTools.Shots;

internal static class ResizePopup
{
    static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public static void Show(FrameworkElement anchor, int sourceWidth, int sourceHeight, OutputSize? current, Action<OutputSize?> apply)
    {
        var model = new ResizeModel(sourceWidth, sourceHeight, current);
        var syncing = false;
        var popup = new Popup { PlacementTarget = anchor, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, Placement = PlacementMode.Custom };
        popup.CustomPopupPlacementCallback = (popupSize, targetSize, _) =>
            [new CustomPopupPlacement(new Point((targetSize.Width - popupSize.Width) / 2, -popupSize.Height), PopupPrimaryAxis.None)];

        var units = new ComboBox { ItemsSource = new[] { "Pixels", "Percent" }, SelectedIndex = model.Percent ? 1 : 0, Style = Chrome.Get("Combo"), Margin = new Thickness(3, 0, 0, 0) };
        var width = Field();
        var height = Field();
        var widthSuffix = Suffix();
        var heightSuffix = Suffix();
        var lockButton = new ToggleButton { IsChecked = true, Focusable = false, Cursor = Cursors.Hand, Width = 28, Height = 28, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Keep aspect ratio" };
        var restore = new Button { Content = "Restore original size", Style = Chrome.Get("Chip"), HorizontalAlignment = HorizontalAlignment.Left };
        var applyButton = new Button { Content = "Apply", Style = Chrome.Get("Chip"), Background = Chrome.Accent, Margin = new Thickness(3, 3, 6, 3), Padding = new Thickness(10, 6, 10, 6) };
        var cancel = new Button { Content = "Cancel", Style = Chrome.Get("Chip"), Margin = new Thickness(6, 3, 3, 3), Padding = new Thickness(10, 6, 10, 6) };

        void Refresh()
        {
            syncing = true;
            width.Text = model.WidthText;
            height.Text = model.HeightText;
            widthSuffix.Text = heightSuffix.Text = model.Percent ? "%" : "px";
            lockButton.Content = Glyph(model.Locked ? "" : "");
            syncing = false;
        }

        units.SelectionChanged += (_, _) =>
        {
            model.Percent = units.SelectedIndex == 1;
            Refresh();
        };
        lockButton.Click += (_, _) =>
        {
            model.Locked = lockButton.IsChecked == true;
            if (model.Locked)
            {
                model.SetWidth(model.Percent ? model.Width * 100.0 / sourceWidth : model.Width);
            }

            Refresh();
        };
        width.TextChanged += (_, _) =>
        {
            if (syncing || !ImageResize.TryParse(width.Text, out var value))
            {
                return;
            }

            model.SetWidth(value);
            syncing = true;
            height.Text = model.HeightText;
            syncing = false;
        };
        height.TextChanged += (_, _) =>
        {
            if (syncing || !ImageResize.TryParse(height.Text, out var value))
            {
                return;
            }

            model.SetHeight(value);
            syncing = true;
            width.Text = model.WidthText;
            syncing = false;
        };
        restore.Click += (_, _) =>
        {
            model.Reset();
            Refresh();
        };
        void Commit()
        {
            popup.IsOpen = false;
            apply(model.Result);
        }

        applyButton.Click += (_, _) => Commit();
        cancel.Click += (_, _) => popup.IsOpen = false;

        var grid = new Grid { Margin = new Thickness(14, 12, 14, 10), MinWidth = 250 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (var i = 0; i < 5; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        var unitsLabel = Label("Units:");
        Place(grid, unitsLabel, 0, 0, 2);
        Place(grid, units, 0, 2, 2);
        var widthLabel = Label("Width:");
        var heightLabel = Label("Height:");
        Place(grid, lockButton, 1, 0, 1, 2);
        Place(grid, widthLabel, 1, 1);
        Place(grid, width, 1, 2);
        Place(grid, widthSuffix, 1, 3);
        Place(grid, heightLabel, 2, 1);
        Place(grid, height, 2, 2);
        Place(grid, heightSuffix, 2, 3);

        var advancedBody = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 6, 0, 0), Children = { restore } };
        var advancedToggle = new ToggleButton { Content = "Advanced ▾", Focusable = false, Cursor = Cursors.Hand, Foreground = Brushes.LightGray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0), Template = LinkTemplate() };
        advancedToggle.Click += (_, _) => advancedBody.Visibility = advancedToggle.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        var advanced = new StackPanel { Children = { advancedToggle, advancedBody } };
        Place(grid, advanced, 3, 0, 4);

        var buttons = new UniformGrid { Columns = 2, Margin = new Thickness(0, 10, 0, 0), Children = { applyButton, cancel } };
        Place(grid, buttons, 4, 0, 4);

        var body = new Border
        {
            Background = Chrome.Panel,
            BorderBrush = Chrome.Ring,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Child = grid,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 10, ShadowDepth = 2, Opacity = 0.5 }
        };
        var pointer = new Polygon { Points = [new Point(0, 0), new Point(16, 0), new Point(8, 8)], Fill = Chrome.Panel, Stroke = Chrome.Ring, StrokeThickness = 1, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, -1, 0, 0) };
        popup.Child = new StackPanel { Margin = new Thickness(8), Children = { body, pointer } };

        popup.Opened += (_, _) =>
        {
            width.Focus();
            width.SelectAll();
        };
        popup.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Commit();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                popup.IsOpen = false;
                e.Handled = true;
            }
        };
        Refresh();
        popup.IsOpen = true;
    }

    static void Place(Grid grid, UIElement element, int row, int column, int columnSpan = 1, int rowSpan = 1)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        Grid.SetColumnSpan(element, columnSpan);
        Grid.SetRowSpan(element, rowSpan);
        grid.Children.Add(element);
    }

    static TextBlock Label(string text) => new() { Text = text, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0), HorizontalAlignment = HorizontalAlignment.Right };

    static TextBlock Suffix() => new() { Foreground = Brushes.LightGray, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0), MinWidth = 16 };

    static TextBlock Glyph(string glyph) => new() { Text = glyph, FontFamily = IconFont, FontSize = 16, Foreground = Chrome.Accent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    static TextBox Field() => new()
    {
        Background = Chrome.Field,
        Foreground = Brushes.White,
        CaretBrush = Brushes.White,
        BorderBrush = Chrome.Ring,
        SelectionBrush = Chrome.Accent,
        Padding = new Thickness(6, 4, 6, 4),
        Margin = new Thickness(0, 3, 0, 3),
        HorizontalContentAlignment = HorizontalAlignment.Right,
        VerticalContentAlignment = VerticalAlignment.Center,
        MinWidth = 90
    };

    static ControlTemplate LinkTemplate()
    {
        var template = new ControlTemplate(typeof(ToggleButton));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        template.VisualTree = presenter;
        return template;
    }
}
