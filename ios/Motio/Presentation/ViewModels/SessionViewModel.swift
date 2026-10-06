import Foundation
import Observation

@MainActor @Observable final class SessionViewModel {
    var account: Account?
    var isRestoring = true
    var isBusy = false
    var error: String?
    private let useCases: AuthUseCases
    private let notifications: any NotificationScheduling

    init(useCases: AuthUseCases, notifications: any NotificationScheduling) { self.useCases = useCases; self.notifications = notifications }

    func restore() async {
        defer { isRestoring = false }
        do { account = try await useCases.repository.restore() }
        catch { self.error = AppError.message(for: error) }
    }

    func authenticate(email: String, password: String, registering: Bool) async {
        guard !isBusy else { return }
        isBusy = true; error = nil
        defer { isBusy = false }
        do { account = try await useCases.authenticate(email: email, password: password, registering: registering) }
        catch is CancellationError { }
        catch { self.error = AppError.message(for: error) }
    }

    func logout() async {
        guard !isBusy else { return }
        isBusy = true; error = nil
        defer { isBusy = false }
        do { try await useCases.repository.logout(); await notifications.clear(); account = nil }
        catch { self.error = AppError.message(for: error) }
    }

    func expire() async {
        do { try await useCases.repository.clearSession(); await notifications.clear(); account = nil; error = AppError.sessionExpired.localizedDescription }
        catch { self.error = AppError.message(for: error) }
    }
}
