using System;
using System.Globalization;

namespace PresenterTools.Shots;

internal sealed record OutputSize(int W, int H);

internal static class ImageResize
{
    public const int MaxSide = 16384;

    public static (int Width, int Height) Output(OutputSize? size, double areaWidth, double areaHeight) =>
        size is { } s ? (s.W, s.H) : (Math.Max(1, (int)Math.Round(areaWidth)), Math.Max(1, (int)Math.Round(areaHeight)));

    public static int Clamp(double value) => (int)Math.Clamp(Math.Round(value), 1, MaxSide);

    public static bool TryParse(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) && double.IsFinite(value) && value > 0;
}

internal sealed class ResizeModel
{
    readonly int sourceW;
    readonly int sourceH;

    public ResizeModel(int sourceWidth, int sourceHeight, OutputSize? current)
    {
        sourceW = Math.Max(1, sourceWidth);
        sourceH = Math.Max(1, sourceHeight);
        Width = current?.W ?? sourceW;
        Height = current?.H ?? sourceH;
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public bool Locked { get; set; } = true;

    public bool Percent { get; set; }

    public string WidthText => Text(Width, sourceW);

    public string HeightText => Text(Height, sourceH);

    public OutputSize? Result => Width == sourceW && Height == sourceH ? null : new OutputSize(Width, Height);

    public void SetWidth(double value)
    {
        Width = ImageResize.Clamp(Percent ? sourceW * value / 100 : value);
        if (Locked)
        {
            Height = ImageResize.Clamp(Width * (double)sourceH / sourceW);
        }
    }

    public void SetHeight(double value)
    {
        Height = ImageResize.Clamp(Percent ? sourceH * value / 100 : value);
        if (Locked)
        {
            Width = ImageResize.Clamp(Height * (double)sourceW / sourceH);
        }
    }

    public void Reset()
    {
        Width = sourceW;
        Height = sourceH;
    }

    string Text(int pixels, int source) =>
        Percent ? (pixels * 100.0 / source).ToString("0.##", CultureInfo.CurrentCulture) : pixels.ToString(CultureInfo.CurrentCulture);
}
