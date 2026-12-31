using System.Collections.Generic;

namespace YulsnApiClient.Models.V2
{
    /// <summary>The statistics of the email messages with a dispatch in the requested period.</summary>
    public class YulsnEmail2StatisticsResult
    {
        /// <summary>One item per message.</summary>
        public List<YulsnEmail2StatisticsItem> Items { get; set; }
    }

    /// <summary>The statistics of one email message.</summary>
    public class YulsnEmail2StatisticsItem
    {
        /// <summary>Id of the message.</summary>
        public int? MessageId { get; set; }

        /// <summary>Name of the message.</summary>
        public string Name { get; set; }

        /// <summary>Whether the message is a campaign or a trigger.</summary>
        public YulsnMessageType? Type { get; set; }

        /// <summary>The current status of the message.</summary>
        public YulsnMessageStatus? Status { get; set; }

        /// <summary>The counters and calculated ratios of the message.</summary>
        public YulsnEmail2Statistics Statistics { get; set; }
    }

    /// <summary>Counters and calculated ratios of an email message. Test dispatches are not counted.</summary>
    public class YulsnEmail2Statistics
    {
        /// <summary>Pre-dispatch: number of contacts in scope at start. Post-dispatch: number of receivers persisted in the database.</summary>
        public int Receivers { get; set; }

        /// <summary>Total number of receivers handed off to the SMTP layer.</summary>
        public int Sent { get; set; }

        /// <summary>Receivers whose persisted status is Delivered, Opened, Clicked or Complained. NOTE: this is a DB-status count, not Sent minus bounces — use CalcDelivered for that.</summary>
        public int Delivered { get; set; }

        /// <summary>Total rows in the opens table (counts repeated opens by the same recipient).</summary>
        public int Opens { get; set; }

        /// <summary>Distinct receivers in the opens table.</summary>
        public int UniqueOpens { get; set; }

        /// <summary>Distinct receivers in the clicks table who are NOT in the opens table (inferred opens via click).</summary>
        public int EstimatedUniqueOpens { get; set; }

        /// <summary>Total rows in the clicks table (counts repeated clicks).</summary>
        public int Clicks { get; set; }

        /// <summary>Distinct (receiver, destination) pairs in the clicks table — a recipient who clicks two different destinations counts as 2.</summary>
        public int UniqueClicks { get; set; }

        /// <summary>Distinct receivers with a soft bounce (temporary delivery failure).</summary>
        public int SoftBounces { get; set; }

        /// <summary>Distinct receivers with a hard bounce (permanent delivery failure).</summary>
        public int HardBounces { get; set; }

        /// <summary>Distinct receivers who marked the message as spam.</summary>
        public int Complaints { get; set; }

        /// <summary>Opens made by a privacy proxy, like Apple Mail Privacy Protection. Included in <see cref="Opens"/>.</summary>
        public int PrivacyOpens { get; set; }

        /// <summary>Distinct receivers with a privacy open.</summary>
        public int UniquePrivacyOpens { get; set; }

        /// <summary>Number of receivers with tracking disabled (message-level off or contact opt-out). Excluded from the open/click rate denominator.</summary>
        public int NoTracking { get; set; }

        /// <summary>Clicks made by bots and email security scanners. Not included in <see cref="Clicks"/>. 0 unless the account filters bots.</summary>
        public int BotClicks { get; set; }

        /// <summary>Distinct receivers with a bot click.</summary>
        public int UniqueBotClicks { get; set; }

        /// <summary>Computed delivered count: Sent − (SoftBounces + HardBounces).</summary>
        public int CalcDelivered { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): CalcDelivered / Sent × 100.</summary>
        public decimal CalcDeliveryRatio { get; set; }

        /// <summary>Computed trackable delivered count (open/click rate denominator): CalcDelivered − NoTracking.</summary>
        public int CalcTrackableDelivered { get; set; }

        /// <summary>Computed total distinct openers including click-inferred: UniqueOpens + EstimatedUniqueOpens.</summary>
        public int CalcOpened { get; set; }

        /// <summary>Computed total open events including click-inferred opens: Opens + EstimatedUniqueOpens.</summary>
        public int CalcEstimatedOpens { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): CalcOpened / CalcTrackableDelivered × 100.</summary>
        public decimal CalcOpenedRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): Opens / CalcTrackableDelivered × 100.</summary>
        public decimal CalcOpensRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): CalcEstimatedOpens / CalcTrackableDelivered × 100.</summary>
        public decimal CalcEstimatedOpensRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): UniqueClicks / CalcTrackableDelivered × 100.</summary>
        public decimal CalcUniqueClicksRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): Clicks / CalcTrackableDelivered × 100.</summary>
        public decimal CalcClicksRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): SoftBounces / Sent × 100.</summary>
        public decimal CalcSoftBounceRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): HardBounces / Sent × 100.</summary>
        public decimal CalcHardBounceRatio { get; set; }

        /// <summary>Computed total bounces: SoftBounces + HardBounces.</summary>
        public int CalcBounces { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): CalcBounces / Sent × 100.</summary>
        public decimal CalcBounceRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): Complaints / Sent × 100.</summary>
        public decimal CalcComplaintsRatio { get; set; }

        /// <summary>Percentage (0–100, 2 decimals): NoTracking / Receivers × 100.</summary>
        public decimal CalcNoTrackingRatio { get; set; }
    }
}
