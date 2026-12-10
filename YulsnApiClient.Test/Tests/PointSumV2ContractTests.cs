using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using YulsnApiClient.Client;
using YulsnApiClient.Models.V1;
using YulsnApiClient.Models.V2;

namespace YulsnApiClient.Test.Tests
{
    /// <summary>
    /// The requests the client makes for the point sums of a contact with an API version, and how it reads the response.
    /// A stub handler answers instead of the API, so no API call.
    /// </summary>
    public class PointSumV2ContractTests
    {
        private const string sumsJson = "[{\"ContactId\":7,\"Type\":\"points\",\"Sum\":85.5,\"LastModified\":\"2026-12-09T10:15:00+00:00\"},{\"ContactId\":7,\"Type\":\"stamps\",\"Sum\":3.0,\"LastModified\":\"2026-12-01T08:00:00+00:00\"}]";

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

        private static (YulsnClient client, StubHandler handler) Client(HttpStatusCode status = HttpStatusCode.OK, string content = sumsJson)
        {
            StubHandler handler = new StubHandler(status, content);
            return (new YulsnClient(new StubFactory(handler), null) { AccountId = 42 }, handler);
        }

        [Fact]
        public async Task Gets_the_sums_of_a_contact()
        {
            (YulsnClient client, StubHandler handler) = Client();

            List<YulsnReadPointSumDto> sums = await client.GetPointSumsAsync(7, null, YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v2/42/Points/Sums", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?contactId=7", handler.Request.RequestUri.Query);
            Assert.Equal(2, sums.Count);
            Assert.Equal(7, sums[0].ContactId);
            Assert.Equal("points", sums[0].Type);
            Assert.Equal(85.5m, sums[0].Sum);
            Assert.Equal(2026, sums[0].LastModified.Year);
            Assert.Equal("stamps", sums[1].Type);
        }

        [Fact]
        public async Task Gets_one_type_escaped_in_the_query()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetPointSumsAsync(7, "gold points", YulsnApiVersion.V2);

            Assert.Equal("?contactId=7&type=gold%20points", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task An_unknown_contact_is_null()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.NotFound, "");

            Assert.Null(await client.GetPointSumsAsync(7, null, YulsnApiVersion.V2));
        }

        [Fact]
        public async Task A_type_that_is_not_allowed_throws_problem_details()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.BadRequest, "{\"Status\":400,\"Detail\":\"'nope' is not an allowed type!\"}");

            ProblemDetails problem = await Assert.ThrowsAsync<ProblemDetails>(() => client.GetPointSumsAsync(7, "nope", YulsnApiVersion.V2));

            Assert.Equal(400, problem.Status);
        }

        [Fact]
        public async Task Without_a_version_or_with_v1_it_still_calls_v1()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetPointSumsAsync(7);
            Assert.Equal("/api/v1/Points/Sums", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?contactId=7", handler.Request.RequestUri.Query);

            await client.GetPointSumsAsync(7, "points", YulsnApiVersion.V1);
            Assert.Equal("/api/v1/Points/Sums", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?contactId=7&type=points", handler.Request.RequestUri.Query);
        }
    }
}
