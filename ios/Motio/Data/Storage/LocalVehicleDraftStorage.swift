import Foundation

@MainActor final class LocalVehicleDraftStorage: VehicleDraftStorage {
    private let defaults: UserDefaults
    init(defaults: UserDefaults = .standard) { self.defaults = defaults }
    private func key(_ id: UUID) -> String { "vehicleDraft.\(id.uuidString)" }
    func load(for userID: UUID) -> VehicleDraft? {
        guard let data = defaults.data(forKey: key(userID)) else { return nil }
        return try? JSONDecoder().decode(VehicleDraft.self, from: data)
    }
    func save(_ draft: VehicleDraft, for userID: UUID) {
        if let data = try? JSONEncoder().encode(draft) { defaults.set(data, forKey: key(userID)) }
    }
    func clear(for userID: UUID) { defaults.removeObject(forKey: key(userID)) }
}
