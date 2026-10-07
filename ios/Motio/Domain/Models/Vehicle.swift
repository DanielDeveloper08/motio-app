import Foundation

enum VehicleType: String, Codable, CaseIterable, Identifiable, Sendable {
    case car, motorcycle, other
    var id: String { rawValue }
    var title: String {
        switch self { case .car: "Auto"; case .motorcycle: "Moto"; case .other: "Otro" }
    }
    var symbol: String {
        switch self { case .car: "car.side.fill"; case .motorcycle: "motorcycle.fill"; case .other: "truck.box.fill" }
    }
    var defaultName: String {
        switch self { case .car: "Mi auto"; case .motorcycle: "Mi moto"; case .other: "Mi vehículo" }
    }
}

enum FuelType: String, Codable, CaseIterable, Identifiable, Sendable {
    case unknown, gasoline, diesel, hybrid, electric, other
    var id: String { rawValue }
    var title: String {
        switch self {
        case .unknown: "No lo sé"; case .gasoline: "Gasolina"; case .diesel: "Diésel"
        case .hybrid: "Híbrido"; case .electric: "Eléctrico"; case .other: "Otro"
        }
    }
}

struct Vehicle: Identifiable, Codable, Equatable, Sendable {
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
    let mileage: Int?
    let mileageRecordedAt: Date?
    let status: VehicleHealthStatus
    var hasPhoto: Bool = false

    var title: String {
        if let nickname, !nickname.isEmpty { return nickname }
        let description = [brand, model].compactMap { $0 }.joined(separator: " ")
        return description.isEmpty ? type.defaultName : description
    }
    var subtitle: String {
        let details = [year.map(String.init), engine, fuelType == .unknown ? nil : fuelType.title].compactMap { $0 }
        return details.isEmpty ? type.title : details.joined(separator: " · ")
    }
    var mileageLabel: String {
        mileage.map { $0.formatted(.number.locale(Locale(identifier: "es_EC"))) + " km" } ?? "Kilometraje sin registrar"
    }
}

enum VehicleHealthStatus: String, Codable, Sendable {
    case upToDate, dueSoon, overdue, unconfigured
    var title: String { switch self { case .upToDate: "Al día"; case .dueSoon: "Próximo"; case .overdue: "Vencido"; case .unconfigured: "Sin plan" } }
    var symbol: String { switch self { case .upToDate: "checkmark.circle.fill"; case .dueSoon: "clock.badge.exclamationmark.fill"; case .overdue: "exclamationmark.triangle.fill"; case .unconfigured: "calendar" } }
}

struct VehicleDraft: Codable, Equatable, Sendable {
    var id = UUID()
    var type: VehicleType = .car
    var brand = ""
    var model = ""
    var year = ""
    var color = ""
    var engine = ""
    var plate = ""
    var nickname = ""
    var fuelType: FuelType = .unknown
    var mileage = ""
    var acquiredOn: Date?
    var remindersEnabled = true
    var photoData: Data?
    var photoName: String?
    var photoContentType: String?
    var lastMaintenanceTypeId: UUID?
    var lastMaintenanceDate: Date = .now
    var lastMaintenanceMileage = ""
    var nextIntervalMileage = ""
    var nextIntervalMonths = ""
}
