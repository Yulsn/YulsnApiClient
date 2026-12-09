using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using YulsnApiClient.Models.V1;
using YulsnApiClient.Models.V2;

namespace YulsnApiClient.Client
{
    /// <summary>
    /// The rows of a dynamic table in v2: api/v2/{accountId}/DynamicTables/Name/{tableName}/Rows, the v2 version of
    /// the v1 table entity methods (<see cref="GetDynamicTableEntityByIdAsync{T}(string, int)"/> and the rest).
    /// A row is the same object as in v1: Id, Secret, Created, LastModified, ExternalId, Name and the table's dynamic
    /// fields. T is a <see cref="YulsnReadDynamicTableEntity"/> subclass with the fields you need, or
    /// <c>Dictionary&lt;string, object&gt;</c> for every field.
    /// Reads need the ReadDynamicTableRows permission on the key, writes WriteDynamicTableRows.
    /// A rejected request throws <see cref="ProblemDetails"/>: 400 for a bad value or filter, 409 for a duplicate
    /// ExternalId or unique value, 423 when the table has a converter for the write.
    /// </summary>
    partial class YulsnClient
    {
        private string rowsUrl(string tableName) =>
            $"api/v2/{AccountId}/DynamicTables/Name/{Uri.EscapeDataString(tableName ?? string.Empty)}/Rows";

        /// <summary>Gets the row with this id.</summary>
        /// <returns>The row, or null (default) when the table or the row is not found.</returns>
        public Task<T> GetDynamicTableRowByIdV2Async<T>(string tableName, int id) =>
            SendAsync<T>($"{rowsUrl(tableName)}/{id}", YulsnApiVersion.V2);

        /// <summary>Gets the row with this secret.</summary>
        /// <returns>The row, or null (default) when the table or the row is not found.</returns>
        public Task<T> GetDynamicTableRowBySecretV2Async<T>(string tableName, string secret) =>
            SendAsync<T>($"{rowsUrl(tableName)}/Secret/{Uri.EscapeDataString(secret ?? string.Empty)}", YulsnApiVersion.V2);

        /// <summary>Gets the row with this external id. It goes in the query string, so it may hold any character.</summary>
        /// <returns>The row, or null (default) when the table or the row is not found.</returns>
        public Task<T> GetDynamicTableRowByExternalIdV2Async<T>(string tableName, string externalId) =>
            SendAsync<T>($"{rowsUrl(tableName)}/ExternalId?externalId={Uri.EscapeDataString(externalId ?? string.Empty)}", YulsnApiVersion.V2);

        /// <summary>Gets the row with this external id. See <see cref="GetDynamicTableRowByExternalIdV2Async{T}(string, string)"/>.</summary>
        public Task<T> GetDynamicTableRowByExternalIdV2Async<T>(string tableName, int externalId) =>
            GetDynamicTableRowByExternalIdV2Async<T>(tableName, externalId.ToString(System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>Gets up to <paramref name="take"/> (1-1000) rows with an id above <paramref name="lastId"/>, by id.</summary>
        /// <returns>The rows; empty after the last one. Null (default) when the table is not found.</returns>
        public Task<List<T>> GetDynamicTableRowsByLastIdV2Async<T>(string tableName, int lastId = 0, int take = 1000) =>
            SendAsync<List<T>>($"{rowsUrl(tableName)}?lastId={lastId}&take={take}", YulsnApiVersion.V2);

        /// <summary>Gets every row of the table, 1000 at a time by id.</summary>
        /// <returns>The rows. Null (default) when the table is not found.</returns>
        public async Task<List<T>> GetAllDynamicTableRowsV2Async<T>(string tableName)
        {
            const int take = 1000;
            int lastId = 0;
            List<T> rows = new List<T>();
            JArray page;

            do
            {
                page = await SendAsync<JArray>($"{rowsUrl(tableName)}?lastId={lastId}&take={take}", YulsnApiVersion.V2).ConfigureAwait(false);

                if (page == null)
                    return rows.Count == 0 ? null : rows;

                rows.AddRange(page.Select(o => o.ToObject<T>()));

                if (page.Count > 0)
                    lastId = page.Max(o => (int)o["Id"]);
            } while (page.Count == take);

            return rows;
        }

        /// <summary>
        /// Gets up to 1000 rows, in no particular order, that match all the filters (at least one): Equal, NotEqual,
        /// MoreThan, MoreThanOrEqual, LessThan and LessThanOrEqual with a Value, Null and NotNull without one. In is
        /// not supported. Filter a large table on Id, Secret, ExternalId or a searchable or unique field.
        /// </summary>
        /// <returns>The rows. Null (default) when the table is not found.</returns>
        public Task<List<T>> SearchDynamicTableRowsV2Async<T>(string tableName, YulsnSearchDynamicTableEntitiesDto search) =>
            SendAsync<List<T>>(HttpMethod.Post, $"{rowsUrl(tableName)}/Search", search, YulsnApiVersion.V2);

        /// <summary>Counts the rows that match all the filters, or every row without filters.</summary>
        /// <returns>The count. 0 when the table is not found.</returns>
        public Task<int> CountDynamicTableRowsV2Async(string tableName, YulsnSearchDynamicTableEntitiesDto search = null) =>
            SendAsync<int>(HttpMethod.Post, $"{rowsUrl(tableName)}/Count", search ?? new YulsnSearchDynamicTableEntitiesDto(), YulsnApiVersion.V2);

        /// <summary>
        /// Creates a row from ExternalId, Name, Secret (generated when null, unless the table has secrets turned off)
        /// and the table's dynamic fields. Other fields, such as Id or Created, are ignored.
        /// </summary>
        /// <param name="row">A <see cref="YulsnCreateDynamicTableEntity"/> subclass, or a dictionary of field name to value.</param>
        /// <returns>The new row. Null (default) when the table is not found.</returns>
        public Task<T> CreateDynamicTableRowV2Async<T>(string tableName, object row) =>
            SendAsync<T>(HttpMethod.Post, rowsUrl(tableName), row, YulsnApiVersion.V2);

        /// <summary>
        /// Creates many rows in one statement. A row whose ExternalId is already in the table, or earlier in the
        /// list, is skipped.
        /// </summary>
        /// <param name="rows"><see cref="YulsnCreateDynamicTableEntity"/> subclasses, or dictionaries of field name to value.</param>
        /// <returns>The number of rows inserted. 0 when the table is not found.</returns>
        public async Task<int> CreateDynamicTableRowsV2Async<R>(string tableName, IEnumerable<R> rows) =>
            (await SendAsync<YulsnDynamicTableRowBulkResponse>(HttpMethod.Post, $"{rowsUrl(tableName)}/Bulk", rows, YulsnApiVersion.V2).ConfigureAwait(false))?.Inserted ?? 0;

        /// <summary>
        /// Updates the given fields of the row: ExternalId, Name and dynamic fields. Leave a field out to keep it,
        /// pass null to clear it. LastModified becomes now.
        /// </summary>
        /// <returns>The row as it is now, or null (default) when the table or the row is not found.</returns>
        public Task<T> UpdateDynamicTableRowV2Async<T>(string tableName, int id, Dictionary<string, object> fields) =>
            SendAsync<T>(patchMethod, $"{rowsUrl(tableName)}/{id}", fields, YulsnApiVersion.V2);

        /// <summary>Deletes the row.</summary>
        /// <returns>True when deleted, false when the table or the row is not found.</returns>
        public async Task<bool> DeleteDynamicTableRowV2Async(string tableName, int id) =>
            await SendAsync<string>(HttpMethod.Delete, $"{rowsUrl(tableName)}/{id}", YulsnApiVersion.V2).ConfigureAwait(false) != null;
    }
}
