using Microsoft.EntityFrameworkCore;
using Student_Login.Controllers;
using Student_Login.Data;
using Student_Login.Services;

namespace Student_Login
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));




            builder.Services.AddScoped<IEmailService, EmailService>();



            builder.Services.AddDistributedMemoryCache();  // Add this line - required for session storage
            builder.Services.AddSession();                 // You already have this, good!

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseStaticFiles();

            app.UseRouting();

            app.UseSession();   // <-- **Add this line!** Enables session middleware

            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Register}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
