import Foundation

actor VehicleCatalogImageCache {
    static let shared = VehicleCatalogImageCache()

    private var cache: [String: VehicleCatalogImageDTO] = [:]

    private init() {}

    func get(key: String) -> VehicleCatalogImageDTO? {
        cache[key]
    }

    func set(key: String, value: VehicleCatalogImageDTO) {
        cache[key] = value
    }

    static func makeKey(year: Int, make: String, model: String, trim: String? = nil) -> String {
        let cleanMake = make.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        let cleanModel = model.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        let cleanTrim = (trim?.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()).flatMap { $0.isEmpty ? nil : $0 } ?? "default"
        return "\(year)|\(cleanMake)|\(cleanModel)|\(cleanTrim)"
    }
}
