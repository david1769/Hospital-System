using hospital_api.Data;
using hospital_api.Interface.Repository;
using hospital_api.Interface.Services;
using hospital_api.Models;
using hospital_api.Repositories;
using hospital_api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowedOrigins", policy =>
    {
        policy.WithOrigins(
                "http://localhost:7245",
                "http://localhost:5203",
                "https://hospital-websystem.netlify.app"
              )
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


var databaseConnection = builder.Configuration["DATABASE_URL"]
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(databaseConnection))
{
    throw new InvalidOperationException("Set DATABASE_URL or ConnectionStrings:DefaultConnection.");
}

if (Uri.TryCreate(databaseConnection, UriKind.Absolute, out var databaseUri)
    && (databaseUri.Scheme.Equals("postgres", StringComparison.OrdinalIgnoreCase)
        || databaseUri.Scheme.Equals("postgresql", StringComparison.OrdinalIgnoreCase)))
{
    var credentials = databaseUri.UserInfo.Split(':', 2);
    var databaseName = Uri.UnescapeDataString(databaseUri.AbsolutePath.Trim('/'));

    if (credentials.Length != 2 || string.IsNullOrWhiteSpace(databaseName))
    {
        throw new InvalidOperationException("DATABASE_URL must include a username, password, and database name.");
    }

    databaseConnection = new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = databaseUri.Host,
        Port = databaseUri.IsDefaultPort ? 5432 : databaseUri.Port,
        Database = databaseName,
        Username = Uri.UnescapeDataString(credentials[0]),
        Password = Uri.UnescapeDataString(credentials[1]),
        SslMode = Npgsql.SslMode.Require,
        ChannelBinding = Npgsql.ChannelBinding.Require
        // Neon presents a publicly-trusted certificate chain, so Npgsql's default
        // validation is left on (TrustServerCertificate is obsolete in Npgsql 9).
    }.ConnectionString;  // end of converted DATABASE_URL
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(databaseConnection));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var jwtSecret = jwtSettings["Secret"];

if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    throw new InvalidOperationException(
        "Set JwtSettings:Secret (env var JwtSettings__Secret) to a value of at least 32 characters.");
}

var secretKey = Encoding.ASCII.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ValidateIssuer = false,
        ValidateAudience = false,
        ClockSkew = TimeSpan.Zero
    };
});


//Service 
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReferenceData, ReferenceDataService>();
builder.Services.AddScoped<IReferenceDataCategory, ReferenceDataCategoryService>();
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();


//Command
builder.Services.AddTransient<ICommandRepository<Appointment>, CommandRepository<Appointment>>();
builder.Services.AddTransient<ICommandRepository<Doctor>, CommandRepository<Doctor>>();
builder.Services.AddTransient<ICommandRepository<Patient>, CommandRepository<Patient>>();
builder.Services.AddTransient<ICommandRepository<ReferenceData>, CommandRepository<ReferenceData>>();
builder.Services.AddTransient<ICommandRepository<ReferenceDataCategory>, CommandRepository<ReferenceDataCategory>>();



//Query
builder.Services.AddTransient<IQueryRepository<Appointment>, AppointmentRepository>();
builder.Services.AddTransient<IQueryRepository<Doctor>, DoctorRepository>();
builder.Services.AddTransient<IQueryRepository<Patient>, PatientRepository>();
builder.Services.AddTransient<IQueryRepository<ReferenceData>, ReferenceDataRepository>();
builder.Services.AddTransient<IQueryRepository<ReferenceDataCategory>, ReferenceDataCategoryRepository>();

builder.Services.AddAutoMapper(typeof(Program)); 



// Render (and most PaaS hosts) inject the port the container must listen on.
var listenPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(listenPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{listenPort}");
}

var app = builder.Build();



// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync(); // optional: applies pending migrations

    async Task<ReferenceDataCategory> Cat(string name)
    {
        var c = db.Set<ReferenceDataCategory>().FirstOrDefault(x => x.Name == name);
        if (c == null)
        {
            c = new ReferenceDataCategory { Name = name };
            db.Add(c);
            await db.SaveChangesAsync();
        }
        return c;
    }

    async Task Seed(string category, params string[] names)
    {
        var cat = await Cat(category);
        foreach (var n in names)
        {
            if (!db.Set<ReferenceData>().Any(x => x.ReferenceDataCategoryId == cat.Id && x.Name == n))
                db.Add(new ReferenceData { ReferenceDataCategoryId = cat.Id, Name = n, Value = n });
        }
        await db.SaveChangesAsync();
    }

    await Seed("Insurance Provider", "Discovery Health", "Bonitas", "Momentum Health", "GEMS", "None");
    await Seed("Appointment Status", "Scheduled", "Completed", "Cancelled", "No Show");
    await Seed("Department", "General Practice", "Cardiology", "Pediatrics", "Radiology", "Emergency");
}

app.UseCors("AllowedOrigins"); 
//app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers(); 

app.Run();


