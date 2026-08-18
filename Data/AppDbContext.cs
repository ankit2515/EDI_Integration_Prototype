using EDI_Integration_Prototype.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EDI_Integration_Prototype.Data
{
    public class AppDbContext :  IdentityDbContext<IdentityUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Dependent> Dependents { get; set; }
        public DbSet<Plan> Plans { get; set; }
        public DbSet<Coverage> Coverages { get; set; }
        public DbSet<CoverageAuditLog> CoverageAuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Employee>().Property(e=>e.EmployeeNumber).HasMaxLength(20);
            // employee number with 20 length at max

            modelBuilder.Entity<Employee>().HasIndex(e => e.EmployeeNumber).IsUnique();
            //ensures that no other employee can have same 'Employee Number' in DB, even if the name will be same
            
            // Employee -> Dependent (1:M)
            modelBuilder.Entity<Dependent>().HasOne(d=>d.Employee).WithMany(e=>e.Dependents).HasForeignKey(d=>d.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade); //if EE Deleted, dependents will go away too

            //Employee -> Coverages (1:M)
            //each coverage records points back to the specific EE, but that EE can have multiple coverages (with plan info)
            modelBuilder.Entity<Coverage>().HasOne(d=>d.Employee).WithMany(c=>c.Coverages).HasForeignKey(d=>d.EmployeeId).
                OnDelete(DeleteBehavior.Restrict); //you cannot delete Parent (EE) table, if Child (Coverage) record exists

            //Plan -> Coverages (1:M)
            //means a plan can have multiple coverages too as per coverage level of multiple enrollees
            modelBuilder.Entity<Coverage>()
            .HasOne(c => c.Plan)
            .WithMany() //meaning “yes, there are many Coverages per Plan, but I don’t care to navigate them from Plan’s side.
            .HasForeignKey(c => c.PlanId)
            .OnDelete(DeleteBehavior.Restrict); //Prevents deleting a Plan if Coverages exist.

            // Coverage -> Dependent (Optional 1:1)
            modelBuilder.Entity<Coverage>()
                .HasOne(c => c.Dependent)
                .WithMany(d => d.Coverages)
                .HasForeignKey(c => c.DependentId)
                .OnDelete(DeleteBehavior.Restrict);

            //Like for a Dependent, it have one EE but that EE can have multiple dependents in relation
            //so as for Coverages too
        }
    }
}

// Employee -> Dependents (1:M)
// Like a parent with multiple children: one employee can list spouse/children as dependents.

// Employee -> Coverages (1:M)
// Like a wallet holding multiple insurance cards: one employee can enroll in Medical, Dental, Vision plans.

// Plan -> Coverages (1:M)
// Like a gym membership plan: one plan (e.g., "Gold Membership") can be chosen by many members.
// WithMany() left empty because Plan doesn’t expose a navigation property back to Coverages.

// Unique Index on EmployeeNumber
// Like a passport number: ensures no two employees share the same unique identifier.

// DeleteBehavior.Cascade (Dependents)
// Like deleting a parent account: all linked child accounts (dependents) are automatically removed.

// DeleteBehavior.Restrict (Coverages/Plans)
// Like a bank account with active loans: you cannot close the account until loans (coverages) are settled.
// Prevents accidental deletion of important coverage history or plan records.
