import Testing
import Foundation
@testable import Motio

struct VehicleUseCasesTests {
    private let useCases = VehicleUseCases(repository: StubVehicles())

    @Test func unknownMileageRemainsUnknown() throws {
        let dto = CreateVehicleDTO(VehicleDraft())
        #expect(dto.initialMileage == nil)
        #expect(dto.year == nil)
        #expect(dto.brand == nil)
    }

    @Test func invalidYearIsNotSilentlyDiscarded() {
        var draft = VehicleDraft(); draft.year = "texto"
        #expect(throws: AppError.self) { try useCases.validateDetails(draft) }
    }

    @Test func negativeMileageCannotBeSubmitted() async {
        var draft = VehicleDraft(); draft.mileage = "-1"
        await #expect(throws: AppError.self) { try await useCases.create(draft) }
    }

    @Test func creationRetainsStableIDForRetries() {
        let draft = VehicleDraft()
        #expect(CreateVehicleDTO(draft).id == CreateVehicleDTO(draft).id)
    }

    @Test func maintenanceDTOCalculatesIntervalsOnServer() throws {
        let type = MaintenanceType(id: UUID(), code: "oil-change", name: "Cambio de aceite", symbol: "oilcan.fill", supportsOilDetails: true)
        var draft = MaintenanceDraft(); draft.type = type; draft.mileage = "42350"; draft.intervalMileage = "5000"; draft.intervalMonths = "6"
        let dto = try CreateMaintenanceDTO(draft)
        #expect(dto.mileage == 42_350)
        #expect(dto.nextIntervalMileage == 5_000)
        #expect(dto.nextIntervalMonths == 6)
    }

    @Test func distanceScheduleRequiresPerformedMileage() async {
        var draft = MaintenanceDraft(); draft.type = MaintenanceType(id: UUID(), code: "oil", name: "Aceite", symbol: "oilcan", supportsOilDetails: true); draft.intervalMileage = "5000"
        await #expect(throws: AppError.self) { try await useCases.addMaintenance(vehicleID: UUID(), draft: draft) }
    }

    @Test func apiDatesAcceptDotNetFractionalSeconds() throws {
        struct Value: Decodable { let recordedAt: Date }
        let data = Data(#"{"recordedAt":"2026-10-05T14:30:00.1234567+00:00"}"#.utf8)
        let value = try APIJSON.decoder().decode(Value.self, from: data)
        #expect(value.recordedAt.timeIntervalSince1970 > 0)
    }

    @Test @MainActor func draftPersistsPerAccount() throws {
        let name = "MotioTests.\(UUID())"
        let defaults = try #require(UserDefaults(suiteName: name))
        defer { defaults.removePersistentDomain(forName: name) }
        let storage = LocalVehicleDraftStorage(defaults: defaults)
        let first = UUID(), second = UUID()
        var draft = VehicleDraft(); draft.nickname = "Mi auto"
        storage.save(draft, for: first)
        #expect(storage.load(for: first) == draft)
        #expect(storage.load(for: second) == nil)
        storage.clear(for: first)
        #expect(storage.load(for: first) == nil)
    }

    @Test func sessionSurvivesNewKeychainStorageInstance() async throws {
        let service = "com.ozera.motio.tests.\(UUID())"
        let storage = KeychainSessionStorage(service: service)
        let account = Account(id: UUID(), email: "keychain@motio.test", timeZone: "UTC", currency: "USD")
        let session = AuthSession(accessToken: "test-access", refreshToken: "test-refresh", expiresAt: .now.addingTimeInterval(600), user: account)
        try await storage.save(session)
        let second = KeychainSessionStorage(service: service)
        let restored = try await second.load()
        #expect(restored?.user == account)
        #expect(restored?.refreshToken == "test-refresh")
        try await second.clear()
        let cleared = try await storage.load()
        #expect(cleared == nil)
    }
}

private struct StubVehicles: VehicleRepository {
    func list() async throws -> [Vehicle] { [] }
    func create(_ draft: VehicleDraft) async throws -> Vehicle { throw AppError.server("Should not reach repository") }
    func update(_ vehicle: Vehicle, draft: VehicleDraft) async throws -> Vehicle { vehicle }
    func delete(id: UUID) async throws { }
    func dashboard(id: UUID) async throws -> VehicleDashboard { throw AppError.invalidResponse }
    func mileage(id: UUID) async throws -> [MileageReading] { [] }
    func addMileage(id: UUID, mileage: Int) async throws -> MileageReading { throw AppError.invalidResponse }
    func maintenance(id: UUID) async throws -> [MaintenanceRecord] { [] }
    func maintenance(id: UUID, recordID: UUID) async throws -> MaintenanceRecord { throw AppError.invalidResponse }
    func addMaintenance(id: UUID, draft: MaintenanceDraft) async throws -> MaintenanceRecord { throw AppError.server("Should not reach repository") }
    func maintenanceTypes() async throws -> [MaintenanceType] { [] }
    func schedules(vehicleID: UUID?) async throws -> [MaintenanceSchedule] { [] }
    func expenses(from: String, to: String) async throws -> [ExpenseItem] { [] }
    func expenseSummary(from: String, to: String) async throws -> ExpenseSummary { ExpenseSummary(from: from, to: to, totals: [:], byCategory: [:]) }
    func uploadDocument(vehicleID: UUID, maintenanceID: UUID, data: Data, name: String, contentType: String) async throws -> MaintenanceDocument { throw AppError.invalidResponse }
    func configureSchedule(vehicleID: UUID, typeID: UUID, baseMileage: Int?, baseDate: String?, intervalMileage: Int?, intervalMonths: Int?) async throws -> MaintenanceSchedule { throw AppError.invalidResponse }
    func uploadVehiclePhoto(vehicleID: UUID, data: Data, name: String, contentType: String) async throws -> Vehicle { throw AppError.invalidResponse }
    func deleteVehiclePhoto(vehicleID: UUID) async throws -> Vehicle { throw AppError.invalidResponse }
}
