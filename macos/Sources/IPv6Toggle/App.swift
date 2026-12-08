// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
// Os textos ficam em IPv6Core/UIText.swift (mesmo vocabulário do Linux e do Windows).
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
            // Só o ícone "IP / v6", sem texto (mesmo desenho do Linux e do Windows).
            Image(nsImage: MenuBarIcon.image(model.overall))
                .accessibilityLabel(UIText.accessibilityLabel(model.overall))
        }
        .menuBarExtraStyle(.menu)
    }
}

/// Desenha o ícone colorido da barra a partir de IPv6Core/IconGeometry (gerado por tools/icon/make_icons.py):
/// verde = ligado, cinza com risco vermelho = desligado, âmbar = parcial, cinza claro com "?" = desconhecido.
@MainActor
enum MenuBarIcon {
    private static var cache: [String: NSImage] = [:]

    static func image(_ state: OverallState) -> NSImage {
        let key = String(describing: state)
        if let cached = cache[key] { return cached }
        let style = IconGeometry.style(state)
        let side: CGFloat = 18   // pontos; a barra de menus tem 22 pt de altura
        let image = NSImage(size: NSSize(width: side, height: side), flipped: true) { rect in
            let k = rect.width / CGFloat(IconGeometry.size)
            func pt(_ p: IconPoint) -> NSPoint { NSPoint(x: CGFloat(p.x) * k, y: CGFloat(p.y) * k) }

            let radius = CGFloat(IconGeometry.cornerRadius) * k
            color(style.fill).setFill()
            NSBezierPath(roundedRect: rect, xRadius: radius, yRadius: radius).fill()

            // texto já em contornos, preenchido par-ímpar para os furos do "P" e do "6"
            let glyphs = NSBezierPath()
            glyphs.windingRule = .evenOdd
            for contour in IconGeometry.contours(style.glyph) {
                guard let first = contour.first else { continue }
                glyphs.move(to: pt(first))
                for p in contour.dropFirst() { glyphs.line(to: pt(p)) }
                glyphs.close()
            }
            color(IconGeometry.text).setFill()
            glyphs.fill()

            if style.slash {
                for (c, w) in [(IconGeometry.slashHaloColor, IconGeometry.slashHaloWidth),
                               (IconGeometry.slashColor, IconGeometry.slashWidth)] {
                    let line = NSBezierPath()
                    line.move(to: pt(IconGeometry.slashFrom))
                    line.line(to: pt(IconGeometry.slashTo))
                    line.lineWidth = CGFloat(w) * k
                    line.lineCapStyle = .round
                    color(c).setStroke()
                    line.stroke()
                }
            }
            return true
        }
        image.isTemplate = false   // colorido: não deixar o macOS pintar de preto/branco
        image.accessibilityDescription = UIText.accessibilityLabel(state)
        cache[key] = image
        return image
    }

    nonisolated private static func color(_ c: RGB) -> NSColor {
        NSColor(srgbRed: CGFloat(c.r) / 255, green: CGFloat(c.g) / 255, blue: CGFloat(c.b) / 255, alpha: 1)
    }
}

struct MenuContent: View {
    @ObservedObject var model: ToggleModel

    var body: some View {
        // 1) interruptor + explicação
        Toggle(UIText.switchLabel, isOn: Binding(
            get: { UIText.switchIsOn(model.overall) },
            set: { model.set(enabled: $0) }
        ))
        .disabled(model.busy)
        Text(model.busy ? UIText.busy : UIText.explanation(model.overall))
        if let message = model.message {
            Text(message)
        }

        // 2) suas redes
        Divider()
        Section(UIText.networksTitle) {
            let rows = UIText.networkRows(model.snapshot)
            if rows.isEmpty {
                Text(UIText.noNetworks)
            } else {
                ForEach(rows, id: \.self) { Text($0) }
            }
        }

        // 3) detalhes técnicos (submenu)
        Divider()
        Menu(UIText.detailsTitle) {
            ForEach(UIText.technicalLines(model.snapshot, overall: model.overall, lastError: model.lastError), id: \.self) {
                Text($0)
            }
            Divider()
            Button(UIText.refresh) { model.refresh() }
                .disabled(model.busy)
            // versão (do bundle) e autor: abrem o site da Blend Tecnologia
            Divider()
            Button(UIText.versionLine(Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String)) {
                NSWorkspace.shared.open(UIText.authorURL)
            }
            Button(UIText.authorLine) { NSWorkspace.shared.open(UIText.authorURL) }
        }

        Divider()
        Toggle(UIText.launchAtLogin, isOn: Binding(
            get: { model.launchAtLogin },
            set: { model.setLaunchAtLogin($0) }
        ))
        Button(UIText.quit) { NSApplication.shared.terminate(nil) }
    }
}

@MainActor
final class ToggleModel: ObservableObject {
    @Published var overall: OverallState = .unknown
    @Published var snapshot = Snapshot(states: [])
    @Published var busy = false
    /// Mensagem em português simples para o usuário (erro, cancelamento).
    @Published var message: String?
    /// Erro cru, só para "Detalhes técnicos".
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
                    self.overall = .unknown
                    self.lastError = String(describing: error)
                }
            }
        }
    }

    func set(enabled: Bool) {
        guard !busy else { return }
        busy = true
        message = nil
        let controller = self.controller
        Task.detached {
            let result = Result { try controller.set(enabled: enabled) }
            let fresh = Result { try controller.snapshot() }
            await MainActor.run { [weak self] in
                guard let self else { return }
                self.busy = false
                if case .success(let snap) = fresh {
                    self.snapshot = snap
                    self.overall = snap.overall
                }
                switch result {
                case .success(.cancelled):
                    self.message = UIText.cancelled
                case .success:
                    self.lastError = nil
                case .failure(let error as ControllerError) where error == .noServices:
                    self.message = UIText.noServices
                case .failure(let error):
                    self.lastError = String(describing: error)
                    self.message = UIText.errorMessage(turningOn: enabled)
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
            message = "Não foi possível mudar a opção \"Abrir no login\". Veja os detalhes técnicos."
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
