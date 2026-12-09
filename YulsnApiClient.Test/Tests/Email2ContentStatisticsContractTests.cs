using Newtonsoft.Json;
using System;
using System.Collections.Generic;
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
    /// The request the client makes for the tracked content statistics endpoint, and how it reads the response. A stub
    /// handler answers instead of the API, so no API call.
    /// </summary>
    public class Email2ContentStatisticsContractTests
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

        private static (YulsnClient client, StubHandler handler) Client(HttpStatusCode status = HttpStatusCode.OK, string content = "[]")
        {
            StubHandler handler = new StubHandler(status, content);
            return (new YulsnClient(new StubFactory(handler), null) { AccountId = 42 }, handler);
        }

        [Fact]
        public async Task Sends_table_ids_and_days()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetEmail2ContentStatisticsAsync("Product offers", new[] { 1, 2 }, new DateTime(2026, 12, 1, 15, 30, 0), new DateTime(2026, 12, 9));

            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v2/42/Messages/Email/Statistics/Content", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?table=Product%20offers&id=1&id=2&from=2026-12-01&to=2026-12-09", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task Leaves_out_to_and_groupBy_when_not_given()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetEmail2ContentStatisticsAsync("offers", new[] { 7 }, new DateTime(2026, 12, 1));

            Assert.Equal("?table=offers&id=7&from=2026-12-01", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task Sends_groupBy_by_name_and_tagKey()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetEmail2ContentStatisticsAsync("offers", new[] { 7 }, new DateTime(2026, 12, 1),
                groupBy: YulsnEmail2ContentStatisticsGroupBy.Tag, tagKey: "placement & slot");

            Assert.Equal("?table=offers&id=7&from=2026-12-01&groupBy=Tag&tagKey=placement%20%26%20slot", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task Days_are_invariant_whatever_the_culture()
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH"); // Buddhist calendar: 2026 is 2569
                (YulsnClient client, StubHandler handler) = Client();

                await client.GetEmail2ContentStatisticsAsync("offers", new[] { 7 }, new DateTime(2026, 12, 1));

                Assert.Equal("?table=offers&id=7&from=2026-12-01", handler.Request.RequestUri.Query);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Fact]
        public async Task Reads_the_server_response()
        {
            (YulsnClient client, _) = Client(content: @"[
                { ""id"": 1, ""messageId"": null, ""date"": null, ""tagKey"": ""placement"", ""tagValue"": ""top"", ""sent"": 100, ""uniqueOpens"": 40, ""uniqueClicks"": 5 },
                { ""id"": 1, ""messageId"": 12, ""date"": ""2026-12-01"", ""tagKey"": null, ""tagValue"": null, ""sent"": 3, ""uniqueOpens"": 2, ""uniqueClicks"": 1 } ]");

            List<YulsnEmail2ContentStatistics> statistics = await client.GetEmail2ContentStatisticsAsync("offers", new[] { 1 }, new DateTime(2026, 12, 1));

            Assert.Equal(2, statistics.Count);
            Assert.Equal("placement", statistics[0].TagKey);
            Assert.Equal("top", statistics[0].TagValue);
            Assert.Null(statistics[0].MessageId);
            Assert.Equal(100, statistics[0].Sent);
            Assert.Equal(40, statistics[0].UniqueOpens);
            Assert.Equal(5, statistics[0].UniqueClicks);
            Assert.Equal(12, statistics[1].MessageId);
            Assert.Equal("2026-12-01", statistics[1].Date);
        }

        [Fact]
        public async Task Unknown_table_is_null()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.NotFound, "");

            Assert.Null(await client.GetEmail2ContentStatisticsAsync("missing", new[] { 1 }, new DateTime(2026, 12, 1)));
        }

        [Fact]
        public async Task Invalid_input_throws_the_problem_details()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.BadRequest,
                JsonConvert.SerializeObject(new { title = "Bad Request", status = 400, detail = "At most 100 ids" }));

            ProblemDetails problem = await Assert.ThrowsAsync<ProblemDetails>(() =>
                client.GetEmail2ContentStatisticsAsync("offers", new[] { 1 }, new DateTime(2026, 12, 1)));

            Assert.Equal(400, problem.Status);
            Assert.Equal("At most 100 ids", problem.Detail);
        }

        [Fact]
        public void GroupBy_values_match_the_server_enum()
        {
            Assert.Equal(1, (int)YulsnEmail2ContentStatisticsGroupBy.MessageId);
            Assert.Equal(2, (int)YulsnEmail2ContentStatisticsGroupBy.Date);
            Assert.Equal(3, (int)YulsnEmail2ContentStatisticsGroupBy.Tag);
        }
    }
}
