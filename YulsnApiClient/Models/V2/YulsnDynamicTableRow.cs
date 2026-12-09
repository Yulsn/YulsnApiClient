namespace YulsnApiClient.Models.V2
{
    /// <summary>The answer of POST DynamicTables/Name/{tableName}/Rows/Bulk</summary>
    public class YulsnDynamicTableRowBulkResponse
    {
        /// <summary>The rows inserted. A row whose ExternalId was already in the table, or earlier in the list, is skipped.</summary>
        public int Inserted { get; set; }
    }
}
