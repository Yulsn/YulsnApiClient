using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using YulsnApiClient.Client;
using YulsnApiClient.Models.V1;

namespace YulsnApiClient.Test.Tests
{
    /// <summary>
    /// The requests the client makes for the contact reads with an API version (by id, secret, email and phone), and how it reads the
    /// response. A stub handler answers instead of the API, so no API call.
    /// </summary>
    public class ContactV2ContractTests
    {
        private const string contactJson = "{\"Id\":7,\"Secret\":\"abc123\",\"Email\":null,\"Version\":\"AAAAAAAB9xQ=\",\"MemberLevel\":\"Gold\"}";

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode status;
            private readonly string content;
            public HttpRequestMessage Request { get; private set; }
            public string RequestBody { get; private set; }

            public StubHandler(HttpStatusCode status, string content)
            {
                this.status = status;
                this.content = content;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Request = request;
                RequestBody = request.Content == null ? null : await request.Content.ReadAsStringAsync();
                return new HttpResponseMessage(status) { Content = new StringContent(content) };
            }
        }

        private sealed class StubFactory : IHttpClientFactory
        {
            private readonly HttpMessageHandler handler;
            public StubFactory(HttpMessageHandler handler) => this.handler = handler;
            public HttpClient CreateClient(string name) => new HttpClient(handler, disposeHandler: false);
        }

        private sealed class MyContact : YulsnContact
        {
            public string Secret { get; set; }
            public string MemberLevel { get; set; }
        }

        private static (YulsnClient client, StubHandler handler) Client(HttpStatusCode status = HttpStatusCode.OK, string content = contactJson)
        {
            StubHandler handler = new StubHandler(status, content);
            return (new YulsnClient(new StubFactory(handler), null) { AccountId = 42 }, handler);
        }

        [Fact]
        public async Task Gets_by_id_into_a_contact_subclass()
        {
            (YulsnClient client, StubHandler handler) = Client();

            MyContact contact = await client.GetContactByIdAsync<MyContact>(7, YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v2/42/Contacts/7", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal(7, contact.Id);
            Assert.Equal("abc123", contact.Secret);
            Assert.Equal("Gold", contact.MemberLevel);
        }

        [Fact]
        public async Task Gets_by_secret_escaped_in_the_path_into_a_dictionary()
        {
            (YulsnClient client, StubHandler handler) = Client();

            Dictionary<string, object> contact = await client.GetContactAsDictionaryBySecretAsync<object>("a/b c", YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v2/42/Contacts/Secret/a%2Fb%20c", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("Gold", contact["MemberLevel"]);
            Assert.Null(contact["Email"]);
        }

        [Fact]
        public async Task Gets_by_email_in_a_post_body_not_the_url()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetContactByEmailAsync<MyContact>("someone@example.com", YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal("/api/v2/42/Contacts/Email/Lookup", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("", handler.Request.RequestUri.Query);
            Assert.Equal("someone@example.com", (string)JObject.Parse(handler.RequestBody)["Email"]);
        }

        [Fact]
        public async Task Gets_by_phone_in_a_post_body_not_the_url()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetContactByPhoneAsync<MyContact>("12345678", YulsnApiVersion.V2);

            Assert.Equal(HttpMethod.Post, handler.Request.Method);
            Assert.Equal("/api/v2/42/Contacts/Phone/Lookup", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("", handler.Request.RequestUri.Query);
            Assert.Equal("12345678", (string)JObject.Parse(handler.RequestBody)["Phone"]);
        }

        [Fact]
        public async Task An_unknown_contact_is_null()
        {
            (YulsnClient client, _) = Client(HttpStatusCode.NotFound, "");

            Assert.Null(await client.GetContactByIdAsync<MyContact>(7, YulsnApiVersion.V2));
            Assert.Null(await client.GetContactAsDictionaryBySecretAsync<object>("nope", YulsnApiVersion.V2));
            Assert.Null(await client.GetContactByEmailAsync<MyContact>("nobody@example.com", YulsnApiVersion.V2));
            Assert.Null(await client.GetContactByPhoneAsync<MyContact>("00000000", YulsnApiVersion.V2));
        }

        [Fact]
        public async Task Without_a_version_or_with_v1_it_still_calls_v1()
        {
            (YulsnClient client, StubHandler handler) = Client();

            await client.GetContactByIdAsync<MyContact>(7);
            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v1/Contacts/7", handler.Request.RequestUri.AbsolutePath);

            await client.GetContactByIdAsync<MyContact>(7, YulsnApiVersion.V1);
            Assert.Equal("/api/v1/Contacts/7", handler.Request.RequestUri.AbsolutePath);

            await client.GetContactByEmailAsync<MyContact>("someone@example.com", YulsnApiVersion.V1);
            Assert.Equal(HttpMethod.Get, handler.Request.Method);
            Assert.Equal("/api/v1/Contacts", handler.Request.RequestUri.AbsolutePath);
            Assert.Equal("?email=someone%40example.com", handler.Request.RequestUri.Query);

            await client.GetContactBySecretAsync<MyContact>("abc123", null);
            Assert.Equal("?secret=abc123", handler.Request.RequestUri.Query);
        }
    }
}