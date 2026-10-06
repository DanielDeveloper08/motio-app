import Foundation
import Observation

@MainActor @Observable final class VehicleDashboardViewModel {
    var dashboard: VehicleDashboard?; var history: [MaintenanceRecord] = []; var maintenanceTypes: [MaintenanceType] = []; var isLoading = false; var error: String?
    var showMileage = false; var showMaintenance = false; var showHistory = false; var showEdit = false; var showConfigureSchedule = false
    let vehicleID: UUID
    private let useCases: VehicleUseCases; private let notifications: any NotificationScheduling
    init(vehicleID: UUID, useCases: VehicleUseCases, notifications: any NotificationScheduling) {
        self.vehicleID = vehicleID; self.useCases = useCases; self.notifications = notifications
    }
    func load() async {
        guard !isLoading else { return }; isLoading = true; error = nil; defer { isLoading = false }
        do {
            async let dashboard = useCases.repository.dashboard(id: vehicleID)
            async let history = useCases.repository.maintenance(id: vehicleID)
            async let types = useCases.repository.maintenanceTypes()
            let values = try await (dashboard, history, types); self.dashboard = values.0; self.history = values.1; self.maintenanceTypes = values.2
            await notifications.synchronize(values.0.upcomingMaintenance + values.0.overdueMaintenance)
        } catch { self.error = AppError.message(for: error) }
    }
    func updateVehicle(_ vehicle: Vehicle, draft: VehicleDraft) async -> Bool {
        do { _ = try await useCases.repository.update(vehicle, draft: draft); await load(); return true }
        catch { self.error = AppError.message(for: error); return false }
    }
    func deleteVehicle() async -> Bool {
        do { try await useCases.repository.delete(id: vehicleID); await notifications.clear(); return true }
        catch { self.error = AppError.message(for: error); return false }
    }
    func addMileage(_ value: String) async -> Bool {
        do { _ = try await useCases.addMileage(vehicleID: vehicleID, value: value); await load(); return true }
        catch { self.error = AppError.message(for: error); return false }
    }
    func addMaintenance(_ draft: MaintenanceDraft) async -> Bool {
        do {
            let record = try await useCases.addMaintenance(vehicleID: vehicleID, draft: draft)
            if let data = draft.attachmentData, let name = draft.attachmentName, let type = draft.attachmentType {
                _ = try await useCases.repository.uploadDocument(vehicleID: vehicleID, maintenanceID: record.id, data: data, name: name, contentType: type)
            }
            await load(); return true
        } catch { self.error = AppError.message(for: error); return false }
    }
    func configureSchedule(typeID: UUID, baseMileage: String?, baseDate: Date?, intervalMileage: String?, intervalMonths: String?) async -> Bool {
        do {
            _ = try await useCases.configureSchedule(vehicleID: vehicleID, typeID: typeID, baseMileage: baseMileage, baseDate: baseDate, intervalMileage: intervalMileage, intervalMonths: intervalMonths)
            await load(); return true
        } catch { self.error = AppError.message(for: error); return false }
    }
    func uploadPhoto(data: Data, name: String = "photo.jpg", contentType: String = "image/jpeg") async -> Bool {
        do {
            _ = try await useCases.uploadVehiclePhoto(vehicleID: vehicleID, data: data, name: name, contentType: contentType)
            await load(); return true
        } catch { self.error = AppError.message(for: error); return false }
    }
    func deletePhoto() async -> Bool {
        do {
            _ = try await useCases.deleteVehiclePhoto(vehicleID: vehicleID)
            await load(); return true
        } catch { self.error = AppError.message(for: error); return false }
    }
}

@MainActor @Observable final class TrackingViewModel {
    var schedules: [MaintenanceSchedule] = []; var expenses: [ExpenseItem] = []; var summary: ExpenseSummary?
    var isLoading = false; var error: String?
    private let useCases: VehicleUseCases; private let notifications: any NotificationScheduling
    init(useCases: VehicleUseCases, notifications: any NotificationScheduling) { self.useCases = useCases; self.notifications = notifications }
    func loadSchedules() async {
        isLoading = true; error = nil; defer { isLoading = false }
        do { schedules = try await useCases.repository.schedules(vehicleID: nil); await notifications.synchronize(schedules) }
        catch { self.error = AppError.message(for: error) }
    }
    func loadExpenses() async {
        isLoading = true; error = nil; defer { isLoading = false }
        let calendar = Calendar.current; let now = Date.now; let from = calendar.date(from: DateComponents(year: calendar.component(.year, from: now), month: 1, day: 1)) ?? now
        do { async let list = useCases.repository.expenses(from: DateOnlyFormat.string(from), to: DateOnlyFormat.string(now)); async let total = useCases.repository.expenseSummary(from: DateOnlyFormat.string(from), to: DateOnlyFormat.string(now)); (expenses, summary) = try await (list, total) }
        catch { self.error = AppError.message(for: error) }
    }
}
