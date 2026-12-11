using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TempShare.Api.Dtos;
using Xunit;

namespace TempShare.Tests;

public class UploadStorageTests
{
    [Fact]
    public async Task Upload_WithTraversalName_StaysInStorage()
    {
        using TempShareFactory factory = new TempShareFactory();
        HttpClient client = factory.CreateClient();
        string root = factory.Services.GetRequiredService<IConfiguration>()["Storage:Root"]!;
        string outside = Path.GetFullPath(Path.Combine(root, "../../appsettings.json"));
        string? before = File.Exists(outside) ? File.ReadAllText(outside) : null;

        string token = await RegisterAsync(client, "alice");
        UploadResponse uploaded = await UploadAsync(client, token, "../../appsettings.json", "evil");

        string? after = File.Exists(outside) ? File.ReadAllText(outside) : null;
        Assert.Equal(before, after);
        string stored = Assert.Single(Directory.GetFiles(root));
        Assert.Matches("^[0-9a-f]{32}$", Path.GetFileName(stored));
        Assert.Equal("evil", File.ReadAllText(stored));
        Assert.Equal("appsettings.json", uploaded.FileName);
    }

    [Fact]
    public async Task Upload_SameName_DoesNotReplaceOtherFile()
    {
        using TempShareFactory factory = new TempShareFactory();
        HttpClient client = factory.CreateClient();

        string alice = await RegisterAsync(client, "alice");
        string bob = await RegisterAsync(client, "bob");
        string carol = await RegisterAsync(client, "carol");

        UploadResponse first = await UploadAsync(client, alice, "report.pdf", "alice data");

        HttpRequestMessage grant = new HttpRequestMessage(HttpMethod.Post, $"/api/files/{first.Id}/permissions")
        {
            Content = JsonContent.Create(new
            {
                recipientUsername = "bob",
                expiresAt = DateTimeOffset.UtcNow.AddHours(1).ToString("o")
            })
        };
        grant.Headers.Authorization = new AuthenticationHeaderValue("Bearer", alice);
        HttpResponseMessage granted = await client.SendAsync(grant);
        granted.EnsureSuccessStatusCode();

        await UploadAsync(client, carol, "report.pdf", "carol data");

        HttpRequestMessage download = new HttpRequestMessage(HttpMethod.Get, $"/api/files/{first.Id}/content");
        download.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bob);
        HttpResponseMessage response = await client.SendAsync(download);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("alice data", await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> RegisterAsync(HttpClient client, string name)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/auth/register", new { username = name, password = "pass-" + name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
    }

    private static async Task<UploadResponse> UploadAsync(HttpClient client, string token, string name, string text)
    {
        using MultipartFormDataContent form = new MultipartFormDataContent();
        ByteArrayContent content = new ByteArrayContent(Encoding.UTF8.GetBytes(text));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(content, "file", name);

        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/files") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UploadResponse>())!;
    }
}