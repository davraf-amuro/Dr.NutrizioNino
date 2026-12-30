using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Dr.NutrizioNino.Api.DeviceAuth;
using Dr.NutrizioNino.Api.Endpoints;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Mcp;
using Dr.NutrizioNino.Api.Middleware;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.ServiceAuth;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Services.Vision;
using Dr.NutrizioNino.Api.Transformers;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using TinyHelpers.AspNetCore.Extensions;
using TinyHelpers.AspNetCore.OpenApi;

try
{
    var permitGetPost = "permitGetPost";
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services);
    });
    Log.Information("Application building..................");

    //carico i parametri di configurazione dal config
    builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);
    builder.Configuration.AddEnvironmentVariables(); //si assicura di ereditare le variabili d'ambiente, serve soprattutto in docker
    //abilito il versionamento delle api
    builder.Services.AddApiVersioning(options =>
    {
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
        options.DefaultApiVersion = ApiVersionFactory.Version1;
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    }).AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

    //uso OpenApi di microsoft    
    builder.Services.AddOpenApi(options =>
    {
        //aggiungo informazioni sul documento
        options.AddDocumentTransformer<AddDocumentInformations>();
        //avviso Openapi che deve tener conto degli headers di sicurezza (per la UI)
        options.AddOperationTransformer<AddHeaders>();
        //documento gli schemi di autenticazione (JWT, X-Device-Key, X-Service-Key) e quale vale per ogni operazione
        options.AddDocumentTransformer<AddSecurity>();
        options.AddOperationTransformer<AddSecurity>();
        options.AddOperationTransformer<AddGenericsInformations>();
        options.AddDefaultProblemDetailsResponse();
    });

    builder.Services.AddDefaultProblemDetails();
    builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();
    builder.Services.AddDefaultExceptionHandler();

    builder.Services.ConfigureHttpJsonOptions(o =>
        o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    //aggiungi i servizi
    builder.Services.AddDbContextFactory<DrNutrizioNinoContext>(options =>
    {
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("DrNutrizioNinoSql"),
            sql => sql.EnableRetryOnFailure(
                maxRetryCount: SqlResilience.MaxRetryCount,
                maxRetryDelay: TimeSpan.FromSeconds(SqlResilience.MaxRetryDelaySeconds),
                errorNumbersToAdd: SqlResilience.AdditionalTransientErrorNumbers));
        // UpdatedAt delle entità sincronizzate con l'app Android (pull incrementale)
        options.AddInterceptors(new SyncTimestampInterceptor());
        if (builder.Environment.IsDevelopment())
        {
            // Valori dei parametri SQL e log su console: solo in Development, mai in produzione (dati personali nei log)
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
            options.LogTo(Console.WriteLine, LogLevel.Information);
        }
    });

    // Identity
    builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(opt =>
    {
        opt.Password.RequiredLength = 8;
        opt.Password.RequireNonAlphanumeric = false;
        opt.Password.RequireUppercase = false;
        opt.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<DrNutrizioNinoContext>()
    .AddDefaultTokenProviders();

    // JWT Bearer — sovrascrive esplicitamente gli scheme default impostati da AddIdentity
    var jwtSecret = builder.Configuration["Jwt:Secret"]!;
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    // Schema dedicato all'endpoint MCP locale (header X-Api-Key), separato dal JWT degli utenti.
    .AddScheme<AuthenticationSchemeOptions, McpApiKeyAuthenticationHandler>(McpApiKeyAuthenticationHandler.SchemeName, null)
    // Schema per gli endpoint service/* usati da dr-photodrop (header X-Service-Key), chiave distinta da quella MCP.
    .AddScheme<AuthenticationSchemeOptions, ServiceApiKeyAuthenticationHandler>(ServiceApiKeyAuthenticationHandler.SchemeName, null)
    // Schema per gli endpoint sync/* usati dall'app Android (header X-Device-Key): token per dispositivo, legato a un utente e revocabile.
    .AddScheme<AuthenticationSchemeOptions, DeviceKeyAuthenticationHandler>(DeviceKeyAuthenticationHandler.SchemeName, null)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.FromMinutes(5)
        };
    });

    // Authorization
    builder.Services.AddAuthorization(opt =>
    {
        opt.AddPolicy(AuthPolicies.AdminOnly, p => p.RequireRole("Admin"));
        opt.AddPolicy(ServiceApiKeyAuthenticationHandler.PolicyName, p => p
            .AddAuthenticationSchemes(ServiceApiKeyAuthenticationHandler.SchemeName)
            .RequireAuthenticatedUser());
        opt.AddPolicy(DeviceKeyAuthenticationHandler.PolicyName, p => p
            .AddAuthenticationSchemes(DeviceKeyAuthenticationHandler.SchemeName)
            .RequireAuthenticatedUser());
        opt.AddPolicy(McpApiKeyAuthenticationHandler.PolicyName, p => p
            .AddAuthenticationSchemes(McpApiKeyAuthenticationHandler.SchemeName)
            .RequireAuthenticatedUser());
    });

    // Accesso di servizio (photodrop): senza Service:ApiKey e Service:OwnerId gli endpoint service/* rispondono 401.
    builder.Services.AddOptions<ServiceOptions>()
        .Bind(builder.Configuration.GetSection(ServiceOptions.SectionName))
        .Validate(o => string.IsNullOrWhiteSpace(o.ApiKey) || o.ApiKey.Length >= ServiceOptions.MinApiKeyLength,
            $"Service:ApiKey must be at least {ServiceOptions.MinApiKeyLength} characters.")
        .ValidateOnStart();

    // Server MCP locale: alimenti dalle foto delle etichette. Senza Mcp:ApiKey l'endpoint rifiuta tutto.
    builder.Services.AddOptions<McpOptions>()
        .Bind(builder.Configuration.GetSection(McpOptions.SectionName))
        .Validate(o => !o.IsEnabled || o.ApiKey!.Length >= McpOptions.MinApiKeyLength,
            $"Mcp:ApiKey must be at least {McpOptions.MinApiKeyLength} characters.")
        .Validate(o => o.Port is null or (> 0 and <= ushort.MaxValue), $"Mcp:Port must be between 1 and {ushort.MaxValue}.")
        .ValidateOnStart();
    builder.Services.AddMcpServer(options => options.ServerInstructions = NutrizioNinoTools.ServerInstructions)
        .WithHttpTransport(options => options.Stateless = true)
        .WithTools<NutrizioNinoTools>();

    builder.Services.AddScoped<DrRepository>();
    builder.Services.AddScoped<BrandService>();
    builder.Services.AddScoped<FoodService>();
    builder.Services.AddScoped<RecipeService>();
    builder.Services.AddScoped<NutrientService>();
    builder.Services.AddScoped<UnitsOfMeasureService>();
    builder.Services.AddScoped<SupermarketService>();
    builder.Services.AddScoped<CategoryService>();
    builder.Services.AddScoped<AuthService>();
    builder.Services.AddScoped<AdminUserService>();
    builder.Services.AddScoped<UserProfileService>();
    builder.Services.AddScoped<SciaudoneCardService>();
    builder.Services.AddScoped<EnergyCardService>();
    builder.Services.AddScoped<DailySimulationService>();
    builder.Services.AddScoped<DailySimulationSectionService>();
    builder.Services.AddScoped<NutritionalTargetService>();
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddScoped<FoodIssueService>();
    builder.Services.AddScoped<DiaryService>();
    builder.Services.AddScoped<PortionMeasureService>();
    builder.Services.AddScoped<FoodDraftService>();
    builder.Services.AddScoped<SyncService>();

    // Validatori degli input esterni
    builder.Services.AddScoped<IValidator<CompareRecipesRequest>, CompareRecipesRequestValidator>();
    builder.Services.AddScoped<IValidator<AddProfileEntryRequest>, AddProfileEntryRequestValidator>();
    builder.Services.AddScoped<IValidator<UpdateBirthdateRequest>, UpdateBirthdateRequestValidator>();
    builder.Services.AddScoped<IValidator<AddWeightRequest>, AddWeightRequestValidator>();
    builder.Services.AddScoped<IValidator<SetEnergyPaceRequest>, SetEnergyPaceRequestValidator>();
    builder.Services.AddScoped<IValidator<SetNutritionalTargetDto>, SetNutritionalTargetDtoValidator>();
    builder.Services.AddScoped<IValidator<FoodDashboardFilter>, FoodDashboardFilterValidator>();
    builder.Services.AddScoped<IValidator<RecipeDashboardFilter>, RecipeDashboardFilterValidator>();
    builder.Services.AddScoped<IValidator<DashboardPage>, DashboardPageValidator>();
    builder.Services.AddScoped<IValidator<FoodDraft>, FoodDraftValidator>();
    builder.Services.AddScoped<IValidator<ReportFoodIssueRequest>, ReportFoodIssueRequestValidator>();
    builder.Services.AddScoped<IValidator<ExtractNutrientsRequest>, ExtractNutrientsRequestValidator>();
    builder.Services.AddScoped<IValidator<DiaryEntryRequest>, DiaryEntryRequestValidator>();
    builder.Services.AddScoped<ServiceDiaryEntryRequestValidator>();
    builder.Services.AddScoped<IValidator<DiaryEntryUpdateRequest>, DiaryEntryUpdateRequestValidator>();
    builder.Services.AddScoped<IValidator<DiaryDaysQuery>, DiaryDaysQueryValidator>();
    builder.Services.AddScoped<IValidator<DiaryAnalysisQuery>, DiaryAnalysisQueryValidator>();
    builder.Services.AddScoped<IValidator<PortionMeasureRequest>, PortionMeasureRequestValidator>();
    builder.Services.AddScoped<IValidator<CreateRecipeDto>, CreateRecipeDtoValidator>();
    builder.Services.AddScoped<IValidator<UpdateRecipeRequest>, UpdateRecipeRequestValidator>();
    builder.Services.AddScoped<IValidator<McpCreateRecipeRequest>, McpCreateRecipeRequestValidator>();
    builder.Services.AddScoped<IValidator<CreateDeviceTokenRequest>, CreateDeviceTokenRequestValidator>();
    builder.Services.AddScoped<IValidator<SyncPullQuery>, SyncPullQueryValidator>();
    builder.Services.AddScoped<IValidator<SyncDiaryPushRequest>, SyncDiaryPushRequestValidator>();
    builder.Services.AddScoped<IValidator<SyncDiaryChange>, SyncDiaryChangeValidator>();
    builder.Services.AddScoped<IValidator<SyncRecipePushRequest>, SyncRecipePushRequestValidator>();
    builder.Services.AddScoped<IValidator<SyncRecipeCreate>, SyncRecipeCreateValidator>();

    builder.Services.AddHttpClient();
    builder.Services.AddHttpClient("ollama", (sp, client) =>
    {
        var cfg = sp.GetRequiredService<IConfiguration>();
        var minutes = cfg.GetValue<int>("Vision:Ollama:TimeoutMinutes", 10);
        client.Timeout = TimeSpan.FromMinutes(minutes);
    });
    builder.Services.AddScoped<VisionExtractionService>();
    builder.Services.AddSingleton<UnitConversionService>();
    builder.Services.AddSingleton<DatabaseStartupService>();
    builder.Services.AddHostedService<CacheCleanupService>();

    // Vision providers — registrati come singleton per SemaphoreSlim in OllamaVisionProvider
    builder.Services.AddSingleton<IVisionProvider, OllamaVisionProvider>();
    builder.Services.AddSingleton<IVisionProvider, ClaudeVisionProvider>();
    builder.Services.AddSingleton<IVisionProvider, AzureVisionProvider>();
    builder.Services.AddSingleton<VisionProviderFactory>();

    // Rate limiting
    builder.Services.AddRateLimiter(options =>
    {
        options.AddSlidingWindowLimiter("vision", opt =>
        {
            opt.PermitLimit = 3;
            opt.Window = TimeSpan.FromMinutes(1);
            opt.SegmentsPerWindow = 3;
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0;
        });
        options.AddSlidingWindowLimiter("aliases", opt =>
        {
            opt.PermitLimit = 10;
            opt.Window = TimeSpan.FromMinutes(1);
            opt.SegmentsPerWindow = 2;
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0;
        });
        options.AddSlidingWindowLimiter("food-search", opt =>
        {
            opt.PermitLimit = 30;
            opt.Window = TimeSpan.FromMinutes(1);
            opt.SegmentsPerWindow = 3;
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0;
        });
        options.AddSlidingWindowLimiter("mcp", opt =>
        {
            opt.PermitLimit = 60;
            opt.Window = TimeSpan.FromMinutes(1);
            opt.SegmentsPerWindow = 3;
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0;
        });
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    });

    var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(name: permitGetPost
            , policy =>
            {
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyHeader()
                      .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                      .AllowCredentials();
            });
    });

    var app = builder.Build();
    Log.Information("Application builded..................");

    // Configure the HTTP request pipeline.
    //creo il set versionamento per gli endpoint
    var versionSet = app.NewApiVersionSet()
        .HasApiVersion(ApiVersionFactory.Version1)
        .ReportApiVersions()
        .Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.DarkMode = false;
            options.DefaultHttpClient = new KeyValuePair<ScalarTarget, ScalarClient>(ScalarTarget.CSharp, ScalarClient.HttpClient);
        });
    }

    // Prima di tutto il resto: sulle porte diverse da Mcp:Port l'endpoint MCP non esiste, nemmeno con la chiave giusta.
    app.UseMiddleware<McpPortMiddleware>();
    app.UseCors(permitGetPost);
    app.UseRateLimiter();
    app.UseHttpsRedirection();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseMiddleware<HttpContextLogger>();

    //aggiungi gli endpoint
    app.MapsFoodsEndpoints(versionSet);
    app.MapsRecipesEndpoints(versionSet);
    app.MapsBrandsEndpoints(versionSet);
    app.MapsNutrientsEndpoints(versionSet);
    app.MapUnitsOfMeasureEndpoints(versionSet);
    app.MapsSupermarketsEndpoints(versionSet);
    app.MapsCategoriesEndpoints(versionSet);
    app.MapsAuthEndpoints(versionSet, app.Environment);
    app.MapsAdminEndpoints(versionSet);
    app.MapsUserProfileEndpoints(versionSet);
    app.MapDailySimulationEndpoints(versionSet);
    app.MapsDailySimulationSectionEndpoints(versionSet);
    app.MapNutritionalTargetEndpoints(versionSet);
    app.MapFoodVisionEndpoints(versionSet);
    app.MapVisionProvidersEndpoints(versionSet);
    app.MapNutrientAliasEndpoints(versionSet);
    app.MapUserPreferencesEndpoints(versionSet);
    app.MapFoodIssuesEndpoints(versionSet);
    app.MapDiaryEndpoints(versionSet);
    app.MapPortionMeasureEndpoints(versionSet);
    app.MapServiceEndpoints(versionSet);
    app.MapDeviceTokenEndpoints(versionSet);
    app.MapSyncEndpoints(versionSet);
    app.MapHealthEndpoints(versionSet);

    // Endpoint MCP, chiave X-Api-Key. In Docker risponde solo sulla porta Mcp:Port, pubblicata su 127.0.0.1 (McpPortMiddleware).
    var mcpOptions = app.Services.GetRequiredService<IOptions<McpOptions>>().Value;
    if (mcpOptions is { IsEnabled: true, Port: null } && !app.Environment.IsDevelopment())
    {
        Log.Warning("Mcp:Port is not set: the MCP endpoint answers on every published port");
    }

    app.MapMcp(McpOptions.EndpointPath)
        .RequireAuthorization(McpApiKeyAuthenticationHandler.PolicyName)
        .RequireRateLimiting("mcp");

    // SEED: garantisce che i ruoli esistano al primo avvio.
    // Resiliente: se il DB non è raggiungibile, l'API parte comunque in stato degradato.
    // Lo stato è consultabile su /api/v1/status e il retry su /api/v1/status/retry-database.
    var dbStartup = app.Services.GetRequiredService<DatabaseStartupService>();
    if (!await dbStartup.TryInitializeAsync(CancellationToken.None))
    {
        Log.Warning("Database non raggiungibile all'avvio: l'API parte in stato degradato. Stato su /api/v1/status, retry su /api/v1/status/retry-database");
    }

    //Log.Information($"Security Protocols Allowed: {ServicePointManager.SecurityProtocol}");
    Log.Information("Application running..................");
    app.Run();

}
catch (Exception ex)
{
    Log.Fatal(ex, "Application start-up failed");
    throw;
}

//non mi ricordo ma mi sembra importante
public partial class Program { }
