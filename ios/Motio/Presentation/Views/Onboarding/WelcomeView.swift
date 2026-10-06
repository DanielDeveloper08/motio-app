import SwiftUI

struct WelcomeView: View {
    let begin: () -> Void
    let login: () -> Void

    var body: some View {
        GeometryReader { geometry in
            ScrollView {
                VStack(spacing: 0) {
                    VStack(spacing: 18) {
                        Image("BrandIcon").resizable().scaledToFit()
                            .frame(width: 70, height: 70).clipShape(RoundedRectangle(cornerRadius: 18))
                            .accessibilityHidden(true)
                        Text("Motio").font(.title.bold())
                        Text("Cuida lo que\nte mueve")
                            .font(.largeTitle.bold()).tracking(-1).multilineTextAlignment(.center)
                        Text("Tu vehículo, su historia y el próximo\npaso para cuidarlo.")
                            .font(.body).multilineTextAlignment(.center)
                    }
                    .foregroundStyle(.white)
                    .padding(.top, 32)
                    Spacer(minLength: 160)
                    VStack(spacing: 16) {
                        PrimaryButton(title: "Comenzar", action: begin).accessibilityIdentifier("welcomeStart")
                        Button("Ya tengo una cuenta", action: login)
                            .font(.subheadline.weight(.semibold)).foregroundStyle(.white)
                            .frame(minHeight: 44).accessibilityIdentifier("welcomeLogin")
                    }
                    .padding(.bottom, 16)
                }
                .padding(.horizontal, 28)
                .frame(minHeight: geometry.size.height)
            }
            .scrollIndicators(.hidden)
        }
        .background {
            GeometryReader { geometry in
                Image("WelcomeBackground")
                    .resizable().scaledToFill()
                    .frame(width: geometry.size.width, height: geometry.size.height)
                    .clipped()
                    .overlay {
                        LinearGradient(stops: [.init(color: .black.opacity(0.38), location: 0),
                                               .init(color: .black.opacity(0.10), location: 0.5),
                                               .init(color: .black.opacity(0.75), location: 1)],
                                       startPoint: .top, endPoint: .bottom)
                    }
            }.ignoresSafeArea()
        }
        .toolbar(.hidden, for: .navigationBar)
    }
}

#if DEBUG
#Preview("Bienvenida") { NavigationStack { WelcomeView(begin: {}, login: {}) } }
#endif
#if DEBUG
#Preview("Bienvenida · texto grande") {
    NavigationStack { WelcomeView(begin: {}, login: {}) }.environment(\.dynamicTypeSize, .accessibility2)
}
#endif
