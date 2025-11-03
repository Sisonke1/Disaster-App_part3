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

namespace Disaster_App.Tests.Controllers
{
    public class HomeControllerTests
    {
        private readonly Mock<ILogger<HomeController>> _mockLogger;
        private readonly DbContextOptions<ApplicationDbContext> _dbContextOptions;
        private readonly ApplicationDbContext _context;
        private readonly HomeController _controller;
        private readonly ITempDataDictionary _tempData;

        public HomeControllerTests()
        {
            _mockLogger = new Mock<ILogger<HomeController>>();

            // Use in-memory database for testing
            _dbContextOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(_dbContextOptions);
            SeedTestData();

            _controller = new HomeController(_mockLogger.Object, _context);

            // Setup TempData
            var tempDataProvider = new Mock<ITempDataProvider>();
            _tempData = new TempDataDictionary(new DefaultHttpContext(), tempDataProvider.Object);
            _controller.TempData = _tempData;

            SetupControllerContext();
        }

        private void SeedTestData()
        {
            // Add test users
            var users = new List<User>
            {
                new User { UserID = 1, FullName = "John Doe", Email = "john@test.com", PasswordHash = HashPassword("password123"), Role = "User" },
                new User { UserID = 2, FullName = "Jane Volunteer", Email = "jane@test.com", PasswordHash = HashPassword("password123"), Role = "Volunteer" },
                new User { UserID = 3, FullName = "Admin User", Email = "admin@test.com", PasswordHash = HashPassword("password123"), Role = "Admin" }
            };
            _context.Users.AddRange(users);

            // Add test incidents
            var incidents = new List<Incident>
            {
                new Incident { IncidentID = 1, Title = "Test Incident", Description = "Test Description", Location = "Test Location", ReportedBy = 1, DateReported = DateTime.Now }
            };
            _context.Incidents.AddRange(incidents);

            // Add test volunteers
            var volunteers = new List<Volunteer>
            {
                new Volunteer { VolunteerID = 1, UserID = 2, Skills = "First Aid", Availability = "Weekends" }
            };
            _context.Volunteers.AddRange(volunteers);

            // Add test donations
            var donations = new List<Donation>
            {
                new Donation { DonationID = 1, DonorName = "Test Donor", Email = "donor@test.com", ResourceType = "Food", Quantity = 10 }
            };
            _context.Donations.AddRange(donations);

            _context.SaveChanges();
        }

        private void SetupControllerContext()
        {
            var httpContext = new DefaultHttpContext();
            var session = new MockSession();
            httpContext.Session = session;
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

        [Fact]
        public void Index_ReturnsViewResult()
        {
            // Act
            var result = _controller.Index();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public void Register_Get_ReturnsViewResult()
        {
            // Act
            var result = _controller.Register();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task Register_Post_ValidUser_ReturnsRedirectToActionResult()
        {
            // Arrange
            var newUser = new User
            {
                FullName = "Test User",
                Email = "newuser@test.com",
                PasswordHash = "password123"
            };

            // Act
            var result = await _controller.Register(newUser);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
        }

        [Fact]
        public async Task Register_Post_DuplicateEmail_ReturnsViewWithError()
        {
            // Arrange
            var existingUser = new User
            {
                FullName = "Duplicate User",
                Email = "john@test.com", // Already exists in test data
                PasswordHash = "password123"
            };

            // Act
            var result = await _controller.Register(existingUser);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.Contains("Email", _controller.ModelState.Keys);
        }

        [Fact]
        public void Login_Get_ReturnsViewResult()
        {
            // Act
            var result = _controller.Login();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task Login_Post_ValidCredentials_ReturnsRedirectBasedOnRole()
        {
            // Arrange
            var loginUser = new User
            {
                Email = "john@test.com",
                PasswordHash = "password123"
            };

            SetupSession();

            // Act
            var result = await _controller.Login(loginUser);

            // Assert
            Assert.IsType<RedirectToActionResult>(result);
        }

        [Fact]
        public async Task Login_Post_InvalidCredentials_ReturnsViewWithError()
        {
            // Arrange
            var loginUser = new User
            {
                Email = "nonexistent@test.com",
                PasswordHash = "wrongpassword"
            };

            // Act
            var result = await _controller.Login(loginUser);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.True(viewResult.ViewData.ContainsKey("Error"));
            Assert.Equal("Invalid login credentials", viewResult.ViewData["Error"]);
        }

        [Fact]
        public void UserHome_Unauthenticated_ReturnsRedirectToLogin()
        {
            // Arrange - Clear session
            _controller.ControllerContext.HttpContext.Session = new MockSession();

            // Act
            var result = _controller.UserHome();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
        }

        [Fact]
        public void UserHome_Authenticated_ReturnsView()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = _controller.UserHome();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public void LogIncident_Get_Unauthenticated_ReturnsRedirectToLogin()
        {
            // Arrange - Clear session
            _controller.ControllerContext.HttpContext.Session = new MockSession();

            // Act
            var result = _controller.LogIncident();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
        }

        [Fact]
        public void LogIncident_Get_Authenticated_ReturnsView()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = _controller.LogIncident();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task LogIncident_Post_ValidModel_ReturnsRedirect()
        {
            // Arrange
            var userId = 1;
            SetupSessionWithUser(userId);

            // Ensure user exists in database
            if (!_context.Users.Any(u => u.UserID == userId))
            {
                _context.Users.Add(new User
                {
                    UserID = userId,
                    FullName = "John Doe",
                    Email = "john@test.com",
                    PasswordHash = "hash",
                    Role = "User"
                });
                await _context.SaveChangesAsync();
            }

            var incident = new Incident
            {
                Title = "New Test Incident",
                Description = "Test Description",
                Location = "Test Location"
            };

            _controller.ModelState.Clear();

            // Act
            var result = await _controller.LogIncident(incident);

            // Assert - Check if incident was saved
            var savedIncident = await _context.Incidents
                .FirstOrDefaultAsync(i => i.Title == "New Test Incident");

            Assert.NotNull(savedIncident);
            Assert.Equal(userId, savedIncident.ReportedBy);

            // Check result type - should be redirect
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("UserHome", redirectResult.ActionName);
        }

        [Fact]
        public async Task LogIncident_Post_InvalidModel_ReturnsView()
        {
            // Arrange
            SetupSessionWithUser();
            var incident = new Incident
            {
                Title = "", // Invalid - required field
                Description = "Test Description"
            };
            _controller.ModelState.AddModelError("Title", "Title is required");

            // Act
            var result = await _controller.LogIncident(incident);

            // Assert
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public void LogDonation_Get_Unauthenticated_ReturnsRedirectToLogin()
        {
            // Arrange - Clear session
            _controller.ControllerContext.HttpContext.Session = new MockSession();

            // Act
            var result = _controller.LogDonation();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
        }

        [Fact]
        public void LogDonation_Get_Authenticated_ReturnsView()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = _controller.LogDonation();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task LogDonation_Post_ValidModel_ReturnsRedirect()
        {
            // Arrange
            SetupSessionWithUser();
            var donation = new Donation
            {
                DonorName = "Test Donor",
                Email = "donor@test.com",
                ResourceType = "Clothing",
                Quantity = 5
            };

            _controller.ModelState.Clear();

            // Act
            var result = await _controller.LogDonation(donation);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("UserHome", redirectResult.ActionName);
        }

        [Fact]
        public void Volunteerss_Get_Unauthenticated_ReturnsRedirectToLogin()
        {
            // Arrange - Clear session
            _controller.ControllerContext.HttpContext.Session = new MockSession();

            // Act
            var result = _controller.Volunteerss();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
        }

        [Fact]
        public void Volunteerss_Get_Authenticated_ReturnsView()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = _controller.Volunteerss();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task Volunteerss_Post_ValidVolunteer_ReturnsRedirect()
        {
            // Arrange
            var userId = 1;
            SetupSessionWithUser(userId);

            // Ensure user exists and is not already a volunteer
            if (!_context.Users.Any(u => u.UserID == userId))
            {
                _context.Users.Add(new User
                {
                    UserID = userId,
                    FullName = "John Doe",
                    Email = "john@test.com",
                    PasswordHash = "hash",
                    Role = "User"
                });
                await _context.SaveChangesAsync();
            }

            var volunteer = new Volunteer
            {
                Skills = "Medical Assistance",
                Availability = "Weekdays"
            };

            _controller.ModelState.Clear();

            // Act
            var result = await _controller.Volunteerss(volunteer);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("UserHome", redirectResult.ActionName);
        }

        [Fact]
        public void VolunteerTask_Get_Unauthenticated_ReturnsRedirectToLogin()
        {
            // Arrange - Clear session
            _controller.ControllerContext.HttpContext.Session = new MockSession();

            // Act
            var result = _controller.VolunteerTask();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
        }

        [Fact]
        public void VolunteerTask_Get_Authenticated_ReturnsView()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = _controller.VolunteerTask();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task VolunteerTask_Post_ValidTask_ReturnsRedirect()
        {
            // Arrange
            SetupSessionWithUser();
            var task = new VolunteerTask
            {
                TaskName = "Test Task",
                Description = "Test Description",
                Status = "Open"
            };

            _controller.ModelState.Clear();

            // Act
            var result = await _controller.VolunteerTask(task);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("VolunteerHome", redirectResult.ActionName);
        }

        [Fact]
        public async Task GetVolunteers_ReturnsJsonResult()
        {
            // Act
            var result = await _controller.GetVolunteers();

            // Assert
            Assert.IsType<JsonResult>(result);
        }

        [Fact]
        public async Task ViewIncidents_ReturnsViewWithIncidents()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = await _controller.ViewIncidents();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Incident>>(viewResult.Model);
            Assert.NotEmpty(model);
        }

        [Fact]
        public async Task ViewDonations_ReturnsViewWithDonations()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = await _controller.ViewDonations();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Donation>>(viewResult.Model);
            Assert.NotEmpty(model);
        }

        [Fact]
        public async Task ViewVolunteers_ReturnsViewWithVolunteers()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = await _controller.ViewVolunteers();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Volunteer>>(viewResult.Model);
            Assert.NotEmpty(model);
        }

        [Fact]
        public async Task ViewVolunteerTasks_ReturnsViewWithTasks()
        {
            // Arrange
            SetupSessionWithUser();

            // Act
            var result = await _controller.ViewVolunteerTasks();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<VolunteerTask>>(viewResult.Model);
        }

        [Fact]
        public async Task TestConnection_ReturnsContentResult()
        {
            // Act
            var result = await _controller.TestConnection();

            // Assert
            Assert.IsType<ContentResult>(result);
        }

        [Fact]
        public async Task DebugUsers_ReturnsJsonResult()
        {
            // Act
            var result = await _controller.DebugUsers();

            // Assert
            Assert.IsType<JsonResult>(result);
        }

        [Fact]
        public void Privacy_ReturnsViewResult()
        {
            // Act
            var result = _controller.Privacy();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public void Error_ReturnsViewWithErrorViewModel()
        {
            // Act
            var result = _controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.IsType<ErrorViewModel>(viewResult.Model);
        }

        private void SetupSessionWithUser(int userId = 1)
        {
            var httpContext = new DefaultHttpContext();
            var session = new MockSession();

            session.Set("UserEmail", Encoding.UTF8.GetBytes("john@test.com"));
            session.Set("UserRole", Encoding.UTF8.GetBytes("User"));
            session.Set("UserId", BitConverter.GetBytes(userId));
            session.Set("UserName", Encoding.UTF8.GetBytes("John Doe"));

            httpContext.Session = session;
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
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }
    }

    // Mock session implementation for testing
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