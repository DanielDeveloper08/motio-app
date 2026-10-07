import Foundation
import SwiftUI

struct GetVehicleCatalogImageUseCase: Sendable {
    private let repository: any VehicleCatalogRepository
    private let cache: VehicleCatalogImageCache

    init(
        repository: any VehicleCatalogRepository,
        cache: VehicleCatalogImageCache = .shared
    ) {
        self.repository = repository
        self.cache = cache
    }

    func execute(year: Int, make: String, model: String, trim: String? = nil) async -> VehicleCatalogImageDTO? {
        let cleanMake = make.trimmingCharacters(in: .whitespacesAndNewlines)
        let cleanModel = model.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !cleanMake.isEmpty, !cleanModel.isEmpty, year >= 1886 else {
            return nil
        }

        let key = VehicleCatalogImageCache.makeKey(year: year, make: cleanMake, model: cleanModel, trim: trim)

        if let cached = await cache.get(key: key) {
            return cached
        }

        do {
            let result = try await repository.fetchImage(year: year, make: cleanMake, model: cleanModel, trim: trim)
            await cache.set(key: key, value: result)
            return result
        } catch {
            // Degradar elegantemente sin fallar el flujo
            let fallback = VehicleCatalogImageDTO(
                year: year,
                make: cleanMake,
                model: cleanModel,
                trim: trim,
                color: nil,
                imageUrl: nil,
                hasImage: false
            )
            await cache.set(key: key, value: fallback)
            return fallback
        }
    }
}

private struct VehicleCatalogUseCaseKey: EnvironmentKey {
    static let defaultValue: GetVehicleCatalogImageUseCase? = nil
}

extension EnvironmentValues {
    var vehicleCatalogUseCase: GetVehicleCatalogImageUseCase? {
        get { self[VehicleCatalogUseCaseKey.self] }
        set { self[VehicleCatalogUseCaseKey.self] = newValue }
    }
}
