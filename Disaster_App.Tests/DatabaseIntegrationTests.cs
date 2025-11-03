using Disaster_App.Data;
using Disaster_App.Models;
using Microsoft.EntityFrameworkCore;

namespace Disaster_App.Tests.Integration
{
    public class DatabaseIntegrationTests
    {
        private readonly DbContextOptions<ApplicationDbContext> _options;

        public DatabaseIntegrationTests()
        {
            _options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: "TestDatabase")
                .Options;
        }

        [Fact]
        public async Task User_Crud_Operations_WorkCorrectly()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);

            // Act - Create
            var user = new User
            {
                FullName = "Integration Test User",
                Email = "integration@test.com",
                PasswordHash = "hashedpassword",
                Role = "User"
            };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            // Assert - Read
            var savedUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "integration@test.com");
            Assert.NotNull(savedUser);
            Assert.Equal("Integration Test User", savedUser.FullName);

            // Act - Update
            savedUser.FullName = "Updated Name";
            await context.SaveChangesAsync();

            // Assert - Update
            var updatedUser = await context.Users.FindAsync(savedUser.UserID);
            Assert.Equal("Updated Name", updatedUser?.FullName);

            // Act - Delete
            context.Users.Remove(updatedUser!);
            await context.SaveChangesAsync();

            // Assert - Delete
            var deletedUser = await context.Users.FindAsync(savedUser.UserID);
            Assert.Null(deletedUser);
        }

        [Fact]
        public async Task Incident_User_Relationship_WorksCorrectly()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);

            var user = new User
            {
                FullName = "Test Reporter",
                Email = "reporter@test.com",
                PasswordHash = "password",
                Role = "User"
            };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            // Act
            var incident = new Incident
            {
                Title = "Test Incident",
                Description = "Test Description",
                Location = "Test Location",
                ReportedBy = user.UserID,
                DateReported = DateTime.Now
            };
            context.Incidents.Add(incident);
            await context.SaveChangesAsync();

            // Assert
            var savedIncident = await context.Incidents
                .Include(i => i.Reporter)
                .FirstOrDefaultAsync(i => i.IncidentID == incident.IncidentID);

            Assert.NotNull(savedIncident);
            Assert.NotNull(savedIncident.Reporter);
            Assert.Equal(user.UserID, savedIncident.Reporter.UserID);
        }

        [Fact]
        public async Task Volunteer_User_Relationship_WorksCorrectly()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);

            var user = new User
            {
                FullName = "Test Volunteer User",
                Email = "volunteeruser@test.com",
                PasswordHash = "password",
                Role = "User"
            };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            // Act
            var volunteer = new Volunteer
            {
                UserID = user.UserID,
                Skills = "First Aid, Rescue",
                Availability = "Weekends"
            };
            context.Volunteers.Add(volunteer);
            await context.SaveChangesAsync();

            // Assert
            var savedVolunteer = await context.Volunteers
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.VolunteerID == volunteer.VolunteerID);

            Assert.NotNull(savedVolunteer);
            Assert.NotNull(savedVolunteer.User);
            Assert.Equal(user.UserID, savedVolunteer.User.UserID);
        }
    }
}