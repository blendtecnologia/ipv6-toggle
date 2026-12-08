// SPDX-License-Identifier: GPL-2.0-or-later
import XCTest
@testable import IPv6Core

final class EscapingTests: XCTestCase {
    func testShellQuote() {
        XCTAssertEqual(shellQuote("Wi-Fi"), "'Wi-Fi'")
        XCTAssertEqual(shellQuote("it's"), "'it'\\''s'")
        XCTAssertEqual(shellQuote("a b; rm -rf /"), "'a b; rm -rf /'")
        XCTAssertEqual(shellQuote("$(id) `id` \"x\" \\"), "'$(id) `id` \"x\" \\'")
        XCTAssertEqual(shellQuote(""), "''")
    }

    /// Prova de verdade: o sh devolve exatamente o texto original para nomes hostis.
    func testShellQuoteRoundTripsThroughRealShell() throws {
        let names = ["Wi-Fi", "it's", "a b; echo PWNED", "$(echo PWNED)", "`echo PWNED`", "\"quoted\"", "back\\slash", "ação 日本 🛜", "-setv6off", "*", "a'b'c"]
        for n in names {
            let r = try ProcessRunner().run("/bin/sh", ["-c", "printf %s \(shellQuote(n))"])
            XCTAssertEqual(r.stdout, n, "falhou para \(n)")
        }
    }

    func testValidServiceName() {
        XCTAssertTrue(isValidServiceName("Wi-Fi"))
        XCTAssertTrue(isValidServiceName("Ethernet 'Dock' \"x\" $y"))
        XCTAssertFalse(isValidServiceName(""))
        XCTAssertFalse(isValidServiceName("a\nb"))
        XCTAssertFalse(isValidServiceName("a\u{0}b"))
        XCTAssertFalse(isValidServiceName(String(repeating: "a", count: 256)))
    }

    func testAdminScript() throws {
        let s = try adminShellScript(for: [
            PlannedChange(service: "Wi-Fi", from: .automatic, target: .off),
            PlannedChange(service: "Dock's LAN", from: .linkLocal, target: .off),
            PlannedChange(service: "Wi-Fi", from: .off, target: .linkLocal),
        ])
        XCTAssertEqual(s, "x=0; /usr/sbin/networksetup -setv6off 'Wi-Fi' || x=1; /usr/sbin/networksetup -setv6off 'Dock'\\''s LAN' || x=1; /usr/sbin/networksetup -setv6LinkLocal 'Wi-Fi' || x=1; exit $x")
    }

    func testAdminScriptRejectsBadInput() {
        XCTAssertThrowsError(try adminShellScript(for: [PlannedChange(service: "a\nb", from: .automatic, target: .off)])) {
            XCTAssertEqual($0 as? CommandBuildError, .invalidServiceName("a\nb"))
        }
        XCTAssertThrowsError(try adminShellScript(for: [PlannedChange(service: "x", from: .off, target: .manual)])) {
            XCTAssertEqual($0 as? CommandBuildError, .unsupportedTarget(.manual))
        }
    }

    func testOsascriptArgumentsKeepScriptOutOfAppleScriptSource() {
        let hostile = "x=0; echo \"; do shell script \"rm -rf /\" -- '"
        let args = osascriptArguments(script: hostile)
        // O texto hostil só aparece como argumento (argv), nunca dentro dos "-e".
        let sources = stride(from: 0, to: 6, by: 2).map { args[$0 + 1] }
        XCTAssertTrue(sources.allSatisfy { !$0.contains("rm -rf") })
        XCTAssertEqual(args[6], hostile)
        XCTAssertEqual(args.filter { $0 == "-e" }.count, 3)
    }

    func testCancelDetection() {
        XCTAssertTrue(isUserCancelled(stderr: "execution error: User canceled. (-128)"))
        XCTAssertFalse(isUserCancelled(stderr: "networksetup: permission denied"))
    }
}
