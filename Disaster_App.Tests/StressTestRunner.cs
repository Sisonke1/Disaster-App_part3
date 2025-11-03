using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using System.Threading;
using System.Linq;
using System.Collections.Generic;

namespace Disaster_App.Tests.LoadTesting
{
    public class StressTestRunner
    {
        private readonly string _baseUrl;
        private readonly HttpClient _httpClient;
        private int _currentUsers;
        private readonly object _lockObject = new object();

        public StressTestRunner(string baseUrl)
        {
            _baseUrl = baseUrl;
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromMinutes(10);
        }

        public async Task RunStressTest(int maxUsers, int rampUpSeconds, int peakDurationSeconds)
        {
            Console.WriteLine($"STRESS TEST: Ramping up to {maxUsers} users over {rampUpSeconds} seconds");
            Console.WriteLine($"Peak duration: {peakDurationSeconds} seconds");
            Console.WriteLine(new string('=', 60));

            var results = new List<StressTestResult>();
            var cts = new CancellationTokenSource();
            var stopwatch = Stopwatch.StartNew();

            // Ramp up phase
            await RampUpUsers(maxUsers, rampUpSeconds, results, cts.Token);

            // Peak load phase
            Console.WriteLine($"\nPEAK LOAD: Maintaining {maxUsers} users for {peakDurationSeconds} seconds...");
            await Task.Delay(TimeSpan.FromSeconds(peakDurationSeconds), cts.Token);

            // Monitor system under stress
            var monitorTask = MonitorSystemPerformance(results, cts.Token);

            // Wait for peak duration
            await Task.Delay(TimeSpan.FromSeconds(peakDurationSeconds), cts.Token);

            cts.Cancel();
            stopwatch.Stop();

            // Generate stress test report
            GenerateStressReport(results, maxUsers, rampUpSeconds, peakDurationSeconds, stopwatch.Elapsed);
        }

        private async Task RampUpUsers(int maxUsers, int rampUpSeconds, List<StressTestResult> results, CancellationToken cancellationToken)
        {
            var usersPerIncrement = Math.Max(1, maxUsers / 10);
            var incrementDelay = rampUpSeconds * 1000 / 10;

            for (int i = 0; i < 10; i++)
            {
                if (cancellationToken.IsCancellationRequested) break;

                var usersToAdd = Math.Min(usersPerIncrement, maxUsers - _currentUsers);
                if (usersToAdd <= 0) break;

                // Add users in this increment
                for (int j = 0; j < usersToAdd; j++)
                {
                    var userNumber = _currentUsers + 1;
                    _ = Task.Run(async () => await StressUser(userNumber, results, cancellationToken));
                    Interlocked.Increment(ref _currentUsers);
                }

                Console.WriteLine($"Ramp Up: {_currentUsers}/{maxUsers} users active");
                await Task.Delay(incrementDelay, cancellationToken);
            }
        }

        private async Task StressUser(int userNumber, List<StressTestResult> results, CancellationToken cancellationToken)
        {
            var random = new Random();
            var operations = new[]
            {
                "Home Page",
                "Login",
                "User Home",
                "Report Incident",
                "Make Donation",
                "View Incidents",
                "View Donations"
            };

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var operation = operations[random.Next(operations.Length)];
                    var stopwatch = Stopwatch.StartNew();
                    var success = await ExecuteStressOperation(operation, userNumber);
                    stopwatch.Stop();

                    lock (_lockObject)
                    {
                        results.Add(new StressTestResult
                        {
                            Timestamp = DateTime.Now,
                            Operation = operation,
                            ResponseTimeMs = stopwatch.ElapsedMilliseconds,
                            Success = success,
                            ActiveUsers = _currentUsers
                        });
                    }

                    // Aggressive think time for stress test
                    await Task.Delay(random.Next(100, 500), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    lock (_lockObject)
                    {
                        results.Add(new StressTestResult
                        {
                            Timestamp = DateTime.Now,
                            Operation = "Error",
                            ResponseTimeMs = 0,
                            Success = false,
                            Error = ex.Message,
                            ActiveUsers = _currentUsers
                        });
                    }
                }
            }
        }

        private async Task<bool> ExecuteStressOperation(string operation, int userNumber)
        {
            try
            {
                switch (operation)
                {
                    case "Home Page":
                        var response = await _httpClient.GetAsync($"{_baseUrl}/");
                        return response.IsSuccessStatusCode;

                    case "Login":
                        var loginData = new FormUrlEncodedContent(new[]
                        {
                            new KeyValuePair<string, string>("Email", $"stressuser{userNumber}@test.com"),
                            new KeyValuePair<string, string>("PasswordHash", "password123")
                        });
                        var loginResponse = await _httpClient.PostAsync($"{_baseUrl}/Home/Login", loginData);
                        return loginResponse.IsSuccessStatusCode;

                    case "Report Incident":
                        var incidentData = new FormUrlEncodedContent(new[]
                        {
                            new KeyValuePair<string, string>("Title", $"Stress Test Incident {userNumber}-{DateTime.Now.Ticks}"),
                            new KeyValuePair<string, string>("Description", "Stress test incident"),
                            new KeyValuePair<string, string>("Location", "Stress Test Location")
                        });
                        var incidentResponse = await _httpClient.PostAsync($"{_baseUrl}/Home/LogIncident", incidentData);
                        return incidentResponse.IsSuccessStatusCode;

                    default:
                        // For other operations, just try to access the page
                        var opResponse = await _httpClient.GetAsync($"{_baseUrl}/Home/{operation.Replace(" ", "")}");
                        return opResponse.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task MonitorSystemPerformance(List<StressTestResult> results, CancellationToken cancellationToken)
        {
            var startTime = DateTime.Now;
            var lastCheck = startTime;

            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(5000, cancellationToken); // Check every 5 seconds

                var now = DateTime.Now;
                var recentResults = results.FindAll(r => r.Timestamp >= lastCheck);

                if (recentResults.Any())
                {
                    var successRate = (double)recentResults.Count(r => r.Success) / recentResults.Count * 100;
                    var avgResponseTime = recentResults.Where(r => r.Success).Average(r => r.ResponseTimeMs);
                    var currentUsers = _currentUsers;

                    Console.WriteLine($"[{now:HH:mm:ss}] Users: {currentUsers}, Success: {successRate:F1}%, Avg Response: {avgResponseTime:F0}ms");

                    // Alert if performance degrades significantly
                    if (successRate < 80 || avgResponseTime > 5000)
                    {
                        Console.WriteLine($"⚠️  PERFORMANCE DEGRADATION DETECTED!");
                    }
                }

                lastCheck = now;
            }
        }

        private void GenerateStressReport(List<StressTestResult> results, int maxUsers, int rampUpSeconds, int peakDurationSeconds, TimeSpan totalDuration)
        {
            var successfulResults = results.Where(r => r.Success).ToList();
            var failedResults = results.Where(r => !r.Success).ToList();

            Console.WriteLine("\n" + new string('=', 60));
            Console.WriteLine("STRESS TEST REPORT");
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"Maximum Users: {maxUsers}");
            Console.WriteLine($"Ramp Up Time: {rampUpSeconds} seconds");
            Console.WriteLine($"Peak Duration: {peakDurationSeconds} seconds");
            Console.WriteLine($"Total Duration: {totalDuration.TotalSeconds:F1} seconds");
            Console.WriteLine($"Total Operations: {results.Count}");
            Console.WriteLine($"Successful: {successfulResults.Count}");
            Console.WriteLine($"Failed: {failedResults.Count}");
            Console.WriteLine($"Success Rate: {(double)successfulResults.Count / results.Count * 100:F2}%");
            Console.WriteLine($"Operations/Second: {results.Count / totalDuration.TotalSeconds:F2}");

            if (successfulResults.Any())
            {
                Console.WriteLine($"Average Response Time: {successfulResults.Average(r => r.ResponseTimeMs):F2} ms");
                Console.WriteLine($"Max Response Time: {successfulResults.Max(r => r.ResponseTimeMs)} ms");
                Console.WriteLine($"95th Percentile: {CalculatePercentile(successfulResults.Select(r => r.ResponseTimeMs).ToList(), 95):F2} ms");
            }

            // Breakdown by operation
            Console.WriteLine("\nOperation Breakdown:");
            foreach (var group in results.GroupBy(r => r.Operation).OrderByDescending(g => g.Count()))
            {
                var successCount = group.Count(r => r.Success);
                var totalCount = group.Count();
                Console.WriteLine($"  {group.Key}: {successCount}/{totalCount} ({successCount / (double)totalCount * 100:F1}%)");
            }

            // Identify breaking point
            var breakingPoint = FindBreakingPoint(results);
            if (breakingPoint.HasValue)
            {
                Console.WriteLine($"\n🚨 SYSTEM BREAKING POINT: {breakingPoint.Value} concurrent users");
            }

            Console.WriteLine(new string('=', 60));
        }

        private int? FindBreakingPoint(List<StressTestResult> results)
        {
            var userGroups = results
                .GroupBy(r => r.ActiveUsers)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Users = g.Key,
                    SuccessRate = (double)g.Count(r => r.Success) / g.Count() * 100,
                    AvgResponseTime = g.Where(r => r.Success).Average(r => r.ResponseTimeMs)
                })
                .ToList();

            var breakingPoint = userGroups.FirstOrDefault(g => g.SuccessRate < 80 || g.AvgResponseTime > 10000);
            return breakingPoint?.Users;
        }

        private double CalculatePercentile(List<long> values, double percentile)
        {
            values.Sort();
            var index = (int)Math.Ceiling(percentile / 100.0 * values.Count) - 1;
            return values[Math.Max(0, index)];
        }
    }

    public class StressTestResult
    {
        public DateTime Timestamp { get; set; }
        public string Operation { get; set; }
        public long ResponseTimeMs { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }
        public int ActiveUsers { get; set; }
    }
}