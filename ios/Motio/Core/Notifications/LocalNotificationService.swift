import Foundation
import UserNotifications

protocol NotificationScheduling: Sendable {
    func requestAuthorization() async throws -> Bool
    func synchronize(_ schedules: [MaintenanceSchedule]) async
    func clear() async
}

actor LocalNotificationService: NotificationScheduling {
    private let center = UNUserNotificationCenter.current()
    func requestAuthorization() async throws -> Bool { try await center.requestAuthorization(options: [.alert, .sound, .badge]) }
    func synchronize(_ schedules: [MaintenanceSchedule]) async {
        let pending = await center.pendingNotificationRequests()
        center.removePendingNotificationRequests(withIdentifiers: pending.map(\.identifier).filter { $0.hasPrefix("motio-maintenance-") })
        for schedule in schedules where schedule.status != .upToDate {
            let content = UNMutableNotificationContent()
            content.title = schedule.status == .overdue ? "Mantenimiento vencido" : "Mantenimiento próximo"
            content.body = schedule.status == .overdue
                ? "\(schedule.type.name) de tu \(schedule.vehicleName) ya alcanzó el intervalo configurado."
                : "Tu \(schedule.vehicleName) está próximo a necesitar \(schedule.type.name.lowercased())."
            content.sound = .default
            let trigger: UNNotificationTrigger
            if let value = schedule.dueDate, let due = DateOnlyFormat.date(value) {
                let fire = schedule.status == .overdue ? Date.now.addingTimeInterval(5) : Calendar.current.date(byAdding: .day, value: -7, to: due) ?? due
                trigger = UNCalendarNotificationTrigger(dateMatching: Calendar.current.dateComponents([.year, .month, .day, .hour], from: max(fire, Date.now.addingTimeInterval(5))), repeats: false)
            } else {
                trigger = UNTimeIntervalNotificationTrigger(timeInterval: 5, repeats: false)
            }
            let request = UNNotificationRequest(identifier: "motio-maintenance-\(schedule.id)", content: content, trigger: trigger)
            try? await center.add(request)
        }
    }
    func clear() async { center.removePendingNotificationRequests(withIdentifiers: (await center.pendingNotificationRequests()).map(\.identifier).filter { $0.hasPrefix("motio-") }) }
}
