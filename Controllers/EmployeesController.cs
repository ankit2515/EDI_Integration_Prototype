using EDI_Integration_Prototype.Data;
using EDI_Integration_Prototype.DTOs;
using EDI_Integration_Prototype.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;


namespace DI_Integration_Prototype.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize] // All endpoints require authentication by default
public class EmployeesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(AppDbContext context, ILogger<EmployeesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // ============================================================
    // 1. GET: api/employees - HEAVY LINQ (Original Complex Query)
    // ============================================================
    [HttpGet]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> GetAllEmployees()
    {
        _logger.LogInformation("Fetching all employees with coverages and dependents.");

        var employees = await _context.Employees
            .Include(e => e.Dependents)
            .GroupJoin(
                _context.Coverages.Include(c => c.Plan).Include(c => c.Dependent),
                employee => employee.Id,
                coverage => coverage.EmployeeId,
                (employee, coverages) => new { Employee = employee, Coverages = coverages }
            )
            .SelectMany(
                x => x.Coverages.DefaultIfEmpty(),
                (x, coverage) => new { x.Employee, Coverage = coverage }
            )
            .GroupBy(
                x => x.Employee.Id,
                x => new { x.Employee, x.Coverage }
            )
            .Select(g => new EmployeeResponseDto
            {
                Id = g.Key,
                FullName = g.First().Employee.FirstName + " " + g.First().Employee.LastName,
                EmployeeNumber = g.First().Employee.EmployeeNumber,
                Status = g.First().Employee.Status,
                TerminationDate = g.First().Employee.TerminationDate,
                TotalActiveCoverages = g.Count(x => x.Coverage != null && x.Coverage.EnrollmentStatus == "Active"),
                TotalMonthlyContribution = g.Where(x => x.Coverage != null)
                                             .Sum(x => x.Coverage!.EmployeeContribution),
                Coverages = g.Where(x => x.Coverage != null)
                             .Select(x => new CoverageResponseDto
                             {
                                 Id = x.Coverage!.Id,
                                 PlanType = x.Coverage.Plan.PlanType,
                                 PlanCode = x.Coverage.Plan.PlanCode,
                                 Tier = x.Coverage.Tier,
                                 EmployeeContribution = x.Coverage.EmployeeContribution,
                                 EmployerContribution = x.Coverage.EmployerContribution,
                                 EffectiveDate = x.Coverage.EffectiveDate,
                                 TermDate = x.Coverage.TermDate,
                                 EnrollmentStatus = x.Coverage.EnrollmentStatus,
                                 CobraEndDate = x.Coverage.CobraEndDate,
                                 DependentName = x.Coverage.Dependent != null
                                     ? x.Coverage.Dependent.FirstName + " " + x.Coverage.Dependent.LastName
                                     : null
                             }).ToList(),
                Dependents = g.First().Employee.Dependents
                               .Where(d => d.IsActive)
                               .Select(d => new DependentResponseDto
                               {
                                   Id = d.Id,
                                   FullName = d.FirstName + " " + d.LastName,
                                   Relationship = d.Relationship,
                                   IsActive = d.IsActive
                               }).ToList()
            })
            .ToListAsync();

        _logger.LogInformation("Successfully fetched {Count} employees.", employees.Count);
        return Ok(employees);
    }

    // ============================================================
    // 2. GET: api/employees/{id} - Individual Employee
    // ============================================================
    [HttpGet("{id}")]
    [Authorize(Policy = "CanViewSensitiveData")]
    public async Task<IActionResult> GetEmployeeById(int id)
    {
        _logger.LogInformation("Fetching employee with ID: {EmployeeId}", id);

        var employee = await _context.Employees
            .Include(e => e.Dependents)
            .Include(e => e.Coverages)
                .ThenInclude(c => c.Plan)
            .Include(e => e.Coverages)
                .ThenInclude(c => c.Dependent)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
        {
            _logger.LogWarning("Employee with ID {EmployeeId} not found.", id);
            return NotFound("Employee not found.");
        }

        var dto = new EmployeeResponseDto
        {
            Id = employee.Id,
            FullName = $"{employee.FirstName} {employee.LastName}",
            EmployeeNumber = employee.EmployeeNumber,
            Status = employee.Status,
            TerminationDate = employee.TerminationDate,
            TotalActiveCoverages = employee.Coverages.Count(c => c.EnrollmentStatus == "Active"),
            TotalMonthlyContribution = employee.Coverages.Sum(c => c.EmployeeContribution),
            Coverages = employee.Coverages.Select(c => new CoverageResponseDto
            {
                Id = c.Id,
                PlanType = c.Plan.PlanType,
                PlanCode = c.Plan.PlanCode,
                Tier = c.Tier,
                EmployeeContribution = c.EmployeeContribution,
                EmployerContribution = c.EmployerContribution,
                EffectiveDate = c.EffectiveDate,
                TermDate = c.TermDate,
                EnrollmentStatus = c.EnrollmentStatus,
                CobraEndDate = c.CobraEndDate,
                DependentName = c.Dependent != null ? $"{c.Dependent.FirstName} {c.Dependent.LastName}" : null
            }).ToList(),
            Dependents = employee.Dependents.Where(d => d.IsActive).Select(d => new DependentResponseDto
            {
                Id = d.Id,
                FullName = $"{d.FirstName} {d.LastName}",
                Relationship = d.Relationship,
                IsActive = d.IsActive
            }).ToList()
        };

        return Ok(dto);
    }

    // ============================================================
    // 3. POST: api/employees - SEQUENCE IMPLEMENTATION
    // ============================================================
    [HttpPost]
    [Authorize(Roles = "HRManager")]
    public async Task<IActionResult> CreateEmployee([FromBody] Employee newEmployee)
    {
        _logger.LogInformation("Creating new employee: {FirstName} {LastName}",
            newEmployee.FirstName, newEmployee.LastName);

        // ---- SEQUENCE IMPLEMENTATION ----
        // Get the next sequence value using raw SQL
        var connection = _context.Database.GetDbConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT NEXT VALUE FOR EmployeeNumberSeq";
        var seqValue = await command.ExecuteScalarAsync();
        var employeeNumber = Convert.ToInt32(seqValue);

        newEmployee.EmployeeNumber = $"EMP-{employeeNumber:D4}";
        newEmployee.Status = "Active";
        // ---- END OF SEQUENCE IMPLEMENTATION ----

        _context.Employees.Add(newEmployee);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Employee created successfully with ID: {EmployeeId}, Number: {EmployeeNumber}",
            newEmployee.Id, newEmployee.EmployeeNumber);

        return CreatedAtAction(nameof(GetEmployeeById), new { id = newEmployee.Id }, newEmployee);
    }

    // ============================================================
    // 4. PUT: api/employees/{id}/terminate - CASCADE LOGIC
    // ============================================================
    [HttpPut("{id}/terminate")]
    [Authorize(Roles = "Admin,HRManager")]
    public async Task<IActionResult> TerminateEmployee(int id, [FromBody] TerminateEmployeeRequest request)
    {
        _logger.LogInformation("Terminating employee with ID: {EmployeeId} as of {TerminationDate}",
            id, request.TerminationDate);

        var employee = await _context.Employees
            .Include(e => e.Coverages)
                .ThenInclude(c => c.Plan)
            .Include(e => e.Dependents)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
        {
            _logger.LogWarning("Employee with ID {EmployeeId} not found for termination.", id);
            return NotFound("Employee not found.");
        }

        if (employee.Status == "Terminated")
        {
            _logger.LogWarning("Employee with ID {EmployeeId} is already terminated.", id);
            return BadRequest("Employee is already terminated.");
        }

        // Update Employee
        employee.Status = "Terminated";
        employee.TerminationDate = request.TerminationDate;

        // Cascade to Coverages
        foreach (var coverage in employee.Coverages.Where(c => c.EnrollmentStatus == "Active"))
        {
            if (coverage.Plan.IsCobraEligible) // Medical, Dental, Vision
            {
                coverage.EnrollmentStatus = "CobraActive";
                coverage.CobraEndDate = request.TerminationDate.AddMonths(18);
                // Do NOT set TermDate for COBRA
                _logger.LogDebug("Coverage {CoverageId} set to COBRA Active until {CobraEndDate}",
                    coverage.Id, coverage.CobraEndDate);
            }
            else // Life, STD, LTD, Cancer, etc.
            {
                coverage.EnrollmentStatus = "Terminated";
                coverage.TermDate = request.TerminationDate;
                _logger.LogDebug("Coverage {CoverageId} terminated.", coverage.Id);
            }
        }

        // Cascade to Dependents
        foreach (var dependent in employee.Dependents)
        {
            dependent.IsActive = false;
            _logger.LogDebug("Dependent {DependentId} ({DependentName}) deactivated.",
                dependent.Id, $"{dependent.FirstName} {dependent.LastName}");
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Employee {EmployeeId} terminated successfully with cascade updates.", id);

        return Ok(new
        {
            message = "Employee terminated successfully with cascade updates.",
            employeeId = id,
            terminationDate = request.TerminationDate
        });
    }

    // ============================================================
    // 5. GET: api/employees/{id}/summary - STORED PROCEDURE
    // ============================================================
    [HttpGet("{id}/summary")]
    [Authorize(Policy = "CanViewSensitiveData")]
    public async Task<IActionResult> GetEnrollmentSummary(int id)
    {
        _logger.LogInformation("Fetching enrollment summary for employee ID: {EmployeeId}", id);

        // ---- STORED PROCEDURE IMPLEMENTATION ----
        var results = new List<EnrollmentSummaryDto>();

        using (var connection = _context.Database.GetDbConnection())
        {
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "EXEC sp_GetEnrollmentSummary @EmployeeId";
            command.Parameters.Add(new SqlParameter("@EmployeeId", id));

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new EnrollmentSummaryDto
                {
                    EmployeeId = reader.GetInt32(reader.GetOrdinal("EmployeeId")),
                    EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                    EmployeeNumber = reader.GetString(reader.GetOrdinal("EmployeeNumber")),
                    EmployeeStatus = reader.GetString(reader.GetOrdinal("EmployeeStatus")),
                    TerminationDate = reader.IsDBNull(reader.GetOrdinal("TerminationDate"))
                        ? null : reader.GetDateTime(reader.GetOrdinal("TerminationDate")),
                    CoverageId = reader.IsDBNull(reader.GetOrdinal("CoverageId"))
                        ? null : reader.GetInt32(reader.GetOrdinal("CoverageId")),
                    PlanType = reader.IsDBNull(reader.GetOrdinal("PlanType"))
                        ? string.Empty : reader.GetString(reader.GetOrdinal("PlanType")),
                    PlanCode = reader.IsDBNull(reader.GetOrdinal("PlanCode"))
                        ? string.Empty : reader.GetString(reader.GetOrdinal("PlanCode")),
                    Tier = reader.IsDBNull(reader.GetOrdinal("Tier"))
                        ? string.Empty : reader.GetString(reader.GetOrdinal("Tier")),
                    EmployeeContribution = reader.GetDecimal(reader.GetOrdinal("EmployeeContribution")),
                    EmployerContribution = reader.GetDecimal(reader.GetOrdinal("EmployerContribution")),
                    EffectiveDate = reader.GetDateTime(reader.GetOrdinal("EffectiveDate")),
                    TermDate = reader.IsDBNull(reader.GetOrdinal("TermDate"))
                        ? null : reader.GetDateTime(reader.GetOrdinal("TermDate")),
                    EnrollmentStatus = reader.GetString(reader.GetOrdinal("EnrollmentStatus")),
                    CobraEndDate = reader.IsDBNull(reader.GetOrdinal("CobraEndDate"))
                        ? null : reader.GetDateTime(reader.GetOrdinal("CobraEndDate")),
                    DependentName = reader.IsDBNull(reader.GetOrdinal("DependentName"))
                        ? null : reader.GetString(reader.GetOrdinal("DependentName")),
                    DependentRelationship = reader.IsDBNull(reader.GetOrdinal("DependentRelationship"))
                        ? null : reader.GetString(reader.GetOrdinal("DependentRelationship"))
                });
            }
        }
        // ---- END OF STORED PROCEDURE IMPLEMENTATION ----

        if (!results.Any())
        {
            _logger.LogWarning("No enrollment data found for employee ID: {EmployeeId}", id);
            return NotFound("No enrollment data found for this employee.");
        }

        _logger.LogInformation("Enrollment summary fetched successfully for employee ID: {EmployeeId} with {Count} records.",
            id, results.Count);

        return Ok(results);
    }
}

