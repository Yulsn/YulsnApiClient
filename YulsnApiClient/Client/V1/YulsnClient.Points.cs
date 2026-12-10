using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using YulsnApiClient.Models.V1;

namespace YulsnApiClient.Client
{
    partial class YulsnClient
    {
        public Task<YulsnReadPointDto> GetPointAsync(int pointId) =>
            SendAsync<YulsnReadPointDto>($"api/v1/Points/{pointId}");

        public Task<List<YulsnReadPointSumDto>> GetPointSumsAsync(int contactId, string type = null) =>
            SendAsync<List<YulsnReadPointSumDto>>($"api/v1/Points/Sums?contactId={contactId + (type != null ? $"&type={type}" : "")}");

        /// <summary>
        /// Gets the point sums of a contact from v1 or v2: one per point type, or only <paramref name="type"/> when it is
        /// set. Without the argument the call goes to v1, as it always has. With YulsnApiVersion.V2 it goes to
        /// api/v2/{AccountId}/Points/Sums (AccountId must be set), returns the same fields ordered by type, needs the
        /// ReadPoints permission, and a rejected request (a type that is not one of the account's point types) throws
        /// ProblemDetails instead of YulsnRequestException.
        /// </summary>
        /// <returns>The sums, empty when the contact has no points (of the type). On v2 null when there is no contact
        /// with the id; v1 answers that with a 400.</returns>
        public Task<List<YulsnReadPointSumDto>> GetPointSumsAsync(int contactId, string type, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2
                ? SendAsync<List<YulsnReadPointSumDto>>($"api/v2/{AccountId}/Points/Sums?contactId={contactId}{(type != null ? $"&type={Uri.EscapeDataString(type)}" : "")}", YulsnApiVersion.V2)
                : GetPointSumsAsync(contactId, type);

        public Task CancelPointAsync(int pointId) =>
            SendAsync<object>(HttpMethod.Post, $"api/v1/Points/{pointId}/Cancel");

        public Task<YulsnReadPointDto> CreatePointAsync<T>(T yulsnCreatePointDto) where T : YulsnCreatePointDto =>
            SendAsync<YulsnReadPointDto>(HttpMethod.Post, "api/v1/Points", yulsnCreatePointDto);
    }
}