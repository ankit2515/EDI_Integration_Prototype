using EDI_Integration_Prototype.Attributes;

namespace EDI_Integration_Prototype.DTOs
{
    //for creating and updating coverages
    public class CoverageRequestDto
    {
        public int EmployeeId { get; set; }
        public int PlanId { get; set; }
        public int? DependentId { get; set; } // Null = Employee-only

        [ValidTier] // Custom Attribute
        public string Tier { get; set; } = "EE";

        [FutureDate] // Custom Attribute
        public DateTime EffectiveDate { get; set; }

        public decimal EmployeeContribution { get; set; }
        public decimal EmployerContribution { get; set; }
    }
}
