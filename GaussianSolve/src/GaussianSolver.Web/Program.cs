using GaussianSolver.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddGaussianSolverInfrastructure(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Add ConnectionStrings:DefaultConnection before starting the application."));
builder.Services.AddSingleton(GaussianSolver.MathEngine.Numbers.FractionNumeric.Instance);
builder.Services.AddSingleton<GaussianSolver.MathEngine.Expressions.LinearEquationSystemParser>();
builder.Services.AddScoped(_ => new GaussianSolver.MathEngine.LinearAlgebra.GaussianEliminationSolver<
    GaussianSolver.MathEngine.Numbers.Fraction>(GaussianSolver.MathEngine.Numbers.FractionNumeric.Instance));
builder.Services.AddScoped<GaussianSolver.Application.Cqrs.IRequestDispatcher,
    GaussianSolver.Application.Cqrs.RequestDispatcher>();

var app = builder.Build();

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
