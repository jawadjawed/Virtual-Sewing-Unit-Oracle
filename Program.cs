using CMT_Offline_Testing.Services;
using CMT_Offline_Testing.Services.Interfaces;
using Dapper;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.RegularExpressions;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Data.Repository;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Data.Tally;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.FlowHcm_option;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;
using Virtual_Sweing_Unit_Web_Based.Models.Options;
using Virtual_Sweing_Unit_Web_Based.Repositories;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.Services.Cmt;
using Virtual_Sweing_Unit_Web_Based.Services.Export;
using Virtual_Sweing_Unit_Web_Based.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// =====================================================================
// 🔹 CONFIGURATION & LOGGING
// =====================================================================
builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(builder.Environment.IsDevelopment() ? LogLevel.Debug : LogLevel.Information);
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// =====================================================================
// 🔹 AUTHENTICATION & AUTHORIZATION
// =====================================================================
// Cookies are shared across ports on the same host, so each instance
// needs its own cookie names. Derived from the port(s) it listens on.
var listenUrls = string.Join(";",
    new[] { builder.Configuration["urls"], builder.Configuration["ASPNETCORE_URLS"] }
    .Concat(builder.Configuration.GetSection("Kestrel:Endpoints").GetChildren().Select(c => c["Url"]))
    .Where(u => !string.IsNullOrWhiteSpace(u)));

var ports = Regex.Matches(listenUrls, @":(\d{2,5})")
    .Select(m => m.Groups[1].Value).Distinct().OrderBy(p => p);

// Optional override: set "Instance:Id" in appsettings if you ever need to force a value
var instanceId = builder.Configuration["Instance:Id"]
    ?? (ports.Any() ? string.Join("-", ports) : "default");

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(100000);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Name = $".LuckyKnits.Auth.{instanceId}";
    });

builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.FormFieldName = "__RequestVerificationToken";
    options.Cookie.Name = $".LuckyKnits.Antiforgery.{instanceId}";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.NumberHandling =
            System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddRazorPages();

// =====================================================================
// 🔹 DATABASE: ORACLE + DAPPER (new)
// =====================================================================
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IApplicationDbContext, ApplicationDbContext>();
builder.Services.AddScoped<IClientInfoProvider, ClientInfoProvider>();

// =====================================================================
// 🔹 DATABASE: SAP HANA (keep until all modules are migrated)
// =====================================================================
builder.Services.AddSingleton<SapHanaConnectionFactory>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var logger = sp.GetService<ILogger<SapHanaConnectionFactory>>();
    return new SapHanaConnectionFactory(configuration, logger);
});

builder.Services.AddScoped<System.Data.IDbConnection>(sp =>
    sp.GetRequiredService<SapHanaConnectionFactory>().CreateConnection());

builder.Services.AddScoped<SapHanaDataAccess>();

SqlMapper.AddTypeHandler(new HanaDecimalTypeHandler());
SqlMapper.AddTypeHandler(new NullableHanaDecimalTypeHandler());

builder.Services.AddOptions<ScanHistoryOptions>()
    .Bind(builder.Configuration.GetSection(ScanHistoryOptions.SectionName))
    .Validate(o => o.NewModuleStartDate > new DateTime(2000, 1, 1),
              "ScanHistory:NewModuleStartDate must be set in appsettings.json")
    .ValidateOnStart();

// =====================================================================
// 🔹 REPOSITORIES
// =====================================================================
builder.Services.AddScoped<IRepository<MachineBrand>, SapDapperRepository<MachineBrand>>();
builder.Services.AddScoped<IRepository<MachineType>, SapDapperRepository<MachineType>>();
builder.Services.AddScoped<IRepository<Machine>, SapDapperRepository<Machine>>();
builder.Services.AddScoped<IRepository<VirtualSewingLine>, SapDapperRepository<VirtualSewingLine>>();
builder.Services.AddScoped<IRepository<Employee>, SapDapperRepository<Employee>>();

builder.Services.AddScoped<IAuthorizationRepository, AuthorizationRepository>();
builder.Services.AddScoped<IMachineRepository, MachineRepository>();
builder.Services.AddScoped<ILineRepository, LineRepository>();
builder.Services.AddScoped<IModelRepository, ModelRepository>();
builder.Services.AddScoped<IModelOperationRepository, ModelOperationRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<ICmtRepository, CmtRepository>();
builder.Services.AddScoped<ILineMonitorRepository, LineMonitorRepository>();
builder.Services.AddScoped<IMachineMasterRepository, MachineMasterRepository>();
builder.Services.AddScoped<QCRepository>();
builder.Services.AddScoped<INewModelAssignmentRepository, ModelAssignmentRepository>();
builder.Services.AddScoped<IMachineLineStatusRepository, MachineLineStatusRepository>();
builder.Services.AddScoped<IOpSetupRepository, OpSetupRepository>();
builder.Services.AddScoped<IEfficiencyReportRepository, EfficiencyReportRepository>();
builder.Services.AddScoped<IUnitLineMapRepository, UnitLineMapRepository>();
builder.Services.AddScoped<INewOperationRepository, newOperationRepository>();
builder.Services.AddScoped<INewModelOperationRepository, NewModelOperationRepository>();
builder.Services.AddScoped<INewMachineAssignmentRepository, NewMachineAssignmentRepository>();
builder.Services.AddScoped<IInductionReportRepository, InductionReportRepository>();

// =====================================================================
// 🔹 SERVICES
// =====================================================================
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<CmtInductionService>();
builder.Services.AddScoped<ICmtOfflineService, CmtOfflineService>();

builder.Services.AddScoped<ILineMonitorService, LineMonitorService>();
builder.Services.AddScoped<IMachineLineStatusReportService, MachineLineStatusReportService>();
builder.Services.AddScoped<IMachineMasterService, MachineMasterService>();
builder.Services.AddScoped<QCService>();
builder.Services.AddScoped<CutPaperDataAccess>();
builder.Services.AddScoped<TallyService>();
builder.Services.AddScoped<IMachineLineStatusService, MachineLineStatusService>();
builder.Services.AddScoped<IMachineScanGuard, EmpScanMachineGuard>();
builder.Services.AddScoped<IOpMasterService, OpMasterService>();
builder.Services.AddScoped<ILineSetupService, LineSetupService>();
builder.Services.AddScoped<IEfficiencyReportService, EfficiencyReportService>();
builder.Services.AddSingleton<IEfficiencyExcelExporter, EfficiencyExcelExporter>();
builder.Services.AddSingleton<IEfficiencyPdfExporter, EfficiencyPdfExporter>();
builder.Services.AddScoped<IUnitLineMapService, UnitLineMapService>();
builder.Services.AddScoped<IMachineBrandService, MachineBrandService>();
builder.Services.AddScoped<IMachineTypeService, MachineTypeService>();
builder.Services.AddScoped<IMachineService, MachineService>();
builder.Services.AddScoped<ILineService, LineService>();
builder.Services.AddScoped<IModelService, ModelService>();
builder.Services.AddScoped<IModelOperationService, ModelOperationService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
//builder.Services.AddScoped<IMachineOperationHistoryService, MachineOperationHistoryService>();
builder.Services.AddScoped<IOperationService, OperationService>();
builder.Services.AddScoped<IInductionReportService, InductionReportService>();
builder.Services.AddScoped<INewOperationService, NewOperationService>();
builder.Services.AddScoped<INewModelOperationService, NewModelOperationService>();
builder.Services.AddScoped<INewMachineAssignmentService, NewMachineAssignmentService>();
builder.Services.AddScoped<ILineMonitorReportService, LineMonitorReportService>();

// =====================================================================
// 🔹 FLOW HCM
// =====================================================================
builder.Services.Configure<FlowHcmOptions>(builder.Configuration.GetSection("FlowHcmApi"));

builder.Services.AddHttpClient("FlowHcmClient", (sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<FlowHcmOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AutomaticDecompression = System.Net.DecompressionMethods.GZip
                           | System.Net.DecompressionMethods.Deflate
                           | System.Net.DecompressionMethods.Brotli
});

builder.Services.AddSingleton<IFlowHcmTokenProvider, FlowHcmTokenProvider>();
builder.Services.AddScoped<IEmployeeImageService, EmployeeImageService>();
builder.Services.AddSingleton<IIdGeneratorService, InMemoryIdGeneratorService>();

// =====================================================================
// 🔹 UTILITIES
// =====================================================================
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AllowNullCollections = true;
    cfg.AllowNullDestinationValues = true;
}, AppDomain.CurrentDomain.GetAssemblies());

builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

// =====================================================================
// 🔹 CORS (only listed origins)
// =====================================================================
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowedOrigins", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// =====================================================================
// 🔹 SESSION
// =====================================================================
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(10000);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.Name = $".LuckyKnits.Session.{instanceId}";
});

// =====================================================================
// 🔹 BUILD APPLICATION
// =====================================================================
var app = builder.Build();

var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
var diagnosticLogger = app.Services
    .GetRequiredService<ILoggerFactory>()
    .CreateLogger("HostDiagnostics");

lifetime.ApplicationStopping.Register(() =>
{
    diagnosticLogger.LogCritical("HOST SHUTDOWN REQUESTED at {Time}", DateTimeOffset.Now);
    Console.Error.WriteLine("HOST SHUTDOWN REQUESTED");
});

lifetime.ApplicationStopped.Register(() =>
{
    diagnosticLogger.LogCritical("HOST STOPPED at {Time}", DateTimeOffset.Now);
});

AppDomain.CurrentDomain.UnhandledException += (_, args) =>
{
    diagnosticLogger.LogCritical(
        args.ExceptionObject as Exception,
        "UNHANDLED PROCESS EXCEPTION. IsTerminating={IsTerminating}",
        args.IsTerminating);
};

// =====================================================================
// 🔹 MIDDLEWARE PIPELINE
// =====================================================================
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
if (!app.Environment.IsDevelopment())
    app.UseResponseCompression();

var employeeImagesPath = builder.Configuration["EmployeeImages:FolderPath"]
    ?? @"C:\Users\Administrator\Desktop\Images\FlowHcmImages";

Directory.CreateDirectory(employeeImagesPath);

app.UseStaticFiles(); // wwwroot
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(employeeImagesPath),
    RequestPath = "/employee-images"
});

app.UseRouting();
app.UseCors("AllowedOrigins");
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// =====================================================================
// 🔹 ROUTES
// =====================================================================
app.MapGet("/health", async (IApplicationDbContext db, CancellationToken ct) =>
{
    try
    {
        await db.ExecuteScalarAsync<int>("SELECT 1 FROM DUAL", ct: ct);
        return Results.Json(new { status = "healthy", timestamp = DateTime.UtcNow });
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Oracle health check failed");
        return Results.StatusCode(503);
    }
});

app.MapControllerRoute(name: "scan", pattern: "scan/{action}", defaults: new { controller = "Scan" }, constraints: new { action = "in|out|dashboard" });
app.MapControllerRoute(name: "cmtinduction", pattern: "cmt-induction", defaults: new { controller = "CmtInduction", action = "Index" });
app.MapControllerRoute(name: "machinemaster", pattern: "machinemaster/{action=Index}/{id?}", defaults: new { controller = "MachineMaster" });
app.MapControllerRoute(name: "cmtoffline", pattern: "cmt-offline/{action=Index}/{id?}", defaults: new { controller = "CmtOffline" });
app.MapControllerRoute(name: "default", pattern: "{controller=Account}/{action=Login}/{id?}");

app.MapRazorPages();
app.MapControllers();

// =====================================================================
// 🔹 STARTUP VALIDATION
// =====================================================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        services.GetRequiredService<SapHanaConnectionFactory>();
        services.GetRequiredService<IApplicationDbContext>();
        services.GetRequiredService<IClientInfoProvider>();
        services.GetRequiredService<IMachineService>();
        services.GetRequiredService<IMachineTypeService>();
        services.GetRequiredService<IMachineBrandService>();

        app.Logger.LogInformation("✅ All services resolved successfully");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "❌ Startup validation failed");
        throw;
    }
}

app.Logger.LogInformation("🚀 Application starting");
await app.RunAsync();

public partial class Program { }