using Disaster_App.Data;
using Disaster_App.Models;
using Microsoft.EntityFrameworkCore;

namespace Disaster_App.Tests.Integration
{
    public class PerformanceIntegrationTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly DbContextOptions<ApplicationDbContext> _options;

        public PerformanceIntegrationTests()
        {
            _options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(_options);
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();
        }

        public void Dispose()
        {
            _context?.Dispose();
        }

        [Fact]
        public async Task Large_Dataset_Performance_Test()
        {
            // Arrange - Create large dataset
            var users = new List<User>();
            for (int i = 0; i < 1000; i++)
            {
                users.Add(new User
                {
                    FullName = $"User {i}",
                    Email = $"user{i}@test.com",
                    PasswordHash = $"hash{i}",
                    Role = i % 3 == 0 ? "Admin" : (i % 2 == 0 ? "Volunteer" : "User")
                });
            }

            var startTime = DateTime.Now;

            // Act - Bulk insert
            _context.Users.AddRange(users);
            await _context.SaveChangesAsync();

            var insertTime = DateTime.Now - startTime;

            // Assert - Insert should complete in reasonable time
            Assert.True(insertTime.TotalSeconds < 10, $"Bulk insert took too long: {insertTime.TotalSeconds} seconds");

            // Act - Query performance
            startTime = DateTime.Now;
            var adminUsers = await _context.Users
                .Where(u => u.Role == "Admin")
                .ToListAsync();
            var queryTime = DateTime.Now - startTime;

            // Assert - Query should be fast
            Assert.True(queryTime.TotalMilliseconds < 1000, $"Query took too long: {queryTime.TotalMilliseconds} ms");
            Assert.True(adminUsers.Count > 0);
        }

        [Fact]
        public async Task Complex_Join_Query_Performance()
        {
            // Arrange - Create related data
            var users = new List<User>();
            var volunteers = new List<Volunteer>();
            var tasks = new List<VolunteerTask>();

            for (int i = 1; i <= 100; i++)
            {
                var user = new User
                {
                    UserID = i,
                    FullName = $"Volunteer User {i}",
                    Email = $"volunteer{i}@test.com",
                    PasswordHash = $"hash{i}",
                    Role = "Volunteer"
                };
                users.Add(user);

                var volunteer = new Volunteer
                {
                    VolunteerID = i,
                    UserID = i,
                    Skills = $"Skills {i}",
                    Availability = "Flexible"
                };
                volunteers.Add(volunteer);

                for (int j = 1; j <= 5; j++)
                {
                    tasks.Add(new VolunteerTask
                    {
                        TaskName = $"Task {i}-{j}",
                        Description = $"Description {i}-{j}",
                        Status = j % 3 == 0 ? "Completed" : "Open",
                        AssignedTo = i,
                        CreatedAt = DateTime.Now.AddDays(-j)
                    });
                }
            }

            _context.Users.AddRange(users);
            _context.Volunteers.AddRange(volunteers);
            _context.VolunteerTasks.AddRange(tasks);
            await _context.SaveChangesAsync();

            // Act - Complex join query
            var startTime = DateTime.Now;

            var volunteerTasks = await _context.VolunteerTasks
                .Include(t => t.AssignedVolunteer)
                .ThenInclude(v => v.User)
                .Where(t => t.Status == "Open")
                .OrderBy(t => t.CreatedAt)
                .Select(t => new
                {
                    TaskName = t.TaskName,
                    VolunteerName = t.AssignedVolunteer.User.FullName,
                    Skills = t.AssignedVolunteer.Skills,
                    CreatedDate = t.CreatedAt
                })
                .ToListAsync();

            var queryTime = DateTime.Now - startTime;

            // Assert
            Assert.True(queryTime.TotalMilliseconds < 500, $"Complex query took too long: {queryTime.TotalMilliseconds} ms");
            Assert.True(volunteerTasks.Count > 0);
        }

        [Fact]
        public async Task Index_Performance_Test()
        {
            // Arrange - Create indexes by querying on different fields
            var users = await _context.Users.ToListAsync();
            var incidents = await _context.Incidents.ToListAsync();
            var donations = await _context.Donations.ToListAsync();

            // Act - Test various query patterns that should use indexes
            var startTime = DateTime.Now;

            // Query by email (should be fast with proper indexing)
            var userByEmail = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == "user@test.com");

            // Query by role with ordering
            var volunteers = await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == "Volunteer")
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // Query with date range
            var recentIncidents = await _context.Incidents
                .AsNoTracking()
                .Where(i => i.DateReported >= DateTime.Now.AddDays(-30))
                .ToListAsync();

            var totalTime = DateTime.Now - startTime;

            // Assert
            Assert.True(totalTime.TotalMilliseconds < 1000, $"Queries took too long: {totalTime.TotalMilliseconds} ms");
        }

        [Fact]
        public async Task Memory_Efficiency_Test()
        {
            // Arrange
            var initialMemory = GC.GetTotalMemory(true);

            // Act - Create and process large dataset
            var donations = new List<Donation>();
            for (int i = 0; i < 500; i++)
            {
                donations.Add(new Donation
                {
                    DonorName = $"Donor {i}",
                    Email = $"donor{i}@test.com",
                    ResourceType = i % 2 == 0 ? "Food" : "Clothing",
                    Quantity = i + 1,
                    DonationDate = DateTime.Now.AddDays(-i),
                    Status = "Pending"
                });
            }

            _context.Donations.AddRange(donations);
            await _context.SaveChangesAsync();

            // Process data in chunks to test memory efficiency
            var processedCount = 0;
            const int chunkSize = 50;

            for (int i = 0; i < donations.Count; i += chunkSize)
            {
                var chunk = donations.Skip(i).Take(chunkSize).ToList();

                // Simulate processing
                foreach (var donation in chunk)
                {
                    donation.Status = "Processed";
                    processedCount++;
                }

                // Force garbage collection to test memory management
                if (i % 100 == 0)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }

            var finalMemory = GC.GetTotalMemory(true);
            var memoryIncrease = finalMemory - initialMemory;

            // Assert
            Assert.Equal(500, processedCount);
            Assert.True(memoryIncrease < 100 * 1024 * 1024, $"Memory usage too high: {memoryIncrease / 1024 / 1024} MB");
        }

        [Fact]
        public async Task Concurrent_Transaction_Performance()
        {
            // Arrange
            var tasks = new List<Task>();
            var successfulOperations = 0;
            var failedOperations = 0;

            // Act - Simulate concurrent transactions
            for (int i = 0; i < 20; i++)
            {
                var taskId = i;
                var task = Task.Run(async () =>
                {
                    try
                    {
                        using var localContext = new ApplicationDbContext(_options);

                        using var transaction = await localContext.Database.BeginTransactionAsync();

                        // Simulate complex operation
                        var donation = new Donation
                        {
                            DonorName = $"Concurrent Donor {taskId}",
                            Email = $"concurrent{taskId}@test.com",
                            ResourceType = "Medical",
                            Quantity = taskId + 1,
                            DonationDate = DateTime.Now,
                            Status = "Pending"
                        };

                        localContext.Donations.Add(donation);
                        await localContext.SaveChangesAsync();

                        // Simulate some processing time
                        await Task.Delay(10);

                        await transaction.CommitAsync();
                        Interlocked.Increment(ref successfulOperations);
                    }
                    catch
                    {
                        Interlocked.Increment(ref failedOperations);
                    }
                });

                tasks.Add(task);
            }

            // Wait for all tasks with timeout
            var completionTask = Task.WhenAll(tasks);
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(10));

            await Task.WhenAny(completionTask, timeoutTask);

            // Assert
            Assert.True(successfulOperations > 0, "No successful operations completed");
            Assert.True(successfulOperations + failedOperations == 20, "Not all operations completed");
        }
    }
}