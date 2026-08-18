using Microsoft.Extensions.DependencyModel;

namespace EDI_Integration_Prototype.Entities
{
    public class Employee
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string SSN { get; set; } = string.Empty;
        public string EmployeeNumber { get; set; } = string.Empty; // Will be populated by SQL Sequence or manually
        public DateTime HireDate { get; set; }
        public DateTime? TerminationDate { get; set; }
        public string Status { get; set; } = "Active"; // Active, Terminated
        public int EmployerId { get; set; } // Keeping it simple, no separate Employer table for prototype

        // Navigation Properties
        public ICollection<Dependent> Dependents { get; set; } = new List<Dependent>(); 
        //one employee can have many Dependents
        public ICollection<Coverage> Coverages { get; set; } = new List<Coverage>();
        //one employee can be associated with many coverages
    }
}
