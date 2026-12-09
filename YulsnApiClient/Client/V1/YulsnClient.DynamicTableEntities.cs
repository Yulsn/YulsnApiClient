using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using YulsnApiClient.Models.V1;
using YulsnApiClient.Models.V2;

namespace YulsnApiClient.Client
{
    partial class YulsnClient
    {
        /// <summary>
        /// Will return all {tableName} entity ids
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>        
        public Task<List<int>> GetAllDynamicTableEntityIdsAsync(string tableName) =>
            SendAsync<List<int>>($"api/v1/table/{tableName}");

        /// <summary>
        /// Will return {tableName} entity by id or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="id">Dynamic table entity id</param>
        public Task<T> GetDynamicTableEntityByIdAsync<T>(string tableName, int id) where T : YulsnReadDynamicTableEntity =>
            SendAsync<T>($"api/v1/table/{tableName}/{id}");

        /// <summary>
        /// Will return {tableName} entity by id or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="id">Dynamic table entity id</param>
        public Task<Dictionary<string, object>> GetDynamicTableEntityByIdAsDictionaryAsync(string tableName, int id) =>
            SendAsync<Dictionary<string, object>>($"api/v1/table/{tableName}/{id}");

        /// <summary>
        /// Will return {tableName} entity by secret or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="secret">Dynamic table entity secret</param>
        public Task<T> GetDynamicTableEntityBySecretAsync<T>(string tableName, string secret) where T : YulsnReadDynamicTableEntity =>
            SendAsync<T>($"api/v1/table/{tableName}?secret={secret}");

        /// <summary>
        /// Will return {tableName} entity by secret or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="secret">Dynamic table entity secret</param>
        public Task<Dictionary<string, object>> GetDynamicTableEntityBySecretAsDictionaryAsync(string tableName, string secret) =>
            SendAsync<Dictionary<string, object>>($"api/v1/table/{tableName}?secret={secret}");

        /// <summary>
        /// Will return {tableName} entity by external id or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="externalId">Dynamic table entity externalId</param>        
        public Task<T> GetDynamicTableEntityByExternalIdAsync<T>(string tableName, int externalId) where T : YulsnReadDynamicTableEntity =>
            GetDynamicTableEntityByExternalIdAsync<T>(tableName, externalId.ToString());

        /// <summary>
        /// Will return {tableName} entity by external id or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="externalId">Dynamic table entity externalId</param>        
        public Task<T> GetDynamicTableEntityByExternalIdAsync<T>(string tableName, string externalId) where T : YulsnReadDynamicTableEntity =>
            SendAsync<T>($"api/v1/table/{tableName}?externalId={externalId}");

        /// <summary>
        /// Will return {tableName} entity by external id or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="externalId">Dynamic table entity externalId</param>        
        public Task<Dictionary<string, object>> GetDynamicTableEntityByExternalIdAsDictionaryAsync(string tableName, int externalId) =>
            GetDynamicTableEntityByExternalIdAsDictionaryAsync(tableName, externalId.ToString());

        /// <summary>
        /// Will return {tableName} entity by external id or null if not exists
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="externalId">Dynamic table entity externalId</param>        
        public Task<Dictionary<string, object>> GetDynamicTableEntityByExternalIdAsDictionaryAsync(string tableName, string externalId) =>
            SendAsync<Dictionary<string, object>>($"api/v1/table/{tableName}?externalId={externalId}");

        /// <summary>
        /// Will return {tableName} entities with id higher than provided lastId up to limit (take)
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="lastId">Last {tableName} entity id</param>
        /// <param name="take">Number of dynamic table entities to return. Max is the default value</param>        
        public Task<List<T>> GetDynamicTableEntitiesByLastIdAsync<T>(string tableName, int lastId, int take = 1000) where T : YulsnReadDynamicTableEntity =>
            SendAsync<List<T>>($"api/v1/table/{tableName}?lastId={lastId}&take={take}");

        /// <summary>
        /// Will return {tableName} entities with id higher than provided lastId up to limit (take)
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="lastId">Last {tableName} entity id</param>
        /// <param name="take">Number of dynamic table entities to return. Max is the default value</param>        
        public Task<List<Dictionary<string, object>>> GetDynamicTableEntitiesByLastIdAsDictionaryAsync(string tableName, int lastId, int take = 1000) =>
            SendAsync<List<Dictionary<string, object>>>($"api/v1/table/{tableName}?lastId={lastId}&take={take}");

        public Task<List<T>> SearchDynamicTableEntitiesAsync<T>(string tableName, YulsnSearchDynamicTableEntitiesDto yulsnSearchDynamicTableEntitiesDto) where T : YulsnReadDynamicTableEntity =>
            SendAsync<List<T>>(new HttpMethod("SEARCH"), $"api/v1/table/{tableName}", yulsnSearchDynamicTableEntitiesDto);

        public Task<List<Dictionary<string, object>>> SearchDynamicTableEntitiesAsDictionaryAsync(string tableName, YulsnSearchDynamicTableEntitiesDto yulsnSearchDynamicTableEntitiesDto) =>
            SendAsync<List<Dictionary<string, object>>>(new HttpMethod("SEARCH"), $"api/v1/table/{tableName}", yulsnSearchDynamicTableEntitiesDto);

        public Task<int> CountDynamicTableEntitiesAsync(string tableName, YulsnSearchDynamicTableEntitiesDto yulsnSearchDynamicTableEntitiesDto) =>
            SendAsync<int>(new HttpMethod("SEARCH"), $"api/v1/table/{tableName}/Count", yulsnSearchDynamicTableEntitiesDto);

        /// <summary>
        /// Will return all {tableName} entities, paging through with lastId until exhausted
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        public async Task<List<T>> GetAllDynamicTableEntitiesAsync<T>(string tableName) where T : YulsnReadDynamicTableEntity
        {
            int lastId = 0;
            int take = 1000;

            List<T> retVal = new List<T>();
            List<T> result;

            do
            {
                result = await GetDynamicTableEntitiesByLastIdAsync<T>(tableName, lastId, take).ConfigureAwait(false);

                retVal.AddRange(result);

                if (result.Count > 0)
                    lastId = result.Max(o => o.Id);

            } while (result.Count == take);

            return retVal;
        }

        /// <summary>
        /// Will return all {tableName} entities as dictionaries, paging through with lastId until exhausted
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        public async Task<List<Dictionary<string, object>>> GetAllDynamicTableEntitiesAsDictionaryAsync(string tableName)
        {
            int lastId = 0;
            int take = 1000;

            List<Dictionary<string, object>> retVal = new List<Dictionary<string, object>>();
            List<Dictionary<string, object>> result;

            do
            {
                result = await GetDynamicTableEntitiesByLastIdAsDictionaryAsync(tableName, lastId, take).ConfigureAwait(false);

                retVal.AddRange(result);

                if (result.Count > 0)
                    lastId = result.Max(o => Convert.ToInt32(o["Id"]));

            } while (result.Count == take);

            return retVal;
        }

        /// <summary>
        /// Will return all {tableName} entity externalIds
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        public async Task<List<string>> GetAllDynamicTableEntityExternalIdsAsync(string tableName)
        {
            int lastId = 0;
            int take = 1000;

            List<string> retVal = new List<string>();
            List<YulsnReadDynamicTableEntity> result = null;

            do
            {
                result = await GetDynamicTableEntitiesByLastIdAsync<YulsnReadDynamicTableEntity>(tableName, lastId, take).ConfigureAwait(false);

                retVal.AddRange(result.Select(o => o.ExternalId));

                if (result.Count > 0)
                    lastId = result.Max(o => o.Id);

            } while (result.Count == take);

            return retVal;
        }

        /// <summary>
        /// Update {tableName} entity - only provided fields will be changed
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="id">Dynamic table entity id</param>
        /// <param name="updateFields">Dynamic table entity fields with new values that should be updated.</param>
        /// <returns></returns>
        public Task<T> UpdateDynamicTableEntityAsync<T>(string tableName, int id, Dictionary<string, object> updateFields) where T : YulsnReadDynamicTableEntity =>
            SendAsync<T>(new HttpMethod("PATCH"), $"api/v1/table/{tableName}/{id}", updateFields);

        /// <summary>
        /// Create {tableName} entity
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>        
        /// <param name="newEntity">Dynamic table entity to be inserted</param>
        /// <returns>The inserted entity added id, secret, created and last modified</returns>
        public Task<T> CreateDynamicTableEntityAsync<T, R>(string tableName, R newEntity) where T : YulsnReadDynamicTableEntity where R : YulsnCreateDynamicTableEntity =>
            SendAsync<T>(HttpMethod.Post, $"api/v1/table/{tableName}", newEntity);

        /// <summary>
        /// Create {tableName} entities
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>        
        /// <param name="newEntities">Dynamic table entites to be inserted</param>
        /// <returns>The inserted entity added id, secret, created and last modified</returns>
        public Task CreateDynamicTableEntitiesAsync<T>(string tableName, List<T> newEntities) where T : YulsnCreateDynamicTableEntity =>
            SendAsync<object>(HttpMethod.Post, $"api/v1/table/{tableName}/Bulk", newEntities);

        public Task CreateDynamicTableEntitiesAsync(string tableName, List<Dictionary<string, object>> newEntities) =>
            SendAsync<object>(HttpMethod.Post, $"api/v1/table/{tableName}/Bulk", newEntities);

        /// <summary>
        /// Will delete {tableName} entity by id
        /// </summary>
        /// <param name="tableName">Dynamic table name</param>
        /// <param name="id">Dynamic table entity id</param>
        public Task DeleteDynamicTableEntityAsync(string tableName, int id) =>
            SendAsync<object>(HttpMethod.Delete, $"api/v1/table/{tableName}/{id}");

        // The same calls with a per-call API version. Without the argument a call goes to v1, as it always has.
        // With YulsnApiVersion.V2 it goes to api/v2/{AccountId}/DynamicTables/Name/{tableName}/Rows (AccountId must be
        // set), reads and writes the same row object (Id, Secret, Created, LastModified, ExternalId, Name and the
        // table's dynamic fields) and needs ReadDynamicTableRows / WriteDynamicTableRows on the key. A rejected v2
        // request throws ProblemDetails instead of YulsnRequestException: 400 for a bad value or filter, 409 for a
        // duplicate ExternalId or unique value, 423 when the table has a converter for the write.

        /// <summary>Gets the {tableName} entity with this id from v1 or v2.</summary>
        /// <returns>The entity, or null (default) when the table or the entity is not found.</returns>
        public Task<T> GetDynamicTableEntityByIdAsync<T>(string tableName, int id, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<T>($"{rowsV2Url(tableName)}/{id}", YulsnApiVersion.V2) : GetDynamicTableEntityByIdAsync<T>(tableName, id);

        /// <summary>Gets the {tableName} entity with this id from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, object>> GetDynamicTableEntityByIdAsDictionaryAsync(string tableName, int id, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<Dictionary<string, object>>($"{rowsV2Url(tableName)}/{id}", YulsnApiVersion.V2) : GetDynamicTableEntityByIdAsDictionaryAsync(tableName, id);

        /// <summary>Gets the {tableName} entity with this secret from v1 or v2.</summary>
        /// <returns>The entity, or null (default) when the table or the entity is not found.</returns>
        public Task<T> GetDynamicTableEntityBySecretAsync<T>(string tableName, string secret, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<T>(rowBySecretV2Url(tableName, secret), YulsnApiVersion.V2) : GetDynamicTableEntityBySecretAsync<T>(tableName, secret);

        /// <summary>Gets the {tableName} entity with this secret from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, object>> GetDynamicTableEntityBySecretAsDictionaryAsync(string tableName, string secret, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<Dictionary<string, object>>(rowBySecretV2Url(tableName, secret), YulsnApiVersion.V2) : GetDynamicTableEntityBySecretAsDictionaryAsync(tableName, secret);

        /// <summary>Gets the {tableName} entity with this external id from v1 or v2.</summary>
        /// <returns>The entity, or null (default) when the table or the entity is not found.</returns>
        public Task<T> GetDynamicTableEntityByExternalIdAsync<T>(string tableName, int externalId, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            GetDynamicTableEntityByExternalIdAsync<T>(tableName, externalId.ToString(CultureInfo.InvariantCulture), apiVersion);

        /// <summary>
        /// Gets the {tableName} entity with this external id from v1 or v2. On v2 it is escaped in the query string,
        /// so it may hold any character.
        /// </summary>
        /// <returns>The entity, or null (default) when the table or the entity is not found.</returns>
        public Task<T> GetDynamicTableEntityByExternalIdAsync<T>(string tableName, string externalId, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<T>(rowByExternalIdV2Url(tableName, externalId), YulsnApiVersion.V2) : GetDynamicTableEntityByExternalIdAsync<T>(tableName, externalId);

        /// <summary>Gets the {tableName} entity with this external id from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, object>> GetDynamicTableEntityByExternalIdAsDictionaryAsync(string tableName, int externalId, YulsnApiVersion apiVersion) =>
            GetDynamicTableEntityByExternalIdAsDictionaryAsync(tableName, externalId.ToString(CultureInfo.InvariantCulture), apiVersion);

        /// <summary>Gets the {tableName} entity with this external id from v1 or v2, as a dictionary of field name to value.</summary>
        public Task<Dictionary<string, object>> GetDynamicTableEntityByExternalIdAsDictionaryAsync(string tableName, string externalId, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<Dictionary<string, object>>(rowByExternalIdV2Url(tableName, externalId), YulsnApiVersion.V2) : GetDynamicTableEntityByExternalIdAsDictionaryAsync(tableName, externalId);

        /// <summary>Gets up to <paramref name="take"/> (1-1000) {tableName} entities with an id above <paramref name="lastId"/>, by id, from v1 or v2.</summary>
        /// <returns>The entities; empty after the last one. On v2 null (default) when the table is not found.</returns>
        public Task<List<T>> GetDynamicTableEntitiesByLastIdAsync<T>(string tableName, int lastId, int take, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<List<T>>(rowsByLastIdV2Url(tableName, lastId, take), YulsnApiVersion.V2) : GetDynamicTableEntitiesByLastIdAsync<T>(tableName, lastId, take);

        /// <summary>Gets a page of {tableName} entities from v1 or v2, as dictionaries of field name to value.</summary>
        public Task<List<Dictionary<string, object>>> GetDynamicTableEntitiesByLastIdAsDictionaryAsync(string tableName, int lastId, int take, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? SendAsync<List<Dictionary<string, object>>>(rowsByLastIdV2Url(tableName, lastId, take), YulsnApiVersion.V2) : GetDynamicTableEntitiesByLastIdAsDictionaryAsync(tableName, lastId, take);

        /// <summary>Gets every {tableName} entity from v1 or v2, 1000 at a time by id.</summary>
        /// <returns>The entities. On v2 null (default) when the table is not found.</returns>
        public Task<List<T>> GetAllDynamicTableEntitiesAsync<T>(string tableName, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2 ? allRowsV2Async<T>(tableName) : GetAllDynamicTableEntitiesAsync<T>(tableName);

        /// <summary>Gets every {tableName} entity from v1 or v2, as dictionaries of field name to value.</summary>
        public Task<List<Dictionary<string, object>>> GetAllDynamicTableEntitiesAsDictionaryAsync(string tableName, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2 ? allRowsV2Async<Dictionary<string, object>>(tableName) : GetAllDynamicTableEntitiesAsDictionaryAsync(tableName);

        /// <summary>
        /// Gets the {tableName} entities that match all the filters from v1 or v2. On v2: at most 1000, in no particular
        /// order, at least one filter, and no In operator; filter a large table on Id, Secret, ExternalId or a
        /// searchable or unique field.
        /// </summary>
        /// <returns>The entities. On v2 null (default) when the table is not found.</returns>
        public Task<List<T>> SearchDynamicTableEntitiesAsync<T>(string tableName, YulsnSearchDynamicTableEntitiesDto yulsnSearchDynamicTableEntitiesDto, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2
                ? SendAsync<List<T>>(HttpMethod.Post, $"{rowsV2Url(tableName)}/Search", yulsnSearchDynamicTableEntitiesDto, YulsnApiVersion.V2)
                : SearchDynamicTableEntitiesAsync<T>(tableName, yulsnSearchDynamicTableEntitiesDto);

        /// <summary>Searches {tableName} entities on v1 or v2, as dictionaries of field name to value.</summary>
        public Task<List<Dictionary<string, object>>> SearchDynamicTableEntitiesAsDictionaryAsync(string tableName, YulsnSearchDynamicTableEntitiesDto yulsnSearchDynamicTableEntitiesDto, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2
                ? SendAsync<List<Dictionary<string, object>>>(HttpMethod.Post, $"{rowsV2Url(tableName)}/Search", yulsnSearchDynamicTableEntitiesDto, YulsnApiVersion.V2)
                : SearchDynamicTableEntitiesAsDictionaryAsync(tableName, yulsnSearchDynamicTableEntitiesDto);

        /// <summary>Counts the {tableName} entities that match all the filters on v1 or v2. On v2 null counts every entity.</summary>
        /// <returns>The count. On v2 0 when the table is not found.</returns>
        public Task<int> CountDynamicTableEntitiesAsync(string tableName, YulsnSearchDynamicTableEntitiesDto yulsnSearchDynamicTableEntitiesDto, YulsnApiVersion apiVersion) =>
            apiVersion == YulsnApiVersion.V2
                ? SendAsync<int>(HttpMethod.Post, $"{rowsV2Url(tableName)}/Count", yulsnSearchDynamicTableEntitiesDto ?? new YulsnSearchDynamicTableEntitiesDto(), YulsnApiVersion.V2)
                : CountDynamicTableEntitiesAsync(tableName, yulsnSearchDynamicTableEntitiesDto);

        /// <summary>
        /// Updates the given fields of the {tableName} entity on v1 or v2: ExternalId, Name and dynamic fields. Leave a
        /// field out to keep it, pass null to clear it.
        /// </summary>
        /// <returns>The entity as it is now, or null (default) when the table or the entity is not found.</returns>
        public Task<T> UpdateDynamicTableEntityAsync<T>(string tableName, int id, Dictionary<string, object> updateFields, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2
                ? SendAsync<T>(new HttpMethod("PATCH"), $"{rowsV2Url(tableName)}/{id}", updateFields, YulsnApiVersion.V2)
                : UpdateDynamicTableEntityAsync<T>(tableName, id, updateFields);

        /// <summary>
        /// Creates a {tableName} entity on v1 or v2 from ExternalId, Name, Secret (generated when null, unless the
        /// table has secrets turned off) and the table's dynamic fields.
        /// </summary>
        /// <returns>The new entity with id, secret, created and last modified. On v2 null (default) when the table is not found.</returns>
        public Task<T> CreateDynamicTableEntityAsync<T, R>(string tableName, R newEntity, YulsnApiVersion apiVersion) where T : YulsnReadDynamicTableEntity where R : YulsnCreateDynamicTableEntity =>
            apiVersion == YulsnApiVersion.V2
                ? SendAsync<T>(HttpMethod.Post, rowsV2Url(tableName), newEntity, YulsnApiVersion.V2)
                : CreateDynamicTableEntityAsync<T, R>(tableName, newEntity);

        /// <summary>
        /// Creates many {tableName} entities in one request on v1 or v2. On v2 an entity whose ExternalId is already in
        /// the table, or earlier in the list, is skipped.
        /// </summary>
        /// <returns>The number of entities inserted. On v2 0 when the table is not found.</returns>
        public Task<int> CreateDynamicTableEntitiesAsync<T>(string tableName, List<T> newEntities, YulsnApiVersion apiVersion) where T : YulsnCreateDynamicTableEntity =>
            createRowsAsync(tableName, newEntities, apiVersion);

        /// <summary>Creates many {tableName} entities, given as dictionaries of field name to value, on v1 or v2.</summary>
        /// <returns>The number of entities inserted. On v2 0 when the table is not found.</returns>
        public Task<int> CreateDynamicTableEntitiesAsync(string tableName, List<Dictionary<string, object>> newEntities, YulsnApiVersion apiVersion) =>
            createRowsAsync(tableName, newEntities, apiVersion);

        /// <summary>Deletes the {tableName} entity on v1 or v2.</summary>
        /// <returns>True when deleted, false when the table or the entity is not found.</returns>
        public async Task<bool> DeleteDynamicTableEntityAsync(string tableName, int id, YulsnApiVersion apiVersion) =>
            await SendAsync<string>(HttpMethod.Delete,
                apiVersion == YulsnApiVersion.V2 ? $"{rowsV2Url(tableName)}/{id}" : $"api/v1/table/{tableName}/{id}",
                apiVersion).ConfigureAwait(false) != null;

        private string rowsV2Url(string tableName) =>
            $"api/v2/{AccountId}/DynamicTables/Name/{Uri.EscapeDataString(tableName ?? string.Empty)}/Rows";

        private string rowBySecretV2Url(string tableName, string secret) =>
            $"{rowsV2Url(tableName)}/Secret/{Uri.EscapeDataString(secret ?? string.Empty)}";

        private string rowByExternalIdV2Url(string tableName, string externalId) =>
            $"{rowsV2Url(tableName)}/ExternalId?externalId={Uri.EscapeDataString(externalId ?? string.Empty)}";

        private string rowsByLastIdV2Url(string tableName, int lastId, int take) =>
            $"{rowsV2Url(tableName)}?lastId={lastId}&take={take}";

        private async Task<List<T>> allRowsV2Async<T>(string tableName)
        {
            const int take = 1000;
            int lastId = 0;
            List<T> rows = new List<T>();
            JArray page;

            do
            {
                page = await SendAsync<JArray>(rowsByLastIdV2Url(tableName, lastId, take), YulsnApiVersion.V2).ConfigureAwait(false);

                if (page == null)
                    return rows.Count == 0 ? null : rows;

                rows.AddRange(page.Select(o => o.ToObject<T>()));

                if (page.Count > 0)
                    lastId = page.Max(o => (int)o["Id"]);
            } while (page.Count == take);

            return rows;
        }

        /// <summary>
        /// v2 answers {"Inserted": n}. v1 answers the JSON string "n rows was inserted", so the count is read from
        /// that text; an answer that does not start with a number throws rather than pass for 0 rows inserted.
        /// </summary>
        private async Task<int> createRowsAsync(string tableName, object rows, YulsnApiVersion apiVersion)
        {
            if (apiVersion == YulsnApiVersion.V2)
                return (await SendAsync<YulsnDynamicTableRowBulkResponse>(HttpMethod.Post, $"{rowsV2Url(tableName)}/Bulk", rows, YulsnApiVersion.V2).ConfigureAwait(false))?.Inserted ?? 0;

            string message = await SendAsync<string>(HttpMethod.Post, $"api/v1/table/{tableName}/Bulk", rows).ConfigureAwait(false);
            message = message == null ? null : JsonConvert.DeserializeObject<string>(message);
            string count = new string((message ?? string.Empty).TakeWhile(char.IsDigit).ToArray());

            if (!int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out int inserted))
                throw new FormatException($"The v1 bulk insert into {tableName} answered \"{message}\", not \"n rows was inserted\".");

            return inserted;
        }
    }
}