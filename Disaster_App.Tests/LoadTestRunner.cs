using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using System.Threading;

namespace Disaster_App.Tests.LoadTesting
{
    public class LoadTestRunner
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private readonly List<LoadTestResult> _results;

        public LoadTestRunner(string baseUrl)
        {
            _baseUrl = baseUrl;
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromMinutes(5);
            _results = new List<LoadTestResult>();
        }

        public async Task RunLoadTest(int concurrentUsers, int durationSeconds, string testScenario)
        {
            Console.WriteLine($"Starting {testScenario} with {concurrentUsers} users for {durationSeconds} seconds...");

            var tasks = new List<Task>();
            var cts = new CancellationTokenSource(TimeSpan.FromSeconds(durationSeconds));

            var stopwatch = Stopwatch.StartNew();

            // Create concurrent user tasks
            for (int i = 0; i < concurrentUsers; i++)
            {
                var userNumber = i + 1;
                tasks.Add(Task.Run(async () => await SimulateUserBehavior(userNumber, cts.Token)));
            }

            // Monitor progress
            var progressTask = Task.Run(async () =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    await Task.Delay(5000);
                    Console.WriteLine($"Elapsed: {stopwatch.Elapsed.TotalSeconds:F1}s, Active Users: {concurrentUsers}");
                }
            });

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (OperationCanceledException)
            {
                // Expected when test duration elapses
            }

            stopwatch.Stop();
            cts.Cancel();

            // Generate report
            GenerateReport(testScenario, concurrentUsers, durationSeconds);
        }

        private async Task SimulateUserBehavior(int userNumber, CancellationToken cancellationToken)
        {
            var userEmail = $"loadtestuser{userNumber}@test.com";
            var random = new Random();

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Simulate user think time
                    await Task.Delay(random.Next(1000, 5000), cancellationToken);

                    // Execute user workflow
                    await ExecuteUserWorkflow(userEmail, userNumber);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    RecordResult("Error", 0, false, ex.Message);
                }
            }
        }

        private async Task ExecuteUserWorkflow(string email, int userNumber)
        {
            var random = new Random();
            var stopwatch = new Stopwatch();

            // 1. Home Page
            stopwatch.Start();
            var homeResponse = await _httpClient.GetAsync($"{_baseUrl}/");
            stopwatch.Stop();
            RecordResult("Home Page", stopwatch.ElapsedMilliseconds, homeResponse.IsSuccessStatusCode);

            // 2. Login
            stopwatch.Restart();
            var loginData = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("Email", email),
                new KeyValuePair<string, string>("PasswordHash", "password123")
            });
            var loginResponse = await _httpClient.PostAsync($"{_baseUrl}/Home/Login", loginData);
            stopwatch.Stop();
            RecordResult("Login", stopwatch.ElapsedMilliseconds, loginResponse.IsSuccessStatusCode);

            if (!loginResponse.IsSuccessStatusCode) return;

            // 3. User Home
            stopwatch.Restart();
            var userHomeResponse = await _httpClient.GetAsync($"{_baseUrl}/Home/UserHome");
            stopwatch.Stop();
            RecordResult("User Home", stopwatch.ElapsedMilliseconds, userHomeResponse.IsSuccessStatusCode);

            // 4. Report Incident (30% chance)
            if (random.NextDouble() < 0.3)
            {
                stopwatch.Restart();
                var incidentData = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("Title", $"Load Test Incident {userNumber}-{DateTime.Now.Ticks}"),
                    new KeyValuePair<string, string>("Description", $"Incident reported during load testing by user {userNumber}"),
                    new KeyValuePair<string, string>("Location", $"Test Location {random.Next(1, 100)}")
                });
                var incidentResponse = await _httpClient.PostAsync($"{_baseUrl}/Home/LogIncident", incidentData);
                stopwatch.Stop();
                RecordResult("Report Incident", stopwatch.ElapsedMilliseconds, incidentResponse.IsSuccessStatusCode);
            }

            // 5. Make Donation (20% chance)
            if (random.NextDouble() < 0.2)
            {
                stopwatch.Restart();
                var donationData = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("DonorName", $"Load Test Donor {userNumber}"),
                    new KeyValuePair<string, string>("Email", email),
                    new KeyValuePair<string, string>("ResourceType", "Food"),
                    new KeyValuePair<string, string>("Quantity", random.Next(1, 100).ToString()),
                    new KeyValuePair<string, string>("Description", "Donation during load testing")
                });
                var donationResponse = await _httpClient.PostAsync($"{_baseUrl}/Home/LogDonation", donationData);
                stopwatch.Stop();
                RecordResult("Make Donation", stopwatch.ElapsedMilliseconds, donationResponse.IsSuccessStatusCode);
            }

            // 6. View Incidents
            stopwatch.Restart();
            var viewIncidentsResponse = await _httpClient.GetAsync($"{_baseUrl}/Home/ViewIncidents");
            stopwatch.Stop();
            RecordResult("View Incidents", stopwatch.ElapsedMilliseconds, viewIncidentsResponse.IsSuccessStatusCode);
        }

        private void RecordResult(string operation, long responseTimeMs, bool success, string error = null)
        {
            lock (_results)
            {
                _results.Add(new LoadTestResult
                {
                    Operation = operation,
                    ResponseTimeMs = responseTimeMs,
                    Timestamp = DateTime.Now,
                    Success = success,
                    Error = error
                });
            }
        }

        private void GenerateReport(string testScenario, int concurrentUsers, int durationSeconds)
        {
            var report = new LoadTestReport
            {
                TestScenario = testScenario,
                ConcurrentUsers = concurrentUsers,
                DurationSeconds = durationSeconds,
                TotalRequests = _results.Count,
                Timestamp = DateTime.Now
            };

            // Calculate statistics
            report.SuccessfulRequests = _results.Count(r => r.Success);
            report.FailedRequests = _results.Count(r => !r.Success);
            report.SuccessRate = (double)report.SuccessfulRequests / report.TotalRequests * 100;

            // Response time statistics
            var successfulResults = _results.Where(r => r.Success).ToList();
            if (successfulResults.Any())
            {
                report.AverageResponseTimeMs = successfulResults.Average(r => r.ResponseTimeMs);
                report.MinResponseTimeMs = successfulResults.Min(r => r.ResponseTimeMs);
                report.MaxResponseTimeMs = successfulResults.Max(r => r.ResponseTimeMs);
                report.P95ResponseTimeMs = CalculatePercentile(successfulResults.Select(r => r.ResponseTimeMs).ToList(), 95);
            }

            // Operations per second
            report.RequestsPerSecond = (double)report.TotalRequests / durationSeconds;

            // Print report
            Console.WriteLine("\n" + new string('=', 60));
            Console.WriteLine($"LOAD TEST REPORT: {testScenario}");
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"Concurrent Users: {concurrentUsers}");
            Console.WriteLine($"Test Duration: {durationSeconds} seconds");
            Console.WriteLine($"Total Requests: {report.TotalRequests}");
            Console.WriteLine($"Successful Requests: {report.SuccessfulRequests}");
            Console.WriteLine($"Failed Requests: {report.FailedRequests}");
            Console.WriteLine($"Success Rate: {report.SuccessRate:F2}%");
            Console.WriteLine($"Requests/Second: {report.RequestsPerSecond:F2}");
            Console.WriteLine($"Average Response Time: {report.AverageResponseTimeMs:F2} ms");
            Console.WriteLine($"Min Response Time: {report.MinResponseTimeMs} ms");
            Console.WriteLine($"Max Response Time: {report.MaxResponseTimeMs} ms");
            Console.WriteLine($"95th Percentile Response Time: {report.P95ResponseTimeMs} ms");
            Console.WriteLine(new string('=', 60));

            // Save detailed results
            SaveDetailedResults(report);
        }

        private double CalculatePercentile(List<long> values, double percentile)
        {
            values.Sort();
            var index = (int)Math.Ceiling(percentile / 100.0 * values.Count) - 1;
            return values[Math.Max(0, index)];
        }

        private void SaveDetailedResults(LoadTestReport report)
        {
            var resultsJson = JsonSerializer.Serialize(new
            {
                Summary = report,
                DetailedResults = _results
            }, new JsonSerializerOptions { WriteIndented = true });

            var filename = $"LoadTestResults_{report.TestScenario}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            System.IO.File.WriteAllText(filename, resultsJson);
            Console.WriteLine($"Detailed results saved to: {filename}");
        }
    }

    public class LoadTestResult
    {
        public string Operation { get; set; }
        public long ResponseTimeMs { get; set; }
        public DateTime Timestamp { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }
    }

    public class LoadTestReport
    {
        public string TestScenario { get; set; }
        public int ConcurrentUsers { get; set; }
        public int DurationSeconds { get; set; }
        public int TotalRequests { get; set; }
        public int SuccessfulRequests { get; set; }
        public int FailedRequests { get; set; }
        public double SuccessRate { get; set; }
        public double RequestsPerSecond { get; set; }
        public double AverageResponseTimeMs { get; set; }
        public long MinResponseTimeMs { get; set; }
        public long MaxResponseTimeMs { get; set; }
        public double P95ResponseTimeMs { get; set; }
        public DateTime Timestamp { get; set; }
    }
}