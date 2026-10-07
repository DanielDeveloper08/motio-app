import SwiftUI

struct GarageView: View {
    @State var model: GarageViewModel
    let makeForm: () -> VehicleFormViewModel
    let notifications: any NotificationScheduling
    let useCases: VehicleUseCases
    let expired: () -> Void
    @State private var showingForm = false
    @State private var offeredOnboarding = false

    var body: some View {
        NavigationStack {
            ScrollView {
                VStack(alignment: .leading, spacing: 24) {
                    if model.isLoading && !model.didLoad {
                        GarageSkeleton()
                    } else if let error = model.error {
                        InlineMessage(message: error)
                        PrimaryButton(title: "Reintentar") { Task { await model.load() } }
                    } else if model.vehicles.isEmpty {
                        ContentUnavailableView {
                            Label("Tu próximo viaje\nempieza aquí", systemImage: "car.2.fill")
                        } description: {
                            Text("Agrega tu primer vehículo. Solo necesitas saber qué tipo es; el resto puede esperar.")
                        } actions: {
                            Button("Agregar mi vehículo") { showingForm = true }
                                .buttonStyle(.glassProminent).accessibilityIdentifier("addFirstVehicle")
                        }
                        .padding(.top, 50)
                    } else {
                        Text("Un lugar para todo lo que te mueve.")
                            .font(.subheadline)
                            .foregroundStyle(.secondary)
                            .padding(.top, -6)

                        Picker("Tipo de vehículo", selection: $model.selectedType) {
                            Text("Todos").tag(VehicleType?.none)
                            ForEach(VehicleType.allCases) { Text($0.title).tag(Optional($0)) }
                        }
                        .pickerStyle(.segmented)

                        if model.visibleVehicles.isEmpty {
                            ContentUnavailableView("Sin vehículos de este tipo", systemImage: "car.side")
                                .padding(.top, 24)
                        } else {
                            VStack(spacing: 14) {
                                ForEach(model.visibleVehicles) { vehicle in
                                    NavigationLink {
                                        VehicleOverviewView(
                                            model: VehicleDashboardViewModel(vehicleID: vehicle.id, useCases: useCases, notifications: notifications),
                                            deleted: { model.removed(vehicle.id) }
                                        )
                                    } label: {
                                        VehicleCard(vehicle: vehicle)
                                    }
                                    .buttonStyle(CardButtonStyle())
                                    .accessibilityIdentifier("garageVehicle_\(vehicle.id)")
                                }
                            }
                        }
                    }
                }
                .padding(20)
                .animation(.spring(response: 0.35, dampingFraction: 0.8), value: model.selectedType)
            }
            .background(Color(.systemGroupedBackground))
            .navigationTitle("Mi Garage")
            .toolbar {
                ToolbarItem(placement: .primaryAction) {
                    Button("Agregar vehículo", systemImage: "plus") { showingForm = true }
                        .accessibilityIdentifier("garageAddVehicle")
                }
            }
            .refreshable { await model.load() }
            .task { if !model.didLoad { await model.load() } }
            .onChange(of: model.didLoad) { _, loaded in
                if loaded && model.vehicles.isEmpty && !offeredOnboarding { offeredOnboarding = true; showingForm = true }
            }
            .onChange(of: model.sessionExpired) { _, value in if value { expired() } }
            .sheet(isPresented: $showingForm) {
                VehicleFormView(model: makeForm(), saved: model.added, expired: expired)
            }
        }
    }
}

#if DEBUG
#Preview("Garage") { PreviewData.garage() }
#endif
#if DEBUG
#Preview("Garage · vacío") { PreviewData.garage(vehicles: []) }
#endif
#if DEBUG
#Preview("Garage · error") { PreviewData.garage(error: "No pudimos conectar. Intenta nuevamente.") }
#endif
#if DEBUG
#Preview("Garage · carga") { PreviewData.garage(loading: true) }
#endif
#if DEBUG
#Preview("Garage · oscuro") { PreviewData.garage().preferredColorScheme(.dark) }
#endif
