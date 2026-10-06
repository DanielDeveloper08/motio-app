import SwiftUI

@main struct MotioApp: App {
    private let container = AppContainer.live()
    var body: some Scene { WindowGroup { RootView(container: container).tint(.blue) } }
}
