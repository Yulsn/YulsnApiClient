namespace YulsnApiClient.Models.V2
{
    /// <summary>
    /// What happened to one tracked content - a row of a dynamic table, recorded in emails with track_content - in the
    /// emails of a period, or in a part of them when the statistics are grouped.
    /// </summary>
    public class YulsnEmail2ContentStatistics
    {
        /// <summary>Id of the row in the dynamic table.</summary>
        public int Id { get; set; }

        /// <summary>The message the emails were sent with. Only with <see cref="YulsnEmail2ContentStatisticsGroupBy.MessageId"/>,
        /// null otherwise.</summary>
        public int? MessageId { get; set; }

        /// <summary>The day, yyyy-MM-dd in the account's time zone, the dispatch of the emails was scheduled for. Only
        /// with <see cref="YulsnEmail2ContentStatisticsGroupBy.Date"/>, null otherwise.</summary>
        public string Date { get; set; }

        /// <summary>The tag key the emails were grouped by, as given in tagKey. Only with
        /// <see cref="YulsnEmail2ContentStatisticsGroupBy.Tag"/>, null otherwise.</summary>
        public string TagKey { get; set; }

        /// <summary>The value of that tag the content had in the emails. Only with
        /// <see cref="YulsnEmail2ContentStatisticsGroupBy.Tag"/>, null otherwise.</summary>
        public string TagValue { get; set; }

        /// <summary>Emails with the content that were handed to the SMTP layer. An email counts once, also when it holds
        /// the content more than once or with different tags; grouped by tag, once for every value of the key the content
        /// had in it, and not for an occurrence without one. Test dispatches and emails sent without tracking are not
        /// counted.</summary>
        public int Sent { get; set; }

        /// <summary>Emails among them that were opened. A privacy open (like Apple Mail Privacy Protection) does not
        /// count, and an email that bounced or was complained about after it was opened no longer does.</summary>
        public int UniqueOpens { get; set; }

        /// <summary>Emails in which a link of the content was clicked at least once.</summary>
        public int UniqueClicks { get; set; }
    }

    /// <summary>
    /// How the statistics of a tracked content are split. Sent by name; the values match Loyaltii's
    /// <c>Email2ContentStatisticsGroupBy</c>.
    /// </summary>
    public enum YulsnEmail2ContentStatisticsGroupBy
    {
        /// <summary>By the message the content was sent in.</summary>
        MessageId = 1,
        /// <summary>By the day, in the account's time zone, the dispatch was scheduled for.</summary>
        Date,
        /// <summary>By the value of the tag tagKey the content had in the email. Content without a tag of the key is
        /// not counted.</summary>
        Tag
    }
}
