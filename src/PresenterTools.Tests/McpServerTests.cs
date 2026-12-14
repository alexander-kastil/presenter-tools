using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PresenterTools.Shots;
using FluentAssertions;
using Xunit;

namespace PresenterTools.Tests;

public class McpServerTests
{
    private static async Task<JsonNode> PostAsync(int port, string json)
    {
        using var http = new HttpClient();
        var response = await http.PostAsync($"http://127.0.0.1:{port}/mcp", new StringContent(json, Encoding.UTF8, "application/json"));
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
    }

    private static void WithServer(Func<int, Task> body) => Sta.Run(async () =>
    {
        using var server = new McpServer(Dispatcher.CurrentDispatcher, () => null, 0);
        await body(server.Port);
    });

    [Fact]
    public void Initialize_answers_with_the_tools_capability()
    {
        WithServer(async port =>
        {
            var reply = await PostAsync(port, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}""");

            reply["id"]!.GetValue<int>().Should().Be(1);
            reply["result"]!["protocolVersion"]!.GetValue<string>().Should().Be("2025-06-18");
            reply["result"]!["capabilities"]!["tools"].Should().NotBeNull();
            reply["result"]!["serverInfo"]!["name"]!.GetValue<string>().Should().Be("presenter-tools");
        });
    }

    [Fact]
    public void Tools_list_names_the_mirror_and_library_tools()
    {
        WithServer(async port =>
        {
            var reply = await PostAsync(port, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");

            reply["result"]!["tools"]!.AsArray().Select(t => t!["name"]!.GetValue<string>()).Should().Equal("mirror_status", "mirror_capture", "library_shots");
        });
    }

    [Fact]
    public void Mirror_status_reports_not_mirrored()
    {
        WithServer(async port =>
        {
            var reply = await PostAsync(port, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"mirror_status","arguments":{}}}""");

            reply["result"]!["isError"]!.GetValue<bool>().Should().BeFalse();
            reply["result"]!["content"]![0]!["text"]!.GetValue<string>().Should().Be("not mirrored");
        });
    }

    [Fact]
    public void Mirror_capture_is_an_error_result_when_not_mirrored()
    {
        WithServer(async port =>
        {
            var reply = await PostAsync(port, """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"mirror_capture"}}""");

            reply["result"]!["isError"]!.GetValue<bool>().Should().BeTrue();
        });
    }

    private static void WithLibrary(Func<string, Task> body) => WithServer(async _ =>
    {
        var previous = LibraryStore.Root;
        var folder = Path.Combine(Path.GetTempPath(), "presenter-tools-mcp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        LibraryStore.UseFolder(folder);
        try
        {
            await body(folder);
        }
        finally
        {
            LibraryStore.UseFolder(previous);
            Directory.Delete(folder, true);
        }
    });

    private static void WriteShot(string folder, string id, int width, int height)
    {
        var pixels = new byte[width * height * 4];
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4)));
        using var stream = File.Create(Path.Combine(folder, id + ".png"));
        encoder.Save(stream);
    }

    [Fact]
    public void Library_shots_returns_the_newest_three_newest_first_with_images()
    {
        WithLibrary(async folder =>
        {
            WriteShot(folder, "20260101-100000-000", 10, 6);
            WriteShot(folder, "20260102-100000-000", 20, 8);
            WriteShot(folder, "20260103-100000-000", 30, 9);
            WriteShot(folder, "20260104-100000-000", 40, 12);
            using var server = new McpServer(Dispatcher.CurrentDispatcher, () => null, 0);

            var reply = await PostAsync(server.Port, """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"library_shots"}}""");

            reply["result"]!["isError"]!.GetValue<bool>().Should().BeFalse();
            var content = reply["result"]!["content"]!.AsArray();
            content.Should().HaveCount(6);
            content[0]!["text"]!.GetValue<string>().Should().Contain("id=20260104-100000-000").And.Contain("size=40x12").And.Contain("20260104-100000-000.png");
            content[2]!["text"]!.GetValue<string>().Should().Contain("id=20260103-100000-000");
            content[4]!["text"]!.GetValue<string>().Should().Contain("id=20260102-100000-000");
            content[1]!["type"]!.GetValue<string>().Should().Be("image");
            content[1]!["mimeType"]!.GetValue<string>().Should().Be("image/png");
            Convert.FromBase64String(content[1]!["data"]!.GetValue<string>()).Should().Equal(File.ReadAllBytes(Path.Combine(folder, "20260104-100000-000.png")));
        });
    }

    [Fact]
    public void Library_shots_honours_count_and_leaves_the_library_untouched()
    {
        WithLibrary(async folder =>
        {
            WriteShot(folder, "20260101-100000-000", 10, 6);
            WriteShot(folder, "20260102-100000-000", 20, 8);
            var before = Directory.GetFiles(folder).Order().ToArray();
            using var server = new McpServer(Dispatcher.CurrentDispatcher, () => null, 0);

            var reply = await PostAsync(server.Port, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"library_shots","arguments":{"count":1}}}""");

            reply["result"]!["content"]!.AsArray().Should().HaveCount(2);
            reply["result"]!["content"]![0]!["text"]!.GetValue<string>().Should().Contain("id=20260102-100000-000");
            Directory.GetFiles(folder).Order().Should().Equal(before);
        });
    }

    [Fact]
    public void Library_shots_returns_the_cropped_annotated_image_the_library_shows()
    {
        WithLibrary(async folder =>
        {
            WriteShot(folder, "20260101-100000-000", 40, 30);
            File.WriteAllText(Path.Combine(folder, "20260101-100000-000.json"), """{"Annotations":[],"Crop":{"X":5,"Y":4,"W":20,"H":10}}""");
            using var server = new McpServer(Dispatcher.CurrentDispatcher, () => null, 0);

            var reply = await PostAsync(server.Port, """{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"library_shots","arguments":{"count":1}}}""");

            reply["result"]!["content"]![0]!["text"]!.GetValue<string>().Should().Contain("size=20x10");
        });
    }

    [Fact]
    public void Library_shots_reports_an_empty_library_and_rejects_a_count_below_one()
    {
        WithLibrary(async _ =>
        {
            using var server = new McpServer(Dispatcher.CurrentDispatcher, () => null, 0);

            var empty = await PostAsync(server.Port, """{"jsonrpc":"2.0","id":8,"method":"tools/call","params":{"name":"library_shots"}}""");
            var zero = await PostAsync(server.Port, """{"jsonrpc":"2.0","id":9,"method":"tools/call","params":{"name":"library_shots","arguments":{"count":0}}}""");

            empty["result"]!["content"]![0]!["text"]!.GetValue<string>().Should().Be("library is empty");
            zero["result"]!["isError"]!.GetValue<bool>().Should().BeTrue();
        });
    }

    [Fact]
    public void Library_shots_returns_the_resized_image()
    {
        WithLibrary(async folder =>
        {
            WriteShot(folder, "20260101-100000-000", 40, 30);
            File.WriteAllText(Path.Combine(folder, "20260101-100000-000.json"), """{"Annotations":[],"Size":{"W":20,"H":15}}""");
            using var server = new McpServer(Dispatcher.CurrentDispatcher, () => null, 0);

            var reply = await PostAsync(server.Port, """{"jsonrpc":"2.0","id":10,"method":"tools/call","params":{"name":"library_shots","arguments":{"count":1}}}""");

            reply["result"]!["content"]![0]!["text"]!.GetValue<string>().Should().Contain("size=20x15");
        });
    }
}
