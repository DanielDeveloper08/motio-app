import Foundation

struct CredentialsDTO: Encodable, Sendable {
    let email: String
    let password: String
    var timeZone: String = TimeZone.current.identifier
}

struct RefreshDTO: Encodable, Sendable { let refreshToken: String }

struct VehicleDTO: Decodable, Sendable {
    struct Mileage: Decodable, Sendable { let mileage: Int; let recordedAt: Date }
    let id: UUID
    let type: VehicleType
    let brand: String?
    let model: String?
    let year: Int?
    let engine: String?
    let plate: String?
    let nickname: String?
    let fuelType: FuelType
    let acquiredOn: String?
    let currentMileage: Mileage?
    let overallStatus: VehicleHealthStatus
    let hasPhoto: Bool?
    let createdAt: Date

    var domain: Vehicle {
        Vehicle(id: id, type: type, brand: brand, model: model, year: year, engine: engine, plate: plate,
                nickname: nickname, fuelType: fuelType, acquiredOn: acquiredOn,
                mileage: currentMileage?.mileage, mileageRecordedAt: currentMileage?.recordedAt, status: overallStatus,
                hasPhoto: hasPhoto ?? false)
    }
}

struct VehicleDashboardDTO: Decodable, Sendable {
    let vehicle: VehicleDTO
    let overallStatus: MaintenanceStatus
    let evaluationCoverage: String
    let nextMaintenance: MaintenanceSchedule?
    let upcomingMaintenance: [MaintenanceSchedule]
    let overdueMaintenance: [MaintenanceSchedule]
    let expenseSummary: ExpenseSummary
    let evaluatedAt: Date

    var domain: VehicleDashboard {
        VehicleDashboard(vehicle: vehicle.domain, overallStatus: overallStatus, evaluationCoverage: evaluationCoverage,
                         nextMaintenance: nextMaintenance, upcomingMaintenance: upcomingMaintenance,
                         overdueMaintenance: overdueMaintenance, expenseSummary: expenseSummary, evaluatedAt: evaluatedAt)
    }
}

struct UpdateVehicleDTO: Encodable, Sendable {
    let type: VehicleType; let brand: String?; let model: String?; let year: Int?; let engine: String?
    let plate: String?; let nickname: String?; let fuelType: FuelType; let acquiredOn: String?
    init(_ draft: VehicleDraft) {
        let create = CreateVehicleDTO(draft); type = create.type; brand = create.brand; model = create.model; year = create.year
        engine = create.engine; plate = create.plate; nickname = create.nickname; fuelType = create.fuelType; acquiredOn = create.acquiredOn
    }
}
struct AddMileageDTO: Encodable, Sendable { let mileage: Int; let recordedAt: Date? = nil }
struct ConfigureScheduleDTO: Encodable, Sendable {
    let baseMileage: Int?
    let baseDate: String?
    let intervalMileage: Int?
    let intervalMonths: Int?
}
struct CreateMaintenanceDTO: Encodable, Sendable {
    let id: UUID; let maintenanceTypeId: UUID; let performedOn: String; let mileage: Int?; let cost: Decimal?
    let currency: String?; let workshop: String?; let notes: String?; let oilType: String?; let oilBrand: String?
    let nextIntervalMileage: Int?; let nextIntervalMonths: Int?
    init(_ draft: MaintenanceDraft) throws {
        guard let type = draft.type else { throw AppError.validation("Selecciona un tipo de mantenimiento.") }
        func clean(_ value: String) -> String? { let result = value.trimmingCharacters(in: .whitespacesAndNewlines); return result.isEmpty ? nil : result }
        id = draft.id; maintenanceTypeId = type.id; performedOn = DateOnlyFormat.string(draft.performedOn); mileage = Int(draft.mileage)
        if draft.cost.isEmpty { cost = nil } else { cost = Decimal(string: draft.cost.replacingOccurrences(of: ",", with: "."), locale: Locale(identifier: "en_US_POSIX")) }
        currency = cost == nil ? nil : draft.currency; workshop = clean(draft.workshop); notes = clean(draft.notes)
        oilType = clean(draft.oilType); oilBrand = clean(draft.oilBrand); nextIntervalMileage = Int(draft.intervalMileage); nextIntervalMonths = Int(draft.intervalMonths)
    }
}

struct CreateVehicleDTO: Encodable, Sendable {
    let id: UUID
    let type: VehicleType
    let brand: String?
    let model: String?
    let year: Int?
    let engine: String?
    let plate: String?
    let nickname: String?
    let fuelType: FuelType
    let acquiredOn: String?
    let initialMileage: Int?

    init(_ draft: VehicleDraft) {
        func clean(_ value: String) -> String? {
            let result = value.trimmingCharacters(in: .whitespacesAndNewlines)
            return result.isEmpty ? nil : result
        }
        id = draft.id; type = draft.type; brand = clean(draft.brand); model = clean(draft.model)
        year = Int(draft.year); engine = clean(draft.engine); plate = clean(draft.plate)
        nickname = clean(draft.nickname); fuelType = draft.fuelType; initialMileage = Int(draft.mileage)
        let formatter = DateFormatter()
        formatter.calendar = Calendar(identifier: .gregorian)
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyy-MM-dd"
        acquiredOn = draft.acquiredOn.map(formatter.string)
    }
}

struct VehicleCatalogImageDTO: Codable, Sendable {
    let year: Int
    let make: String
    let model: String
    let trim: String?
    let color: String?
    let imageUrl: String?
    let hasImage: Bool
}

struct ProblemDTO: Decodable {
    let title: String?
    let code: String?
    let errors: [String: [String]]?
    var message: String { errors?.sorted(by: { $0.key < $1.key }).flatMap(\.value).joined(separator: "\n") ?? title ?? "No se pudo completar la operación." }
}

enum APIJSON {
    static func decoder() -> JSONDecoder {
        let decoder = JSONDecoder()
        decoder.dateDecodingStrategy = .custom { value in
            let container = try value.singleValueContainer()
            let string = try container.decode(String.self)
            let formatter = ISO8601DateFormatter()
            formatter.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
            if let date = formatter.date(from: string) { return date }
            formatter.formatOptions = [.withInternetDateTime]
            if let date = formatter.date(from: string) { return date }
            throw DecodingError.dataCorruptedError(in: container, debugDescription: "Invalid ISO date")
        }
        return decoder
    }
    static func encoder() -> JSONEncoder {
        let encoder = JSONEncoder()
        encoder.dateEncodingStrategy = .iso8601
        return encoder
    }
}
