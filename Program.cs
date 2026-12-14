using Microsoft.EntityFrameworkCore;
using SmartLiftQueueSystem.Data;
using SmartLiftQueueSystem.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSession();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!db.Lifts.Any())
    {
        db.Lifts.AddRange(
            new Lift { Name = "Lift 1", FloorsServed = "1,2,3,4,5,6,7,8,9,10,11,12", IsActive = true, Capacity = 20 },
            new Lift { Name = "Lift 2", FloorsServed = "1,4,7,10", IsActive = true, Capacity = 20 },
            new Lift { Name = "Lift 3", FloorsServed = "1,5,8,11", IsActive = true, Capacity = 20 },
            new Lift { Name = "Lift 4", FloorsServed = "1,6,9,12", IsActive = false, Capacity = 20 }
        );
        db.SaveChanges();
    }
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!db.Guards.Any())
    {
        db.Guards.Add(new Guard
        {
            FullName = "Test Guard",
            Email = "guard@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("guard123")
        });
        db.SaveChanges();
    }
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!db.Admins.Any())
    {
        db.Admins.Add(new Admin
        {
            FullName = "Test Admin",
            Email = "admin@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123")
        });
        db.SaveChanges();
    }
}
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();