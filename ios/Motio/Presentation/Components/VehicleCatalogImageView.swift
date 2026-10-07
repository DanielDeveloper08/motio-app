import SwiftUI

struct VehicleCatalogImageView: View {
    private let directImageUrl: String?
    private let year: Int?
    private let make: String?
    private let model: String?
    private let trim: String?
    private let type: VehicleType
    private let width: CGFloat?
    private let height: CGFloat?
    private let cornerRadius: CGFloat
    private let showsBackground: Bool

    @Environment(\.vehicleCatalogUseCase) private var catalogUseCase
    @State private var resolvedImageUrl: String?
    @State private var isLoading = false
    @State private var isLoaded = false

    init(
        imageUrl: String?,
        type: VehicleType,
        width: CGFloat? = 108,
        height: CGFloat? = 96,
        cornerRadius: CGFloat = 22,
        showsBackground: Bool = true
    ) {
        self.directImageUrl = imageUrl
        self.year = nil
        self.make = nil
        self.model = nil
        self.trim = nil
        self.type = type
        self.width = width
        self.height = height
        self.cornerRadius = cornerRadius
        self.showsBackground = showsBackground
    }

    init(
        year: Int?,
        make: String?,
        model: String?,
        trim: String? = nil,
        type: VehicleType,
        width: CGFloat? = 108,
        height: CGFloat? = 96,
        cornerRadius: CGFloat = 22,
        showsBackground: Bool = true
    ) {
        self.directImageUrl = nil
        self.year = year
        self.make = make
        self.model = model
        self.trim = trim
        self.type = type
        self.width = width
        self.height = height
        self.cornerRadius = cornerRadius
        self.showsBackground = showsBackground
    }

    var body: some View {
        let activeImageUrl = directImageUrl ?? resolvedImageUrl
        ZStack {
            if let validUrlString = activeImageUrl, let url = URL(string: validUrlString) {
                AsyncImage(url: url) { phase in
                    switch phase {
                    case .empty:
                        loadingSkeleton
                    case .success(let image):
                        image
                            .resizable()
                            .scaledToFit()
                            .frame(
                                maxWidth: width != nil ? max(0, width! - 10) : .infinity,
                                maxHeight: max(0, (height ?? 80) - (showsBackground ? 10 : 0))
                            )
                            .scaleEffect(isLoaded ? 1.0 : 0.88)
                            .opacity(isLoaded ? 1.0 : 0.0)
                            .onAppear {
                                withAnimation(.spring(response: 0.42, dampingFraction: 0.76)) {
                                    isLoaded = true
                                }
                            }
                    case .failure:
                        fallbackGlyph
                    @unknown default:
                        fallbackGlyph
                    }
                }
            } else if isLoading {
                loadingSkeleton
            } else {
                fallbackGlyph
            }
        }
        .frame(maxWidth: width == nil ? .infinity : nil)
        .frame(width: width, height: height)
        .background(showsBackground ? Color.blue.opacity(0.04) : Color.clear, in: RoundedRectangle(cornerRadius: cornerRadius))
        .clipShape(RoundedRectangle(cornerRadius: cornerRadius))
        .animation(.spring(response: 0.42, dampingFraction: 0.76), value: isLoaded)
        .task(id: "\(year ?? 0)|\(make ?? "")|\(model ?? "")|\(trim ?? "")") {
            isLoaded = false
            await resolveImageIfNeeded()
        }
    }

    private var loadingSkeleton: some View {
        ZStack {
            RoundedRectangle(cornerRadius: cornerRadius)
                .fill(Color(.secondarySystemGroupedBackground))
            ProgressView()
                .scaleEffect(0.85)
                .tint(.secondary)
        }
    }

    private func resolveImageIfNeeded() async {
        guard directImageUrl == nil,
              let year, year >= 1886,
              let make, !make.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
              let model, !model.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else {
            return
        }

        let key = VehicleCatalogImageCache.makeKey(year: year, make: make, model: model, trim: trim)
        if let cached = await VehicleCatalogImageCache.shared.get(key: key) {
            resolvedImageUrl = cached.imageUrl
            withAnimation(.spring(response: 0.45, dampingFraction: 0.72)) {
                isLoaded = true
            }
            return
        }

        guard let catalogUseCase else { return }
        isLoading = true
        do {
            try await Task.sleep(for: .milliseconds(400))
            let result = await catalogUseCase.execute(year: year, make: make, model: model, trim: trim)
            withAnimation(.spring(response: 0.45, dampingFraction: 0.72)) {
                resolvedImageUrl = result?.imageUrl
                isLoading = false
                isLoaded = true
            }
        } catch {
            isLoading = false
        }
    }

    private var fallbackGlyph: some View {
        Image(systemName: type.symbol)
            .font(.system(size: (height ?? 96) * 0.45, weight: .medium))
            .foregroundStyle(MotioTheme.electricGlowGradient)
            .frame(maxWidth: .infinity, maxHeight: .infinity)
            .accessibilityHidden(true)
    }
}

#if DEBUG
#Preview("Catalog Image View") {
    VStack(spacing: 20) {
        VehicleCatalogImageView(imageUrl: nil, type: .car)
        VehicleCatalogImageView(imageUrl: nil, type: .motorcycle)
        VehicleCatalogImageView(year: 2022, make: "Mazda", model: "CX-5", type: .car, width: 280, height: 160)
    }
    .padding()
}
#endif
