import Foundation

@MainActor final class AppContainer {
    let auth: AuthUseCases
    let vehicles: VehicleUseCases
    let drafts: any VehicleDraftStorage
    let notifications: any NotificationScheduling

    init(auth: AuthUseCases, vehicles: VehicleUseCases, drafts: any VehicleDraftStorage, notifications: any NotificationScheduling) {
        self.auth = auth; self.vehicles = vehicles; self.drafts = drafts; self.notifications = notifications
    }

    static func live() -> AppContainer {
        guard let value = Bundle.main.object(forInfoDictionaryKey: "APIBaseURL") as? String,
              let url = URL(string: value), url.scheme != nil else {
            preconditionFailure("Configure API_BASE_URL in Config.")
        }
        let client = APIClient(baseURL: url, storage: KeychainSessionStorage())
        return AppContainer(auth: AuthUseCases(repository: APIAuthRepository(client: client)),
                            vehicles: VehicleUseCases(repository: APIVehicleRepository(client: client)),
                            drafts: LocalVehicleDraftStorage(), notifications: LocalNotificationService())
    }
}
