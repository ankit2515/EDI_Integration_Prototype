using EDI_Integration_Prototype.Data;
using EDI_Integration_Prototype.DTOs;
using EDI_Integration_Prototype.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EDI_Integration_Prototype.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CoveragesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CoveragesController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/coverages
        [HttpPost]
        [Authorize(Roles = "Admin,HRManager")]
        public async Task<IActionResult> AddCoverage([FromBody] CoverageRequestDto dto)
        {
            // Validate Employee exists
            var employee = await _context.Employees.FindAsync(dto.EmployeeId);
            if (employee == null)
                return BadRequest("Invalid Employee ID.");

            // Validate Plan exists
            var plan = await _context.Plans.FindAsync(dto.PlanId);
            if (plan == null)
                return BadRequest("Invalid Plan ID.");

            // If DependentId provided, validate it belongs to the employee
            if (dto.DependentId.HasValue)
            {
                var dependent = await _context.Dependents
                    .FirstOrDefaultAsync(d => d.Id == dto.DependentId && d.EmployeeId == dto.EmployeeId);
                if (dependent == null)
                    return BadRequest("Dependent not found for this employee.");
            }

            // Create Coverage
            var coverage = new Coverage
            {
                EmployeeId = dto.EmployeeId,
                PlanId = dto.PlanId,
                DependentId = dto.DependentId,
                Tier = dto.Tier,
                EmployeeContribution = dto.EmployeeContribution,
                EmployerContribution = dto.EmployerContribution,
                EffectiveDate = dto.EffectiveDate,
                EnrollmentStatus = "Active"
            };

            _context.Coverages.Add(coverage);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCoverageById), new { id = coverage.Id }, coverage);
        }

        // GET: api/coverages/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCoverageById(int id)
        {
            var coverage = await _context.Coverages
                .Include(c => c.Plan)
                .Include(c => c.Dependent)
                .Include(c => c.Employee)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (coverage == null)
                return NotFound();

            return Ok(coverage);
        }

        // PUT: api/coverages/{id}/tier
        // EFFECTIVE DATING LOGIC: Terminate old, Create new
        [HttpPut("{id}/tier")]
        [Authorize(Roles = "Admin,HRManager")]
        public async Task<IActionResult> ChangeTier(int id, [FromBody] TierChangeRequest request)
        {
            // 1. Fetch existing coverage
            var oldCoverage = await _context.Coverages
                .Include(c => c.Plan)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (oldCoverage == null)
                return NotFound("Coverage not found.");

            if (oldCoverage.EnrollmentStatus != "Active")
                return BadRequest("Cannot change tier of a terminated or COBRA coverage.");

            // 2. Terminate the old record (Effective Dating)
            oldCoverage.TermDate = request.EffectiveDate.AddDays(-1);
            oldCoverage.EnrollmentStatus = "Terminated";

            // 3. Create the new record (with the new tier)
            var newCoverage = new Coverage
            {
                EmployeeId = oldCoverage.EmployeeId,
                PlanId = oldCoverage.PlanId,
                DependentId = oldCoverage.DependentId,
                Tier = request.NewTier,
                EmployeeContribution = oldCoverage.EmployeeContribution, // Copy over
                EmployerContribution = oldCoverage.EmployerContribution, // Copy over
                EffectiveDate = request.EffectiveDate,
                EnrollmentStatus = "Active"
            };

            _context.Coverages.Add(newCoverage);

            // 4. Save both changes in one transaction
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Tier changed successfully via effective dating.",
                terminatedCoverageId = oldCoverage.Id,
                newCoverageId = newCoverage.Id
            });
        }

        // DELETE: api/coverages/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CancelCoverage(int id)
        {
            var coverage = await _context.Coverages.FindAsync(id);
            if (coverage == null)
                return NotFound();

            // Soft delete: Just mark as Terminated (don't hard delete for audit)
            coverage.EnrollmentStatus = "Terminated";
            coverage.TermDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}