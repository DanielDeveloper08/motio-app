using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using VehicleCare.Application.Auth;
using VehicleCare.Application.Vehicles;
using VehicleCare.Application.VehicleCare;
using VehicleCare.Domain.Entities;
using Xunit;

namespace VehicleCare.Api.IntegrationTests;

public sealed class FirstVehicleTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    private async Task<(HttpClient Client, SessionDto Session)> RegisterAsync()
    {
        var client = fixture.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest($"{Guid.NewGuid():N}@motio.test", "long-test-passphrase", "America/Guayaquil"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var session = (await response.Content.ReadFromJsonAsync<SessionDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return (client, session);
    }

    [Fact]
    public async Task VehiclePersistsAcrossLoginAndIsPrivate()
    {
        var (owner, session) = await RegisterAsync();
        var id = Guid.NewGuid();
        var request = new CreateVehicleRequest(id, VehicleType.Car, "Mazda", "CX-5", 2022, null, null, null, FuelType.Gasoline, null, 42350);
        var created = await owner.PostAsJsonAsync("/api/vehicles", request, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.EndsWith(id.ToString(), created.Headers.Location!.ToString());
        var dto = (await created.Content.ReadFromJsonAsync<VehicleDto>(Json))!;
        Assert.Equal(42350, dto.CurrentMileage?.Mileage);
        Assert.Equal("unconfigured", dto.OverallStatus);

        var login = await owner.PostAsJsonAsync("/api/auth/login", new LoginRequest(session.User.Email, "long-test-passphrase"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var renewed = (await login.Content.ReadFromJsonAsync<SessionDto>())!;
        owner.DefaultRequestHeaders.Authorization = new("Bearer", renewed.AccessToken);
        var vehicles = await owner.GetFromJsonAsync<List<VehicleDto>>("/api/vehicles", Json);
        Assert.Equal(id, Assert.Single(vehicles!).Id);

        var (stranger, _) = await RegisterAsync();
        Assert.Empty((await stranger.GetFromJsonAsync<List<VehicleDto>>("/api/vehicles", Json))!);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/vehicles/{id}")).StatusCode);
    }

    [Fact]
    public async Task RepeatedCreateDoesNotDuplicateVehicleOrReading()
    {
        var (client, _) = await RegisterAsync();
        var request = new CreateVehicleRequest(Guid.NewGuid(), VehicleType.Motorcycle, null, null, null, null, null, null, FuelType.Unknown, null, 0);
        var results = await Task.WhenAll(client.PostAsJsonAsync("/api/vehicles", request, Json), client.PostAsJsonAsync("/api/vehicles", request, Json));
        Assert.All(results, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Single((await client.GetFromJsonAsync<List<VehicleDto>>("/api/vehicles", Json))!);
        var conflict = await client.PostAsJsonAsync("/api/vehicles", request with { Brand = "Different" }, Json);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task UnknownMileageAndOptionalDetailsRemainNull()
    {
        var (client, _) = await RegisterAsync();
        var request = new CreateVehicleRequest(Guid.NewGuid(), VehicleType.Other, null, null, null, null, null, null, FuelType.Unknown, null, null);
        var response = await client.PostAsJsonAsync("/api/vehicles", request, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var vehicle = (await response.Content.ReadFromJsonAsync<VehicleDto>(Json))!;
        Assert.Null(vehicle.CurrentMileage);
        Assert.Null(vehicle.Brand);
    }

    [Fact]
    public async Task InvalidMileageReturnsProblemDetailsAndDoesNotSave()
    {
        var (client, _) = await RegisterAsync();
        var request = new CreateVehicleRequest(Guid.NewGuid(), VehicleType.Car, null, null, null, null, null, null, FuelType.Unknown, null, -1);
        var response = await client.PostAsJsonAsync("/api/vehicles", request, Json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation_failed", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty("initialMileage", out _));
        Assert.Empty((await client.GetFromJsonAsync<List<VehicleDto>>("/api/vehicles", Json))!);
    }

    [Fact]
    public async Task RefreshRotatesAndLogoutRevokes()
    {
        var (client, session) = await RegisterAsync();
        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(session.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var next = (await rotated.Content.ReadFromJsonAsync<SessionDto>())!;
        Assert.NotEqual(session.RefreshToken, next.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(session.RefreshToken))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/logout", new RefreshRequest(next.RefreshToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(next.RefreshToken))).StatusCode);
    }

    [Fact]
    public async Task AnonymousGarageRequiresAuthentication()
    {
        using var client = fixture.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/vehicles")).StatusCode);
    }

    [Fact]
    public async Task ConcurrentRefreshAllowsOnlyOneRotation()
    {
        var (client, session) = await RegisterAsync();
        var responses = await Task.WhenAll(
            client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(session.RefreshToken)),
            client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(session.RefreshToken)));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DuplicateEmailAndIncorrectPasswordAreRejected()
    {
        var (client, session) = await RegisterAsync();
        var duplicate = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(session.User.Email.ToUpperInvariant(), "another-long-passphrase", "UTC"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var badLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(session.User.Email, "incorrect-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);
    }

    [Fact]
    public async Task MileageMaintenanceDashboardAndExpensesFormACompleteVerticalSlice()
    {
        var (client, _) = await RegisterAsync();
        var vehicleId = Guid.NewGuid();
        var vehicle = new CreateVehicleRequest(vehicleId, VehicleType.Car, "Mazda", "CX-5", 2022, null, null, null, FuelType.Gasoline, null, 42350);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/vehicles", vehicle, Json)).StatusCode);

        var lower = await client.PostAsJsonAsync($"/api/vehicles/{vehicleId}/mileage", new AddMileageRequest(42000, null), Json);
        Assert.Equal(HttpStatusCode.Conflict, lower.StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync($"/api/vehicles/{vehicleId}/mileage", new AddMileageRequest(42400, null), Json)).StatusCode);

        var types = (await client.GetFromJsonAsync<List<MaintenanceTypeDto>>("/api/maintenance-types", Json))!;
        var oil = types.Single(x => x.Code == "oil-change");
        var record = new CreateMaintenanceRequest(Guid.NewGuid(), oil.Id, new DateOnly(2026, 10, 4), 42350, 58, "USD", "Taller XYZ", "Cambio completo", "5W-30", "Mobil 1", 5000, 6);
        var created = await client.PostAsJsonAsync($"/api/vehicles/{vehicleId}/maintenance", record, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var dashboard = (await client.GetFromJsonAsync<VehicleDashboardDto>($"/api/vehicles/{vehicleId}/dashboard", Json))!;
        Assert.Equal(47350, dashboard.NextMaintenance!.DueMileage);
        Assert.Equal(new DateOnly(2027, 4, 4), dashboard.NextMaintenance.DueDate);
        Assert.Equal(58, dashboard.ExpenseSummary.Totals["USD"]);
        Assert.Equal("complete", dashboard.EvaluationCoverage);
        Assert.Single((await client.GetFromJsonAsync<List<MaintenanceRecordDto>>($"/api/vehicles/{vehicleId}/maintenance", Json))!);
    }

    [Fact]
    public async Task OlderMaintenanceDoesNotReplaceNewerSchedule()
    {
        var (client, _) = await RegisterAsync();
        var vehicleId = Guid.NewGuid();
        await client.PostAsJsonAsync("/api/vehicles", new CreateVehicleRequest(vehicleId, VehicleType.Car, null, null, null, null, null, null, FuelType.Unknown, null, 10000), Json);
        var oil = (await client.GetFromJsonAsync<List<MaintenanceTypeDto>>("/api/maintenance-types", Json))!.Single(x => x.Code == "oil-change");
        await client.PostAsJsonAsync($"/api/vehicles/{vehicleId}/maintenance", new CreateMaintenanceRequest(Guid.NewGuid(), oil.Id, new(2026, 10, 1), 10000, null, null, null, null, null, null, 5000, 6), Json);
        await client.PostAsJsonAsync($"/api/vehicles/{vehicleId}/maintenance", new CreateMaintenanceRequest(Guid.NewGuid(), oil.Id, new(2026, 1, 1), 5000, null, null, null, null, null, null, 3000, 3), Json);
        var schedule = Assert.Single((await client.GetFromJsonAsync<List<ScheduleDto>>($"/api/vehicles/{vehicleId}/schedule", Json))!);
        Assert.Equal(15000, schedule.DueMileage); Assert.Equal(new DateOnly(2027, 4, 1), schedule.DueDate);
    }

    [Fact]
    public async Task IndependentScheduleCanBeConfiguredWithoutMaintenanceRecord()
    {
        var (client, _) = await RegisterAsync();
        var vehicleId = Guid.NewGuid();
        await client.PostAsJsonAsync("/api/vehicles", new CreateVehicleRequest(vehicleId, VehicleType.Car, "Toyota", "Corolla", 2020, null, null, null, FuelType.Gasoline, null, 50000), Json);

        var types = (await client.GetFromJsonAsync<List<MaintenanceTypeDto>>("/api/maintenance-types", Json))!;
        var brakes = types.Single(x => x.Code == "brakes");

        var configRequest = new ConfigureScheduleRequest(50000, new DateOnly(2026, 10, 1), 10000, 12);
        var response = await client.PutAsJsonAsync($"/api/vehicles/{vehicleId}/schedule/{brakes.Id}", configRequest, Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var schedule = (await response.Content.ReadFromJsonAsync<ScheduleDto>(Json))!;
        Assert.Equal(60000, schedule.DueMileage);
        Assert.Equal(new DateOnly(2027, 10, 1), schedule.DueDate);
        Assert.Equal(10000, schedule.RemainingMileage);

        var schedules = await client.GetFromJsonAsync<List<ScheduleDto>>($"/api/vehicles/{vehicleId}/schedule", Json);
        Assert.Contains(schedules!, s => s.Type.Code == "brakes" && s.DueMileage == 60000);
    }

    [Fact]
    public async Task UserIsolationProtectsAllResources()
    {
        var (userA, _) = await RegisterAsync();
        var (userB, _) = await RegisterAsync();

        var vehicleId = Guid.NewGuid();
        await userA.PostAsJsonAsync("/api/vehicles", new CreateVehicleRequest(vehicleId, VehicleType.Car, "Honda", "Civic", 2021, null, null, null, FuelType.Gasoline, null, 30000), Json);

        var types = (await userA.GetFromJsonAsync<List<MaintenanceTypeDto>>("/api/maintenance-types", Json))!;
        var oil = types.Single(x => x.Code == "oil-change");
        var recordId = Guid.NewGuid();
        await userA.PostAsJsonAsync($"/api/vehicles/{vehicleId}/maintenance", new CreateMaintenanceRequest(recordId, oil.Id, new DateOnly(2026, 9, 1), 30000, 45, "USD", "Taller", "Cambio", null, null, 5000, 6), Json);

        // User B cannot access User A's vehicle
        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/vehicles/{vehicleId}")).StatusCode);
        // User B cannot access User A's vehicle dashboard
        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/vehicles/{vehicleId}/dashboard")).StatusCode);
        // User B cannot access User A's vehicle maintenance
        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/vehicles/{vehicleId}/maintenance")).StatusCode);
        // User B cannot access User A's vehicle schedule
        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/vehicles/{vehicleId}/schedule")).StatusCode);

        // User B's global schedule and expenses lists are completely isolated
        var userBSchedules = await userB.GetFromJsonAsync<List<ScheduleDto>>("/api/schedule", Json);
        Assert.Empty(userBSchedules!);

        var userBExpenses = await userB.GetFromJsonAsync<List<ExpenseItemDto>>("/api/expenses?from=2026-01-01&to=2026-12-31", Json);
        Assert.Empty(userBExpenses!);
    }

    [Fact]
    public async Task VehiclePhotoUploadDownloadAndDeleteLifecycle()
    {
        var (client, _) = await RegisterAsync();
        var vehicleId = Guid.NewGuid();
        var createRes = await client.PostAsJsonAsync("/api/vehicles", new CreateVehicleRequest(vehicleId, VehicleType.Car, "Ford", "Focus", 2019, null, null, null, FuelType.Gasoline, null, 75000), Json);
        var initialDto = (await createRes.Content.ReadFromJsonAsync<VehicleDto>(Json))!;
        Assert.False(initialDto.HasPhoto);

        // Upload photo
        using var content = new MultipartFormDataContent();
        var photoBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 }; // Fake JPEG header
        var byteContent = new ByteArrayContent(photoBytes);
        byteContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(byteContent, "file", "car.jpg");

        var uploadRes = await client.PostAsync($"/api/vehicles/{vehicleId}/photo", content);
        Assert.Equal(HttpStatusCode.OK, uploadRes.StatusCode);
        var withPhoto = (await uploadRes.Content.ReadFromJsonAsync<VehicleDto>(Json))!;
        Assert.True(withPhoto.HasPhoto);

        // Download photo
        var downloadRes = await client.GetAsync($"/api/vehicles/{vehicleId}/photo");
        Assert.Equal(HttpStatusCode.OK, downloadRes.StatusCode);
        Assert.Equal("image/jpeg", downloadRes.Content.Headers.ContentType?.MediaType);
        var downloadedBytes = await downloadRes.Content.ReadAsByteArrayAsync();
        Assert.Equal(photoBytes, downloadedBytes);

        // Delete photo
        var deleteRes = await client.DeleteAsync($"/api/vehicles/{vehicleId}/photo");
        Assert.Equal(HttpStatusCode.OK, deleteRes.StatusCode);
        var afterDelete = (await deleteRes.Content.ReadFromJsonAsync<VehicleDto>(Json))!;
        Assert.False(afterDelete.HasPhoto);

        // After deletion, download returns 404
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/vehicles/{vehicleId}/photo")).StatusCode);
    }
}
