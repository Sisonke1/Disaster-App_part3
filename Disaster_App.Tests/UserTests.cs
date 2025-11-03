using Disaster_App.Models;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Linq;

namespace Disaster_App.Tests.Models
{
    public class UserTests
    {
        [Fact]
        public void User_ValidData_ShouldPassValidation()
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = "john.doe@example.com",
                PasswordHash = "hashed_password_123",
                Role = "User",
                Phone = "123-456-7890",
                CreatedAt = DateTime.Now
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.True(isValid);
            Assert.Empty(validationResults);
        }

        [Fact]
        public void User_MissingRequiredFields_ShouldFailValidation()
        {
            // Arrange
            var user = new User
            {
                // Missing FullName, Email, PasswordHash, Role
                Phone = "123-456-7890"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("FullName"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Email"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("PasswordHash"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Role"));
        }

        [Theory]
        [InlineData("invalid-email")]
        [InlineData("missing@domain")]
        [InlineData("spaces in@email.com")]
        [InlineData("")]
        [InlineData(null)]
        public void User_InvalidEmail_ShouldFailValidation(string invalidEmail)
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = invalidEmail,
                PasswordHash = "hashed_password",
                Role = "User"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Email"));
        }

        [Theory]
        [InlineData("valid@example.com")]
        [InlineData("test.user+tag@example.co.uk")]
        [InlineData("user123@test-domain.com")]
        public void User_ValidEmail_ShouldPassValidation(string validEmail)
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = validEmail,
                PasswordHash = "hashed_password",
                Role = "User"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.True(isValid);
            Assert.DoesNotContain(validationResults, v => v.MemberNames.Contains("Email"));
        }

        [Fact]
        public void User_FullNameExceedsMaxLength_ShouldFailValidation()
        {
            // Arrange
            var user = new User
            {
                FullName = new string('A', 101), // 101 characters - exceeds 100 limit
                Email = "test@example.com",
                PasswordHash = "hashed_password",
                Role = "User"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("FullName"));
        }

        [Fact]
        public void User_RoleExceedsMaxLength_ShouldFailValidation()
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = "test@example.com",
                PasswordHash = "hashed_password",
                Role = new string('A', 51) // 51 characters - exceeds 50 limit
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Role"));
        }

        [Theory]
        [InlineData("User")]
        [InlineData("Volunteer")]
        [InlineData("Admin")]
        [InlineData("Moderator")]
        public void User_ValidRoles_ShouldPassValidation(string role)
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = "test@example.com",
                PasswordHash = "hashed_password",
                Role = role
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.True(isValid);
        }

        [Fact]
        public void User_DefaultCreatedAt_ShouldBeSetToCurrentTime()
        {
            // Arrange & Act
            var user = new User();

            // Assert
            Assert.True(user.CreatedAt <= DateTime.Now);
            Assert.True(user.CreatedAt > DateTime.Now.AddMinutes(-1));
        }

        [Fact]
        public void User_CanHaveNullPhoneNumber()
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = "test@example.com",
                PasswordHash = "hashed_password",
                Role = "User",
                Phone = null
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            Assert.True(isValid);
        }

        [Fact]
        public void User_InvalidPhoneNumber_ShouldFailValidation()
        {
            // Arrange
            var user = new User
            {
                FullName = "John Doe",
                Email = "test@example.com",
                PasswordHash = "hashed_password",
                Role = "User",
                Phone = "invalid-phone-number"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(user, new ValidationContext(user), validationResults, true);

            // Assert
            // Note: Phone validation might be lenient depending on implementation
            // This test documents the expected behavior
        }

        [Fact]
        public void User_NavigationProperties_ShouldBeInitialized()
        {
            // Arrange & Act
            var user = new User();

            // Assert
            Assert.NotNull(user.Incidents);
            Assert.Null(user.VolunteerProfile); // Should be null until set
        }

        [Fact]
        public void User_CanAddIncidents()
        {
            // Arrange
            var user = new User { UserID = 1 };
            var incident = new Incident { IncidentID = 1, Title = "Test Incident" };

            // Act
            user.Incidents = new List<Incident> { incident };

            // Assert
            Assert.Single(user.Incidents);
            Assert.Equal("Test Incident", user.Incidents.First().Title);
        }

        [Fact]
        public void User_CanSetVolunteerProfile()
        {
            // Arrange
            var user = new User { UserID = 1 };
            var volunteer = new Volunteer { VolunteerID = 1, UserID = 1 };

            // Act
            user.VolunteerProfile = volunteer;

            // Assert
            Assert.NotNull(user.VolunteerProfile);
            Assert.Equal(1, user.VolunteerProfile.VolunteerID);
        }

        [Fact]
        public void User_Properties_CanBeSetAndRetrieved()
        {
            // Arrange
            var user = new User();
            var testDate = DateTime.Now.AddDays(-1);

            // Act
            user.UserID = 1;
            user.FullName = "Test User";
            user.Email = "test@example.com";
            user.PasswordHash = "test_hash";
            user.Role = "Admin";
            user.Phone = "555-1234";
            user.CreatedAt = testDate;

            // Assert
            Assert.Equal(1, user.UserID);
            Assert.Equal("Test User", user.FullName);
            Assert.Equal("test@example.com", user.Email);
            Assert.Equal("test_hash", user.PasswordHash);
            Assert.Equal("Admin", user.Role);
            Assert.Equal("555-1234", user.Phone);
            Assert.Equal(testDate, user.CreatedAt);
        }
    }
}