import AppKit
import Combine
import CoreGraphics
import CoreText
import Darwin
import ImageIO
import UniformTypeIdentifiers
import ServiceManagement
import SwiftUI

struct ArtworkSource: Codable, Hashable, Sendable {
    let title: String
    let publisher: String
    let url: URL
}

struct Artwork: Codable, Identifiable, Sendable {
    let id: Int
    let title: String
    let titles: [String: String]?
    let artist: String
    let year: String
    let note: String
    let museum: URL
    let storySource: URL?
    let sources: [ArtworkSource]?
    let notes: [String: String]?
    let artists: [String: String]?
    let years: [String: String]?
    let movement: Movement

    func title(in language: MuseumLanguage) -> String {
        titles?[language.rawValue] ?? title
    }

    func note(in language: MuseumLanguage) -> String { notes?[language.rawValue] ?? note }

    func artist(in language: MuseumLanguage) -> String { artists?[language.rawValue] ?? artist }

    func year(in language: MuseumLanguage) -> String { years?[language.rawValue] ?? year }

    var theme: PeriodTheme { movement.theme }

    var image: URL? { Bundle.main.url(forResource: String(id), withExtension: "jpg") }
    var preview: URL? { Bundle.main.url(forResource: "\(id)-preview", withExtension: "jpg") ?? image }
}

enum WallpaperImage {
    static func render(_ artwork: Artwork, source: URL, size: CGSize, caption: Bool, language: MuseumLanguage = .tr) throws -> Data {
        let width = Int(size.width)
        let height = Int(size.height)
        let space = CGColorSpace(name: CGColorSpace.sRGB)!
        guard width > 0, height > 0,
              let input = CGImageSourceCreateWithURL(source as CFURL, nil),
              let image = CGImageSourceCreateThumbnailAtIndex(input, 0, [
                kCGImageSourceCreateThumbnailFromImageAlways: true,
                kCGImageSourceCreateThumbnailWithTransform: true,
                kCGImageSourceThumbnailMaxPixelSize: max(width, height),
              ] as CFDictionary),
              let context = CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                                      bytesPerRow: 0, space: space, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue) else {
            throw WallpaperError.unavailable
        }
        do {
            let horizontal = size.width / size.height > CGFloat(image.width) / CGFloat(image.height)
            let bounds = CGRect(x: 0, y: 0, width: image.width, height: image.height)
            let near = horizontal ? CGRect(x: 0, y: 0, width: bounds.width * 0.18, height: bounds.height)
                                  : CGRect(x: 0, y: bounds.height * 0.82, width: bounds.width, height: bounds.height * 0.18)
            let far = horizontal ? near.offsetBy(dx: bounds.width * 0.82, dy: 0)
                                 : near.offsetBy(dx: 0, dy: -bounds.height * 0.82)
            let first = edgeColor(image, in: near.integral, space: space)
            let last = edgeColor(image, in: far.integral, space: space)
            context.setFillColor(first)
            context.fill(CGRect(origin: .zero, size: size))
            if let background = CGGradient(colorsSpace: space, colors: [first, last] as CFArray, locations: [0, 1]) {
                context.drawLinearGradient(background, start: .zero,
                                           end: horizontal ? CGPoint(x: size.width, y: 0) : CGPoint(x: 0, y: size.height),
                                           options: [])
            }
        }
        let stage = CGRect(origin: .zero, size: size)
        let scale = min(stage.width / CGFloat(image.width), stage.height / CGFloat(image.height))
        let fitted = CGSize(width: CGFloat(image.width) * scale, height: CGFloat(image.height) * scale)
        context.interpolationQuality = .high
        let picture = CGRect(x: stage.midX - fitted.width / 2, y: stage.midY - fitted.height / 2,
                             width: fitted.width, height: fitted.height)
        context.draw(image, in: picture)

        if caption {
            let theme = artwork.theme
            let right = size.width * 0.958
            let bottom = size.height * 0.056
            let fontSize = max(12, min(size.width, size.height) * 0.025)
            let maxWidth = size.width * 0.70
            draw(artwork.title(in: language), font: theme.fontName, fontSize: fontSize, right: right,
                 y: bottom + fontSize * 1.06, maxWidth: maxWidth, in: context)
            draw("\(artwork.artist(in: language)) · \(artwork.year(in: language))", font: "HelveticaNeue-Medium",
                 fontSize: fontSize * 0.68, right: right, y: bottom, maxWidth: maxWidth, in: context)
        }
        guard let output = context.makeImage() else { throw WallpaperError.unavailable }
        let bytes = NSMutableData()
        guard let destination = CGImageDestinationCreateWithData(bytes, UTType.jpeg.identifier as CFString, 1, nil) else {
            throw WallpaperError.unavailable
        }
        CGImageDestinationAddImage(destination, output, [kCGImageDestinationLossyCompressionQuality: 0.92] as CFDictionary)
        guard CGImageDestinationFinalize(destination) else { throw WallpaperError.unavailable }
        return bytes as Data
    }

    private static func edgeColor(_ image: CGImage, in rect: CGRect, space: CGColorSpace) -> CGColor {
        let neutral = CGColor(red: 0.56, green: 0.51, blue: 0.43, alpha: 1)
        guard let sample = image.cropping(to: rect), let context = CGContext(
            data: nil, width: 12, height: 12, bitsPerComponent: 8, bytesPerRow: 48,
            space: space, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue
        ) else { return neutral }
        context.interpolationQuality = .medium
        context.draw(sample, in: CGRect(x: 0, y: 0, width: 12, height: 12))
        guard let pixels = context.data?.assumingMemoryBound(to: UInt8.self) else { return neutral }
        var sums = [Double](repeating: 0, count: 3)
        for pixel in 0..<144 {
            for channel in 0..<3 { sums[channel] += Double(pixels[pixel * 4 + channel]) }
        }
        let base: [Double] = [0.56, 0.51, 0.43]
        let rgb: [CGFloat] = (0..<3).map { (channel: Int) -> CGFloat in
            let average: Double = sums[channel] / 36_720 // 144 piksel × 255
            return CGFloat(0.82 * average + 0.18 * base[channel])
        }
        return CGColor(red: rgb[0], green: rgb[1], blue: rgb[2], alpha: 1)
    }

    private static func draw(_ text: String, font: String, fontSize: CGFloat, right: CGFloat, y: CGFloat,
                             maxWidth: CGFloat, color: CGColor = CGColor(gray: 1, alpha: 1), in context: CGContext) {
        func line(_ size: CGFloat) -> CTLine {
            CTLineCreateWithAttributedString(NSAttributedString(string: text, attributes: [
                NSAttributedString.Key(kCTFontAttributeName as String): CTFontCreateWithName(font as CFString, size, nil),
                NSAttributedString.Key(kCTForegroundColorAttributeName as String): color,
            ]))
        }
        let original = line(fontSize)
        let measured = CTLineGetTypographicBounds(original, nil, nil, nil)
        let fitted = measured > maxWidth ? line(fontSize * maxWidth / measured) : original
        context.setShadow(offset: CGSize(width: 0, height: -1.5), blur: 5, color: CGColor(gray: 0, alpha: 0.9))
        context.textPosition = CGPoint(x: right - CTLineGetTypographicBounds(fitted, nil, nil, nil), y: y)
        CTLineDraw(fitted, context)
    }
}

actor WallpaperCache {
    func render(_ artwork: Artwork, source: URL, file: URL, size: CGSize, caption: Bool, language: MuseumLanguage = .tr) throws {
        try Task.checkCancellation()
        let manager = FileManager.default
        guard !manager.fileExists(atPath: file.path) else { return }
        try manager.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
        try autoreleasepool {
            try WallpaperImage.render(artwork, source: source, size: size, caption: caption, language: language)
                .write(to: file, options: .atomic)
        }
    }

    /// Removes rendered copies that can be rebuilt from the bundled artwork.
    /// Personal photos, saved originals and unknown files are never touched.
    /// Lock screen copies are never shown by a Space, so they go as soon as they are replaced.
    func prune(in directory: URL, keeping protected: Set<String>, olderThan cutoff: Date) {
        let manager = FileManager.default
        guard let files = try? manager.contentsOfDirectory(
            at: directory, includingPropertiesForKeys: [.contentModificationDateKey]) else { return }
        for file in files {
            let name = file.lastPathComponent
            guard !protected.contains(name),
                  name.range(of: #"^(desktop-v\d+|lock-v\d+(-[a-z]{2})?|caption)-\d+-\d+x\d+\.jpg$"#,
                             options: .regularExpression) != nil,
                  let modified = try? file.resourceValues(forKeys: [.contentModificationDateKey]).contentModificationDate,
                  name.hasPrefix("lock-") || modified < cutoff else { continue }
            try? manager.removeItem(at: file)
        }
    }

    func publish(_ file: URL, to destination: URL) throws {
        try Task.checkCancellation()
        let manager = FileManager.default
        let existing = try? manager.attributesOfItem(atPath: destination.path)[.systemFileNumber] as? NSNumber
        let incoming = try manager.attributesOfItem(atPath: file.path)[.systemFileNumber] as? NSNumber
        if let incoming, existing == incoming { return }
        let staging = destination.deletingLastPathComponent().appending(path: ".written-\(UUID().uuidString).jpg")
        defer { try? manager.removeItem(at: staging) }
        try manager.linkItem(at: file, to: staging)
        if manager.fileExists(atPath: destination.path) {
            _ = try manager.replaceItemAt(destination, withItemAt: staging)
        } else {
            try manager.moveItem(at: staging, to: destination)
        }
    }
}

struct Picture: Codable {
    let url: URL
    let scaling: Int?
    let clipping: Bool?
    let fill: [Double]?
    var backup: URL?

    init(url: URL, options: [NSWorkspace.DesktopImageOptionKey: Any]) {
        self.url = url
        scaling = (options[.imageScaling] as? NSNumber)?.intValue
        clipping = (options[.allowClipping] as? NSNumber)?.boolValue
        if let color = (options[.fillColor] as? NSColor)?.usingColorSpace(.sRGB) {
            fill = [color.redComponent, color.greenComponent, color.blueComponent, color.alphaComponent]
        } else {
            fill = nil
        }
    }

    var restorableURL: URL? {
        if !url.isFileURL || FileManager.default.fileExists(atPath: url.path) { return url }
        if let backup, FileManager.default.fileExists(atPath: backup.path) { return backup }
        return nil
    }

    var options: [NSWorkspace.DesktopImageOptionKey: Any] {
        var result: [NSWorkspace.DesktopImageOptionKey: Any] = [:]
        result[.imageScaling] = scaling
        result[.allowClipping] = clipping
        if let fill, fill.count == 4 {
            result[.fillColor] = NSColor(srgbRed: fill[0], green: fill[1], blue: fill[2], alpha: fill[3])
        }
        return result
    }
}

struct Settings: Codable {
    var automatic = false
    var language: MuseumLanguage?
    var nextChange: Date?
    var active: Int?
    var originals: [String: Picture] = [:]
    var personal: Picture?

    static func nextDate(after date: Date, calendar: Calendar = .current) -> Date {
        calendar.date(byAdding: .day, value: 1, to: date) ?? date.addingTimeInterval(86400)
    }
}

enum WallpaperError: LocalizedError {
    case unavailable
    case cannotSaveOriginal
    case notConfirmed

    var errorDescription: String? {
        switch self {
        case .unavailable: return "Eser veya kullanılabilir ekran bulunamadı."
        case .notConfirmed: return "macOS duvar kâğıdı değişikliğini doğrulamadı. Sistem Ayarları’ndan duvar kâğıdı seçimini kontrol et."
        case .cannotSaveOriginal: return "macOS mevcut duvar kâğıdını okuyamadı. Önceki görseli kaybetmemek için işlem durduruldu."
        }
    }
}

@MainActor
final class Gallery: ObservableObject {
    @Published private(set) var settings = Settings()
    @Published private(set) var works: [Artwork] = []
    @Published var selected: Int?
    @Published var message: String?
    @Published private(set) var login = SMAppService.mainApp.status
    private let workspace = NSWorkspace.shared
    private let directory: URL
    private let cache = WallpaperCache()
    @Published private(set) var isApplying = false
    private var writtenTask: Task<Void, Never>?
    private var desktopRepair: Task<Void, Never>?
    private var subscriptions = Set<AnyCancellable>()
    private var stateReadable = true
    private var rotationTimer: Timer?
    private var retryAfter: Date?
    private var writtenSource: URL?
    @Published private(set) var writtenReady = false

    // Klasörün eski adı bilerek duruyor: önceki sürümün ayarları kaybolmasın.
    init(directory: URL = URL.applicationSupportDirectory.appending(path: "Sanat Masası")) {
        self.directory = directory
        do {
            guard let catalog = Bundle.main.url(forResource: "Catalog", withExtension: "json") else {
                throw WallpaperError.unavailable
            }
            works = try JSONDecoder().decode([Artwork].self, from: Data(contentsOf: catalog))
            let saved = directory.appending(path: "settings.json")
            if FileManager.default.fileExists(atPath: saved.path) {
                settings = try JSONDecoder().decode(Settings.self, from: Data(contentsOf: saved))
                if settings.automatic {
                    let tomorrow = Settings.nextDate(after: .now)
                    if (settings.nextChange ?? .distantFuture) > tomorrow {
                        var updated = settings
                        updated.nextChange = tomorrow
                        try save(updated)
                    }
                }
            }
        } catch {
            stateReadable = false
            message = localizedError(error)
        }
        selected = works.first(where: { $0.id == settings.active })?.id ?? works.first?.id
        workspace.notificationCenter.publisher(for: NSWorkspace.didWakeNotification)
            .receive(on: RunLoop.main)
            .sink { [weak self] _ in self?.checkSchedule() }.store(in: &subscriptions)
        NotificationCenter.default.publisher(for: .NSSystemClockDidChange)
            .receive(on: RunLoop.main)
            .sink { [weak self] _ in self?.checkSchedule() }.store(in: &subscriptions)
        NotificationCenter.default.publisher(for: NSApplication.didChangeScreenParametersNotification)
            .receive(on: RunLoop.main)
            .sink { [weak self] _ in self?.screenConfigurationChanged() }.store(in: &subscriptions)
        workspace.notificationCenter.publisher(for: NSWorkspace.activeSpaceDidChangeNotification)
            .receive(on: RunLoop.main)
            .sink { [weak self] _ in self?.scheduleDesktopRepair() }.store(in: &subscriptions)
        checkSchedule()
        updateCurrentWrittenImage()
        scheduleDesktopRepair()
    }

    var artwork: Artwork? { works.first { $0.id == selected } }

    func move(_ offset: Int) {
        guard !works.isEmpty else { return }
        let index = works.firstIndex { $0.id == selected } ?? 0
        selected = works[(index + offset + works.count) % works.count].id
    }

    func setAutomatic(_ enabled: Bool) {
        do {
            var updated = settings
            updated.automatic = enabled
            updated.nextChange = enabled ? Settings.nextDate(after: .now) : nil
            try save(updated)
            retryAfter = nil
            scheduleRotation()
            if enabled && login == .notRegistered { setLogin(true) }
        } catch { message = localizedError(error) }
    }

    func setLogin(_ enabled: Bool) {
        do {
            if enabled { try SMAppService.mainApp.register() }
            else { try SMAppService.mainApp.unregister() }
        } catch {
            message = "\(language[.loginFailed]) \(error.localizedDescription)"
        }
        updateLogin()
    }

    func updateLogin() { login = SMAppService.mainApp.status }

    var language: MuseumLanguage { settings.language ?? .system() }

    func setLanguage(_ language: MuseumLanguage) {
        do {
            var updated = settings
            updated.language = language
            try save(updated)
            message = nil
            updateCurrentWrittenImage()
        } catch { message = localizedError(error) }
    }

    func applySelected() {
        guard let artwork else { return }
        startApply(artwork, automatic: false)
    }

    func pickPersonalWallpaper(applyImmediately: Bool = true) {
        guard !isApplying else { return }
        let panel = NSOpenPanel()
        panel.title = language[.personal]
        panel.prompt = applyImmediately ? language[.apply] : language[.choose]
        panel.allowedContentTypes = [.jpeg, .png, .heic, .tiff, .webP]
        panel.allowsMultipleSelection = false
        NSApp.activate()
        panel.begin { [weak self] response in
            guard response == .OK, let url = panel.url else { return }
            guard let self, !self.isApplying else { return }
            self.savePersonalWallpaper(url, applyImmediately: applyImmediately)
        }
    }

    private func savePersonalWallpaper(_ source: URL, applyImmediately: Bool) {
        do {
            guard NSImage(contentsOf: source)?.isValid == true else { throw WallpaperError.unavailable }
            try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
            let image = directory.appending(path: "personal-\(UUID().uuidString).\(source.pathExtension)")
            try FileManager.default.copyItem(at: source, to: image)
            var personal = Picture(url: source, options: [
                .imageScaling: NSImageScaling.scaleProportionallyUpOrDown.rawValue, .allowClipping: true
            ])
            personal.backup = image
            var updated = settings
            updated.personal = personal
            try save(updated)
            if applyImmediately { applyPersonalWallpaper(personal) }
            else { message = nil }
        } catch { message = localizedError(error) }
    }

    private func applyPersonalWallpaper(_ personal: Picture) {
        do {
            let screens = NSScreen.screens
            let stored = personal.backup.flatMap { FileManager.default.fileExists(atPath: $0.path) ? $0 : nil }
            guard !screens.isEmpty, let durableImage = stored ?? personal.restorableURL else {
                throw WallpaperError.unavailable
            }
            var updated = settings
            updated.automatic = false
            updated.nextChange = nil
            try save(updated)
            scheduleRotation()
            var applied = 0
            for screen in screens {
                do {
                    try workspace.setDesktopImageURL(durableImage, for: screen, options: personal.options)
                    updated.originals.removeValue(forKey: screenKey(screen))
                    applied += 1
                } catch {
                    continue
                }
            }
            if updated.originals.isEmpty && applied > 0 { updated.active = nil }
            try save(updated)
            if updated.active == nil { updateCurrentWrittenImage() }
            message = applied == screens.count ? nil : language[.personalPartial]
        } catch { message = localizedError(error) }
    }

    private func screenConfigurationChanged() {
        if NSScreen.main != nil {
            retryAfter = nil
            checkSchedule()
        }
        updateCurrentWrittenImage()
        scheduleDesktopRepair()
    }

    private func scheduleDesktopRepair() {
        desktopRepair?.cancel()
        guard !isApplying, settings.active != nil else { return }
        desktopRepair = Task { [weak self] in
            // The wallpaper service resolves the newly visible Space after the notification.
            try? await Task.sleep(for: .milliseconds(300))
            guard let self, !Task.isCancelled else { return }
            await repairManagedDesktop()
        }
    }

    private func isManagedArtwork(_ url: URL) -> Bool {
        guard url.isFileURL,
              url.deletingLastPathComponent().standardizedFileURL.path == directory.standardizedFileURL.path else { return false }
        let stem = url.deletingPathExtension().lastPathComponent
        return stem.hasPrefix("desktop-v") || stem.hasPrefix("lock-v") ||
            stem.hasPrefix("caption-") || Int(stem) != nil
    }

    private func repairManagedDesktop() async {
        guard !isApplying, let id = settings.active,
              let work = works.first(where: { $0.id == id }), let image = work.image else { return }
        for screen in NSScreen.screens {
            guard let current = workspace.desktopImageURL(for: screen), isManagedArtwork(current) else { continue }
            let target = artworkTarget(for: work, screen: screen, caption: false)
            guard current.standardizedFileURL != target.file.standardizedFileURL else { continue }
            do {
                try await cache.render(work, source: image, file: target.file, size: target.size, caption: false)
                try Task.checkCancellation()
                guard !isApplying, settings.active == id,
                      let connected = NSScreen.screens.first(where: { screenKey($0) == screenKey(screen) }),
                      let stillCurrent = workspace.desktopImageURL(for: connected),
                      stillCurrent.standardizedFileURL == current.standardizedFileURL else { continue }
                try workspace.setDesktopImageURL(target.file, for: connected, options: Self.artworkOptions)
            } catch is CancellationError {
                return
            } catch {
                message = localizedError(error)
            }
        }
    }

    private func scheduleRotation() {
        rotationTimer?.invalidate()
        rotationTimer = nil
        guard !isApplying, stateReadable, settings.automatic, let due = settings.nextChange,
              !works.isEmpty else { return }
        let fireDate = max(due, retryAfter ?? .distantPast)
        let timer = Timer(fire: fireDate, interval: 0, repeats: false) { [weak self] _ in
            Task { @MainActor in self?.checkSchedule() }
        }
        timer.tolerance = 30
        RunLoop.main.add(timer, forMode: .common)
        rotationTimer = timer
    }

    private func checkSchedule() {
        defer { scheduleRotation() }
        guard !isApplying, stateReadable, settings.automatic, let due = settings.nextChange, due <= .now,
              (retryAfter ?? .distantPast) <= .now, !works.isEmpty else { return }
        let index = works.firstIndex { $0.id == settings.active } ?? -1
        startApply(works[(index + 1) % works.count], automatic: true)
    }

    private func startApply(_ artwork: Artwork, automatic: Bool) {
        guard !isApplying else { return }
        desktopRepair?.cancel()
        isApplying = true
        message = nil
        Task { [weak self] in
            guard let self else { return }
            defer {
                isApplying = false
                scheduleRotation()
            }
            do {
                try await apply(artwork)
            } catch {
                if automatic { retryAfter = .now.addingTimeInterval(30 * 60) }
                message = localizedError(error)
            }
        }
    }

    private func apply(_ artwork: Artwork) async throws {
        guard stateReadable, let image = artwork.image else { throw WallpaperError.unavailable }
        let screens = NSScreen.screens
        guard !screens.isEmpty else { throw WallpaperError.unavailable }
        var targets: [(String, URL)] = []
        for screen in screens {
            let target = artworkTarget(for: artwork, screen: screen, caption: false)
            try await cache.render(artwork, source: image, file: target.file, size: target.size, caption: false)
            targets.append((screenKey(screen), target.file))
        }
        let connected = Dictionary(NSScreen.screens.map { (screenKey($0), $0) }, uniquingKeysWith: { first, _ in first })
        var updated = settings
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        for (key, _) in targets {
            guard let screen = connected[key] else { continue }
            if updated.originals[key] == nil {
                guard let url = workspace.desktopImageURL(for: screen) else { continue }
                var original = Picture(url: url, options: workspace.desktopImageOptions(for: screen) ?? [:])
                if url.isFileURL && ["jpg", "jpeg", "png", "heic", "tiff", "webp"].contains(url.pathExtension.lowercased()) {
                    let backup = directory.appending(path: "original-\(UUID().uuidString).\(url.pathExtension)")
                    if (try? FileManager.default.copyItem(at: url, to: backup)) != nil {
                        original.backup = backup
                    }
                }
                updated.originals[key] = original
            }
        }
        // Persist restore information before changing any screen.
        try save(updated)
        let confirmed = try await applyAndVerify(targets)
        guard !confirmed.isEmpty else { throw WallpaperError.notConfirmed }
        updated = settings
        updated.active = artwork.id
        if updated.automatic { updated.nextChange = Settings.nextDate(after: .now) }
        try save(updated)
        retryAfter = nil
        selected = artwork.id
        message = language[confirmed.count == targets.count ? .applied : .partial]
        updateCurrentWrittenImage()
    }

    private func artworkTarget(for artwork: Artwork, screen: NSScreen, caption: Bool) -> (file: URL, size: CGSize) {
        let backing = screen.convertRectToBacking(screen.frame).size
        let scale = min(1, 6144 / max(1, backing.width, backing.height))
        let pixels = CGSize(width: (backing.width * scale).rounded(), height: (backing.height * scale).rounded())
        let stem = "\(artwork.id)-\(Int(pixels.width))x\(Int(pixels.height)).jpg"
        let file = directory.appending(path: caption ? "lock-v9-\(language.rawValue)-\(stem)" : "desktop-v3-\(stem)")
        return (file, pixels)
    }

    private var lockFolder: URL {
        directory.appending(path: "Kilit Ekranı", directoryHint: .isDirectory)
    }

    private var writtenImage: URL {
        lockFolder.appending(path: "Etkin Eser.jpg")
    }

    private func updateCurrentWrittenImage() {
        guard let id = settings.active, let work = works.first(where: { $0.id == id }),
              let image = work.image, let screen = NSScreen.screens.first else {
            writtenTask?.cancel()
            writtenTask = nil
            writtenSource = nil
            writtenReady = false
            return
        }
        let titleLanguage = language
        let target = artworkTarget(for: work, screen: screen, caption: true)
        guard writtenSource != target.file || (writtenTask == nil && !FileManager.default.fileExists(atPath: writtenImage.path)) else { return }
        writtenTask?.cancel()
        writtenSource = target.file
        writtenReady = false
        writtenTask = Task { [weak self] in
            guard let self else { return }
            do {
                try await cache.render(work, source: image, file: target.file, size: target.size, caption: true, language: titleLanguage)
                try Task.checkCancellation()
                try FileManager.default.createDirectory(at: lockFolder, withIntermediateDirectories: true)
                try await cache.publish(target.file, to: writtenImage)
                try Task.checkCancellation()
                writtenReady = true
                await pruneCache()
            } catch is CancellationError {
                return
            } catch {
                guard !Task.isCancelled else { return }
                writtenSource = nil
                message = "\(language[.lockFailed]) \(error.localizedDescription)"
            }
            writtenTask = nil
        }
    }

    private func pruneCache() async {
        var protected = Set<String>()
        for picture in Array(settings.originals.values) + [settings.personal].compactMap({ $0 }) {
            protected.insert(picture.url.lastPathComponent)
            if let backup = picture.backup { protected.insert(backup.lastPathComponent) }
        }
        for screen in NSScreen.screens {
            if let current = workspace.desktopImageURL(for: screen) { protected.insert(current.lastPathComponent) }
            if let work = works.first(where: { $0.id == settings.active }) {
                for caption in [false, true] {
                    protected.insert(artworkTarget(for: work, screen: screen, caption: caption).file.lastPathComponent)
                }
            }
        }
        // Spaces that have not been visited recently may still show an older rendering.
        await cache.prune(in: directory, keeping: protected, olderThan: .now.addingTimeInterval(-14 * 86400))
    }

    func revealLockFolder() {
        guard writtenReady else { return }
        workspace.activateFileViewerSelecting([lockFolder])
    }

    func openWallpaperSettings() {
        if let url = URL(string: "x-apple.systempreferences:com.apple.Wallpaper-Settings.extension") {
            workspace.open(url)
        }
    }

    private static let artworkOptions: [NSWorkspace.DesktopImageOptionKey: Any] = [
        .imageScaling: NSImageScaling.scaleProportionallyUpOrDown.rawValue,
        .allowClipping: false
    ]

    private func applyAndVerify(_ targets: [(String, URL)]) async throws -> Set<String> {
        var confirmed = Set<String>()
        for delay in [180, 350, 650] {
            let screens = Dictionary(NSScreen.screens.map { (screenKey($0), $0) }, uniquingKeysWith: { first, _ in first })
            for (key, file) in targets where !confirmed.contains(key) {
                guard let screen = screens[key] else { continue }
                try? workspace.setDesktopImageURL(file, for: screen, options: Self.artworkOptions)
            }
            try await Task.sleep(for: .milliseconds(delay))
            for screen in NSScreen.screens {
                let key = screenKey(screen)
                guard let target = targets.first(where: { $0.0 == key })?.1,
                      let actual = workspace.desktopImageURL(for: screen) else { continue }
                if actual.resolvingSymlinksInPath().standardizedFileURL == target.resolvingSymlinksInPath().standardizedFileURL {
                    confirmed.insert(key)
                }
            }
            if confirmed.count == targets.count { break }
        }
        return confirmed
    }

    private func localizedError(_ error: Error) -> String {
        switch error as? WallpaperError {
        case .unavailable: return language[.unavailable]
        case .cannotSaveOriginal: return language[.settingsFailed]
        case .notConfirmed: return language[.notConfirmed]
        case nil: return error.localizedDescription
        }
    }

    private func save(_ updated: Settings) throws {
        guard stateReadable else { throw WallpaperError.cannotSaveOriginal }
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        try JSONEncoder().encode(updated).write(to: directory.appending(path: "settings.json"), options: .atomic)
        settings = updated
    }

    private func screenKey(_ screen: NSScreen) -> String {
        guard let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber else {
            return screen.localizedName
        }
        let display = CGDirectDisplayID(number.uint32Value)
        if let uuid = CGDisplayCreateUUIDFromDisplayID(display)?.takeRetainedValue(),
           let string = CFUUIDCreateString(nil, uuid) {
            return string as String
        }
        return number.stringValue
    }
}

@main
struct WallseumApp: App {
    @StateObject private var gallery = Gallery()
    private let instanceLock: Int32

    init() {
        let directory = URL.applicationSupportDirectory.appending(path: "Sanat Masası")
        try? FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        instanceLock = open(directory.appending(path: ".running").path, O_CREAT | O_RDWR, S_IRUSR | S_IWUSR)
        if instanceLock >= 0, flock(instanceLock, LOCK_EX | LOCK_NB) == -1, errno == EWOULDBLOCK {
            exit(EXIT_SUCCESS)
        }
    }

    var body: some Scene {
        MenuBarExtra("Wallseum", systemImage: "photo.artframe") {
            MuseumWindow(gallery: gallery)
                .frame(width: min(755, (NSScreen.main?.visibleFrame.width ?? 900) - 36),
                       height: min(480, (NSScreen.main?.visibleFrame.height ?? 650) - 30))
        }
        .menuBarExtraStyle(.window)
    }
}

@MainActor
enum GalleryThumbnail {
    private static let cache: NSCache<NSURL, NSImage> = {
        let cache = NSCache<NSURL, NSImage>()
        cache.totalCostLimit = 12 * 1024 * 1024
        return cache
    }()

    static func load(_ url: URL, maxPixels: Int = 740) -> NSImage? {
        let key = url.appending(queryItems: [URLQueryItem(name: "px", value: String(maxPixels))]) as NSURL
        if let image = cache.object(forKey: key) { return image }
        guard let source = CGImageSourceCreateWithURL(url as CFURL, nil),
              let thumbnail = CGImageSourceCreateThumbnailAtIndex(source, 0, [
                  kCGImageSourceCreateThumbnailFromImageAlways: true,
                  kCGImageSourceCreateThumbnailWithTransform: true,
                  kCGImageSourceThumbnailMaxPixelSize: maxPixels
              ] as CFDictionary) else { return nil }
        let image = NSImage(cgImage: thumbnail, size: .zero)
        cache.setObject(image, forKey: key, cost: thumbnail.bytesPerRow * thumbnail.height)
        return image
    }
}

