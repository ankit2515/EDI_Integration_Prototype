using EDI_Integration_Prototype.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.Text;
using EDI_Integration_Prototype.Services;
using Microsoft.AspNetCore.Authorization;
using EDI_Integration_Prototype.Handlers;
using EDI_Integration_Prototype.BackgroundJobs;
using EDI_Integration_Prototype.HealthChecks;
using EDI_Integration_Prototype.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

//Add Db Context
builder.Services.AddDbContext<AppDbContext>(options=>options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

//-----------Add Identity Services------------------
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true; //password must contain with at least one digit
    options.Password.RequiredLength = 6; //must be of length 6 at least
    options.Password.RequireNonAlphanumeric = false; // @, #, !...etc are not mandatory / are optional to include 
    options.Password.RequireUppercase = true; //contains at least one Upper case alphabet
    options.Password.RequireLowercase = true; //contains at least one lower case alphabet

    //Lockout setting
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5); //If a user fails login too many times, they are locked out for 5 minutes.
    options.Lockout.MaxFailedAccessAttempts = 5; //Maximum failed login attempts allowed before lockout
    options.Lockout.AllowedForNewUsers = true; //Even new users are subject to lockout rules

    //User setting
    options.User.RequireUniqueEmail = true; //No two users can register with the same email.
}).AddEntityFrameworkStores<AppDbContext>() //Identity will store users, roles, claims, and tokens in your AppDbContext database.
.AddDefaultTokenProviders(); //Enables token generation for password reset, email confirmation, 2FA, etc.


//-----------------Add JWT Service---------------
var jwtkey = builder.Configuration["Jwt:Key"] ?? throw new Exception("JWT Key is missing"); //Reads the secret key from configuration 
var key = Encoding.ASCII.GetBytes(jwtkey); //This key is the “lock” used to sign and verify tokens. If leaked, attackers can forge tokens.

//Registers JWT Bearer as the default authentication method
builder.Services.AddAuthentication(options =>
{
    //user calls your API with a token, the system knows to check it using JWT rules. If no token or invalid → challenge 
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme; //Ensures every request is validated against JWT,
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; //In production, set true so tokens are only exchanged over HTTPS. In production, if someone tries to send a token over plain HTTP, it will be rejected.
    options.SaveToken = true; //Keeps the token available in HttpContext after authentication.

    options.TokenValidationParameters = new TokenValidationParameters //Ensures the token was signed with your secret key
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key), //User sends token → system checks signature against your jwtKey. If mismatch → rejected
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"], //Checks that the token was issued by your trusted server, Stops tokens from other sources being accepted.
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"], //Ensures the token is meant for your app, Prevents token reuse across different apps.
        ValidateLifetime = true, // Token must not be expired.
        ClockSkew = TimeSpan.Zero //No grace period; token expires exactly at its set time. Prevents replay attacks with expired tokens
        //ex: If John’s token expired at 3:00 PM, at 3:01 PM it’s invalid.
    };
});

//-------------Add Authorization scheme------------------

//Registers custom authorization rules (policies) into the app. When request comes then it checks if user meets these policies before allowing access.
builder.Services.AddAuthorization(options => {
    //role-base policy
    options.AddPolicy("RequireAdmin", policy=>policy.RequireRole("Admin")); //Only users in the Admin role can access endpoints with this policy
    //ex: John logs in with role = Employee. He tries to access /api/admin/dashboard. → Denied (401).

    //claim-based policy
    options.AddPolicy("CanViewSensitiveData", policy=>policy.RequireClaim("Permission", "ViewSensitiveData")); //User must have a claim "Permission" = "ViewSensitiveData"
    //ex: Mary’s JWT has { "Permission": "EditEmployee" } → She cannot view sensitive data

    //Composite policy
    options.AddPolicy("AdminOrSensitive", policy=>policy.RequireAssertion(context =>
    context.User.IsInRole("Admin") ||  context.User.HasClaim(c=>c.Type== "Permission" && c.Value== "ViewSensitiveData")));
    //Ex: John is not Admin but has claim "Permission": "ViewSensitiveData" → Allowed.
    //    Mary is Admin but has no claim → Allowed...    Alex is Employee with no claim → Denied.
});

//-----Custom Authorization Handler
builder.Services.AddSingleton<IAuthorizationHandler, EmployeeAccessHandler>();

//----------Add Rate Limiting---------------
builder.Services.AddRateLimiter(options=>
{
    options.AddFixedWindowLimiter("LoginLimiter", opt =>
    {
        opt.PermitLimit = 5; //A user can only make 5 login attempts
        opt.Window = TimeSpan.FromMinutes(1);  //The counter resets every minute.
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst; //If queuing were allowed, requests would be processed in order of arrival.
        opt.QueueLimit = 0; // No queuing; once the limit is hit, further requests are rejected
    });
    //The guard only lets you try unlocking the door 5 times per minute. If you keep failing, you’re blocked until the next minute. This prevents brute force attacks on login by throttling repeated attempts.

    options.AddFixedWindowLimiter("GlobalLimiter", opt =>
    {
        opt.PermitLimit = 100; //Allows up to 100 requests.
        opt.Window = TimeSpan.FromSeconds(10); //Limit applies per 10‑second window
    });
    //The guard also ensures that no more than 100 people can enter the building within 10 seconds, so the lobby doesn’t get overcrowded.
});

//-----Registering Custom Jwt service------
builder.Services.AddScoped<JwtService>();

//---------Background service---
builder.Services.AddHostedService<EdiBackgroundGenerator>();

//------Health checks-------------
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database_health");

//-----Add CORS------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

//------Add Controllers--------
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();


// Create a scoped service provider at startup to resolve Identity services.
// Used here to seed default roles and users into the database before app runs.
//app.service is This is the root dependency injection (DI) container for your application. It knows how to construct all registered services (like UserManager, RoleManager, DbContext, etc.).
//Creates a service scope.
using ( var scope = app.Services.CreateScope())
{
    //This gives you a scoped IServiceProvider — basically a mini DI container valid for this scope.
    var services = scope.ServiceProvider;

    await DbSeeder.SeedRolesAndAdminAsync(services);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

//------global exception middleware
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

//------Request/Response Logging
app.UseMiddleware<RequestResponseLoggingMiddleware>();

//enable cors
app.UseCors("AllowAll");

//enable rate limitng (must before Authentication and Authorization)
app.UseRateLimiter();

//enable authentixcation
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    AllowCachingResponses = false,
    Predicate = _ =>true
});

app.Run();
