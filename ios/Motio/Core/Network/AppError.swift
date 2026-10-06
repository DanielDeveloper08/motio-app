import Foundation

enum AppError: LocalizedError, Equatable {
    case validation(String)
    case server(String)
    case sessionExpired
    case invalidResponse
    case storage

    var errorDescription: String? {
        switch self {
        case .validation(let message), .server(let message): message
        case .sessionExpired: "Tu sesión venció. Inicia sesión nuevamente."
        case .invalidResponse: "No pudimos interpretar la respuesta. Intenta nuevamente."
        case .storage: "No pudimos acceder al almacenamiento seguro del dispositivo."
        }
    }

    static func message(for error: Error) -> String {
        if let url = error as? URLError {
            switch url.code {
            case .notConnectedToInternet, .networkConnectionLost: return "No hay conexión. Tus datos del formulario se conservan."
            case .cannotConnectToHost, .cannotFindHost: return "No pudimos conectar con Motio. Intenta nuevamente."
            case .timedOut: return "La conexión tardó demasiado. Puedes reintentar."
            default: break
            }
        }
        return error.localizedDescription
    }
}
