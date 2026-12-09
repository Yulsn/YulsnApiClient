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
    /// The requests the client makes for dynamic table entities with an API version (v2 rows, and v1 unchanged), and how it reads the response. A stub handler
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

            MyRow row = await client.GetDynamicTableEntityByIdAsync<MyRow>("Goals", 7, YulsnApiVersion.V2);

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

            Dictionary<string, object> row = await client.GetDynamicTableEntityBySecretAsDictionaryAsync("Goals", "a/b c", YulsnApiVersion.V2);

            Assert.Equal($"{rows}/Secret/a%2Fb%20c", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(12L, row["Points"]);
        }

        [Fact]
        public async Task Gets_by_external_id_escaped_in_the_query_string()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetDynamicTableEntityByExternalIdAsync<MyRow>("Goals", "1-a/b&c", YulsnApiVersion.V2);
            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal($"{rows}/ExternalId", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?externalId=1-a%2Fb%26c", handler.Request.RequestUri.Query);

            await client.GetDynamicTableEntityByExternalIdAsync<MyRow>("Goals", 15, YulsnApiVersion.V2);
            Assert.Equal("?externalId=15", handler.Request.RequestUri.Query);
        }

        [Fact]
        public async Task Gets_a_page_by_last_id()
        {
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.OK, $"[{rowJson}]");

            List<MyRow> page = await client.GetDynamicTableEntitiesByLastIdAsync<MyRow>("Goals", 5, 10, YulsnApiVersion.V2);

            Assert.Equal(rows, handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?lastId=5&take=10", handler.Request.RequestUri.Query);
            Assert.Equal(7, Assert.Single(page).Id);
        }

        [Fact]
        public async Task Gets_all_rows_page_by_page_until_a_short_page()
        {
            string fullPage = "[" + string.Join(",", Enumerable.Range(1, 1000).Select(i => $"{{\"Id\":{i}}}")) + "]";
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.OK, fullPage, "[{\"Id\":1001}]");

            List<Dictionary<string, object>> all = await client.GetAllDynamicTableEntitiesAsDictionaryAsync("Goals", YulsnApiVersion.V2);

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

            List<MyRow> found = await client.SearchDynamicTableEntitiesAsync<MyRow>("Goals", search, YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal($"{rows}/Search", handler.Request.RequestUri.AbsolutePath);
            JToken filter = JObject.Parse(handler.RequestBody)["Fields"][0];
            Assert.Equal("GoalId", (string)filter["Field"]);
            Assert.Equal(1, (int)filter["Operator"]);
            Assert.Equal("3", (string)filter["Value"]);
            Assert.Single(found);

            (client, handler) = Client(HttpStatusCode.OK, "5");
            Assert.Equal(5, await client.CountDynamicTableEntitiesAsync("Goals", null, YulsnApiVersion.V2));
            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal($"{rows}/Count", handler.Request.RequestUri.AbsolutePath);
            Assert.NotNull(handler.RequestBody);
        }

        [Fact]
        public async Task Creates_one_and_many()
        {
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.Created);

            MyRow created = await client.CreateDynamicTableEntityAsync<MyRow, MyNewRow>("Goals", new MyNewRow { ExternalId = "ext", Points = 12 }, YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal(rows, handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(12, (int)JObject.Parse(handler.RequestBody)["Points"]);
            Assert.Equal(7, created.Id);

            (client, handler) = Client(HttpStatusCode.OK, "{\"Inserted\":2}");
            int inserted = await client.CreateDynamicTableEntitiesAsync("Goals", new List<MyNewRow> { new MyNewRow { ExternalId = "a" }, new MyNewRow { ExternalId = "b" } }, YulsnApiVersion.V2);

            Assert.Equal($"{rows}/Bulk", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(2, JArray.Parse(handler.RequestBody).Count);
            Assert.Equal(2, inserted);
        }

        [Fact]
        public async Task Updates_with_patch_and_deletes()
        {
            (YulsnClient client, StubHandler handler) = Client();

            MyRow updated = await client.UpdateDynamicTableEntityAsync<MyRow>("Goals", 7, new Dictionary<string, object> { ["Points"] = 12, ["Name"] = null }, YulsnApiVersion.V2);

            Assert.Equal("PATCH", handler.Request.Method.Method);
            Assert.Equal($"{rows}/7", handler.Request.RequestUri.AbsolutePath);
            JObject body = JObject.Parse(handler.RequestBody);
            Assert.Equal(12, (int)body["Points"]);
            Assert.Equal(JTokenType.Null, body["Name"].Type);
            Assert.Equal(12, updated.Points);

            Assert.True(await client.DeleteDynamicTableEntityAsync("Goals", 7, YulsnApiVersion.V2));
            Assert.Equal(HttpMethod.Delete, handler.Request.Method);
            Assert.Equal($"{rows}/7", handler.Request.RequestUri.AbsolutePath);
        }

        [Fact]
        public async Task A_table_name_is_escaped()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetDynamicTableEntityByIdAsync<MyRow>("a/b", 7, YulsnApiVersion.V2);

            Assert.Equal("/api/v2/42/DynamicTables/Name/a%2Fb/Rows/7", handler.Request.RequestUri.AbsolutePath);
        }

        [Fact]
        public async Task An_unknown_row_or_table_is_null_or_false()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.NotFound, "");

            Assert.Null(await client.GetDynamicTableEntityByIdAsync<MyRow>("Goals", 7, YulsnApiVersion.V2));
            Assert.Null(await client.GetDynamicTableEntityBySecretAsDictionaryAsync("Goals", "nope", YulsnApiVersion.V2));
            Assert.Null(await client.GetDynamicTableEntityByExternalIdAsync<MyRow>("Goals", "nope", YulsnApiVersion.V2));
            Assert.Null(await client.UpdateDynamicTableEntityAsync<MyRow>("Goals", 7, new Dictionary<string, object> { ["Points"] = 1 }, YulsnApiVersion.V2));
            Assert.Null(await client.GetAllDynamicTableEntitiesAsync<MyRow>("Nosuch", YulsnApiVersion.V2));
            Assert.False(await client.DeleteDynamicTableEntityAsync("Goals", 7, YulsnApiVersion.V2));
        }

        [Fact]
        public async Task A_rejected_write_throws_problem_details()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.Conflict, "{\"Status\":409,\"Detail\":\"Cannot save duplicate value 'ext'!\"}");

            ProblemDetails problem = await Assert.ThrowsAsync<ProblemDetails>(() => client.CreateDynamicTableEntityAsync<MyRow, MyNewRow>("Goals", new MyNewRow { ExternalId = "ext" }, YulsnApiVersion.V2));

            Assert.Equal(409, problem.Status);
        }

        [Fact]
        public async Task Without_a_version_or_with_v1_it_still_calls_v1()
        {
            (YulsnClient client, StubHandler handler) = Client();
            YulsnSearchDynamicTableEntitiesDto search = new YulsnSearchDynamicTableEntitiesDto { Fields = new List<YulsnSearchFieldDto>() };

            await client.GetDynamicTableEntityByIdAsync<MyRow>("Goals", 7);
            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v1/table/Goals/7", handler.Request.RequestUri.AbsolutePath);

            await client.GetDynamicTableEntityByIdAsync<MyRow>("Goals", 7, YulsnApiVersion.V1);
            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v1/table/Goals/7", handler.Request.RequestUri.AbsolutePath);

            await client.GetDynamicTableEntityByExternalIdAsDictionaryAsync("Goals", "ext", YulsnApiVersion.V1);
            Assert.Equal("/api/v1/table/Goals", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?externalId=ext", handler.Request.RequestUri.Query);

            (client, handler) = Client(HttpStatusCode.OK, $"[{rowJson}]");
            await client.SearchDynamicTableEntitiesAsync<MyRow>("Goals", search, YulsnApiVersion.V1);
            Assert.Equal("SEARCH", handler.Request.Method.Method);
            Assert.Equal("/api/v1/table/Goals", handler.Request.RequestUri.AbsolutePath);

            (client, handler) = Client(HttpStatusCode.OK, "5");
            Assert.Equal(5, await client.CountDynamicTableEntitiesAsync("Goals", search, YulsnApiVersion.V1));
            Assert.Equal("SEARCH", handler.Request.Method.Method);
            Assert.Equal("/api/v1/table/Goals/Count", handler.Request.RequestUri.AbsolutePath);
        }

        [Fact]
        public async Task V1_bulk_create_reads_the_count_from_the_message()
        {
            (YulsnClient client, StubHandler handler) = Client(HttpStatusCode.OK, "\"2 rows was inserted\"");

            int inserted = await client.CreateDynamicTableEntitiesAsync("Goals", new List<MyNewRow> { new MyNewRow { ExternalId = "a" }, new MyNewRow { ExternalId = "b" } }, YulsnApiVersion.V1);

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal("/api/v1/table/Goals/Bulk", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(2, inserted);

            (client, _) = Client(HttpStatusCode.OK, "\"something else\"");
            await Assert.ThrowsAsync<System.FormatException>(() => client.CreateDynamicTableEntitiesAsync("Goals", new List<Dictionary<string, object>>(), YulsnApiVersion.V1));
        }

        [Fact]
        public async Task V1_delete_is_true_or_false()
        {
            (YulsnClient client, StubHandler handler) = Client();

            Assert.True(await client.DeleteDynamicTableEntityAsync("Goals", 7, YulsnApiVersion.V1));
            Assert.Equal(HttpMethod.Delete, handler.Request.Method);
            Assert.Equal("/api/v1/table/Goals/7", handler.Request.RequestUri.AbsolutePath);

            (client, _) = Client(HttpStatusCode.NotFound, "");
            Assert.False(await client.DeleteDynamicTableEntityAsync("Goals", 7, YulsnApiVersion.V1));
        }
    }
}