import Foundation
import Observation

@MainActor @Observable final class GarageViewModel {
    var vehicles: [Vehicle] = []
    var isLoading = false
    var didLoad = false
    var error: String?
    var sessionExpired = false
    var selectedType: VehicleType?
    private let useCases: VehicleUseCases

    init(useCases: VehicleUseCases) { self.useCases = useCases }
    var visibleVehicles: [Vehicle] { vehicles.filter { selectedType == nil || $0.type == selectedType } }

    func load() async {
        guard !isLoading else { return }
        isLoading = true; error = nil
        defer { isLoading = false }
        do { vehicles = try await useCases.repository.list(); didLoad = true }
        catch is CancellationError { }
        catch AppError.sessionExpired { sessionExpired = true }
        catch { self.error = AppError.message(for: error) }
    }

    func added(_ vehicle: Vehicle) {
        vehicles.removeAll { $0.id == vehicle.id }
        vehicles.insert(vehicle, at: 0)
        selectedType = nil
        didLoad = true
    }
    func removed(_ id: UUID) { vehicles.removeAll { $0.id == id } }
}
