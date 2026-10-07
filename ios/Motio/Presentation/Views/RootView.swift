import SwiftUI

struct RootView: View {
    let container: AppContainer
    @State private var session: SessionViewModel
    @State private var path: [AuthRoute] = []
    private enum AuthRoute: Hashable { case benefits, register, login }

    init(container: AppContainer) {
        self.container = container
        _session = State(initialValue: SessionViewModel(useCases: container.auth, notifications: container.notifications))
    }

    var body: some View {
        Group {
            if session.isRestoring {
                ProgressView("Abriendo tu garage…")
            } else if let account = session.account {
                TabView {
                    Tab("Garage", systemImage: "car.2.fill") {
                        GarageView(model: GarageViewModel(useCases: container.vehicles), makeForm: {
                            VehicleFormViewModel(userID: account.id, useCases: container.vehicles, storage: container.drafts, notifications: container.notifications)
                        }, notifications: container.notifications, useCases: container.vehicles, expired: { Task { await session.expire() } })
                    }
                    Tab("Recordatorios", systemImage: "bell.badge.fill") {
                        ScheduleListView(model: TrackingViewModel(useCases: container.vehicles, notifications: container.notifications))
                    }
                    Tab("Gastos", systemImage: "chart.bar.fill") {
                        ExpensesView(model: TrackingViewModel(useCases: container.vehicles, notifications: container.notifications))
                    }
                    Tab("Perfil", systemImage: "person.crop.circle") { ProfileView(session: session) }
                }
                .tint(MotioTheme.electricBlue)
                .id(account.id)
            } else {
                NavigationStack(path: $path) {
                    WelcomeView(begin: { path.append(.benefits) }, login: { path.append(.login) })
                        .navigationDestination(for: AuthRoute.self) { route in
                            switch route {
                            case .benefits: BenefitsView { path.append(.register) }
                            case .register: AuthView(session: session, registering: true)
                            case .login: AuthView(session: session, registering: false)
                            }
                        }
                }
            }
        }
        .environment(\.vehicleCatalogUseCase, container.catalog)
        .task { await session.restore() }
        .onChange(of: session.account) { _, _ in path = [] }
    }
}

#if DEBUG
#Preview("App") { RootView(container: PreviewData.container()) }
#endif
