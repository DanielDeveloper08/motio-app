import Foundation

actor APIClient {
    private let baseURL: URL
    private let session: URLSession
    private let storage: any SessionStorage
    private var refreshTask: Task<AuthSession, Error>?

    init(baseURL: URL, session: URLSession = .shared, storage: any SessionStorage) {
        self.baseURL = baseURL; self.session = session; self.storage = storage
    }

    func restoredAccount() async throws -> Account? { try await storage.load()?.user }

    func authenticate(path: String, credentials: CredentialsDTO) async throws -> Account {
        let data = try await send(path: path, method: "POST", body: APIJSON.encoder().encode(credentials), token: nil)
        let result = try APIJSON.decoder().decode(AuthSession.self, from: data)
        try await storage.save(result)
        return result.user
    }

    func request<T: Decodable & Sendable>(_ path: String, method: String = "GET", body: Data? = nil) async throws -> T {
        let data = try await requestData(path, method: method, body: body)
        return try APIJSON.decoder().decode(T.self, from: data)
    }

    func requestData(_ path: String, method: String = "GET", body: Data? = nil) async throws -> Data {
        guard var current = try await storage.load() else { throw AppError.sessionExpired }
        if current.expiresAt < Date.now.addingTimeInterval(30) { current = try await refresh(current) }
        do {
            let data = try await send(path: path, method: method, body: body, token: current.accessToken)
            return data
        } catch AppError.sessionExpired {
            // Another request may already have refreshed while this one was in flight.
            guard let latest = try await storage.load() else { throw AppError.sessionExpired }
            let renewed = latest.accessToken == current.accessToken ? try await refresh(latest) : latest
            let data = try await send(path: path, method: method, body: body, token: renewed.accessToken)
            return data
        }
    }

    func upload<T: Decodable & Sendable>(_ path: String, data: Data, fileName: String, contentType: String) async throws -> T {
        guard var current = try await storage.load() else { throw AppError.sessionExpired }
        if current.expiresAt < Date.now.addingTimeInterval(30) { current = try await refresh(current) }
        let boundary = "Motio-\(UUID().uuidString)"
        var body = Data()
        body.append("--\(boundary)\r\nContent-Disposition: form-data; name=\"file\"; filename=\"\(fileName.replacingOccurrences(of: "\"", with: ""))\"\r\nContent-Type: \(contentType)\r\n\r\n".data(using: .utf8)!)
        body.append(data); body.append("\r\n--\(boundary)--\r\n".data(using: .utf8)!)
        var request = URLRequest(url: url(for: path)); request.httpMethod = "POST"; request.httpBody = body; request.timeoutInterval = 60
        request.setValue("multipart/form-data; boundary=\(boundary)", forHTTPHeaderField: "Content-Type")
        request.setValue("Bearer \(current.accessToken)", forHTTPHeaderField: "Authorization")
        let (responseData, response) = try await session.data(for: request)
        guard let http = response as? HTTPURLResponse else { throw AppError.invalidResponse }
        guard (200..<300).contains(http.statusCode) else {
            let problem = try? APIJSON.decoder().decode(ProblemDTO.self, from: responseData)
            if http.statusCode == 401 { throw AppError.sessionExpired }
            throw AppError.server(problem?.message ?? "No se pudo subir el archivo.")
        }
        return try APIJSON.decoder().decode(T.self, from: responseData)
    }

    func logout() async throws {
        if let pending = refreshTask { _ = try await pending.value }
        if let current = try await storage.load() {
            _ = try await send(path: "auth/logout", method: "POST", body: APIJSON.encoder().encode(RefreshDTO(refreshToken: current.refreshToken)), token: nil)
        }
        try await storage.clear()
    }

    func clearSession() async throws {
        refreshTask?.cancel()
        refreshTask = nil
        try await storage.clear()
    }

    private func refresh(_ old: AuthSession) async throws -> AuthSession {
        if let refreshTask { return try await refreshTask.value }
        if let latest = try await storage.load(), latest.refreshToken != old.refreshToken { return latest }
        // Loading the store suspends this actor; another request may have started a refresh.
        if let refreshTask { return try await refreshTask.value }
        let task = Task<AuthSession, Error> {
            let data = try await self.send(path: "auth/refresh", method: "POST", body: APIJSON.encoder().encode(RefreshDTO(refreshToken: old.refreshToken)), token: nil)
            let result = try APIJSON.decoder().decode(AuthSession.self, from: data)
            try Task.checkCancellation()
            try await self.storage.save(result)
            return result
        }
        refreshTask = task
        defer { refreshTask = nil }
        do { return try await task.value }
        catch AppError.sessionExpired {
            try await storage.clear()
            throw AppError.sessionExpired
        }
    }

    private func send(path: String, method: String, body: Data?, token: String?) async throws -> Data {
        var request = URLRequest(url: url(for: path))
        request.httpMethod = method
        request.httpBody = body
        request.timeoutInterval = 30
        request.setValue("application/json", forHTTPHeaderField: "Accept")
        if body != nil { request.setValue("application/json", forHTTPHeaderField: "Content-Type") }
        if let token { request.setValue("Bearer \(token)", forHTTPHeaderField: "Authorization") }
        let (data, response) = try await session.data(for: request)
        guard let http = response as? HTTPURLResponse else { throw AppError.invalidResponse }
        guard (200..<300).contains(http.statusCode) else {
            let problem = try? APIJSON.decoder().decode(ProblemDTO.self, from: data)
            if http.statusCode == 401 {
                if problem?.code == "invalid_credentials" { throw AppError.server(problem!.message) }
                throw AppError.sessionExpired
            }
            if http.statusCode == 429 { throw AppError.server("Demasiados intentos. Espera un minuto y vuelve a intentar.") }
            throw AppError.server(problem?.message ?? "No se pudo completar la operación (\(http.statusCode)).")
        }
        return data
    }

    private func url(for path: String) -> URL {
        let parts = path.split(separator: "?", maxSplits: 1, omittingEmptySubsequences: false)
        let resource = baseURL.appending(path: String(parts[0]))
        guard parts.count == 2, var components = URLComponents(url: resource, resolvingAgainstBaseURL: false) else { return resource }
        components.percentEncodedQuery = String(parts[1])
        return components.url ?? resource
    }
}
