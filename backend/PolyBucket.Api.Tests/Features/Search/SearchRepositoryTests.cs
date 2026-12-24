using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.Federation.Domain;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.Repository;
using PolyBucket.Api.Features.Search.SearchModels.Domain;
using PolyBucket.Api.Features.Search.SearchModels.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Api.Features.Collections.Domain;
using PolyBucket.Api.Features.Collections.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search
{
    public class SearchRepositoryTests : IDisposable
    {
        private readonly PolyBucketDbContext _context;
        private readonly SearchRepository _searchRepository;
        private readonly SearchModelsRepository _modelsRepository;

        public SearchRepositoryTests()
        {
            var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new PolyBucketDbContext(options);
            var capabilities = new Mock<ISearchCapabilities>();
            capabilities.Setup(c => c.GetModeAsync(It.IsAny<PolyBucketDbContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(SearchTextMode.Basic);
            _modelsRepository = new SearchModelsRepository(_context, capabilities.Object);
            var thumbnails = new Mock<IThumbnailUrlResolver>();
            thumbnails
                .Setup(t => t.ResolveAsync(It.IsAny<Guid>(), It.IsAny<PrivacySettings>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid _, PrivacySettings _, string? url, CancellationToken _) => url);
            var provenance = new Mock<IFederatedProvenanceLookup>();
            provenance
                .Setup(p => p.GetByInstanceIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, FederatedProvenance>());
            var searchModelsService = new SearchModelsService(_modelsRepository, thumbnails.Object, provenance.Object);
            _searchRepository = new SearchRepository(_context, capabilities.Object, searchModelsService);

            SeedTestData();
        }

        [Fact]
        public async Task SearchAsync_WithValidQuery_ReturnsResults()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "test",
                Page = 1,
                PageSize = 10,
                Type = SearchType.All
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.TotalCount > 0);
            Assert.Equal("test", result.Query);
            Assert.Equal(SearchType.All, result.Type);
        }

        [Fact]
        public async Task SearchAsync_WithModelSearch_ReturnsModels()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "test model",
                Page = 1,
                PageSize = 10,
                Type = SearchType.Models
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Results.Any());
            Assert.All(result.Results, item => Assert.Equal(SearchResultType.Model, item.Type));
        }

        [Fact]
        public async Task SearchAsync_WithUserSearch_ReturnsUsers()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "testuser",
                Page = 1,
                PageSize = 10,
                Type = SearchType.Users
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Results.Any());
            Assert.All(result.Results, item => Assert.Equal(SearchResultType.User, item.Type));
        }

        [Fact]
        public async Task SearchAsync_WithCollectionSearch_ReturnsCollections()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "test collection",
                Page = 1,
                PageSize = 10,
                Type = SearchType.Collections
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Results.Any());
            Assert.All(result.Results, item => Assert.Equal(SearchResultType.Collection, item.Type));
        }

        [Fact]
        public async Task SearchAsync_WithPagination_ReturnsCorrectPage()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "test",
                Page = 2,
                PageSize = 1,
                Type = SearchType.Models
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Page);
            Assert.Equal(1, result.PageSize);
            Assert.Equal(2, result.TotalPages);
            Assert.Single(result.Results);
        }

        [Fact]
        public async Task SearchAsync_WithAllType_ReportsCountsPerType()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "test",
                Page = 1,
                PageSize = 1,
                Type = SearchType.All
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.Equal(2, result.Counts.Models);
            Assert.Equal(2, result.Counts.Users);
            Assert.Equal(2, result.Counts.Collections);
            Assert.Equal(6, result.TotalCount);
            Assert.Equal(3, result.Results.Count());
            Assert.Equal(2, result.TotalPages);
        }

        [Fact]
        public async Task SearchAsync_WithoutTrigramSupport_DoesNotMatchTypos()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "tesst",
                Page = 1,
                PageSize = 10,
                Type = SearchType.All
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.Equal(0, result.TotalCount);
        }

        [Fact]
        public async Task SearchAsync_WithPrivateOrDeletedModels_ExcludesThem()
        {
            // Arrange
            var author = _context.Users.First();
            _context.Models.AddRange(
                new Model { Id = Guid.NewGuid(), Name = "Hidden test", AuthorId = author.Id, Privacy = PrivacySettings.Private, IsPublic = false, CreatedAt = DateTime.UtcNow },
                new Model { Id = Guid.NewGuid(), Name = "Deleted test", AuthorId = author.Id, Privacy = PrivacySettings.Public, IsPublic = true, DeletedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });
            await _context.SaveChangesAsync();
            var query = new SearchQuery { Query = "test", Page = 1, PageSize = 10, Type = SearchType.Models };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.DoesNotContain(result.Results, r => r.Title == "Hidden test" || r.Title == "Deleted test");
        }

        [Fact]
        public async Task SearchAsync_WithUserSearch_HidesEmailUnlessShown()
        {
            // Arrange
            var query = new SearchQuery { Query = "user", Page = 1, PageSize = 10, Type = SearchType.Users };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.All(result.Results, r => Assert.Null(r.Email));
        }

        [Fact]
        public async Task SearchAsync_WithEmptyQuery_ReturnsEmptyResults()
        {
            // Arrange
            var query = new SearchQuery
            {
                Query = "",
                Page = 1,
                PageSize = 10,
                Type = SearchType.All
            };

            // Act
            var result = await _searchRepository.SearchAsync(query);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(0, result.TotalCount);
            Assert.Empty(result.Results);
        }

        [Fact(DisplayName = "When models are hidden by privacy, visibility, deletion, or moderation, search omits them.")]
        public async Task SearchAsync_ModelVisibility_OmitsHiddenRows()
        {
            // Arrange
            var author = AddUser("qxauthor");
            AddModel(author, "Qxvis open");
            var approved = AddModel(author, "Qxvis approved");
            var pending = AddModel(author, "Qxvis pending");
            var rejected = AddModel(author, "Qxvis rejected");
            AddModel(author, "Qxvis private", PrivacySettings.Private, isPublic: false);
            AddModel(author, "Qxvis unlisted", PrivacySettings.Unlisted, isPublic: true);
            AddModel(author, "Qxvis flag", PrivacySettings.Public, isPublic: false);
            var deleted = AddModel(author, "Qxvis deleted");
            deleted.DeletedAt = DateTime.UtcNow;
            _context.ModelModerationRecords.AddRange(
                new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = approved.Id, Status = ModelModerationStatus.Approved },
                new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = pending.Id, Status = ModelModerationStatus.Pending },
                new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = rejected.Id, Status = ModelModerationStatus.Rejected });
            await _context.SaveChangesAsync();

            // Act
            var result = await _searchRepository.SearchAsync(new SearchQuery
            {
                Query = "qxvis",
                Page = 1,
                PageSize = 20,
                Type = SearchType.Models
            });

            // Assert
            result.Results.Select(r => r.Title).OrderBy(t => t).ShouldBe(new[] { "Qxvis approved", "Qxvis open" });
        }

        [Fact(DisplayName = "When a category is set, search keeps an exact trimmed match and a blank category does not filter.")]
        public async Task SearchAsync_Category_IsExactAndBlankDoesNotFilter()
        {
            // Arrange
            var author = AddUser("qxcatowner");
            AddModel(author, "Qxcat brick", categoryName: "Toys");
            AddModel(author, "Qxcat car", categoryName: "Toy");
            AddModel(author, "Qxcat extra", categoryName: "Toys extra");
            await _context.SaveChangesAsync();

            // Act
            var toys = await _searchRepository.SearchAsync(Query("qxcat", category: "  TOYS "));
            var toy = await _searchRepository.SearchAsync(Query("qxcat", category: "toy"));
            var blank = await _searchRepository.SearchAsync(Query("qxcat", category: "   "));

            // Assert
            toys.Results.Select(r => r.Title).ShouldBe(new[] { "Qxcat brick" });
            toy.Results.Select(r => r.Title).ShouldBe(new[] { "Qxcat car" });
            blank.Results.Select(r => r.Title).OrderBy(t => t).ShouldBe(new[] { "Qxcat brick", "Qxcat car", "Qxcat extra" });
        }

        [Fact(DisplayName = "When models are sorted, the requested key changes order and an unknown key uses relevance.")]
        public async Task SearchAsync_ModelSort_UsesRequestedKey()
        {
            // Arrange
            var author = AddUser("qxsortowner");
            var now = DateTime.UtcNow;
            AddModel(author, "Qxsort older", createdAt: now.AddDays(-2), downloads: 5, likes: 1, dislikes: 9);
            AddModel(author, "Qxsort newer", createdAt: now, downloads: 1, likes: 4, dislikes: 0);
            await _context.SaveChangesAsync();

            // Act
            var byCreated = await Titles("qxsort", "createdat", descending: false);
            var byDownloads = await Titles("qxsort", "downloads", descending: true);
            var byLikes = await Titles("qxsort", "likes", descending: true);
            var byDislikes = await Titles("qxsort", "dislikes", descending: true);
            var byScore = await Titles("qxsort", "score", descending: true);
            var byUnknown = await Titles("qxsort", "nope", descending: true);

            // Assert
            byCreated.ShouldBe(new[] { "Qxsort older", "Qxsort newer" });
            byDownloads.ShouldBe(new[] { "Qxsort older", "Qxsort newer" });
            byLikes.ShouldBe(new[] { "Qxsort newer", "Qxsort older" });
            byDislikes.ShouldBe(new[] { "Qxsort older", "Qxsort newer" });
            byScore.ShouldBe(new[] { "Qxsort newer", "Qxsort older" });
            byUnknown.ShouldBe(new[] { "Qxsort newer", "Qxsort older" });
        }

        [Fact(DisplayName = "When a user is banned with a public profile, user search omits them.")]
        public async Task SearchAsync_BannedPublicUser_Omitted()
        {
            // Arrange
            var banned = AddUser("qxbannedpublic", isProfilePublic: true);
            banned.IsBanned = true;
            await _context.SaveChangesAsync();

            // Act
            var result = await _searchRepository.SearchAsync(Query("qxbannedpublic", SearchType.Users));

            // Assert
            result.Results.ShouldBeEmpty();
        }

        [Fact(DisplayName = "When users are hidden, private, or deleted, search omits them. Email is not a match field.")]
        public async Task SearchAsync_UserVisibility_OmitsHiddenRowsAndEmail()
        {
            // Arrange
            AddUser("qxplain", email: "qxsecret-mail@example.com", showEmail: false);
            AddUser("qxprivate", isProfilePublic: false);
            var deleted = AddUser("qxdeleted");
            deleted.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Act
            var visible = await _searchRepository.SearchAsync(Query("qxplain", SearchType.Users));
            var byEmail = await _searchRepository.SearchAsync(Query("qxsecret-mail", SearchType.Users));
            var hidden = await _searchRepository.SearchAsync(Query("qxprivate", SearchType.Users));
            var gone = await _searchRepository.SearchAsync(Query("qxdeleted", SearchType.Users));

            // Assert
            visible.Results.Single().Title.ShouldBe("qxplain");
            visible.Results.Single().Email.ShouldBeNull();
            byEmail.Results.ShouldBeEmpty();
            hidden.Results.ShouldBeEmpty();
            gone.Results.ShouldBeEmpty();
        }

        [Fact(DisplayName = "When a user shows an email, search returns that email.")]
        public async Task SearchAsync_ShowEmail_ReturnsEmail()
        {
            // Arrange
            AddUser("qxshown", email: "shown-qx@example.com", showEmail: true);
            await _context.SaveChangesAsync();

            // Act
            var result = await _searchRepository.SearchAsync(Query("qxshown", SearchType.Users));

            // Assert
            result.Results.Single().Email.ShouldBe("shown-qx@example.com");
        }

        [Fact(DisplayName = "When users share a score, createdat changes order and downloads stays on relevance.")]
        public async Task SearchAsync_UserSort_CreatedAtChangesOrder()
        {
            // Arrange
            var now = DateTime.UtcNow;
            AddUser("qxolderuser", bio: "qxusersort", createdAt: now.AddDays(-2));
            AddUser("qxneweruser", bio: "qxusersort", createdAt: now);
            await _context.SaveChangesAsync();

            // Act
            var byCreated = await _searchRepository.SearchAsync(Query("qxusersort", SearchType.Users, sortBy: "createdat", sortDescending: false));
            var byDownloads = await _searchRepository.SearchAsync(Query("qxusersort", SearchType.Users, sortBy: "downloads", sortDescending: true));

            // Assert
            byCreated.Results.Select(r => r.Title).ShouldBe(new[] { "qxolderuser", "qxneweruser" });
            byDownloads.Results.Select(r => r.Title).ShouldBe(new[] { "qxneweruser", "qxolderuser" });
        }

        [Fact(DisplayName = "When collections are private, unlisted, or deleted, search omits them and counts member models.")]
        public async Task SearchAsync_CollectionVisibility_OmitsHiddenRowsAndCountsModels()
        {
            // Arrange
            var owner = AddUser("qxcolowner");
            var visible = AddCollection(owner, "Qxcol public");
            AddCollection(owner, "Qxcol private", CollectionVisibility.Private);
            AddCollection(owner, "Qxcol unlisted", CollectionVisibility.Unlisted);
            var deleted = AddCollection(owner, "Qxcol deleted");
            deleted.DeletedAt = DateTime.UtcNow;
            var first = AddModel(owner, "Qxcol part a");
            var second = AddModel(owner, "Qxcol part b");
            _context.CollectionModels.AddRange(
                new CollectionModel { CollectionId = visible.Id, Collection = visible, ModelId = first.Id, Model = first },
                new CollectionModel { CollectionId = visible.Id, Collection = visible, ModelId = second.Id, Model = second });
            await _context.SaveChangesAsync();

            // Act
            var result = await _searchRepository.SearchAsync(Query("qxcol", SearchType.Collections));

            // Assert
            var item = result.Results.Single();
            item.Title.ShouldBe("Qxcol public");
            item.ModelCount.ShouldBe(2);
        }

        [Fact(DisplayName = "When collections share a score, createdat changes order and downloads stays on relevance.")]
        public async Task SearchAsync_CollectionSort_CreatedAtChangesOrder()
        {
            // Arrange
            var owner = AddUser("qxbinsowner");
            var now = DateTime.UtcNow;
            AddCollection(owner, "Qxbin older", createdAt: now.AddDays(-2), description: "qxbinsort");
            AddCollection(owner, "Qxbin newer", createdAt: now, description: "qxbinsort");
            await _context.SaveChangesAsync();

            // Act
            var byCreated = await _searchRepository.SearchAsync(Query("qxbinsort", SearchType.Collections, sortBy: "createdat", sortDescending: false));
            var byDownloads = await _searchRepository.SearchAsync(Query("qxbinsort", SearchType.Collections, sortBy: "downloads", sortDescending: true));

            // Assert
            byCreated.Results.Select(r => r.Title).ShouldBe(new[] { "Qxbin older", "Qxbin newer" });
            byDownloads.Results.Select(r => r.Title).ShouldBe(new[] { "Qxbin newer", "Qxbin older" });
        }

        [Fact(DisplayName = "When the type is All, a category limits models only and paging uses the largest type count.")]
        public async Task SearchAsync_AllType_CategoryLimitsModelsAndPagesIndependently()
        {
            // Arrange
            var owner = AddUser("qxallperson");
            var now = DateTime.UtcNow;
            AddModel(owner, "Qxall holder", createdAt: now, categoryName: "Gadgets");
            AddModel(owner, "Qxall clip", createdAt: now.AddDays(-1), categoryName: "Gadgets");
            AddModel(owner, "Qxall spare", categoryName: "Tools");
            AddCollection(owner, "Qxall box");
            await _context.SaveChangesAsync();

            // Act
            var first = await _searchRepository.SearchAsync(Query("qxall", SearchType.All, pageSize: 1, category: "  gadgets "));
            var second = await _searchRepository.SearchAsync(Query("qxall", SearchType.All, page: 2, pageSize: 1, category: "gadgets"));
            var past = await _searchRepository.SearchAsync(Query("qxall", SearchType.All, page: 3, pageSize: 1, category: "gadgets"));

            // Assert
            first.Counts.Models.ShouldBe(2);
            first.Counts.Users.ShouldBe(1);
            first.Counts.Collections.ShouldBe(1);
            first.TotalCount.ShouldBe(4);
            first.TotalPages.ShouldBe(2);
            first.Results.Count().ShouldBe(3);
            first.Results.Select(r => r.Title).ShouldNotContain("Qxall spare");
            second.Results.Select(r => r.Title).ShouldBe(new[] { "Qxall clip" });
            second.Counts.Models.ShouldBe(2);
            past.Results.ShouldBeEmpty();
            past.Counts.Models.ShouldBe(2);
            past.Counts.Users.ShouldBe(1);
            past.Counts.Collections.ShouldBe(1);
        }

        [Fact(DisplayName = "When no model matches, the models repository returns an empty models response.")]
        public async Task SearchModelsAsync_NoMatch_ReturnsEmptyModelsShape()
        {
            // Arrange
            var query = new SearchQuery { Query = "zzzz-no-match", Page = 1, PageSize = 10, Type = SearchType.All };

            // Act
            var result = await _modelsRepository.SearchModelsAsync(query);

            // Assert
            result.Type.ShouldBe(SearchType.Models);
            result.TotalCount.ShouldBe(0);
            result.TotalPages.ShouldBe(0);
            result.Counts.Models.ShouldBe(0);
            result.Results.ShouldBeEmpty();
        }

        [Fact(DisplayName = "When a model matches, the models repository reports the model count.")]
        public async Task SearchModelsAsync_Match_SetsModelsCount()
        {
            // Arrange
            var author = AddUser("qxshapemaker");
            AddModel(author, "Qxshape one");
            AddModel(author, "Qxshape two");
            await _context.SaveChangesAsync();

            // Act
            var result = await _modelsRepository.SearchModelsAsync(Query("qxshape", SearchType.All, pageSize: 1));

            // Assert
            result.Type.ShouldBe(SearchType.Models);
            result.TotalCount.ShouldBe(2);
            result.Counts.Models.ShouldBe(2);
            result.TotalPages.ShouldBe(2);
            result.Results.Count().ShouldBe(1);
        }

        private async Task<string[]> Titles(string term, string sortBy, bool descending)
        {
            var result = await _searchRepository.SearchAsync(Query(term, SearchType.Models, sortBy: sortBy, sortDescending: descending));
            return result.Results.Select(r => r.Title).ToArray();
        }

        private static SearchQuery Query(
            string term,
            SearchType type = SearchType.Models,
            int page = 1,
            int pageSize = 20,
            string? category = null,
            string? sortBy = "relevance",
            bool sortDescending = false) => new()
        {
            Query = term,
            Page = page,
            PageSize = pageSize,
            Type = type,
            Category = category,
            SortBy = sortBy,
            SortDescending = sortDescending
        };

        private User AddUser(
            string username,
            string? email = null,
            string? bio = null,
            bool isProfilePublic = true,
            bool showEmail = false,
            DateTime? createdAt = null)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = username,
                Email = email ?? $"{username}@example.com",
                Bio = bio,
                PasswordHash = "hash",
                Salt = "salt",
                CreatedAt = createdAt ?? DateTime.UtcNow,
                IsProfilePublic = isProfilePublic,
                ShowEmail = showEmail
            };
            _context.Users.Add(user);
            return user;
        }

        private Model AddModel(
            User author,
            string name,
            PrivacySettings privacy = PrivacySettings.Public,
            bool isPublic = true,
            DateTime? createdAt = null,
            int downloads = 0,
            int likes = 0,
            int dislikes = 0,
            string? categoryName = null)
        {
            var model = new Model
            {
                Id = Guid.NewGuid(),
                Name = name,
                Description = "Calibration print",
                AuthorId = author.Id,
                Author = author,
                Privacy = privacy,
                IsPublic = isPublic,
                CreatedAt = createdAt ?? DateTime.UtcNow,
                Downloads = downloads,
                Likes = likes,
                Dislikes = dislikes
            };
            if (categoryName != null)
            {
                model.Categories.Add(new Category
                {
                    Id = Guid.NewGuid(),
                    Name = categoryName,
                    Description = categoryName,
                    Icon = "i",
                    Color = "c"
                });
            }

            _context.Models.Add(model);
            return model;
        }

        private Collection AddCollection(
            User owner,
            string name,
            CollectionVisibility visibility = CollectionVisibility.Public,
            DateTime? createdAt = null,
            string? description = null)
        {
            var collection = new Collection
            {
                Id = Guid.NewGuid(),
                Name = name,
                Description = description,
                OwnerId = owner.Id,
                Owner = owner,
                Visibility = visibility,
                CreatedAt = createdAt ?? DateTime.UtcNow
            };
            _context.Collections.Add(collection);
            return collection;
        }

        private void SeedTestData()
        {
            var user1 = new User
            {
                Id = Guid.NewGuid(),
                Username = "testuser",
                Email = "testuser@example.com",
                FirstName = "Test",
                LastName = "User",
                Bio = "Test user bio",
                PasswordHash = "hash",
                Salt = "salt",
                CreatedAt = DateTime.UtcNow,
                IsProfilePublic = true
            };

            var user2 = new User
            {
                Id = Guid.NewGuid(),
                Username = "anotheruser",
                Email = "another@example.com",
                FirstName = "Another",
                LastName = "User",
                Bio = "Another test user bio",
                PasswordHash = "hash",
                Salt = "salt",
                CreatedAt = DateTime.UtcNow,
                IsProfilePublic = true
            };

            _context.Users.AddRange(user1, user2);

            var model1 = new Model
            {
                Id = Guid.NewGuid(),
                Name = "Test Model",
                Description = "A test model for search testing",
                AuthorId = user1.Id,
                Author = user1,
                Privacy = PrivacySettings.Public,
                IsPublic = true,
                CreatedAt = DateTime.UtcNow,
                Downloads = 10,
                Likes = 5
            };

            var model2 = new Model
            {
                Id = Guid.NewGuid(),
                Name = "Another Model",
                Description = "Another test model",
                AuthorId = user2.Id,
                Author = user2,
                Privacy = PrivacySettings.Public,
                IsPublic = true,
                CreatedAt = DateTime.UtcNow,
                Downloads = 20,
                Likes = 8
            };

            _context.Models.AddRange(model1, model2);

            var collection1 = new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Test Collection",
                Description = "A test collection for search testing",
                OwnerId = user1.Id,
                Owner = user1,
                Visibility = CollectionVisibility.Public,
                CreatedAt = DateTime.UtcNow
            };

            var collection2 = new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Another Collection",
                Description = "Another test collection",
                OwnerId = user2.Id,
                Owner = user2,
                Visibility = CollectionVisibility.Public,
                CreatedAt = DateTime.UtcNow
            };

            _context.Collections.AddRange(collection1, collection2);

            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
