import SwiftUI

struct ProfileView: View {
    @Bindable var session: SessionViewModel
    var body: some View {
        NavigationStack {
            List {
                Section {
                    Label(session.account?.email ?? "", systemImage: "person.crop.circle")
                    LabeledContent("Zona horaria", value: session.account?.timeZone ?? "")
                    LabeledContent("Moneda", value: session.account?.currency ?? "USD")
                } header: { Text("Tu cuenta") }
                Section {
                    if let error = session.error { InlineMessage(message: error) }
                    Button(role: .destructive) { Task { await session.logout() } } label: {
                        HStack { Text("Cerrar sesión"); if session.isBusy { ProgressView() } }
                    }.disabled(session.isBusy).accessibilityIdentifier("logout")
                }
            }.navigationTitle("Perfil")
        }
    }
}

#if DEBUG
#Preview("Perfil") { ProfileView(session: PreviewData.session(signedIn: true)) }
#endif
