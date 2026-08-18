namespace EDI_Integration_Prototype.DTOs
{
    //it will return the response to API as per the format we want
    public class EmployeeResponseDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string EmployeeNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? TerminationDate { get; set; }
        public int TotalActiveCoverages { get; set; }
        public decimal TotalMonthlyContribution { get; set; }
        public List<CoverageResponseDto> Coverages { get; set; } = new(); //associate with how many coverage records does that employee holds
        public List<DependentResponseDto> Dependents { get; set; } = new(); //associate with how many dependents in relations does that employee holds
    }

    //return only the required coverage information to API and each coverage is associaye with only one EE
    public class CoverageResponseDto
    {
        public int Id { get; set; }
        public string PlanType { get; set; } = string.Empty;
        public string PlanCode { get; set; } = string.Empty;
        public string Tier { get; set; } = string.Empty;
        public decimal EmployeeContribution { get; set; }
        public decimal EmployerContribution { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime? TermDate { get; set; }
        public string EnrollmentStatus { get; set; } = string.Empty;
        public DateTime? CobraEndDate { get; set; }
        public string? DependentName { get; set; } // If coverage is for a dependent
    }

    //returns only the required dependents info and each dependent have only one EE associated
    public class DependentResponseDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Relationship { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
