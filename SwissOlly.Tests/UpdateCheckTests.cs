using System.Net;
using System.Text;
using SwissOlly.Core.Models;

namespace SwissOlly.Tests;

public class UpdateCheckTests
{
    private static string Release(string tag) =>
        $$"""{"tag_name":"{{tag}}","html_url":"https://example.com/elsewhere","draft":false,"prerelease":false}""";

    [Fact]
    public void A_Newer_Release_Is_Offered_With_Its_Release_Page()
    {
        var result = UpdateCheck.Evaluate("1.2.1", Release("v1.3.0"));

        Assert.Equal(UpdateCheckOutcome.NewerAvailable, result.Outcome);
        Assert.Equal("1.3.0", result.LatestVersion);
        Assert.Equal("SwissOlly 1.3.0 is available. You have 1.2.1.", result.Message);
        Assert.Equal("https://github.com/swissolly/SwissOlly/releases/tag/v1.3.0", result.DownloadPageUrl);
    }

    [Fact]
    public void The_Link_Comes_From_The_Version_Never_From_The_Answer()
    {
        var result = UpdateCheck.Evaluate("1.2.1", Release("v1.2.2"));

        Assert.StartsWith("https://github.com/swissolly/SwissOlly/", result.DownloadPageUrl);
        Assert.DoesNotContain("example.com", result.DownloadPageUrl);
    }

    [Theory]
    [InlineData("1.2.1", "v1.2.1")]
    [InlineData("1.2.1", "v1.2.0")]
    [InlineData("1.3.0", "1.2.9")]
    [InlineData("1.2.1", "v1.2")]
    public void The_Same_Or_An_Older_Release_Means_Up_To_Date(string current, string tag)
    {
        var result = UpdateCheck.Evaluate(current, Release(tag));

        Assert.Equal(UpdateCheckOutcome.UpToDate, result.Outcome);
        Assert.Null(result.DownloadPageUrl);
        Assert.StartsWith("You have the newest version", result.Message);
    }

    [Fact]
    public void Versions_Compare_As_Numbers_Not_Text()
    {
        Assert.Equal(UpdateCheckOutcome.NewerAvailable, UpdateCheck.Evaluate("1.2.9", Release("v1.2.10")).Outcome);
    }

    [Fact]
    public void An_Unknown_Running_Version_Still_Gets_The_Newest_One()
    {
        var result = UpdateCheck.Evaluate("unknown", Release("v1.2.1"));

        Assert.Equal(UpdateCheckOutcome.NewerAvailable, result.Outcome);
        Assert.Equal("The newest version is 1.2.1.", result.Message);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"tag_name":42}""")]
    [InlineData("""{"tag_name":"latest"}""")]
    [InlineData("""{"tag_name":"v1.2.1/../../evil"}""")]
    public void An_Unreadable_Answer_Is_A_Failure(string json)
    {
        var result = UpdateCheck.Evaluate("1.2.1", json);

        Assert.Equal(UpdateCheckOutcome.Failed, result.Outcome);
        Assert.Null(result.DownloadPageUrl);
    }

    [Theory]
    [InlineData("v1.2.1", "1.2.1")]
    [InlineData("1.2", "1.2.0")]
    [InlineData(" V2.0.3 ", "2.0.3")]
    [InlineData("1.3.0-beta", "1.3.0")]
    [InlineData("1.2.1+58b1c26", "1.2.1")]
    public void Tags_Parse_To_Three_Part_Versions(string text, string expected)
    {
        Assert.True(UpdateCheck.TryParseVersion(text, out var version));
        Assert.Equal(expected, version.ToString(3));
    }

    [Fact]
    public async Task Sends_One_Get_To_The_Releases_Api_Naming_Only_The_App()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK, Release("v1.2.1")));

        var result = await UpdateCheck.CheckAsync(handler, "1.2.1");

        Assert.Equal(UpdateCheckOutcome.UpToDate, result.Outcome);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(UpdateCheck.LatestReleaseApiUrl, request.RequestUri!.ToString());
        Assert.Equal("SwissOlly/1.2.1", request.Headers.UserAgent.ToString());
        Assert.Null(request.Content);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "no release")]
    [InlineData(HttpStatusCode.Forbidden, "limiting requests")]
    [InlineData(HttpStatusCode.TooManyRequests, "limiting requests")]
    [InlineData(HttpStatusCode.InternalServerError, "error 500")]
    public async Task Error_Answers_Say_What_Happened(HttpStatusCode status, string expected)
    {
        var handler = new FakeHandler(_ => Json(status, "{}"));

        var result = await UpdateCheck.CheckAsync(handler, "1.2.1");

        Assert.Equal(UpdateCheckOutcome.Failed, result.Outcome);
        Assert.Contains(expected, result.Message);
    }

    [Fact]
    public async Task No_Connection_Is_A_Failure_Not_A_Crash()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("No such host is known."));

        var result = await UpdateCheck.CheckAsync(handler, "1.2.1");

        Assert.Equal(UpdateCheckOutcome.Failed, result.Outcome);
        Assert.Contains("Couldn't reach GitHub", result.Message);
    }

    [Fact]
    public async Task An_Answer_Far_Larger_Than_A_Release_Is_Refused()
    {
        var padding = new string(' ', UpdateCheck.MaxResponseBytes);
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK, Release("v9.9.9") + padding));

        var result = await UpdateCheck.CheckAsync(handler, "1.2.1");

        Assert.Equal(UpdateCheckOutcome.Failed, result.Outcome);
    }

    [Fact]
    public async Task A_Slow_Answer_Times_Out()
    {
        var handler = new FakeHandler(async (_, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), token);
            return Json(HttpStatusCode.OK, Release("v9.9.9"));
        });

        var result = await UpdateCheck.CheckAsync(handler, "1.2.1", TimeSpan.FromMilliseconds(100));

        Assert.Equal(UpdateCheckOutcome.Failed, result.Outcome);
        Assert.Contains("in time", result.Message);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;

        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
            : this((request, _) => Task.FromResult(respond(request)))
        {
        }

        public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) => _respond = respond;

        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return _respond(request, cancellationToken);
        }
    }
}
