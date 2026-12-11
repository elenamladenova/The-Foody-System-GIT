using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using The_Foody_System.DTO;

namespace The_Foody_System
{
    [TestFixture]
    [Order(1)]
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:81/";
        private static RestClient _client = null!;
        private static string? _createdFoodId;

        [OneTimeSetUp]
        public void Authenticate()
        {
            var userName = Environment.GetEnvironmentVariable("FOODY_USERNAME");
            var password = Environment.GetEnvironmentVariable("FOODY_PASSWORD");

            Assert.That(userName, Is.Not.Null.And.Not.Empty,
                "FOODY_USERNAME environment variable is required.");
            Assert.That(password, Is.Not.Null.And.Not.Empty,
                "FOODY_PASSWORD environment variable is required.");

            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new { userName, password });

            var loginResponse = loginClient.Execute(loginRequest);
            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Authentication failed: {loginResponse.StatusCode} - {loginResponse.Content}");

            using var document = JsonDocument.Parse(loginResponse.Content!);
            var accessToken = document.RootElement.GetProperty("accessToken").GetString();
            Assert.That(accessToken, Is.Not.Null.And.Not.Empty);

            _client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(accessToken!)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            _client?.Dispose();
        }

        [Test, Order(1)]
        public void CreateNewFood_WithRequiredFields_ReturnsCreatedAndFoodId()
        {
            var request = new RestRequest("api/Food/Create", Method.Post);
            request.AddJsonBody(new FoodDTO
            {
                Name = $"Test Food {Guid.NewGuid():N}",
                Description = "Automated Foody API test",
                Url = ""
            });

            var response = _client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));

            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.That(body, Is.Not.Null);
            Assert.That(body!.FoodId, Is.Not.Null.And.Not.Empty);
            _createdFoodId = body.FoodId;
        }

        [Test, Order(2)]
        public void EditCreatedFood_ValidId_ReturnsSuccessfullyEdited()
        {
            Assert.That(_createdFoodId, Is.Not.Null.And.Not.Empty,
                "The create test must run first and store a foodId.");

            var request = new RestRequest($"api/Food/Edit/{_createdFoodId}", Method.Patch);
            request.AddJsonBody(new[]
            {
                new { path = "/name", op = "replace", value = $"Edited Test Food {Guid.NewGuid():N}" }
            });

            var response = _client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(body?.Msg, Does.Contain("Successfully edited"));
        }

        [Test, Order(3)]
        public void GetAllFoods_ReturnsOkAndNonEmptyArray()
        {
            var request = new RestRequest("api/Food/All", Method.Get);
            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            using var document = JsonDocument.Parse(response.Content!);
            Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(document.RootElement.GetArrayLength(), Is.GreaterThan(0));
        }

        [Test, Order(4)]
        public void DeleteCreatedFood_ValidId_ReturnsDeletedSuccessfully()
        {
            Assert.That(_createdFoodId, Is.Not.Null.And.Not.Empty,
                "The create test must run first and store a foodId.");

            var request = new RestRequest($"api/Food/Delete/{_createdFoodId}", Method.Delete);
            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(body?.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public void CreateFood_MissingRequiredFields_ReturnsBadRequest()
        {
            var request = new RestRequest("api/Food/Create", Method.Post);
            request.AddJsonBody(new { name = "", description = "", url = "" });

            var response = _client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public void EditNonExistingFood_ReturnsNotFound()
        {
            var request = new RestRequest("api/Food/Edit/non-existing-food-id", Method.Patch);
            request.AddJsonBody(new[]
            {
                new { path = "/name", op = "replace", value = "Missing food" }
            });

            var response = _client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(body?.Msg, Does.Contain("No food revues"));
        }

        [Test, Order(7)]
        public void DeleteNonExistingFood_ReturnsNotFound()
        {
            var request = new RestRequest("api/Food/Delete/non-existing-food-id", Method.Delete);
            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

            var body = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(body?.Msg, Does.Contain("No food revues"));
        }
    }
}