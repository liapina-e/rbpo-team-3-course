using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using TempShare.Api.Dtos;
using Xunit;

namespace TempShare.Tests;

public class SecurityHeadersTests
{
    [Fact]
    public async Task AnonymousRequest_Returns401WithNosniff()
    {
        using TempShareFactory factory = new TempShareFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/files/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out IEnumerable<string>? values));
        Assert.Equal("nosniff", Assert.Single(values!));
    }

    [Fact]
    public async Task OwnerDownload_Returns200WithNosniff()
    {
        using TempShareFactory factory = new TempShareFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage register = await client.PostAsJsonAsync(
            "/api/auth/register", new { username = "alice", password = "pass-alice" });
        register.EnsureSuccessStatusCode();
        string token = (await register.Content.ReadFromJsonAsync<AuthResponse>())!.Token;

        using MultipartFormDataContent form = new MultipartFormDataContent();
        ByteArrayContent file = new ByteArrayContent(Encoding.UTF8.GetBytes("file contents"));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", "report.pdf");
        HttpRequestMessage upload = new HttpRequestMessage(HttpMethod.Post, "/api/files") { Content = form };
        upload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage uploaded = await client.SendAsync(upload);
        uploaded.EnsureSuccessStatusCode();
        Guid fileId = (await uploaded.Content.ReadFromJsonAsync<UploadResponse>())!.Id;

        HttpRequestMessage download = new HttpRequestMessage(HttpMethod.Get, $"/api/files/{fileId}/content");
        download.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage response = await client.SendAsync(download);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out IEnumerable<string>? values));
        Assert.Equal("nosniff", Assert.Single(values!));
    }
}
