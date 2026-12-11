using DispatchQueue.Data;
using DispatchQueue.Repositories;
using DispatchQueue.Services;
using Microsoft.EntityFrameworkCore;

namespace DispatchQueue
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("The DefaultConnection connection string is not configured.");

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(connectionString));
            builder.Services.AddScoped<IDispatcherRepository, DispatcherRepository>();
            builder.Services.AddScoped<IJobRepository, JobRepository>();
            builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
            builder.Services.AddScoped<DispatchersService>();
            builder.Services.AddScoped<JobsService>();
            builder.Services.AddScoped<IClaimService, ClaimService>();
            builder.Services.AddControllers();
            builder.Services.AddCors(options =>
                options.AddDefaultPolicy(policy =>
                    policy
                        .WithOrigins("http://localhost:4200")
                        .WithMethods("GET", "POST")
                        .WithHeaders("Content-Type")));

            var host = builder.Build();

            await using (var scope = host.Services.CreateAsyncScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await dbContext.Database.MigrateAsync();
            }

            host.UseCors();
            host.MapControllers();
            await host.RunAsync();
        }
    }
}
