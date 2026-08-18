namespace EDI_Integration_Prototype.Entities
{
    public class Plan
    {
        public int Id { get; set; }
        public string PlanCode { get; set; } = string.Empty; // e.g., "MED-PPO"
        public string PlanType { get; set; } = string.Empty; // Medical, Dental, Vision, Life
        public bool IsDependentOnly { get; set; } // True for Dental/Vision child-only?
        public bool IsCobraEligible { get; set; } // True for Medical/Dental/Vision
        public decimal BasePremium { get; set; }
    }
}
