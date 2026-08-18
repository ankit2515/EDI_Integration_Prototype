/*
Its job: periodically check the database for employee coverage changes (new enrollments or terminations) 
and generate an EDI‑834 style JSON payload that represents benefit enrollment changes.

It runs automatically in the background every 30 seconds.
*/

using System.Text.Json;
using EDI_Integration_Prototype.Data;
using Microsoft.EntityFrameworkCore;

namespace EDI_Integration_Prototype.BackgroundJobs
{
    //Defines a background worker that runs continuously alongside your web app.
    public class EdiBackgroundGenerator : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider; //Used to create a scoped DbContext (so each run has its own database connection
        private readonly ILogger<EdiBackgroundGenerator> _logger;
        private DateTime _lastRunTime = DateTime.UtcNow.AddDays(-1); // Tracks the last time the job ran; ensures only changes since then are processed.

        public EdiBackgroundGenerator(IServiceProvider serviceProvider, ILogger<EdiBackgroundGenerator> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        //Entry point for the background loop. Runs until the app shuts down
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("EDI Background Generator is starting.");

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30)); //Creates a timer that ticks every 30 seconds.

            //Infinite loop that executes every tick until cancellation.
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await ProcessChanges(stoppingToken); //Calls the method that checks for employee coverage changes.
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in EDI Background Generator.");
                }
            }

            _logger.LogInformation("EDI Background Generator is stopping.");
        }

        //queries the database for employees with coverage changes.
        private async Task ProcessChanges(CancellationToken stoppingToken)
        {
           
            using var scope = _serviceProvider.CreateScope();//Creates a DI scope so you can safely resolve AppDbContext
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>(); //Gets the EF Core database context.

            //Queries employees whose coverages have changed since _lastRunTime
            var changedEmployees = await dbContext.Employees
                .Include(e => e.Coverages).ThenInclude(c => c.Plan) //Loads coverages and their plans.
                .Include(e => e.Dependents) //Loads dependents.
                .Where(e => e.Coverages.Any(c => c.EffectiveDate > _lastRunTime) ||
                            e.Coverages.Any(c => c.TermDate > _lastRunTime)) //Filters employees with coverage effective/term dates newer than last run.
                .Select(e => new //Projects into a lightweight object with employee info, active coverages, and dependents.
                {
                    e.Id,
                    e.FirstName,
                    e.LastName,
                    e.EmployeeNumber,
                    e.Status,
                    ActiveCoverages = e.Coverages.Where(c => c.EnrollmentStatus == "Active")
                                                .Select(c => new
                                                {
                                                    c.Id,
                                                    c.Tier,
                                                    PlanType = c.Plan.PlanType,
                                                    PlanCode = c.Plan.PlanCode,
                                                    c.EmployeeContribution,
                                                    c.EffectiveDate
                                                }).ToList(),
                    Dependents = e.Dependents.Where(d => d.IsActive).Select(d => new { d.FirstName, d.LastName, d.Relationship }).ToList()
                })
                .ToListAsync(stoppingToken);

            
            if (changedEmployees.Any())
            {
                var filePayload = new
                {
                    GeneratedAt = DateTime.UtcNow,
                    TransactionType = "834 - Benefit Enrollment",
                    TotalEmployees = changedEmployees.Count,
                    Employees = changedEmployees
                };

                var jsonOutput = JsonSerializer.Serialize(filePayload, new JsonSerializerOptions { WriteIndented = true });

               
                _logger.LogInformation("834 File Generated with {Count} employee changes. Payload: \n{Payload}",
                    changedEmployees.Count,
                    jsonOutput);

                
                _lastRunTime = DateTime.UtcNow;
            }
            else
            {
                _logger.LogInformation("No employee changes detected since last check.");
            }
        }
    }
}

/*
 In ASP.NET Core, when you run a BackgroundService or any async operation, 
the framework automatically provides a CancellationToken parameter

Here, stoppingToken is given to you by the runtime. 
It’s linked to the lifecycle of the application — when the app shuts down, the token is triggered.

        -If the server is shutting down, you don’t want the job to keep running or the query to finish unnecessarily.

        -The CancellationToken acts like a “stop signal”.

        -Passing it into ToListAsync tells EF Core: “If a stop signal comes while fetching data, cancel the query immediately.”
 */