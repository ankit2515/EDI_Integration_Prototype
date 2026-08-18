namespace EDI_Integration_Prototype.Entities
{
    public class Coverage
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; } //getting Employee ID mapping, to see which EE is associated here
        public int? DependentId { get; set; } // Null means Employee-only, or if Dependents are eligible then only
        public int PlanId { get; set; } //coverage infomration regarding a one specific plan

        public string Tier { get; set; } = "EE"; // EE, EE+Spouse, EE+Children, EE+Family, by default EE
        public decimal EmployeeContribution { get; set; } //how much an EE will contribute
        public decimal EmployerContribution { get; set; } //how much contribution does Employer offers
        public DateTime EffectiveDate { get; set; } //date from when an EE will be effective in 'Plan'
        public DateTime? TermDate { get; set; } //date from when an EE leaves either Company or Plan
        public string EnrollmentStatus { get; set; } = "Active"; // Active, Terminated, CobraActive (by default active)
        public DateTime? CobraEndDate { get; set; } //if plan is Cobra-eligible then its cobra end date

        // Navigation Properties
        public Employee Employee { get; set; } = null!; //coverage information regarding one EE with its specific plan
        public Dependent? Dependent { get; set; } //If dependents are associated then information will be showed
        public Plan Plan { get; set; } = null!; //coverage row with a specific 'Plan' information or record
    }
}

/*
 This shows the coverage information regarding one plan associated with an EE (or Dep.) at a time
 */