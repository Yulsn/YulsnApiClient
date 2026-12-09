using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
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
    /// The requests the client makes for the v2 rows of a dynamic table, and how it reads the response. A stub handler
    /// answers instead of the API, so no API call.
    /// </summary>
    public class DynamicTableRowV2ContractTests
    {
        private const string rowJson = "{\"Id\":7,\"Secret\":\"abc123\",\"ExternalId\":\"ext\",\"Name\":null,\"Created\":\"2026-12-09T10:00:00+00:00\",\"LastModified\":\"2026-12-09T10:00:00+00:00\",\"Points\":12}";

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode status;
            private readonly Queue<string> contents;
            public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();
            public HttpRequestMessage Request => Requests.Last();
            public string RequestBody { get; private set; }

            public StubHandler(HttpStatusCode status, params string[] contents)
            {
                this.status = status;
                this.contents = new Queue<string>(contents);
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                RequestBody = request.Content == null ? null : await request.Content.ReadAsStringAsync();
                string content = contents.Count > 1 ? contents.Dequeue() : contents.Peek();
                return new HttpResponseMessage(status) { Content = new StringContent(content) };
            }
        }

        private sealed class StubFactory : IHttpClientFactory
        {
            private readonly HttpMessageHandler handler;
            public StubFactory(HttpMessageHandler handler) => this.handler = handler;
            public HttpClient CreateClient(string name) => new HttpClient(handler, disposeHandler: false);
        }

        private sealed class MyRow : YulsnReadDynamicTableEntity
        {
            public int? Points { get; set; }
        }

        private sealed class MyNewRow : YulsnCreateDynamicTableEntity
        {
            public int? Points { get; set; }
        }

        private const string rows = "/api/v2/42/DynamicTables/Name/Goals/Rows";

        private static (YulsnClient client, StubHandler handler) Client(HttpStatusCode status = HttpStatusCode.OK, params string[] contents)
        {
            StubHandler handler = new StubHandler(status, contents.Length == 0 ? new[] { rowJson } : contents);
            return (new YulsnClient(new StubFactory(handler), null) { AccountId = 42 }, handler);
        }

        [Fact]
        public async Task Gets_by_id_into_a_row_subclass()
        {
            (YulsnClient client, StubHandler handler) = Client();

            MyRow row = await client.GetDynamicTableRowByIdV2Async<MyRow>("Goals", 7);

            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal($"{rows}/7", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(7, row.Id);
            Assert.Equal("abc123", row.Secret);
            Assert.Equal(12, row.Points);
        }

        [Fact]
        public async Task Gets_by_secret_escaped_in_the_path_into_a_dictionary()
        {
            (YulsnClient client, StubHandler handler) = Client();

            Dictionary<string, object> row = await client.GetDynamicTableRowBySecretV2Async<Dictionary<string, object>>("Goals", "a/b c");

            Assert.Equal($"{rows}/Secret/a%2Fb%20c", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(12L, row["Points"]);
        }

        [Fact]
        public async Task Gets_by_external_id_escaped_in_the_query_string()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetDynamicTableRowByExternalIdV2Async<MyRow>("Goals", "1-a/b&c");
            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal($"{rows}/ExternalId", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?externalId=1-a%2Fb%26c", handler.Request.RequestUri.Query);

            await client.GetDynamicTableRowByExternalIdV2Async<MyRow>("Goals", 15);
            Assert.Equal("?externalId=15", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task Gets_a_page_by_last_id()
        {
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.OK, $"[{rowJson}]");

            List<MyRow> page = await client.GetDynamicTableRowsByLastIdV2Async<MyRow>("Goals", 5, 10);

            Assert.Equal(rows, handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?lastId=5&take=10", handler.Request.RequestUri.Query);
            Assert.Equal(7, Assert.Single(page).Id);
        }

        [Fact]
        public async Task Gets_all_rows_page_by_page_until_a_short_page()
        {
            string fullPage = "[" + string.Join(",", Enumerable.Range(1, 1000).Select(i => $"{{\"Id\":{i}}}")) + "]";
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.OK, fullPage, "[{\"Id\":1001}]");

            List<Dictionary<string, object>> all = await client.GetAllDynamicTableRowsV2Async<Dictionary<string, object>>("Goals");

            Assert.Equal(1001, all.Count);
            Assert.Equal(new[] { "?lastId=0&take=1000", "?lastId=1000&take=1000" }, handler.Requests.Select(o => o.RequestUri.Query));
        }

        [Fact]
        public async Task Searches_and_counts_with_a_post_body()
        {
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.OK, $"[{rowJson}]");
            YulsnSearchDynamicTableEntitiesDto search = new YulsnSearchDynamicTableEntitiesDto
            {
                Fields = new List<YulsnSearchFieldDto> { new YulsnSearchFieldDto { Field = "GoalId", Operator = YulsnFieldFilterOperator.Equal, Value = "3" } }
            };

            List<MyRow> found = await client.SearchDynamicTableRowsV2Async<MyRow>("Goals", search);

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal($"{rows}/Search", handler.Request.RequestUri.AbsolutePath);
            JToken filter = JObject.Parse(handler.RequestBody)["Fields"][0];
            Assert.Equal("GoalId", (string)filter["Field"]);
            Assert.Equal(1, (int)filter["Operator"]);
            Assert.Equal("3", (string)filter["Value"]);
            Assert.Single(found);

            (client, handler) = Client(HttpStatusCode.OK, "5");
            Assert.Equal(5, await client.CountDynamicTableRowsV2Async("Goals"));
            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal($"{rows}/Count", handler.Request.RequestUri.AbsolutePath);
            Assert.NotNull(handler.RequestBody);
        }

        [Fact]
        public async Task Creates_one_and_many()
        {
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.Created);

            MyRow created = await client.CreateDynamicTableRowV2Async<MyRow>("Goals", new MyNewRow { ExternalId = "ext", Points = 12 });

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal(rows, handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(12, (int)JObject.Parse(handler.RequestBody)["Points"]);
            Assert.Equal(7, created.Id);

            (client, handler) = Client(HttpStatusCode.OK, "{\"Inserted\":2}");
            int inserted = await client.CreateDynamicTableRowsV2Async("Goals", new[] { new MyNewRow { ExternalId = "a" }, new MyNewRow { ExternalId = "b" } });

            Assert.Equal($"{rows}/Bulk", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(2, JArray.Parse(handler.RequestBody).Count);
            Assert.Equal(2, inserted);
        }

        [Fact]
        public async Task Updates_with_patch_and_deletes()
        {
            (YulsnClient client, StubHandler handler) = Client();

            MyRow updated = await client.UpdateDynamicTableRowV2Async<MyRow>("Goals", 7, new Dictionary<string, object> { ["Points"] = 12, ["Name"] = null });

            Assert.Equal("PATCH", handler.Request.Method.Method);
            Assert.Equal($"{rows}/7", handler.Request.RequestUri.AbsolutePath);
            JObject body = JObject.Parse(handler.RequestBody);
            Assert.Equal(12, (int)body["Points"]);
            Assert.Equal(JTokenType.Null, body["Name"].Type);
            Assert.Equal(12, updated.Points);

            Assert.True(await client.DeleteDynamicTableRowV2Async("Goals", 7));
            Assert.Equal(HttpMethod.Delete, handler.Request.Method);
            Assert.Equal($"{rows}/7", handler.Request.RequestUri.AbsolutePath);
        }

        [Fact]
        public async Task A_table_name_is_escaped()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetDynamicTableRowByIdV2Async<MyRow>("a/b", 7);

            Assert.Equal("/api/v2/42/DynamicTables/Name/a%2Fb/Rows/7", handler.Request.RequestUri.AbsolutePath);
        }

        [Fact]
        public async Task An_unknown_row_or_table_is_null_or_false()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.NotFound, "");

            Assert.Null(await client.GetDynamicTableRowByIdV2Async<MyRow>("Goals", 7));
            Assert.Null(await client.GetDynamicTableRowBySecretV2Async<Dictionary<string, object>>("Goals", "nope"));
            Assert.Null(await client.GetDynamicTableRowByExternalIdV2Async<MyRow>("Goals", "nope"));
            Assert.Null(await client.UpdateDynamicTableRowV2Async<MyRow>("Goals", 7, new Dictionary<string, object> { ["Points"] = 1 }));
            Assert.Null(await client.GetAllDynamicTableRowsV2Async<MyRow>("Nosuch"));
            Assert.False(await client.DeleteDynamicTableRowV2Async("Goals", 7));
        }

        [Fact]
        public async Task A_rejected_write_throws_problem_details()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.Conflict, "{\"Status\":409,\"Detail\":\"Cannot save duplicate value 'ext'!\"}");

            ProblemDetails problem = await Assert.ThrowsAsync<ProblemDetails>(() => client.CreateDynamicTableRowV2Async<MyRow>("Goals", new MyNewRow { ExternalId = "ext" }));

            Assert.Equal(409, problem.Status);
        }
    }
}
