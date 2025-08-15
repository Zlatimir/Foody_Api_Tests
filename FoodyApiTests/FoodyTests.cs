using FoodyApiTests.Models;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;

namespace FoodyApiTests
{
    public class FoodyTests
    {
        private const string Username = "Tester007";
        private const string Password = "Tester007";
        private string jwtToken = string.Empty;

        private RestClient client;
        private static readonly string baseUrl = "http://softuni-qa-loadbalancer-2137572849.eu-north-1.elb.amazonaws.com:86";

        private static string lastCreatedFoodId;        
        private const string FoodImageUrl = "https://thumbs.dreamstime.com/b/miniature-workers-helmets-stacking-oversized-cheeseburger-fresh-lettuce-tomatoes-melted-cheese-sesame-bun-playful-363228762.jpg";

        [OneTimeSetUp]
        public void Setup()
        {
            jwtToken = GetJwtToken( Username, Password);

            var options = new RestClientOptions(baseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            this.client = new RestClient(options);

        }

        [Test, Order(1)]
        public void CreateFood_WithRequiredFields_ShouldReturnCreated()
        {
            var food = new FoodDTO
            {
                Name = "Test Food",
                Description = "This is a test food item.",
                Url = FoodImageUrl
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(food);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), "Expected status code 201 Created");

            var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);           

            Assert.That(responseData, Has.Property("FoodId"), "Expected response to contain 'FoodId' property");

            lastCreatedFoodId = responseData.FoodId;            
        }

        [Test, Order(2)]
        public void EditFood_WithValidId_ShouldReturnOk()
        {
            var editedFood = new[]
            {
                new {path = "/name", op = "replace", value = "Updated Food Name"}
            };

            var request = new RestRequest($"/api/Food/Edit/{lastCreatedFoodId}", Method.Patch);
            request.AddJsonBody(editedFood);

            var responce = client.Execute(request);

            Assert.That(responce.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK");

            var responseData = JsonSerializer.Deserialize<ApiResponseDTO>(responce.Content);

            Assert.That(responseData, Has.Property("Msg").EqualTo("Successfully edited"), "Expected response message to indicate successful update");
        }

        [Test, Order(3)]
        public void GetAllFoods_ShouldReturnListOfFoods()
        {
            {
                var request = new RestRequest("/api/Food/All", Method.Get);
                var response = client.Execute(request);

                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK");

                var responseData = JsonSerializer.Deserialize<List<ApiResponseDTO>>(response.Content);

                Assert.That(responseData, Is.Not.Null, "Responce is null");
                Assert.That(responseData.Count, Is.GreaterThan(0), "Expected at least one idea in the response");
            }
        }

        [Test, Order(4)]
        public void DeleteEditedFood_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Food/Delete/{lastCreatedFoodId}", Method.Delete);        

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK");

            Assert.That(response.Content, Does.Contain("Deleted successfully!"), "Expected success message");
        }

        [Test, Order(5)]
        public void CreateFood_WithMissingFields_ShouldReturnBadRequest()
        {
            var newIdea = new FoodDTO
            {
                Name = string.Empty,
                Description = string.Empty,
                Url = string.Empty
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(newIdea);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected status code 400 BadRequest");
        }

        [Test, Order(6)]
        public void EditNonExistingFood_ShouldReturnNotFound()
        {
            var editedFood = new[]
            {
                new {path = "/name", op = "replace", value = "Updated Food Name"}
            };

            var request = new RestRequest("/api/Food/Edit/123", Method.Patch);
            
            request.AddJsonBody(editedFood);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "Expected status code 404 Not Found");

            Assert.That(response.Content, Does.Contain("No food revues..."), "Expected warning message");
        }

        [Test, Order(7)]
        public void DeleteNonExistingFood_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Food/Delete/123", Method.Delete);

            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected status code 404 Bad Request");

            Assert.That(response.Content, Does.Contain("Unable to delete this food revue!"), "Expected warning message");
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            client.Dispose();
        }

        public string GetJwtToken(string username, string password)
        {
            var tempClient = new RestClient(baseUrl);
            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { username, password });
            var response = tempClient.Execute(request);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new Exception($"Authentication failed: {response.Content}");
            }

            var responseData = JsonSerializer.Deserialize<JsonElement>(response.Content);
            var token = responseData.GetProperty("accessToken").GetString();

            if (string.IsNullOrEmpty(token))
            {
                throw new Exception("Authentication failed: No token received.");
            }

            return token;
        }
    }
}