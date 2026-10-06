import Foundation
import Observation

@MainActor @Observable final class VehicleFormViewModel {
    enum Step: Int, CaseIterable { case type, details, mileage, lastMaintenance, reminders }
    var draft: VehicleDraft { didSet { storage.save(draft, for: userID) } }
    var step = Step.type
    var maintenanceTypes: [MaintenanceType] = []
    var isSaving = false
    var error: String?
    var sessionExpired = false
    private let userID: UUID
    private let useCases: VehicleUseCases
    private let storage: any VehicleDraftStorage
    private let notifications: any NotificationScheduling

    init(userID: UUID, useCases: VehicleUseCases, storage: any VehicleDraftStorage, notifications: any NotificationScheduling) {
        self.userID = userID; self.useCases = useCases; self.storage = storage; self.notifications = notifications
        draft = storage.load(for: userID) ?? VehicleDraft()
        Task { [weak self] in
            guard let self else { return }
            self.maintenanceTypes = (try? await useCases.repository.maintenanceTypes()) ?? []
        }
    }
    func next() {
        error = nil
        do {
            if step == .details { try useCases.validateDetails(draft) }
            if step == .mileage && !draft.mileage.isEmpty {
                guard let km = Int(draft.mileage), (0...10_000_000).contains(km) else {
                    throw AppError.validation("Ingresa un kilometraje válido, sin puntos ni comas, o déjalo vacío.")
                }
            }
            if let next = Step(rawValue: step.rawValue + 1) { step = next }
        } catch { self.error = AppError.message(for: error) }
    }
    func back() { error = nil; step = Step(rawValue: step.rawValue - 1) ?? .type }
    func save() async -> Vehicle? {
        guard !isSaving else { return nil }
        isSaving = true; error = nil
        defer { isSaving = false }
        do {
            let vehicle = try await useCases.create(draft)
            storage.clear(for: userID)
            if draft.remindersEnabled { _ = try? await notifications.requestAuthorization() }
            return vehicle
        } catch AppError.sessionExpired { sessionExpired = true; return nil }
        catch { self.error = AppError.message(for: error); return nil }
    }
}
