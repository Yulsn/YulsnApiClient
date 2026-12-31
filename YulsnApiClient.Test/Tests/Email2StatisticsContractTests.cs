using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using YulsnApiClient.Client;
using YulsnApiClient.Models.V2;

namespace YulsnApiClient.Test.Tests
{
    /// <summary>
    /// The request the client makes for the email statistics endpoint, and how it reads the response. A stub
    /// handler answers instead of the API, so no API call.
    /// </summary>
    public class Email2StatisticsContractTests
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode status;
            private readonly string content;
            public HttpRequestMessage Request { get; private set; }

            public StubHandler(HttpStatusCode status, string content)
            {
                this.status = status;
                this.content = content;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Request = request;
                return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(content) });
            }
        }

        private sealed class StubFactory : IHttpClientFactory
        {
            private readonly HttpMessageHandler handler;
            public StubFactory(HttpMessageHandler handler) => this.handler = handler;
            public HttpClient CreateClient(string name) => new HttpClient(handler, disposeHandler: false);
        }

        private static (YulsnClient client, StubHandler handler) Client(HttpStatusCode status = HttpStatusCode.OK, string content = "{}")
        {
            StubHandler handler = new StubHandler(status, content);
            return (new YulsnClient(new StubFactory(handler), null) { AccountId = 42 }, handler);
        }

        [Fact]
        public async Task Sends_period_and_type_by_name()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetEmail2StatisticsAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 9, 15, 30, 0), YulsnMessageType.Trigger);

            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v2/42/Messages/Email/Statistics", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?scheduledFrom=2026-12-01T00:00:00&scheduledTo=2026-12-09T15:30:00&type=Trigger", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task Sends_only_what_is_given()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetEmail2StatisticsAsync(null, new DateTime(2026, 12, 9));

            Assert.Equal("?scheduledTo=2026-12-09T00:00:00", handler.Request.RequestUri.Query);
        }

        [Theory]
        [InlineData(DateTimeKind.Utc)]
        [InlineData(DateTimeKind.Local)]
        public async Task Sends_the_time_as_it_is_whatever_the_kind_and_culture(DateTimeKind kind)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH"); // Buddhist calendar: 2026 is 2569
                (YulsnClient client, StubHandler handler) = Client();

                await client.GetEmail2StatisticsAsync(new DateTime(2026, 12, 1, 8, 0, 0, kind));

                Assert.Equal("?scheduledFrom=2026-12-01T08:00:00", handler.Request.RequestUri.Query);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Fact]
        public async Task Needs_a_period()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await Assert.ThrowsAsync<ArgumentException>(() => client.GetEmail2StatisticsAsync(null));
            Assert.Null(handler.Request);
        }

        [Fact]
        public async Task Reads_the_server_response()
        {
            (YulsnClient client, _) = Client(content: @"{ ""items"": [ { ""messageId"": 12, ""name"": ""Welcome"", ""type"": ""Trigger"", ""status"": ""Active"",
                ""statistics"": { ""sent"": 100, ""opens"": 40, ""privacyOpens"": 10, ""uniquePrivacyOpens"": 9, ""clicks"": 7, ""uniqueClicks"": 5, ""botClicks"": 30, ""uniqueBotClicks"": 4, ""calcClicksRatio"": 7.07 } } ] }");

            YulsnEmail2StatisticsResult result = await client.GetEmail2StatisticsAsync(new DateTime(2026, 12, 1));

            YulsnEmail2StatisticsItem item = Assert.Single(result.Items);
            Assert.Equal(12, item.MessageId);
            Assert.Equal("Welcome", item.Name);
            Assert.Equal(YulsnMessageType.Trigger, item.Type);
            Assert.Equal(YulsnMessageStatus.Active, item.Status);
            Assert.Equal(100, item.Statistics.Sent);
            Assert.Equal(40, item.Statistics.Opens);
            Assert.Equal(10, item.Statistics.PrivacyOpens);
            Assert.Equal(9, item.Statistics.UniquePrivacyOpens);
            Assert.Equal(7, item.Statistics.Clicks);
            Assert.Equal(5, item.Statistics.UniqueClicks);
            Assert.Equal(30, item.Statistics.BotClicks);
            Assert.Equal(4, item.Statistics.UniqueBotClicks);
            Assert.Equal(7.07m, item.Statistics.CalcClicksRatio);
        }
    }
}
