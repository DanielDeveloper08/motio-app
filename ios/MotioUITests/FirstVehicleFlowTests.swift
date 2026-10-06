import XCTest

@MainActor final class FirstVehicleFlowTests: XCTestCase {
    func testRegisterCreateVehiclePersistSessionAndLogin() throws {
        continueAfterFailure = false
        let app = XCUIApplication()
        app.launch()
        dismissPasswordPrompt(in: app)
        if app.buttons["vehicleFormClose"].waitForExistence(timeout: 2) { app.buttons["vehicleFormClose"].tap() }
        // Each test owns a fresh account; an existing test session can be logged out normally.
        if app.tabBars.buttons["Perfil"].waitForExistence(timeout: 3) {
            app.tabBars.buttons["Perfil"].tap()
            app.buttons["logout"].tap()
        }
        XCTAssertTrue(app.buttons["welcomeStart"].waitForExistence(timeout: 15))
        app.buttons["welcomeStart"].tap()
        app.buttons["benefitsContinue"].tap()
        let email = "ios-\(UUID().uuidString.lowercased())@motio.test"
        let password = "Motio-test-passphrase-2026"
        app.textFields["authEmail"].tap(); app.textFields["authEmail"].typeText(email)
        app.secureTextFields["authPassword"].tap(); app.secureTextFields["authPassword"].typeText(password)
        app.buttons["authSubmit"].tap()
        XCTAssertTrue(app.buttons["vehicleContinue"].waitForExistence(timeout: 20))
        dismissPasswordPrompt(in: app)
        tapWhenReady(app.buttons["vehicleContinue"])
        XCTAssertTrue(app.textFields["vehicleBrand"].waitForExistence(timeout: 5))
        app.textFields["vehicleBrand"].tap(); app.textFields["vehicleBrand"].typeText("Mazda")
        app.textFields["vehicleModel"].tap(); app.textFields["vehicleModel"].typeText("CX-5")
        tapWhenReady(app.buttons["vehicleContinue"])
        app.textFields["vehicleMileage"].tap(); app.textFields["vehicleMileage"].typeText("42350")
        tapWhenReady(app.buttons["vehicleContinue"])
        tapWhenReady(app.buttons["vehicleContinue"])
        tapWhenReady(app.buttons["vehicleContinue"])
        allowNotificationsIfNeeded()
        XCTAssertTrue(app.staticTexts["Mazda CX-5"].waitForExistence(timeout: 15))
        app.terminate(); app.launch()
        XCTAssertTrue(app.staticTexts["Mazda CX-5"].waitForExistence(timeout: 15))
        app.tabBars.buttons["Perfil"].tap(); app.buttons["logout"].tap()
        XCTAssertTrue(app.buttons["welcomeLogin"].waitForExistence(timeout: 15))
        app.buttons["welcomeLogin"].tap()
        app.textFields["authEmail"].tap(); app.textFields["authEmail"].typeText(email)
        app.secureTextFields["authPassword"].tap(); app.secureTextFields["authPassword"].typeText(password)
        app.buttons["authSubmit"].tap()
        XCTAssertTrue(app.staticTexts["Mazda CX-5"].waitForExistence(timeout: 15))
        dismissPasswordPrompt(in: app)
        let screenshot = XCTAttachment(screenshot: app.screenshot())
        screenshot.name = "Garage conectado a PostgreSQL"; screenshot.lifetime = .keepAlways
        add(screenshot)
    }

    private func allowNotificationsIfNeeded() {
        let springboard = XCUIApplication(bundleIdentifier: "com.apple.springboard")
        let allow = springboard.alerts.firstMatch.buttons.matching(NSPredicate(format: "label IN %@", ["Permitir", "Allow"])).firstMatch
        if allow.waitForExistence(timeout: 3) { allow.tap() }
    }

    private func dismissPasswordPrompt(in app: XCUIApplication) {
        let button = app.buttons.matching(NSPredicate(format: "label IN %@", ["Ahora no", "Not Now"])).firstMatch
        if button.waitForExistence(timeout: 2) { button.tap() }
    }

    private func tapWhenReady(_ element: XCUIElement) {
        let ready = XCTNSPredicateExpectation(predicate: NSPredicate(format: "hittable == true"), object: element)
        XCTAssertEqual(XCTWaiter.wait(for: [ready], timeout: 10), .completed)
        element.tap()
    }
}
