// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
// App de barra de menus em AppKit: NSStatusItem + NSMenu nativo. A primeira linha do menu é uma view própria
// (como o menu de Wi-Fi do macOS): "IPv6" e a explicação à esquerda, um NSSwitch à direita.
// Os textos ficam em IPv6Core/UIText.swift; a regra do interruptor, em IPv6Core/SwitchModel.swift.
#if canImport(AppKit)
import AppKit
import ServiceManagement
import IPv6Core

@main
enum IPv6ToggleMain {
    @MainActor
    static func main() {
        let app = NSApplication.shared
        let delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.accessory)   // sem ícone no Dock (também LSUIElement no Info.plist)
        withExtendedLifetime(delegate) { app.run() }
    }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let controller = IPv6Controller()
    private var statusItem: NSStatusItem!
    private let menu = NSMenu()
    private let header = SwitchHeaderView()
    private let headerItem = NSMenuItem()

    private var overall: OverallState = .unknown
    private var snapshot = Snapshot(states: [])
    private var switchModel = SwitchModel()
    private var refreshing = false
    /// Mensagem em português simples (cancelamento, erro).
    private var message: String?
    /// Erro cru, só para "Detalhes técnicos".
    private var lastError: String?
    private var timer: Timer?

    func applicationDidFinishLaunching(_ notification: Notification) {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        menu.autoenablesItems = false
        menu.delegate = self
        header.onUserToggle = { [weak self] on in self?.userToggled(on) }
        headerItem.view = header
        menu.addItem(headerItem)   // fica sempre: o interruptor não é recriado com o menu aberto
        statusItem.menu = menu

        render()
        refresh()
        // .common: a leitura periódica continua mesmo com o menu aberto
        let t = Timer(timeInterval: 30, repeats: true) { [weak self] _ in
            Task { @MainActor in self?.refresh() }
        }
        RunLoop.main.add(t, forMode: .common)
        timer = t
        NSWorkspace.shared.notificationCenter.addObserver(
            forName: NSWorkspace.didWakeNotification, object: nil, queue: .main
        ) { [weak self] _ in
            Task { @MainActor in self?.refresh() }
        }
    }

    // MARK: NSMenuDelegate

    func menuWillOpen(_ menu: NSMenu) {
        guard menu === self.menu else { return }
        refresh()
    }

    // MARK: estado

    private func refresh() {
        guard !refreshing, !switchModel.busy else { return }
        refreshing = true
        let controller = self.controller
        Task.detached {
            let result = Result { try controller.snapshot() }
            await MainActor.run { [weak self] in
                guard let self else { return }
                self.refreshing = false
                switch result {
                case .success(let snap):
                    self.snapshot = snap
                    self.overall = snap.overall
                    self.lastError = nil
                case .failure(let error):
                    self.overall = .unknown
                    self.lastError = String(describing: error)
                }
                self.switchModel.sync(to: self.overall)
                self.render()
            }
        }
    }

    /// Só chamado por um clique do usuário no NSSwitch (mudar `state` pelo código não envia ação).
    private func userToggled(_ on: Bool) {
        guard let enable = switchModel.userToggled(to: on) else {
            render()   // ignorado: devolve o interruptor à posição do modelo
            return
        }
        message = nil
        render()
        let controller = self.controller
        Task.detached {
            let result = Result { try controller.set(enabled: enable) }
            let fresh = Result { try controller.snapshot() }
            await MainActor.run { [weak self] in
                guard let self else { return }
                var cancelled = false
                switch result {
                case .success(.cancelled):
                    cancelled = true
                    self.message = UIText.cancelled
                case .success:
                    self.lastError = nil
                case .failure(let error as ControllerError) where error == .noServices:
                    self.message = UIText.noServices
                case .failure(let error):
                    self.lastError = String(describing: error)
                    self.message = UIText.errorMessage(turningOn: enable)
                }
                var freshOverall: OverallState?
                if case .success(let snap) = fresh {
                    self.snapshot = snap
                    self.overall = snap.overall
                    freshOverall = snap.overall
                }
                self.switchModel.finished(cancelled: cancelled, overall: freshOverall)
                self.render()
            }
        }
    }

    // MARK: desenho

    private func render() {
        statusItem.button?.image = MenuBarIcon.image(overall)
        statusItem.button?.setAccessibilityLabel(UIText.accessibilityLabel(overall))

        header.update(isOn: switchModel.isOn, busy: switchModel.busy,
                      explanation: switchModel.busy ? UIText.busy : UIText.explanation(overall),
                      hint: switchModel.busy ? nil : UIText.switchHint(overall))

        while menu.items.count > 1 { menu.removeItem(at: 1) }
        if let message { menu.addItem(Self.label(message)) }

        // 2) suas redes
        menu.addItem(.separator())
        menu.addItem(Self.sectionTitle(UIText.networksTitle))
        let rows = UIText.networkRows(snapshot)
        if rows.isEmpty {
            menu.addItem(Self.label(UIText.noNetworks))
        } else {
            for r in rows { menu.addItem(Self.label(r)) }
        }

        // 3) detalhes técnicos (submenu)
        menu.addItem(.separator())
        let details = NSMenuItem(title: UIText.detailsTitle, action: nil, keyEquivalent: "")
        let sub = NSMenu()
        sub.autoenablesItems = false
        for line in UIText.technicalLines(snapshot, overall: overall, lastError: lastError) {
            sub.addItem(Self.label(line, font: .monospacedSystemFont(ofSize: NSFont.smallSystemFontSize, weight: .regular)))
        }
        sub.addItem(.separator())
        sub.addItem(Self.action(UIText.refresh, #selector(refreshClicked), target: self, enabled: !switchModel.busy))
        sub.addItem(.separator())
        let version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String
        sub.addItem(Self.action(UIText.versionLine(version), #selector(openSite), target: self))
        sub.addItem(Self.action(UIText.authorLine, #selector(openSite), target: self))
        details.submenu = sub
        menu.addItem(details)

        // 4) opções
        menu.addItem(.separator())
        let login = Self.action(UIText.launchAtLogin, #selector(toggleLaunchAtLogin), target: self)
        login.state = SMAppService.mainApp.status == .enabled ? .on : .off
        menu.addItem(login)
        menu.addItem(Self.action(UIText.quit, #selector(quit), target: self, key: "q"))
    }

    private static func label(_ text: String, font: NSFont? = nil) -> NSMenuItem {
        let item = NSMenuItem(title: text, action: nil, keyEquivalent: "")
        item.isEnabled = false
        if let font { item.attributedTitle = NSAttributedString(string: text, attributes: [.font: font]) }
        return item
    }

    private static func sectionTitle(_ text: String) -> NSMenuItem {
        if #available(macOS 14.0, *) { return NSMenuItem.sectionHeader(title: text) }
        return label(text, font: .boldSystemFont(ofSize: NSFont.smallSystemFontSize))
    }

    private static func action(_ title: String, _ selector: Selector, target: AnyObject,
                               enabled: Bool = true, key: String = "") -> NSMenuItem {
        let item = NSMenuItem(title: title, action: selector, keyEquivalent: key)
        item.target = target
        item.isEnabled = enabled
        return item
    }

    // MARK: ações do menu

    @objc private func refreshClicked() { refresh() }

    @objc private func openSite() { NSWorkspace.shared.open(UIText.authorURL) }

    @objc private func toggleLaunchAtLogin() {
        do {
            if SMAppService.mainApp.status == .enabled { try SMAppService.mainApp.unregister() }
            else { try SMAppService.mainApp.register() }
            lastError = nil
        } catch {
            lastError = "abrir no login: \(error.localizedDescription)"
            message = "Não foi possível mudar a opção \"Abrir no login\". Veja os detalhes técnicos."
        }
        render()
    }

    @objc private func quit() { NSApplication.shared.terminate(nil) }
}

/// Primeira linha do menu, no estilo do menu de Wi-Fi: "IPv6" em negrito e a explicação em cinza à esquerda,
/// NSSwitch à direita. Só um clique do usuário chama `onUserToggle`; `update` muda a posição sem ação.
final class SwitchHeaderView: NSView {
    var onUserToggle: ((Bool) -> Void)?

    private let title = NSTextField(labelWithString: UIText.switchLabel)
    private let detail = NSTextField(wrappingLabelWithString: "")
    private let toggle = NSSwitch()
    private static let width: CGFloat = 300
    private static let inset: CGFloat = 14

    init() {
        super.init(frame: NSRect(x: 0, y: 0, width: Self.width, height: 44))
        autoresizingMask = [.width]
        title.font = .boldSystemFont(ofSize: NSFont.systemFontSize)
        detail.font = .systemFont(ofSize: NSFont.smallSystemFontSize)
        detail.textColor = .secondaryLabelColor
        detail.isSelectable = false
        toggle.controlSize = .small
        toggle.target = self
        toggle.action = #selector(switchClicked)
        toggle.setAccessibilityLabel(UIText.switchLabel)
        addSubview(title)
        addSubview(detail)
        addSubview(toggle)
    }

    required init?(coder: NSCoder) { fatalError("init(coder:) não usado") }

    func update(isOn: Bool, busy: Bool, explanation: String, hint: String?) {
        toggle.state = isOn ? .on : .off        // programático: NSSwitch não envia ação
        toggle.isEnabled = !busy
        detail.stringValue = hint.map { "\(explanation)\n\($0)" } ?? explanation
        layoutRows()
    }

    override func resizeSubviews(withOldSize oldSize: NSSize) {
        super.resizeSubviews(withOldSize: oldSize)
        layoutRows()
    }

    private func layoutRows() {
        let w = max(bounds.width, Self.width), inset = Self.inset
        toggle.sizeToFit()
        let sw = toggle.frame.size
        let textW = w - inset * 2 - sw.width - 10
        title.sizeToFit()
        let detailW = w - inset * 2   // a explicação usa a largura toda, sob o título e o interruptor
        detail.preferredMaxLayoutWidth = detailW
        let detailH = ceil(detail.fittingSize.height)
        let titleH = ceil(title.frame.height)
        let h = 6 + titleH + 1 + detailH + 6
        if frame.size != NSSize(width: w, height: h) { setFrameSize(NSSize(width: w, height: h)) }
        // coordenadas do AppKit: y cresce para cima
        title.frame = NSRect(x: inset, y: h - 6 - titleH, width: textW, height: titleH)
        detail.frame = NSRect(x: inset, y: 6, width: detailW, height: detailH)
        // interruptor alinhado à direita, centrado na linha do título (como no menu de Wi-Fi)
        toggle.frame = NSRect(x: w - inset - sw.width, y: h - 6 - titleH + (titleH - sw.height) / 2,
                              width: sw.width, height: sw.height)
    }

    @objc private func switchClicked() {
        onUserToggle?(toggle.state == .on)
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

#else
// Linux (CI/desenvolvimento): o app de barra de menus só existe no macOS.
@main
struct IPv6ToggleStub {
    static func main() {
        print("IPv6 Toggle (macOS): este executável só funciona no macOS 13+. Use `swift test` para a lógica.")
    }
}
#endif
