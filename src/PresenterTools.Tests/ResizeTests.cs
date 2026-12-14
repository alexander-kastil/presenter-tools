using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FluentAssertions;
using PresenterTools.Shots;
using Xunit;

namespace PresenterTools.Tests;

public class ResizeTests
{
    [Fact]
    public void Locked_width_change_keeps_the_aspect_ratio()
    {
        var model = new ResizeModel(2752, 1536, null);

        model.SetWidth(1376);

        model.Height.Should().Be(768);
        model.Result.Should().Be(new OutputSize(1376, 768));
    }

    [Fact]
    public void Locked_height_change_keeps_the_aspect_ratio()
    {
        var model = new ResizeModel(2000, 1000, null);

        model.SetHeight(250);

        model.Width.Should().Be(500);
    }

    [Fact]
    public void Unlocked_fields_change_independently()
    {
        var model = new ResizeModel(2000, 1000, null) { Locked = false };

        model.SetWidth(300);

        model.Height.Should().Be(1000);
        model.Result.Should().Be(new OutputSize(300, 1000));
    }

    [Fact]
    public void Percent_scales_both_sides_of_the_source()
    {
        var model = new ResizeModel(2000, 1000, null) { Percent = true };

        model.SetWidth(25);

        (model.Width, model.Height).Should().Be((500, 250));
    }

    [Fact]
    public void Sizes_are_clamped_to_at_least_one_and_the_maximum()
    {
        var model = new ResizeModel(100, 100, null) { Locked = false };

        model.SetWidth(0.2);
        model.SetHeight(1_000_000);

        model.Width.Should().Be(1);
        model.Height.Should().Be(ImageResize.MaxSide);
    }

    [Fact]
    public void The_source_size_is_no_resize_and_reset_returns_to_it()
    {
        var model = new ResizeModel(640, 480, new OutputSize(320, 240));

        model.Result.Should().Be(new OutputSize(320, 240));
        model.Reset();

        model.Result.Should().BeNull();
    }

    [Theory]
    [InlineData("120", true)]
    [InlineData("0", false)]
    [InlineData("-4", false)]
    [InlineData("", false)]
    [InlineData("abc", false)]
    public void Only_positive_numbers_parse(string text, bool valid) =>
        ImageResize.TryParse(text, out _).Should().Be(valid);

    [Fact]
    public void Output_falls_back_to_the_visible_area()
    {
        ImageResize.Output(null, 40.2, 30).Should().Be((40, 30));
        ImageResize.Output(new OutputSize(10, 5), 40, 30).Should().Be((10, 5));
    }

    [Fact]
    public void The_library_renders_a_resized_shot_at_the_stored_size()
    {
        var folder = Path.Combine(Path.GetTempPath(), "pt-resize-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var previous = LibraryStore.Root;
        try
        {
            LibraryStore.UseFolder(folder);
            var pixels = new byte[40 * 30 * 4];
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(40, 30, 96, 96, PixelFormats.Bgra32, null, pixels, 160)));
            using (var file = File.Create(Path.Combine(folder, "20260101-100000-000.png")))
            {
                encoder.Save(file);
            }

            var entry = LibraryStore.List().Single();
            LibraryStore.SaveSidecar(entry, new Sidecar([], null, new OutputSize(20, 15)));

            LibraryStore.LoadSidecar(entry).Size.Should().Be(new OutputSize(20, 15));
            Sta.Run(() =>
            {
                var image = LibraryWindow.Render(entry, int.MaxValue, int.MaxValue);
                (image.PixelWidth, image.PixelHeight).Should().Be((20, 15));
                return Task.CompletedTask;
            });
        }
        finally
        {
            LibraryStore.UseFolder(previous);
            Directory.Delete(folder, true);
        }
    }
}
