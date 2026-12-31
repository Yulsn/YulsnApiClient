using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using YulsnApiClient.Models.V2;

namespace YulsnApiClient.Client
{
    partial class YulsnClient
    {
        public Task<List<YulsnTriggerMessageResponse>> GetActiveTriggersAsync(YulsnMessageForm form) =>
            SendAsync<List<YulsnTriggerMessageResponse>>(HttpMethod.Get, $"api/v2/{AccountId}/Messages/{form}/Triggers/Active", nameof(SendSinglePushMessageAsync), YulsnApiVersion.V2);

        /// <summary>
        /// Returns the statistics of the email messages with a dispatch scheduled from <paramref name="scheduledFrom"/>
        /// up to, but not including, <paramref name="scheduledTo"/>: one item per message, with its sends, opens, clicks,
        /// bounces and complaints. Test dispatches are not counted. At least one of the two times is required.
        /// The times are times of the account's time zone, sent as they are: <see cref="DateTime.Kind"/> is ignored and
        /// nothing is converted.
        /// Permission: ReadEmail2Messages.
        /// </summary>
        /// <param name="scheduledFrom">The start of the period; no start when null.</param>
        /// <param name="scheduledTo">The end of the period, not included; no end when null.</param>
        /// <param name="type">Only campaigns or only triggers; both when null.</param>
        /// <exception cref="ArgumentException">Both <paramref name="scheduledFrom"/> and <paramref name="scheduledTo"/> are null.</exception>
        public Task<YulsnEmail2StatisticsResult> GetEmail2StatisticsAsync(DateTime? scheduledFrom, DateTime? scheduledTo = null, YulsnMessageType? type = null)
        {
            if (scheduledFrom == null && scheduledTo == null)
                throw new ArgumentException($"{nameof(scheduledFrom)} or {nameof(scheduledTo)} is required.");

            List<string> query = new List<string>();
            if (scheduledFrom != null)
                query.Add($"{nameof(scheduledFrom)}={formatLocal(scheduledFrom.Value)}");
            if (scheduledTo != null)
                query.Add($"{nameof(scheduledTo)}={formatLocal(scheduledTo.Value)}");
            if (type != null)
                query.Add($"{nameof(type)}={type}");

            return SendAsync<YulsnEmail2StatisticsResult>(HttpMethod.Get,
                $"api/v2/{AccountId}/Messages/Email/Statistics?{string.Join("&", query)}",
                YulsnApiVersion.V2);

            // Without an offset: the API reads the wall-clock time in the account's time zone.
            string formatLocal(DateTime time) => time.ToString("yyyy-MM-dd'T'HH':'mm':'ss.FFFFFFF", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Returns the statistics of tracked contents - rows of a dynamic table, recorded in emails with track_content:
        /// how many emails were sent with each, how many of those were opened and in how many its links were clicked,
        /// among the emails prepared from the day <paramref name="from"/> to the day <paramref name="to"/>, both
        /// included. The days are days of the account's time zone; only the date part of them is sent.
        /// Permission: ReadEmail2Messages.
        /// </summary>
        /// <param name="table">Name of the dynamic table whose rows are the tracked contents.</param>
        /// <param name="ids">Ids of the rows, at most 100 distinct ones.</param>
        /// <param name="from">The first day.</param>
        /// <param name="to">The last day; today in the account's time zone when null. Not before <paramref name="from"/>.</param>
        /// <param name="groupBy">Splits a row by the message it was sent in, by the day its dispatch was scheduled for,
        /// or by the value of the tag <paramref name="tagKey"/> the content had in the email. Without
        /// <see cref="YulsnEmail2ContentStatisticsGroupBy.Tag"/> the tags of the content are ignored.</param>
        /// <param name="tagKey">The tag key to group by. Required with <see cref="YulsnEmail2ContentStatisticsGroupBy.Tag"/>,
        /// and only allowed with it.</param>
        /// <returns>The statistics, null when there is no dynamic table of that name.</returns>
        /// <exception cref="ProblemDetails">The input is invalid (400): no table or ids, more than 100 ids,
        /// <paramref name="from"/> after <paramref name="to"/>, or <paramref name="tagKey"/> without
        /// <see cref="YulsnEmail2ContentStatisticsGroupBy.Tag"/> or the other way round.</exception>
        public Task<List<YulsnEmail2ContentStatistics>> GetEmail2ContentStatisticsAsync(string table, IEnumerable<int> ids, DateTime from,
            DateTime? to = null, YulsnEmail2ContentStatisticsGroupBy? groupBy = null, string tagKey = null)
        {
            List<string> query = new List<string>
            {
                $"{nameof(table)}={Uri.EscapeDataString(table ?? string.Empty)}"
            };
            query.AddRange((ids ?? Enumerable.Empty<int>()).Select(id => $"id={id}"));
            query.Add($"{nameof(from)}={from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
            if (to != null)
                query.Add($"{nameof(to)}={to.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
            if (groupBy != null)
                query.Add($"{nameof(groupBy)}={groupBy}");
            if (tagKey != null)
                query.Add($"{nameof(tagKey)}={Uri.EscapeDataString(tagKey)}");

            return SendAsync<List<YulsnEmail2ContentStatistics>>(HttpMethod.Get,
                $"api/v2/{AccountId}/Messages/Email/Statistics/Content?{string.Join("&", query)}",
                YulsnApiVersion.V2);
        }
    }
}
