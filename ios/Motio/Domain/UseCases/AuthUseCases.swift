import Foundation

struct AuthUseCases: Sendable {
    let repository: any AuthRepository

    func authenticate(email: String, password: String, registering: Bool) async throws -> Account {
        let email = email.trimmingCharacters(in: .whitespacesAndNewlines)
        guard email.contains("@"), email.count <= 254 else { throw AppError.validation("Ingresa un correo válido.") }
        guard !password.isEmpty, password.count <= 128 else { throw AppError.validation("Ingresa tu contraseña.") }
        if registering && password.count < 12 { throw AppError.validation("Utiliza una contraseña de al menos 12 caracteres.") }
        return try await registering ? repository.register(email: email, password: password) : repository.login(email: email, password: password)
    }
}
