import Foundation

struct Account: Codable, Equatable, Sendable {
    let id: UUID
    let email: String
    let timeZone: String
    let currency: String
}

struct AuthSession: Codable, Sendable {
    let accessToken: String
    let refreshToken: String
    let expiresAt: Date
    let user: Account
}
