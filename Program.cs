using CourseManagementSystem.Data;
using CourseManagementSystem.Models;
using CourseManagementSystem.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
namespace CourseManagementSystem
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ==========================================================================
            // 1. Database Configuration
            // ==========================================================================
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            // ==========================================================================
            // 2. Globalization & Localization (Setup System Culture)
            // ==========================================================================
            var culture = new CultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            builder.Services.AddLocalization(options =>
            {
                options.ResourcesPath = "Resources";
            });

            // ==========================================================================
            // 3. Identity & Authentication Security Configuration
            // ==========================================================================
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // إعدادات الباسورد المريحة للـ Testing في المعمل
                options.Password.RequireDigit = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;

                // تفعيل وتأكيد حماية قفل الحساب عند التخمين (Lockout)
                options.Lockout.AllowedForNewUsers = true;            // تفعيل الميزة للمستخدمين الجدد
                options.Lockout.MaxFailedAccessAttempts = 5;          // أقصى عدد محاولات خاطئة قبل القفل
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5); // مدة قفل الحساب
            })
 .AddEntityFrameworkStores<ApplicationDbContext>()
 .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            // ==========================================================================
            // 4. MVC Architecture & Razor Pages
            // ==========================================================================
            builder.Services
                .AddControllersWithViews()
                .AddViewLocalization();

            builder.Services.AddRazorPages();




            // ==========================================================================
            // 5. Dependency Injection (Register All Repositories)
            // ==========================================================================
            builder.Services.AddScoped<ICourseRepository, CourseRepository>();
            builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
            builder.Services.AddScoped<ISectionRepository, SectionRepository>();
            builder.Services.AddScoped<ILessonRepository, LessonRepository>();
            builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
            builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
            builder.Services.AddScoped<IWishlistRepository, WishlistRepository>();
            builder.Services.AddScoped<ICartRepository, CartRepository>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();

            // Build the Web Application
            var app = builder.Build();

            // ==========================================================================
            // 6. Database Seeding (Roles & Initial Data)
            // ==========================================================================
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;

                // 1. تشغيل الـ SeedData الرئيسي إذا كان غير معلق
                // await SeedData.Initialize(services);

                // 2. إنشاء الأدوار التلقائية (Roles Seeding) لضمان عدم حدوث NullReference لاحقاً
                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                var roles = new[] { "Admin", "Instructor", "Student" };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        await roleManager.CreateAsync(new IdentityRole(role));
                    }
                }
            }

            // ==========================================================================
            // 7. HTTP Request Pipeline (Middleware)
            // ==========================================================================
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts(); // تفعيل الحماية في الـ Production
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles(); // لضمان قراءة ملفات الـ CSS والـ JS والصور بكل كفاءة

            app.UseRouting();

            // ترتيب الميدل وير ده مهم جداً: الـ Localization الأول ثم الـ Auth
            var supportedCultures = new[] { "en", "ar" };
            var localizationOptions = new RequestLocalizationOptions()
                .SetDefaultCulture("en")
                .AddSupportedCultures(supportedCultures)
                .AddSupportedUICultures(supportedCultures);

            app.UseRequestLocalization(localizationOptions);

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            // ==========================================================================
            // 8. Routing Configuration
            // ==========================================================================
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapRazorPages().WithStaticAssets();

            // Run the App
            app.Run();
        }
    }
}