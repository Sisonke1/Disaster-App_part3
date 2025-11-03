using Disaster_App.Controllers;
using Disaster_App.Data;
using Disaster_App.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;

namespace Disaster_App.Tests.Integration
{
    public class ControllerIntegrationTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly HomeController _controller;
        private readonly Mock<ILogger<HomeController>> _mockLogger;

        public ControllerIntegrationTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _mockLogger = new Mock<ILogger<HomeController>>();

            InitializeDatabase();

            _controller = new HomeController(_mockLogger.Object, _context);
            SetupControllerContext();
        }

        private void InitializeDatabase()
        {
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            // Seed initial data
            var users = new List<User>
            {
                new User { UserID = 1, FullName = "Test User", Email = "user@test.com", PasswordHash = HashPassword("password123"), Role = "User" },
                new User { UserID = 2, FullName = "Test Volunteer", Email = "volunteer@test.com", PasswordHash = HashPassword("password123"), Role = "Volunteer" },
                new User { UserID = 3, FullName = "Test Admin", Email = "admin@test.com", PasswordHash = HashPassword("password123"), Role = "Admin" }
            };
            _context.Users.AddRange(users);

            var volunteers = new List<Volunteer>
            {
                new Volunteer { VolunteerID = 1, UserID = 2, Skills = "First Aid, Rescue", Availability = "Weekends" }
            };
            _context.Volunteers.AddRange(volunteers);

            _context.SaveChanges();
        }

        private void SetupControllerContext()
        {
            var httpContext = new DefaultHttpContext();
            var session = new MockSession();
            httpContext.Session = session;

            var tempDataProvider = new Mock<ITempDataProvider>();
            _controller.TempData = new TempDataDictionary(httpContext, tempDataProvider.Object);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        private static string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        public void Dispose()
        {
            _context?.Dispose();
        }

        [Fact]
        public async Task Full_User_Registration_Login_Flow_Works()
        {
            // Arrange - Register new user
            var newUser = new User
            {
                FullName = "New Integration User",
                Email = "newintegration@test.com",
                PasswordHash = "password123"
            };

            // Act - Register
            var registerResult = await _controller.Register(newUser);

            // Assert - Registration successful
            var redirectResult = Assert.IsType<RedirectToActionResult>(registerResult);
            Assert.Equal("Login", redirectResult.ActionName);

            // Verify user was saved to database
            var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "newintegration@test.com");
            Assert.NotNull(savedUser);
            Assert.Equal("New Integration User", savedUser.FullName);

            // Act - Login with registered user
            SetupSession(); // Clear previous session
            var loginUser = new User
            {
                Email = "newintegration@test.com",
                PasswordHash = "password123"
            };
            var loginResult = await _controller.Login(loginUser);

            // Assert - Login successful and redirected to UserHome
            var loginRedirect = Assert.IsType<RedirectToActionResult>(loginResult);
            Assert.Equal("UserHome", loginRedirect.ActionName);
        }

        [Fact]
        public async Task Complete_Incident_Reporting_Flow_Works()
        {
            // Arrange - Login as user
            SetupSessionWithUser(1, "user@test.com", "User");

            // Act - Report incident
            var incident = new Incident
            {
                Title = "Integration Test Incident",
                Description = "This is a test incident from integration tests",
                Location = "Test Location"
            };

            var result = await _controller.LogIncident(incident);

            // Assert - Incident saved and redirect occurred
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("UserHome", redirectResult.ActionName);

            // Verify incident was saved
            var savedIncident = await _context.Incidents
                .FirstOrDefaultAsync(i => i.Title == "Integration Test Incident");
            Assert.NotNull(savedIncident);
            Assert.Equal(1, savedIncident.ReportedBy);
            Assert.True(DateTime.Now - savedIncident.DateReported < TimeSpan.FromMinutes(1));

            // Act - View incidents
            var viewResult = await _controller.ViewIncidents();

            // Assert - Incidents are displayed
            var view = Assert.IsType<ViewResult>(viewResult);
            var model = Assert.IsAssignableFrom<IEnumerable<Incident>>(view.Model);
            Assert.Contains(model, i => i.Title == "Integration Test Incident");
        }

        [Fact]
        public async Task Complete_Donation_Flow_Works()
        {
            // Arrange - Login as user
            SetupSessionWithUser(1, "user@test.com", "User");

            // Act - Make donation
            var donation = new Donation
            {
                DonorName = "Integration Donor",
                Email = "donor@test.com",
                ResourceType = "Medical Supplies",
                Quantity = 50,
                Description = "Bandages, antiseptics, and first aid kits",
                ContactNumber = "555-9876",
                PickupAddress = "456 Oak Street"
            };

            var result = await _controller.LogDonation(donation);

            // Assert - Donation saved and redirect occurred
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("UserHome", redirectResult.ActionName);

            // Verify donation was saved
            var savedDonation = await _context.Donations
                .FirstOrDefaultAsync(d => d.DonorName == "Integration Donor");
            Assert.NotNull(savedDonation);
            Assert.Equal("Medical Supplies", savedDonation.ResourceType);
            Assert.Equal(50, savedDonation.Quantity);

            // Act - View donations
            var viewResult = await _controller.ViewDonations();

            // Assert - Donations are displayed
            var view = Assert.IsType<ViewResult>(viewResult);
            var model = Assert.IsAssignableFrom<IEnumerable<Donation>>(view.Model);
            Assert.Contains(model, d => d.DonorName == "Integration Donor");
        }

        [Fact]
        public async Task Complete_Volunteer_Registration_Flow_Works()
        {
            // Arrange - Create a new user and login
            var newUser = new User
            {
                UserID = 4,
                FullName = "New Volunteer Candidate",
                Email = "volunteercandidate@test.com",
                PasswordHash = HashPassword("password123"),
                Role = "User"
            };
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            SetupSessionWithUser(4, "volunteercandidate@test.com", "User");

            // Act - Register as volunteer
            var volunteer = new Volunteer
            {
                Skills = "Search and Rescue, First Aid",
                Availability = "24/7 Emergency Response"
            };

            var result = await _controller.Volunteerss(volunteer);

            // Assert - Volunteer registration successful
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("UserHome", redirectResult.ActionName);

            // Verify volunteer was saved and user role was updated
            var savedVolunteer = await _context.Volunteers
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.UserID == 4);
            Assert.NotNull(savedVolunteer);
            Assert.Equal("Search and Rescue, First Aid", savedVolunteer.Skills);
            Assert.Equal("Volunteer", savedVolunteer.User.Role);

            // Verify session was updated with new role by checking the session directly
            var session = (MockSession)_controller.ControllerContext.HttpContext.Session;
            byte[] roleBytes;
            var hasRole = session.TryGetValue("UserRole", out roleBytes);
            Assert.True(hasRole);
            Assert.Equal("Volunteer", Encoding.UTF8.GetString(roleBytes));
        }

        [Fact]
        public async Task Volunteer_Task_Management_Flow_Works()
        {
            // Arrange - Login as admin
            SetupSessionWithUser(3, "admin@test.com", "Admin");

            // Act - Create volunteer task
            var task = new VolunteerTask
            {
                TaskName = "Emergency Response Coordination",
                Description = "Coordinate emergency response teams in affected areas",
                Status = "Open",
                AssignedTo = 1 // Assign to existing volunteer
            };

            var createResult = await _controller.VolunteerTask(task);

            // Assert - Task created successfully
            var redirectResult = Assert.IsType<RedirectToActionResult>(createResult);
            Assert.Equal("VolunteerHome", redirectResult.ActionName);

            // Verify task was saved
            var savedTask = await _context.VolunteerTasks
                .Include(t => t.AssignedVolunteer)
                .FirstOrDefaultAsync(t => t.TaskName == "Emergency Response Coordination");
            Assert.NotNull(savedTask);
            Assert.Equal(1, savedTask.AssignedTo);
            Assert.NotNull(savedTask.AssignedVolunteer);

            // Act - View volunteer tasks
            var viewResult = await _controller.ViewVolunteerTasks();

            // Assert - Tasks are displayed
            var view = Assert.IsType<ViewResult>(viewResult);
            var model = Assert.IsAssignableFrom<IEnumerable<VolunteerTask>>(view.Model);
            Assert.Contains(model, t => t.TaskName == "Emergency Response Coordination");
        }

        [Fact]
        public async Task Multi_User_Role_Access_Control_Works()
        {
            // Test User access
            SetupSessionWithUser(1, "user@test.com", "User");
            var userHomeResult = _controller.UserHome();
            Assert.IsType<ViewResult>(userHomeResult);

            var userAdminResult = _controller.AdminHome();
            Assert.IsType<RedirectToActionResult>(userAdminResult); // Should redirect to login

            // Test Volunteer access
            SetupSessionWithUser(2, "volunteer@test.com", "Volunteer");
            var volunteerHomeResult = _controller.VolunteerHome();
            Assert.IsType<ViewResult>(volunteerHomeResult);

            // Test Admin access
            SetupSessionWithUser(3, "admin@test.com", "Admin");
            var adminHomeResult = _controller.AdminHome();
            Assert.IsType<ViewResult>(adminHomeResult);
        }

        [Fact]
        public async Task Error_Handling_And_Validation_Works()
        {
            // Arrange - Login as user
            SetupSessionWithUser(1, "user@test.com", "User");

            // Act - Try to create incident with invalid data
            var invalidIncident = new Incident
            {
                Title = "", // Required field missing
                Description = "Test description"
            };
            _controller.ModelState.AddModelError("Title", "The Title field is required.");

            var result = await _controller.LogIncident(invalidIncident);

            // Assert - Returns view with validation errors
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Session_Management_Across_Requests_Works()
        {
            // Arrange & Act - First request: Login
            SetupSession();
            var loginUser = new User
            {
                Email = "user@test.com",
                PasswordHash = "password123"
            };
            var loginResult = await _controller.Login(loginUser);

            // Assert - Login successful
            Assert.IsType<RedirectToActionResult>(loginResult);

            // Act - Second request: Access protected page
            var userHomeResult = _controller.UserHome();

            // Assert - Access granted (not redirected to login)
            Assert.IsType<ViewResult>(userHomeResult);

            // Act - Third request: Clear session and try to access protected page
            _controller.ControllerContext.HttpContext.Session = new MockSession();
            var unauthorizedResult = _controller.UserHome();

            // Assert - Access denied (redirected to login)
            Assert.IsType<RedirectToActionResult>(unauthorizedResult);
        }

        [Fact]
        public async Task Concurrent_Operations_Work_Correctly()
        {
            // Arrange
            var tasks = new List<Task>();

            // Act - Simulate multiple concurrent donations
            for (int i = 0; i < 5; i++) // Reduced to 5 for stability
            {
                var taskId = i;
                var task = Task.Run(async () =>
                {
                    // Create new context for each task to avoid conflicts
                    var taskOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                        .UseInMemoryDatabase(_context.Database.GetDbConnection().ConnectionString)
                        .Options;

                    using var taskContext = new ApplicationDbContext(taskOptions);
                    var taskController = new HomeController(_mockLogger.Object, taskContext);

                    // Setup session for this controller
                    var httpContext = new DefaultHttpContext();
                    var session = new MockSession();
                    httpContext.Session = session;

                    var tempDataProvider = new Mock<ITempDataProvider>();
                    taskController.TempData = new TempDataDictionary(httpContext, tempDataProvider.Object);
                    taskController.ControllerContext = new ControllerContext { HttpContext = httpContext };

                    var donation = new Donation
                    {
                        DonorName = $"Concurrent Donor {taskId}",
                        Email = $"concurrent{taskId}@test.com",
                        ResourceType = "Food",
                        Quantity = 10,
                        Description = "Concurrent test donation"
                    };

                    await taskController.LogDonation(donation);
                });
                tasks.Add(task);
            }

            // Wait for all tasks to complete
            await Task.WhenAll(tasks);

            // Assert - All donations were saved
            var donationCount = await _context.Donations.CountAsync(d => d.DonorName.StartsWith("Concurrent Donor"));
            Assert.True(donationCount >= 5); // At least 5 donations
        }

        private void SetupSessionWithUser(int userId, string email, string role)
        {
            var httpContext = new DefaultHttpContext();
            var session = new MockSession();

            session.Set("UserEmail", Encoding.UTF8.GetBytes(email));
            session.Set("UserRole", Encoding.UTF8.GetBytes(role));
            session.Set("UserId", BitConverter.GetBytes(userId));
            session.Set("UserName", Encoding.UTF8.GetBytes("Test User"));

            httpContext.Session = session;

            var tempDataProvider = new Mock<ITempDataProvider>();
            _controller.TempData = new TempDataDictionary(httpContext, tempDataProvider.Object);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        private void SetupSession()
        {
            var httpContext = new DefaultHttpContext();
            var session = new MockSession();
            httpContext.Session = session;

            var tempDataProvider = new Mock<ITempDataProvider>();
            _controller.TempData = new TempDataDictionary(httpContext, tempDataProvider.Object);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }
    }

    // Fixed MockSession class
    public class MockSession : ISession
    {
        private readonly Dictionary<string, byte[]> _sessionStorage = new Dictionary<string, byte[]>();

        public string Id => Guid.NewGuid().ToString();
        public bool IsAvailable => true;
        public IEnumerable<string> Keys => _sessionStorage.Keys;

        public void Clear()
        {
            _sessionStorage.Clear();
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void Remove(string key)
        {
            _sessionStorage.Remove(key);
        }

        public void Set(string key, byte[] value)
        {
            _sessionStorage[key] = value;
        }

        public bool TryGetValue(string key, out byte[] value)
        {
            return _sessionStorage.TryGetValue(key, out value);
        }
    }
}