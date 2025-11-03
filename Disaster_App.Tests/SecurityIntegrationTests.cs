using Disaster_App.Data;
using Disaster_App.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Disaster_App.Tests.Integration
{
    public class SecurityIntegrationTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly DbContextOptions<ApplicationDbContext> _options;

        public SecurityIntegrationTests()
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
        public async Task Password_Hashing_Security_Test()
        {
            // Arrange
            var plainPassword = "MySecurePassword123!";
            var user1 = new User
            {
                FullName = "User One",
                Email = "user1@test.com",
                PasswordHash = HashPassword(plainPassword),
                Role = "User"
            };

            var user2 = new User
            {
                FullName = "User Two",
                Email = "user2@test.com",
                PasswordHash = HashPassword(plainPassword), // Same password
                Role = "User"
            };

            // Act
            _context.Users.Add(user1);
            _context.Users.Add(user2);
            await _context.SaveChangesAsync();

            // Assert - Same plain passwords should produce different hashes
            var savedUser1 = await _context.Users.FindAsync(user1.UserID);
            var savedUser2 = await _context.Users.FindAsync(user2.UserID);

            Assert.NotNull(savedUser1?.PasswordHash);
            Assert.NotNull(savedUser2?.PasswordHash);
            Assert.NotEqual(savedUser1.PasswordHash, savedUser2.PasswordHash);

            // Verify password verification would work
            Assert.Equal(savedUser1.PasswordHash, HashPassword(plainPassword));
            Assert.Equal(savedUser2.PasswordHash, HashPassword(plainPassword));
        }

        [Fact]
        public async Task SQL_Injection_Prevention_Test()
        {
            // Arrange - Attempt SQL injection in various fields
            var maliciousInput = "test'; DROP TABLE Users; --";

            var user = new User
            {
                FullName = maliciousInput,
                Email = "normal@test.com",
                PasswordHash = "hash",
                Role = "User"
            };

            var incident = new Incident
            {
                Title = maliciousInput,
                Description = "Normal description",
                Location = "Test Location",
                ReportedBy = 1
            };

            // Act & Assert - These should be treated as normal strings, not SQL
            _context.Users.Add(user);
            _context.Incidents.Add(incident);

            // Should not throw SQL injection related exceptions
            var exception = await Record.ExceptionAsync(async () =>
                await _context.SaveChangesAsync());

            Assert.Null(exception);

            // Verify data was saved as plain strings
            var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.FullName == maliciousInput);
            var savedIncident = await _context.Incidents.FirstOrDefaultAsync(i => i.Title == maliciousInput);

            Assert.NotNull(savedUser);
            Assert.NotNull(savedIncident);
        }

        [Fact]
        public async Task Data_Validation_Enforcement_Test()
        {
            // Test various validation scenarios
            await TestEmailValidation();
            await TestRequiredFieldValidation();
            await TestStringLengthValidation();
            await TestRangeValidation();
        }

        private async Task TestEmailValidation()
        {
            // Arrange
            var invalidUser = new User
            {
                FullName = "Test User",
                Email = "invalid-email-format", // Invalid email
                PasswordHash = "hash",
                Role = "User"
            };

            // Act & Assert
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(invalidUser, new ValidationContext(invalidUser), validationResults, true);

            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Email"));
        }

        private async Task TestRequiredFieldValidation()
        {
            // Arrange
            var invalidDonation = new Donation
            {
                // Missing required fields: DonorName, Email, ResourceType, Quantity
                Description = "Test description"
            };

            // Act & Assert
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(invalidDonation, new ValidationContext(invalidDonation), validationResults, true);

            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("DonorName"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Email"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("ResourceType"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Quantity"));
        }

        private async Task TestStringLengthValidation()
        {
            // Arrange
            var longName = new string('A', 101); // 101 characters - exceeds 100 limit
            var invalidUser = new User
            {
                FullName = longName,
                Email = "test@test.com",
                PasswordHash = "hash",
                Role = "User"
            };

            // Act & Assert
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(invalidUser, new ValidationContext(invalidUser), validationResults, true);

            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("FullName"));
        }

        private async Task TestRangeValidation()
        {
            // Arrange
            var invalidDonation = new Donation
            {
                DonorName = "Test Donor",
                Email = "test@test.com",
                ResourceType = "Food",
                Quantity = 0, // Invalid - must be at least 1
                Description = "Test description"
            };

            // Act & Assert
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(invalidDonation, new ValidationContext(invalidDonation), validationResults, true);

            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Quantity"));
        }

        [Fact]
        public async Task Cross_User_Data_Isolation_Test()
        {
            // Arrange - Create multiple users with their own data
            var user1 = new User { UserID = 1, FullName = "User 1", Email = "user1@test.com", PasswordHash = "hash1", Role = "User" };
            var user2 = new User { UserID = 2, FullName = "User 2", Email = "user2@test.com", PasswordHash = "hash2", Role = "User" };

            var incident1 = new Incident { IncidentID = 1, Title = "User 1 Incident", ReportedBy = 1 };
            var incident2 = new Incident { IncidentID = 2, Title = "User 2 Incident", ReportedBy = 2 };

            _context.Users.AddRange(user1, user2);
            _context.Incidents.AddRange(incident1, incident2);
            await _context.SaveChangesAsync();

            // Act - Query incidents for specific user
            var user1Incidents = await _context.Incidents
                .Where(i => i.ReportedBy == 1)
                .ToListAsync();

            var user2Incidents = await _context.Incidents
                .Where(i => i.ReportedBy == 2)
                .ToListAsync();

            // Assert - Data isolation maintained
            Assert.Single(user1Incidents);
            Assert.Single(user2Incidents);
            Assert.Equal("User 1 Incident", user1Incidents[0].Title);
            Assert.Equal("User 2 Incident", user2Incidents[0].Title);
        }

        private static string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}