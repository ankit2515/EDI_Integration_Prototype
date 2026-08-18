using EDI_Integration_Prototype.Attributes;

namespace EDI_Integration_Prototype.DTOs
{
    public class TierChangeRequest
    {
        [ValidTier]
        public string NewTier { get; set; } = string.Empty;

        [FutureDate]
        public DateTime EffectiveDate { get; set; }
    }
}
