namespace EDI_Integration_Prototype.Entities
{
    public class Dependent
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        //.net core will infer Id from 'Employee' table automatically
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateTime DOB { get; set; }
        public string Relationship { get; set; } = string.Empty; // Spouse, Child
        public bool IsActive { get; set; } = true;

        public Employee Employee { get; set; } = null!; //promise that EF core will bring the value before evaluation of business code
        // a dependent will associate with particularly one employee only .......
        public ICollection<Coverage> Coverages { get; set; } = new List<Coverage>();
        //but a dependent too can be covered with multiple coverages
    }
}
