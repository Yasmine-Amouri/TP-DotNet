using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp4.Data;
using tp4.Repositories;
using tp4.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2")));

builder.Services.AddScoped(
    typeof(IGenericRepository<,>),
    typeof(GenericRepository<,>));
    
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IRentalService, RentalService>();

builder.Services.AddSingleton<IMongoClient>(_ =>
    new MongoClient(builder.Configuration["MongoDb:ConnectionString"]
        ?? throw new InvalidOperationException("MongoDb:ConnectionString is missing.")));
builder.Services.AddScoped<IReviewRepository, MongoReviewRepository>();

var app = builder.Build();

// le SQL de la requête paginée sans ajouter de contrôleur.
if (args.Contains("--sql-demo"))
{
    using var scope = app.Services.CreateScope();
    var movieService = scope.ServiceProvider.GetRequiredService<IMovieService>();
    await movieService.GetAvailableMoviesByGenreAsync(
        Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"),
        page: 1,
        pageSize: 5);
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
