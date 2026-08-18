
namespace EDI_Integration_Prototype.DTOs
{

    public class EnrollmentSummaryDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeNumber { get; set; } = string.Empty;
        public string EmployeeStatus { get; set; } = string.Empty;
        public DateTime? TerminationDate { get; set; }
        public int? CoverageId { get; set; }
        public string PlanType { get; set; } = string.Empty;
        public string PlanCode { get; set; } = string.Empty;
        public string Tier { get; set; } = string.Empty;
        public decimal EmployeeContribution { get; set; }
        public decimal EmployerContribution { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime? TermDate { get; set; }
        public string EnrollmentStatus { get; set; } = string.Empty;
        public DateTime? CobraEndDate { get; set; }
        public string? DependentName { get; set; }
        public string? DependentRelationship { get; set; }
    }
}