namespace EDI_Integration_Prototype.Entities
{
    public class CoverageAuditLog
    {
        public int Id { get; set; }
        public int CoverageId { get; set; } //tracking the particular 'Coverage' row if any changes has happened or not
        public string? OldTier { get; set; } //if EE do some updates, then previous coverage Tier
        public string? NewTier { get; set; } //after updates if made, then new coverage tier
        public DateTime ChangedDate { get; set; } = DateTime.UtcNow; //when an EE performed changes, when trigger will run then 
                                                                    //it will capture that moment of specific time    
    }
}
