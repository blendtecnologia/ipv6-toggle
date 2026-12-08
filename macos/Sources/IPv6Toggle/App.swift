// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Silva / Blend Tecnologia
#if canImport(SwiftUI) && canImport(AppKit)
import SwiftUI
import AppKit
import ServiceManagement
import IPv6Core

@main
struct IPv6ToggleApp: App {
    @StateObject private var model = ToggleModel()

    var body: some Scene {
        MenuBarExtra {
            MenuContent(model: model)
        } label: {
            HStack(spacing: 2) {
                Image(systemName: model.symbolName)
                Text(model.barText)
            }
        }
        .menuBarExtraStyle(.menu)
    }
}

struct MenuContent: View {
    @ObservedObject var model: ToggleModel

    var body: some View {
        Text(model.headline)
        ForEach(model.detailLines, id: \.self) { line in
            Text(line)
        }
        if let error = model.lastError {
            Text("Erro: \(error)")
        }
        Divider()
        Button(model.overall == .disabled ? "Ligar IPv6" : "Desligar IPv6") { model.toggle() }
            .disabled(model.busy)
        Button("Atualizar") { model.refresh() }
            .disabled(model.busy)
        Toggle("Abrir no login", isOn: Binding(
            get: { model.launchAtLogin },
            set: { model.setLaunchAtLogin($0) }
        ))
        Divider()
        Button("Sair") { NSApplication.shared.terminate(nil) }
    }
}

@MainActor
final class ToggleModel: ObservableObject {
    @Published var overall: OverallState = .unknown
    @Published var snapshot = Snapshot(states: [])
    @Published var busy = false
    @Published var lastError: String?
    @Published var launchAtLogin = (SMAppService.mainApp.status == .enabled)

    private let controller = IPv6Controller()
    private var timer: Timer?

    init() {
        refresh()
        timer = Timer.scheduledTimer(withTimeInterval: 30, repeats: true) { [weak self] _ in
            Task { @MainActor in self?.refresh() }
        }
        NSWorkspace.shared.notificationCenter.addObserver(
            forName: NSWorkspace.didWakeNotification, object: nil, queue: .main
        ) { [weak self] _ in
            Task { @MainActor in self?.refresh() }
        }
    }

    var symbolName: String {
        switch overall {
        case .enabled: return "network"
        case .disabled: return "network.slash"
        case .mixed: return "exclamationmark.triangle"
        case .unknown: return "questionmark.circle"
        }
    }

    var barText: String {
        switch overall {
        case .enabled: return "v6"
        case .disabled: return "v6 off"
        case .mixed: return "v6 ?"
        case .unknown: return "v6 ?"
        }
    }

    var headline: String {
        switch overall {
        case .enabled: return "IPv6 ligado"
        case .disabled: return "IPv6 desligado"
        case .mixed: return "IPv6 parcialmente ligado"
        case .unknown: return "IPv6: estado desconhecido"
        }
    }

    var detailLines: [String] {
        var lines = snapshot.managed.map { "\($0.service.name): \($0.method?.displayName ?? "?")" }
        for s in snapshot.skipped {
            lines.append("\(s.service.name): \(s.method?.displayName ?? "?") (não alterado)")
        }
        return lines
    }

    func refresh() {
        guard !busy else { return }
        let controller = self.controller
        Task.detached {
            let result = Result { try controller.snapshot() }
            await MainActor.run { [weak self] in
                guard let self else { return }
                switch result {
                case .success(let snap):
                    self.snapshot = snap
                    self.overall = snap.overall
                    self.lastError = nil
                case .failure(let error):
                    self.lastError = String(describing: error)
                }
            }
        }
    }

    func toggle() {
        guard !busy else { return }
        busy = true
        let controller = self.controller
        Task.detached {
            let result = Result { try controller.toggle() }
            let fresh = Result { try controller.snapshot() }
            await MainActor.run { [weak self] in
                guard let self else { return }
                self.busy = false
                if case .success(let snap) = fresh {
                    self.snapshot = snap
                    self.overall = snap.overall
                }
                switch result {
                case .success: self.lastError = nil
                case .failure(let error): self.lastError = String(describing: error)
                }
            }
        }
    }

    func setLaunchAtLogin(_ on: Bool) {
        do {
            if on { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() }
            lastError = nil
        } catch {
            lastError = "abrir no login: \(error.localizedDescription)"
        }
        launchAtLogin = (SMAppService.mainApp.status == .enabled)
    }
}

#else
// Linux (CI/desenvolvimento): o app de barra de menus só existe no macOS.
@main
struct IPv6ToggleStub {
    static func main() {
        print("IPv6 Toggle (macOS): este executável só funciona no macOS 13+. Use `swift test` para a lógica.")
    }
}
#endif
