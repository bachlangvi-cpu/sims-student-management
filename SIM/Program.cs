using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SIM.Models;
using SIM.Repositories.Sql;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using SIM.Interfaces;
using SIM.Repositories;

using SIM.Services;
using SIM.SimsDB;

namespace SIM;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddDbContext<SimsDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultSqlServer")));
        builder.Services.AddScoped<IUserRepository, UserRepositories>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IAcademicRepository, SqlAcademicRepository>();
        builder.Services.AddScoped<AcademicSchema>();
        builder.Services.AddScoped<StudentRegistrationService>();
        builder.Services.AddSingleton<IEnrollmentPolicy, ProgramEnrollmentPolicy>();
        builder.Services.AddScoped<AcademicService>();
        builder.Services.AddScoped<AcademicQueries>();
        builder.Services.AddScoped<AcademicCsvExport>();
        builder.Services.AddScoped<TrainingSchema>();
        builder.Services.AddScoped<PortalSchema>();
        builder.Services.AddScoped<PortalQueries>();
        builder.Services.AddScoped<PortalRegistration>();
        builder.Services.AddScoped<PortalProfiles>();
        builder.Services.AddScoped<PortalSamples>();
        builder.Services.AddScoped<ClassRepository>();
        builder.Services.AddScoped<ClassCatalog>();
        builder.Services.AddScoped<ClassEnrollmentPolicy>();
        builder.Services.AddScoped<ClassGrades>();
        builder.Services.AddScoped<WeeklySchedules>();
        builder.Services.AddScoped<RegistrationRequests>();
        builder.Services.AddScoped<AccountAdministration>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<AcademicClock>();

        builder.Services.AddControllersWithViews(options =>
        {
            var messages = options.ModelBindingMessageProvider;
            messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Giá trị «{value}» không hợp lệ cho {field}.");
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị «{value}» không hợp lệ.");
            messages.SetUnknownValueIsInvalidAccessor(field => $"Giá trị của {field} không hợp lệ.");
            messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
            messages.SetValueIsInvalidAccessor(value => $"Giá trị «{value}» không hợp lệ.");
            messages.SetValueMustBeANumberAccessor(field => $"{field} phải là số.");
            messages.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
            messages.SetValueMustNotBeNullAccessor(_ => "Vui lòng nhập giá trị.");
            messages.SetMissingBindRequiredValueAccessor(field => $"Vui lòng nhập {field}.");
            messages.SetMissingKeyOrValueAccessor(() => "Thiếu thông tin bắt buộc.");
            messages.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
        });
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Login";
                options.AccessDeniedPath = "/Login/Denied";
                options.Cookie.Name = "SIM.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.Events.OnValidatePrincipal = async context =>
                {
                    var principal = context.Principal;
                    var users = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
                    if (int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
                        principal?.FindFirstValue(ClaimTypes.Role) is { } role && await users.IsActiveAccountAsync(id, role))
                        return;
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                };
            });
        builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var schema = scope.ServiceProvider.GetRequiredService<AcademicSchema>();
            schema.Initialize();
            scope.ServiceProvider.GetRequiredService<TrainingSchema>().Initialize();
            scope.ServiceProvider.GetRequiredService<PortalSchema>().Initialize();
            if (!args.Contains("--import-legacy-csv", StringComparer.Ordinal))
            {
                scope.ServiceProvider.GetRequiredService<AccountAdministration>().CompleteLegacyStudentProfiles();
                scope.ServiceProvider.GetRequiredService<RegistrationRequests>().CompleteLegacyRetakes();
            }
            if (args.Contains("--initialize-schema", StringComparer.Ordinal))
                return;
            if (args.Contains("--import-legacy-csv", StringComparer.Ordinal))
            {
                var directory = Path.Combine(app.Environment.ContentRootPath, "App_Data");
                if (!schema.ImportLegacy(directory))
                    throw new InvalidOperationException("Import requires empty academic tables.");
                return;
            }
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseRequestLocalization(new RequestLocalizationOptions
        {
            // HTML number fields still post values such as 6.25.
            DefaultRequestCulture = new RequestCulture("en", "vi-VN"),
            SupportedCultures = [CultureInfo.GetCultureInfo("en")],
            SupportedUICultures = [CultureInfo.GetCultureInfo("vi-VN")],
            RequestCultureProviders = [],
            ApplyCurrentCultureToResponseHeaders = true,
        });
        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllerRoute("default", "{controller=Login}/{action=Index}/{id?}");
        app.Run();
    }
}
