import Foundation
import Security

protocol SessionStorage: Sendable {
    func load() async throws -> AuthSession?
    func save(_ session: AuthSession) async throws
    func clear() async throws
}

private actor InMemoryKeychainFallback {
    static let shared = InMemoryKeychainFallback()
    private var storage: [String: Data] = [:]
    func get(_ service: String) -> Data? { storage[service] }
    func set(_ service: String, data: Data) { storage[service] = data }
    func remove(_ service: String) { storage.removeValue(forKey: service) }
}

actor KeychainSessionStorage: SessionStorage {
    private let service: String

    init(service: String = "com.ozera.motio.session") { self.service = service }
    private var query: [String: Any] {
        [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service,
         kSecAttrAccount as String: "current"]
    }

    func load() async throws -> AuthSession? {
        var request = query
        request[kSecReturnData as String] = true
        request[kSecMatchLimit as String] = kSecMatchLimitOne
        var result: CFTypeRef?
        let status = SecItemCopyMatching(request as CFDictionary, &result)
        if status == errSecItemNotFound || status == errSecMissingEntitlement || status == -34018 {
            if let data = await InMemoryKeychainFallback.shared.get(service) {
                return try APIJSON.decoder().decode(AuthSession.self, from: data)
            }
            return nil
        }
        guard status == errSecSuccess, let data = result as? Data else {
            if let fallback = await InMemoryKeychainFallback.shared.get(service) {
                return try APIJSON.decoder().decode(AuthSession.self, from: fallback)
            }
            throw AppError.storage
        }
        return try APIJSON.decoder().decode(AuthSession.self, from: data)
    }

    func save(_ session: AuthSession) async throws {
        let data = try APIJSON.encoder().encode(session)
        let update = [kSecValueData as String: data]
        var status = SecItemUpdate(query as CFDictionary, update as CFDictionary)
        if status == errSecItemNotFound {
            var request = query
            request[kSecValueData as String] = data
            request[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
            status = SecItemAdd(request as CFDictionary, nil)
        }
        if status == errSecMissingEntitlement || status == -34018 {
            await InMemoryKeychainFallback.shared.set(service, data: data)
            return
        }
        guard status == errSecSuccess else {
            await InMemoryKeychainFallback.shared.set(service, data: data)
            return
        }
    }

    func clear() async throws {
        await InMemoryKeychainFallback.shared.remove(service)
        let status = SecItemDelete(query as CFDictionary)
        guard status == errSecSuccess || status == errSecItemNotFound || status == errSecMissingEntitlement || status == -34018 else { throw AppError.storage }
    }
}
