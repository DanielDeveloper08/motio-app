import SwiftUI

/// Sistema de color e identidad visual de Motio inspirado en la cinta cromática del logotipo:
/// Azul Cobalto profundo (#0D47A1 / #0A58CA), Azul Eléctrico (#1E70EB), Cyan Neón (#29B6F6) y Reflejo Platino.
enum MotioTheme {
    // MARK: - Colores Base de Marca
    static let midnightNavy = Color(red: 0.04, green: 0.16, blue: 0.42) // Azul Cobalto profundo
    static let electricBlue = Color(red: 0.07, green: 0.40, blue: 0.95) // Azul Eléctrico vibrante del logo
    static let neonCyan = Color(red: 0.16, green: 0.71, blue: 0.96)     // Cyan / Brillo de la cinta de carretera
    static let cobaltDark = Color(red: 0.03, green: 0.10, blue: 0.28)   // Azul noche para superficies oscuras

    // MARK: - Gradientes Primarios de Acción e Identidad
    
    /// Degradado icónico del botón principal y elementos protagónicos (representa la pista de asfalto iluminada del logo)
    static var brandGradient: LinearGradient {
        LinearGradient(
            colors: [
                Color(red: 0.08, green: 0.45, blue: 0.98),
                Color(red: 0.04, green: 0.28, blue: 0.82)
            ],
            startPoint: .topLeading,
            endPoint: .bottomTrailing
        )
    }

    /// Degradado con brillo cyan para elementos destacados o estados activos
    static var electricGlowGradient: LinearGradient {
        LinearGradient(
            colors: [
                Color(red: 0.16, green: 0.68, blue: 0.98),
                Color(red: 0.05, green: 0.35, blue: 0.90)
            ],
            startPoint: .topLeading,
            endPoint: .bottomTrailing
        )
    }

    /// Gradiente sutil para fondos de botones de acción rápida
    static func actionButtonBackground(isDark: Bool) -> LinearGradient {
        LinearGradient(
            colors: isDark
                ? [
                    Color(red: 0.08, green: 0.14, blue: 0.28).opacity(0.85),
                    Color(red: 0.05, green: 0.09, blue: 0.20).opacity(0.85)
                ]
                : [
                    Color(red: 0.94, green: 0.97, blue: 1.0),
                    Color(red: 0.89, green: 0.94, blue: 0.99)
                ],
            startPoint: .topLeading,
            endPoint: .bottomTrailing
        )
    }

    /// Borde sutil con destello de luz cyan/azul
    static func glowBorder(isDark: Bool) -> LinearGradient {
        LinearGradient(
            colors: isDark
                ? [
                    neonCyan.opacity(0.35),
                    electricBlue.opacity(0.20),
                    Color.clear
                ]
                : [
                    electricBlue.opacity(0.25),
                    neonCyan.opacity(0.15),
                    Color.clear
                ],
            startPoint: .topLeading,
            endPoint: .bottomTrailing
        )
    }
}

// MARK: - Botón Prominente Motio (con degradado y acabado de marca)
struct MotioBrandButton: View {
    let title: String
    var systemImage: String? = nil
    var action: () -> Void

    var body: some View {
        Button(action: action) {
            HStack(spacing: 8) {
                Text(title)
                    .font(.subheadline.weight(.semibold))
                if let systemImage {
                    Image(systemName: systemImage)
                        .font(.caption.weight(.bold))
                }
            }
            .frame(maxWidth: .infinity)
            .padding(.vertical, 14)
            .background(MotioTheme.brandGradient, in: RoundedRectangle(cornerRadius: 16, style: .continuous))
            .foregroundStyle(.white)
            .shadow(color: MotioTheme.electricBlue.opacity(0.32), radius: 10, y: 4)
        }
        .buttonStyle(.plain)
    }
}
