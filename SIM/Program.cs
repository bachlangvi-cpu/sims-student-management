
using Microsoft.EntityFrameworkCore;
using SIM.SimsDB;
using SIM.Interfaces;
using SIM.Repositories;
using SIM.Services;

namespace SIM
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Connect to database
            builder.Services.AddDbContext<SimsDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultSqlServer")
                )
            );

            // Register Repository
            builder.Services.AddScoped<IUserRepository, UserRepositories>();

            // Register Service
            builder.Services.AddScoped<IUserService, UserService>();

            // Add MVC
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // Configure HTTP request pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Login}/{action=Index}/{id?}"
            );

            app.Run();
        }
    }
}
