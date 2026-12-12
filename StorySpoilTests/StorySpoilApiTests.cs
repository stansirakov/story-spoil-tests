using System.Net;
using System.Text.Json;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using StorySpoilTests.DTOs;

namespace StorySpoilTests
{
    [TestFixture]
    public class StorySpoilApiTests
    {
        private const string BaseUrl = "http://144.91.123.158:100/api";
        private const string UserName = "Stan";
        private const string Password = "stan123";

        private static string? createdStoryId;
        private RestClient client = null!;

        [OneTimeSetUp]
        public void Setup()
        {
            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(GetJwtToken(UserName, Password))
            };
            client = new RestClient(options);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public void CreateStory_WithRequiredFields_ShouldReturnCreated()
        {
            var request = new RestRequest("Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "New story spoiler",
                Description = "Description of the new story spoiler."
            });

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            var result = Deserialize<ApiResponseDTO>(response);
            Assert.That(result.StoryId, Is.Not.Null.And.Not.Empty);
            Assert.That(result.Msg, Is.EqualTo("Successfully created!"));
            createdStoryId = result.StoryId;
        }

        [Test, Order(2)]
        public void EditStory_WithExistingId_ShouldReturnOk()
        {
            Assert.That(createdStoryId, Is.Not.Null.And.Not.Empty);
            var request = new RestRequest($"Story/Edit/{createdStoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited story spoiler",
                Description = "Edited description of the story spoiler."
            });

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var result = Deserialize<ApiResponseDTO>(response);
            Assert.That(result.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public void GetAllStories_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("Story/All", Method.Get);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var stories = Deserialize<List<JsonElement>>(response);
            Assert.That(stories, Is.Not.Empty);
        }

        [Test, Order(4)]
        public void DeleteStory_WithExistingId_ShouldReturnOk()
        {
            Assert.That(createdStoryId, Is.Not.Null.And.Not.Empty);
            var request = new RestRequest($"Story/Delete/{createdStoryId}", Method.Delete);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var result = Deserialize<ApiResponseDTO>(response);
            Assert.That(result.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public void CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO());

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public void EditStory_WithNonExistingId_ShouldReturnNotFound()
        {
            var request = new RestRequest($"Story/Edit/{Guid.NewGuid()}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Non-existing story",
                Description = "This story does not exist."
            });

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            var result = Deserialize<ApiResponseDTO>(response);
            Assert.That(result.Msg, Does.Contain("No spoilers"));
        }

        [Test, Order(7)]
        public void DeleteStory_WithNonExistingId_ShouldReturnBadRequest()
        {
            var request = new RestRequest($"Story/Delete/{Guid.NewGuid()}", Method.Delete);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var result = Deserialize<ApiResponseDTO>(response);
            Assert.That(result.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
        }

        private static string GetJwtToken(string userName, string password)
        {
            using var authClient = new RestClient(BaseUrl);
            var request = new RestRequest("User/Authentication", Method.Post);
            request.AddJsonBody(new { userName, password });

            var response = authClient.Execute(request);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new InvalidOperationException(
                    $"Authentication failed: {response.StatusCode} {response.Content}");
            }
            var token = Deserialize<JsonElement>(response).GetProperty("accessToken").GetString();
            return string.IsNullOrWhiteSpace(token)
                ? throw new InvalidOperationException("The access token is empty.")
                : token;
        }

        private static T Deserialize<T>(RestResponse response)
        {
            return JsonSerializer.Deserialize<T>(response.Content!)!;
        }
    }
}
