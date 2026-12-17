using Microsoft.EntityFrameworkCore;
using Wishlist.Api.Data;
using Wishlist.Api.Data.Repositories;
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
builder.Services.AddScoped<IListService, ListService>();
builder.Services.AddScoped<IGroupService, GroupService>();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
