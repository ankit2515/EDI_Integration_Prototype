using EDI_Integration_Prototype.Data;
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
    public class DependentsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DependentsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("employee/{employeeId}")]
        public async Task<IActionResult> GetDependentsByEmployee(int employeeId)
        {
            var dependents = await _context.Dependents
                .Where(d => d.EmployeeId == employeeId && d.IsActive)
                .ToListAsync();
            return Ok(dependents);
        }

        [HttpPost]
        [Authorize(Roles = "HRManager")]
        public async Task<IActionResult> AddDependent([FromBody] Dependent dependent)
        {
            var employee = await _context.Employees.FindAsync(dependent.EmployeeId);
            if (employee == null)
                return BadRequest("Invalid Employee ID.");

            dependent.IsActive = true;
            _context.Dependents.Add(dependent);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetDependentsByEmployee), new { employeeId = dependent.EmployeeId }, dependent);
        }
    }
}
