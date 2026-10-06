import SwiftUI

struct AuthView: View {
    @Bindable var session: SessionViewModel
    let registering: Bool
    @State private var email = ""
    @State private var password = ""
    @FocusState private var focus: Field?
    private enum Field { case email, password }

    private var passwordContentType: UITextContentType {
        #if targetEnvironment(simulator)
        // iOS 26.2 Simulator's strong-password overlay can consume typed characters
        // without iCloud Keychain. Keep secure entry and existing-password AutoFill.
        return .password
        #else
        return registering ? .newPassword : .password
        #endif
    }

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 28) {
                StepHeading(title: registering ? "Tu garage\nempieza aquí" : "Qué bueno\nverte de nuevo", subtitle: registering ? "Crea tu cuenta para guardar tus vehículos y tenerlos siempre a mano." : "Inicia sesión para volver a tu garage.")
                VStack(alignment: .leading, spacing: 20) {
                    VStack(alignment: .leading, spacing: 8) {
                        Text("Correo electrónico").font(.subheadline.weight(.medium))
                        TextField("nombre@correo.com", text: $email)
                            .textContentType(.emailAddress).keyboardType(.emailAddress)
                            .textInputAutocapitalization(.never).autocorrectionDisabled()
                            .focused($focus, equals: .email).submitLabel(.next)
                            .onSubmit { focus = .password }.accessibilityIdentifier("authEmail")
                    }
                    Divider()
                    VStack(alignment: .leading, spacing: 8) {
                        Text("Contraseña").font(.subheadline.weight(.medium))
                        SecureField(registering ? "Al menos 12 caracteres" : "Tu contraseña", text: $password)
                            .textContentType(passwordContentType)
                            .textInputAutocapitalization(.never).autocorrectionDisabled()
                            .focused($focus, equals: .password).submitLabel(.go)
                            .onSubmit(submit).accessibilityIdentifier("authPassword")
                    }
                }
                .padding(20).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24))
                if let error = session.error { InlineMessage(message: error) }
                PrimaryButton(title: registering ? "Crear cuenta" : "Iniciar sesión", isLoading: session.isBusy, action: submit)
                    .accessibilityIdentifier("authSubmit")
                if registering {
                    Label("Puedes completar los datos de tu vehículo después.", systemImage: "lock.shield")
                        .font(.footnote).foregroundStyle(.secondary)
                }
            }.padding(24)
        }
        .background(Color(.systemGroupedBackground))
        .navigationTitle(registering ? "Crear cuenta" : "Iniciar sesión")
        .navigationBarTitleDisplayMode(.inline)
        .onAppear { session.error = nil }
    }

    private func submit() {
        focus = nil
        Task { await session.authenticate(email: email, password: password, registering: registering) }
    }
}

#if DEBUG
#Preview("Registro") { NavigationStack { AuthView(session: PreviewData.session(), registering: true) } }
#endif
#if DEBUG
#Preview("Login · oscuro") {
    NavigationStack { AuthView(session: PreviewData.session(), registering: false) }.preferredColorScheme(.dark)
}
#endif
