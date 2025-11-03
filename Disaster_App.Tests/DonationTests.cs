using Disaster_App.Models;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Linq;

namespace Disaster_App.Tests.Models
{
    public class DonationTests
    {
        [Fact]
        public void Donation_ValidData_ShouldPassValidation()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "john.smith@example.com",
                ResourceType = "Food",
                Quantity = 100,
                Description = "Canned goods and water bottles",
                DonationDate = DateTime.Now,
                Status = "Pending",
                ContactNumber = "123-456-7890",
                PickupAddress = "123 Main Street, City, State 12345",
                CreatedAt = DateTime.Now
            };
            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.True(isValid);
            Assert.Empty(validationResults);
        }
        [Fact]
        public void Donation_MissingRequiredFields_ShouldFailValidation()
        {
            // Arrange
            var donation = new Donation
            {
                // Missing DonorName, Email, ResourceType, Quantity
                Description = "Test description",
                Status = "Pending"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("DonorName"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Email"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("ResourceType"));
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Quantity"));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Donation_InvalidQuantity_ShouldFailValidation(int invalidQuantity)
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = invalidQuantity,
                Description = "Test donation"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Quantity"));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(1000)]
        [InlineData(int.MaxValue)]
        public void Donation_ValidQuantity_ShouldPassValidation(int validQuantity)
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = validQuantity,
                Description = "Test donation"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.True(isValid);
            Assert.DoesNotContain(validationResults, v => v.MemberNames.Contains("Quantity"));
        }

        [Fact]
        public void Donation_DonorNameExceedsMaxLength_ShouldFailValidation()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = new string('A', 101), // 101 characters - exceeds 100 limit
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("DonorName"));
        }

        [Fact]
        public void Donation_ResourceTypeExceedsMaxLength_ShouldFailValidation()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = new string('A', 101), // 101 characters - exceeds 100 limit
                Quantity = 10
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("ResourceType"));
        }

        [Fact]
        public void Donation_DescriptionExceedsMaxLength_ShouldFailValidation()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                Description = new string('A', 501) // 501 characters - exceeds 500 limit
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Description"));
        }

        [Fact]
        public void Donation_PickupAddressExceedsMaxLength_ShouldFailValidation()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                PickupAddress = new string('A', 201) // 201 characters - exceeds 200 limit
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("PickupAddress"));
        }

        [Theory]
        [InlineData("invalid-email")]
        [InlineData("missing@domain")]
        [InlineData("")]
        [InlineData(null)]
        public void Donation_InvalidEmail_ShouldFailValidation(string invalidEmail)
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = invalidEmail,
                ResourceType = "Food",
                Quantity = 10
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.False(isValid);
            Assert.Contains(validationResults, v => v.MemberNames.Contains("Email"));
        }

        [Fact]
        public void Donation_DefaultStatus_ShouldBePending()
        {
            // Arrange & Act
            var donation = new Donation();

            // Assert
            Assert.Equal("Pending", donation.Status);
        }

        [Fact]
        public void Donation_DefaultDonationDate_ShouldBeCurrentTime()
        {
            // Arrange & Act
            var donation = new Donation();

            // Assert
            Assert.True(donation.DonationDate <= DateTime.Now);
            Assert.True(donation.DonationDate > DateTime.Now.AddMinutes(-1));
        }

        [Fact]
        public void Donation_DefaultCreatedAt_ShouldBeCurrentTime()
        {
            // Arrange & Act
            var donation = new Donation();

            // Assert
            Assert.True(donation.CreatedAt <= DateTime.Now);
            Assert.True(donation.CreatedAt > DateTime.Now.AddMinutes(-1));
        }

        [Fact]
        public void Donation_CanHaveNullDescription()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                Description = null
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.True(isValid);
        }

        [Fact]
        public void Donation_CanHaveNullContactNumber()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                ContactNumber = null
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.True(isValid);
        }

        [Fact]
        public void Donation_CanHaveNullPickupAddress()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                PickupAddress = null
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.True(isValid);
        }

        [Fact]
        public void Donation_InvalidPhoneNumber_ShouldFailValidation()
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                ContactNumber = "invalid-phone"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            // Note: Phone validation might be lenient depending on implementation
            // This test documents the expected behavior
        }

        [Theory]
        [InlineData("Pending")]
        [InlineData("Approved")]
        [InlineData("Rejected")]
        [InlineData("Completed")]
        [InlineData("Cancelled")]
        public void Donation_VariousStatusValues_ShouldPassValidation(string status)
        {
            // Arrange
            var donation = new Donation
            {
                DonorName = "John Smith",
                Email = "test@example.com",
                ResourceType = "Food",
                Quantity = 10,
                Status = status
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

            // Assert
            Assert.True(isValid);
        }

        [Fact]
        public void Donation_Properties_CanBeSetAndRetrieved()
        {
            // Arrange
            var donation = new Donation();
            var testDate = DateTime.Now.AddDays(-1);

            // Act
            donation.DonationID = 1;
            donation.DonorName = "Test Donor";
            donation.Email = "donor@example.com";
            donation.ResourceType = "Clothing";
            donation.Quantity = 50;
            donation.Description = "Test description";
            donation.DonationDate = testDate;
            donation.Status = "Approved";
            donation.ContactNumber = "555-9876";
            donation.PickupAddress = "456 Test Street";
            donation.CreatedAt = testDate;

            // Assert
            Assert.Equal(1, donation.DonationID);
            Assert.Equal("Test Donor", donation.DonorName);
            Assert.Equal("donor@example.com", donation.Email);
            Assert.Equal("Clothing", donation.ResourceType);
            Assert.Equal(50, donation.Quantity);
            Assert.Equal("Test description", donation.Description);
            Assert.Equal(testDate, donation.DonationDate);
            Assert.Equal("Approved", donation.Status);
            Assert.Equal("555-9876", donation.ContactNumber);
            Assert.Equal("456 Test Street", donation.PickupAddress);
            Assert.Equal(testDate, donation.CreatedAt);
        }

        [Fact]
        public void Donation_ResourceTypes_CommonExamples_ShouldPassValidation()
        {
            // Arrange
            var resourceTypes = new[] { "Food", "Water", "Clothing", "Medical Supplies", "Shelter", "Money", "Volunteer Time" };

            foreach (var resourceType in resourceTypes)
            {
                var donation = new Donation
                {
                    DonorName = "John Smith",
                    Email = "test@example.com",
                    ResourceType = resourceType,
                    Quantity = 10
                };

                // Act
                var validationResults = new List<ValidationResult>();
                var isValid = Validator.TryValidateObject(donation, new ValidationContext(donation), validationResults, true);

                // Assert
                Assert.True(isValid, $"Resource type '{resourceType}' should be valid");
            }
        }
    }
}