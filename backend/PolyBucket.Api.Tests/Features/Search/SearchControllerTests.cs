using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Database.Persistence;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search
{
    [Collection("TestCollection")]
    public class SearchControllerTests : BaseIntegrationTest
    {
        public SearchControllerTests(TestCollectionFixture testFixture) : base(testFixture)
        {
        }

        [Fact]
        public async Task Search_WithValidQuery_ReturnsOk()
        {
            // Arrange
            var query = "test";
            var url = $"/api/search?query={query}";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            response.EnsureSuccessStatusCode();
            Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        }

        [Fact]
        public async Task Search_WithEmptyQuery_ReturnsBadRequest()
        {
            // Arrange
            var url = "/api/search?query=";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Search_WithInvalidPage_ReturnsBadRequest()
        {
            // Arrange
            var url = "/api/search?query=test&page=0";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Search_WithInvalidPageSize_ReturnsBadRequest()
        {
            // Arrange
            var url = "/api/search?query=test&pageSize=0";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Search_WithModelsType_ReturnsModels()
        {
            // Arrange
            var url = "/api/search?query=test&type=Models";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            response.EnsureSuccessStatusCode();
        }

        [Fact]
        public async Task Search_WithUsersType_ReturnsUsers()
        {
            // Arrange
            var url = "/api/search?query=test&type=Users";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            response.EnsureSuccessStatusCode();
        }

        [Fact]
        public async Task Search_WithCollectionsType_ReturnsCollections()
        {
            // Arrange
            var url = "/api/search?query=test&type=Collections";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            response.EnsureSuccessStatusCode();
        }

        [Fact]
        public async Task Search_WithPagination_ReturnsCorrectPage()
        {
            // Arrange
            var url = "/api/search?query=test&page=2&pageSize=5";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            response.EnsureSuccessStatusCode();
        }

        [Fact]
        public async Task Search_WithSorting_ReturnsSortedResults()
        {
            // Arrange
            var url = "/api/search?query=test&sortBy=relevance&sortDescending=false";

            // Act
            var response = await Client.GetAsync(url);

            // Assert
            response.EnsureSuccessStatusCode();
        }

        [Theory(DisplayName = "When anonymous search requests exceed the search rate limit, the endpoint returns 429 with Retry-After.")]
        [InlineData("/api/search?query=test")]
        [InlineData("/api/search/models?query=test")]
        public async Task Search_ExceedingRateLimit_Returns429(string url)
        {
            // Arrange
            await ResetStateAsync();
            Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", "true");
            Environment.SetEnvironmentVariable("RateLimiting__Enabled", "true");
            Environment.SetEnvironmentVariable("RateLimiting__SearchStandard__PermitLimit", "2");
            Environment.SetEnvironmentVariable("RateLimiting__SearchStandard__WindowSeconds", "60");
            try
            {
                await using var limitedFactory = Factory.WithWebHostBuilder(_ => { });
                using var client = limitedFactory.CreateClient();

                // Act
                var first = await client.GetAsync(url);
                var second = await client.GetAsync(url);
                var third = await client.GetAsync(url);

                // Assert
                Assert.NotEqual(System.Net.HttpStatusCode.TooManyRequests, first.StatusCode);
                Assert.NotEqual(System.Net.HttpStatusCode.TooManyRequests, second.StatusCode);
                Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, third.StatusCode);
                Assert.True(third.Headers.Contains("Retry-After"));
            }
            finally
            {
                Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", null);
                Environment.SetEnvironmentVariable("RateLimiting__Enabled", null);
                Environment.SetEnvironmentVariable("RateLimiting__SearchStandard__PermitLimit", null);
                Environment.SetEnvironmentVariable("RateLimiting__SearchStandard__WindowSeconds", null);
            }
        }
    }
}
