using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Data;
using Wishlist.Api.Data.Repositories;
using Wishlist.Api.Filters;
using Wishlist.Api.OpenApi;
using Wishlist.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// adding database
var connectionString = builder.Configuration.GetConnectionString("WishlistDb");
builder.Services.AddDbContext<WishlistDbContext>(options =>
    options.UseSqlServer(connectionString));

// registering repository
builder.Services.AddScoped<IListRepository, ListRepository>();
builder.Services.AddScoped<IGroupRepository, GroupRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// registering services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IListService, ListService>();
builder.Services.AddScoped<IGroupService, GroupService>();

// Add services to the container.

// CORS: let the React UI (Vite dev server, a different origin) call the API from the browser,
// including the custom X-User-Id header, which makes the browser send an OPTIONS preflight first.
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicies.WishlistUi, policy => policy
        .WithOrigins("http://localhost:5173")
        .WithHeaders(CurrentUser.HeaderName, "Content-Type")
        .WithMethods("GET", "POST", "PUT", "DELETE")));

// Every controller action first checks the X-User-Id header (401 if it is missing or unknown).
builder.Services.AddControllers(options => options.Filters.Add<CurrentUserFilter>());
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<UserIdHeaderTransformer>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Swagger UI at /swagger, reading the document served by MapOpenApi.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Wishlist API v1"));
}

app.UseHttpsRedirection();

// Before authorization, so the preflight is answered before any user check runs.
app.UseCors(CorsPolicies.WishlistUi);

app.UseAuthorization();

app.MapControllers();

app.Run();

/// <summary>
/// Names of the CORS policies.
/// </summary>
internal static class CorsPolicies
{
    /// <summary>The React UI served by the Vite dev server at http://localhost:5173.</summary>
    public const string WishlistUi = "WishlistUi";
}
