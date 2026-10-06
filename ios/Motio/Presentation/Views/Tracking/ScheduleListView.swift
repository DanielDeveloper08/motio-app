import Charts
import SwiftUI

struct ScheduleListView: View {
    @State var model: TrackingViewModel
    @State private var filter: MaintenanceStatus?
    var body: some View {
        NavigationStack {
            StateContainer(isLoading: model.isLoading && model.schedules.isEmpty, error: model.error, retry: { Task { await model.loadSchedules() } }) {
                if model.schedules.isEmpty {
                    ContentUnavailableView("Sin recordatorios", systemImage: "bell.slash", description: Text("Configura el próximo intervalo al registrar un mantenimiento."))
                } else {
                    List {
                        Section {
                            Picker("Estado", selection: $filter) {
                                Text("Todos").tag(MaintenanceStatus?.none)
                                Text("Próximos").tag(Optional(MaintenanceStatus.dueSoon))
                                Text("Vencidos").tag(Optional(MaintenanceStatus.overdue))
                                Text("Al día").tag(Optional(MaintenanceStatus.upToDate))
                            }.pickerStyle(.segmented)
                        }
                        ForEach(visible) { ScheduleRow(schedule: $0) }.listRowBackground(Color.clear).listRowInsets(.init(top: 6, leading: 16, bottom: 6, trailing: 16))
                    }.listStyle(.plain).refreshable { await model.loadSchedules() }
                }
            }
            .navigationTitle("Próximos")
            .task { if model.schedules.isEmpty { await model.loadSchedules() } }
        }
    }
    private var visible: [MaintenanceSchedule] { model.schedules.filter { filter == nil || $0.status == filter } }
}

struct ExpensesView: View {
    @State var model: TrackingViewModel
    var body: some View {
        NavigationStack {
            ScrollView {
                StateContainer(isLoading: model.isLoading && model.summary == nil, error: model.error, retry: { Task { await model.loadExpenses() } }) {
                    if model.expenses.isEmpty { ContentUnavailableView("Sin gastos", systemImage: "chart.bar", description: Text("Los costos de mantenimiento aparecerán aquí.")) }
                    else { expenseContent }
                }
            }
            .background(Color(.systemGroupedBackground)).navigationTitle("Gastos")
            .task { if model.summary == nil { await model.loadExpenses() } }.refreshable { await model.loadExpenses() }
        }
    }
    private var expenseContent: some View {
        VStack(alignment: .leading, spacing: 20) {
            if let summary = model.summary {
                VStack(alignment: .leading, spacing: 8) {
                    Text("Este año").font(.subheadline).foregroundStyle(.secondary)
                    ForEach(summary.totals.sorted(by: { $0.key < $1.key }), id: \.key) { currency, amount in Text("\(currency) \(amount)").font(.largeTitle.bold()) }
                }.frame(maxWidth: .infinity, alignment: .leading).padding(22).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24))
                if !summary.byCategory.isEmpty {
                    Chart(summary.byCategory.sorted(by: { $0.value > $1.value }), id: \.key) { item in
                        BarMark(x: .value("Costo", NSDecimalNumber(decimal: item.value).doubleValue), y: .value("Categoría", item.key)).foregroundStyle(.blue.gradient)
                    }.frame(height: max(180, CGFloat(summary.byCategory.count * 42))).padding(18).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24))
                }
            }
            Text("Movimientos").font(.title2.bold())
            ForEach(model.expenses) { expense in
                HStack { VStack(alignment: .leading) { Text(expense.maintenanceName).font(.headline); Text("\(expense.vehicleName) · \(expense.performedOn)").font(.caption).foregroundStyle(.secondary) }; Spacer(); Text("\(expense.currency) \(expense.amount)").fontWeight(.semibold) }
                    .padding(16).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 18))
            }
        }.padding(20)
    }
}

#if DEBUG
#Preview("Recordatorios") { let value = PreviewData.container(); let model = TrackingViewModel(useCases: value.vehicles, notifications: value.notifications); model.schedules = PreviewData.schedules; return ScheduleListView(model: model) }
#Preview("Gastos") { let value = PreviewData.container(); let model = TrackingViewModel(useCases: value.vehicles, notifications: value.notifications); model.expenses = PreviewData.expenses; model.summary = PreviewData.summary; return ExpensesView(model: model) }
#endif
