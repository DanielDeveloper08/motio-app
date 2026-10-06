import Foundation

enum MaintenanceStatus: String, Codable, CaseIterable, Sendable {
    case upToDate, dueSoon, overdue, unknown
    var title: String { switch self { case .upToDate: "AL DÍA"; case .dueSoon: "PRÓXIMO"; case .overdue: "VENCIDO"; case .unknown: "SIN DATOS" } }
    var symbol: String { switch self { case .upToDate: "checkmark.circle.fill"; case .dueSoon: "clock.badge.exclamationmark.fill"; case .overdue: "exclamationmark.triangle.fill"; case .unknown: "questionmark.circle.fill" } }
}

struct MaintenanceType: Identifiable, Codable, Hashable, Sendable {
    let id: UUID
    let code: String
    let name: String
    let symbol: String
    let supportsOilDetails: Bool

    init(id: UUID, code: String, name: String, symbol: String, supportsOilDetails: Bool = false) {
        self.id = id
        self.code = code
        self.name = name
        self.symbol = symbol
        self.supportsOilDetails = supportsOilDetails
    }
}

struct Money: Codable, Equatable, Sendable { let amount: Decimal; let currency: String }
struct MaintenanceDocument: Identifiable, Codable, Equatable, Sendable {
    let id: UUID; let fileName: String; let contentType: String; let size: Int64; let createdAt: Date
}
struct MaintenanceRecord: Identifiable, Codable, Equatable, Sendable {
    let id: UUID; let type: MaintenanceType; let performedOn: String; let mileage: Int?; let cost: Money?
    let workshop: String?; let notes: String?; let oilType: String?; let oilBrand: String?
    let documents: [MaintenanceDocument]; let createdAt: Date
}
struct MaintenanceSchedule: Identifiable, Codable, Equatable, Sendable {
    let id: UUID; let vehicleId: UUID; let vehicleName: String; let type: MaintenanceType; let status: MaintenanceStatus
    let dueMileage: Int?; let dueDate: String?; let remainingMileage: Int?; let remainingDays: Int?
    let urgency: Double; let intervalMileage: Int?; let intervalMonths: Int?
}
struct ExpenseSummary: Codable, Equatable, Sendable {
    let from: String; let to: String; let totals: [String: Decimal]; let byCategory: [String: Decimal]
}
struct VehicleDashboard: Codable, Equatable, Sendable {
    let vehicle: Vehicle; let overallStatus: MaintenanceStatus; let evaluationCoverage: String
    let nextMaintenance: MaintenanceSchedule?; let upcomingMaintenance: [MaintenanceSchedule]
    let overdueMaintenance: [MaintenanceSchedule]; let expenseSummary: ExpenseSummary; let evaluatedAt: Date
}
struct ExpenseItem: Identifiable, Codable, Equatable, Sendable {
    let id: UUID; let vehicleId: UUID; let vehicleName: String; let maintenanceName: String
    let performedOn: String; let amount: Decimal; let currency: String
}
struct MileageReading: Identifiable, Codable, Equatable, Sendable { let id: UUID; let mileage: Int; let recordedAt: Date }

struct MaintenanceDraft: Equatable, Sendable {
    var id = UUID(); var type: MaintenanceType?; var performedOn = Date.now; var mileage = ""; var cost = ""
    var currency = "USD"; var workshop = ""; var notes = ""; var oilType = ""; var oilBrand = ""
    var intervalMileage = ""; var intervalMonths = ""; var attachmentData: Data?; var attachmentName: String?; var attachmentType: String?
}

enum DateOnlyFormat {
    static let formatter: DateFormatter = {
        let value = DateFormatter(); value.calendar = Calendar(identifier: .gregorian)
        value.locale = Locale(identifier: "en_US_POSIX"); value.dateFormat = "yyyy-MM-dd"; return value
    }()
    static func string(_ date: Date) -> String { formatter.string(from: date) }
    static func date(_ value: String) -> Date? { formatter.date(from: value) }
}
