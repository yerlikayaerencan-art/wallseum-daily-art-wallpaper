import AppKit
import ServiceManagement
import SwiftUI

private struct MuseumPalette {
    let base: Color
    let paper: Color
    let gold: Color
    let action: Color
    let heading: String
    let scriptHeading: String?
    let style: Movement

    init(_ style: Movement) {
        self.style = style
        let theme = style.theme
        let values: (UInt32, UInt32, UInt32, UInt32, String)
        switch style {
        case .ottoman: values = (0x173D43, 0xEBD0A6, 0xD6AA67, 0x782A25, "Baskerville-Italic")
        case .persian: values = (0x162C63, 0xF2DFBF, 0xDFA746, 0x263D77, "Cochin-Italic")
        case .japanese: values = (0x173744, 0xEED6AE, 0xBD9460, 0xA23521, "HiraMinProN-W3")
        case .chinese: values = (0x5C6251, 0xF1DFC2, 0xA58050, 0x993926, "STSongti-SC-Regular")
        case .artDeco: values = (0x191713, 0xEDDBBC, 0xDEB469, 0x302415, "Futura-Medium")
        case .renaissance: values = (0x655343, 0xF0DEC6, 0xBA905F, 0x5C4933, theme.fontName)
        case .baroque: values = (0x311815, 0xEDCE9C, 0xD3A352, 0x631F1D, theme.fontName)
        case .impressionism: values = (0x506779, 0xF3DDC7, 0xCF9A59, 0x374D4A, "Baskerville-Italic")
        case .artNouveau: values = (0x333D2B, 0xEBD2A4, 0xD6A564, 0x465238, theme.fontName)
        default: values = (theme.ground, 0xEFDBC2, theme.highlight, theme.ground, theme.fontName)
        }
        base = Color(nsColor: theme.color(values.0))
        paper = Color(nsColor: theme.color(values.1))
        gold = Color(nsColor: theme.color(values.2))
        action = Color(nsColor: theme.color(values.3))
        if style == .chinese || style == .japanese {
            scriptHeading = NSFont(name: values.4, size: 22)?.fontName
            heading = style == .chinese ? "Palatino-Italic".turkishFont(fallback: "Palatino-Roman")
                : "Baskerville".turkishFont(fallback: "Georgia")
        } else {
            scriptHeading = nil
            heading = values.4.turkishFont(fallback: theme.fontName)
        }
    }

    var ink: Color { Color(red: 0.16, green: 0.11, blue: 0.075) }
    var lightRail: Bool { style == .chinese }

    var motif: String? {
        switch style {
        case .ottoman: return "ottoman"
        case .persian: return "persian"
        case .japanese: return "japanese"
        case .chinese: return "chinese"
        case .artDeco: return "deco"
        case .impressionism: return "impression"
        default: return nil
        }
    }
}

struct MuseumWindow: View {
    @ObservedObject var gallery: Gallery
    @State private var page = Page.explore
    @State private var query = ""
    @State private var period: Movement?

    private enum Page: String, CaseIterable {
        case explore, works, periods, settings
        var label: MuseumText {
            switch self {
            case .explore: return .explore
            case .works: return .works
            case .periods: return .periods
            case .settings: return .settings
            }
        }
        var icon: String {
            switch self {
            case .explore: return "building.columns"
            case .works: return "photo.on.rectangle"
            case .periods: return "square.3.layers.3d"
            case .settings: return "gearshape"
            }
        }
    }

    private static let palettes = Dictionary(uniqueKeysWithValues: Movement.allCases.map { ($0, MuseumPalette($0)) })

    private var palette: MuseumPalette { Self.palettes[gallery.artwork?.movement ?? .gallery] ?? MuseumPalette(.gallery) }
    private var language: MuseumLanguage { gallery.language }
    private var groups: [Movement] { Movement.allCases.filter { movement in gallery.works.contains { $0.movement == movement } } }
    private var filtered: [Artwork] {
        let needle = query.trimmingCharacters(in: .whitespacesAndNewlines)
        return gallery.works.filter { work in
            (period == nil || period == work.movement) &&
            (needle.isEmpty || [work.title(in: language), work.title, work.artist(in: language), work.artist, language.name(work.movement)].contains { $0.localizedStandardContains(needle) })
        }
    }

    var body: some View {
        VStack(spacing: 0) {
            header
            HStack(spacing: 0) {
                navigation
                Group {
                    switch page {
                    case .explore:
                        if let work = gallery.artwork { exhibit(work) }
                    case .works: collection
                    case .periods: periodList
                    case .settings: settings
                    }
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity)
                .background {
                    ZStack {
                        palette.paper
                        LinearGradient(colors: [.white.opacity(0.24), palette.gold.opacity(0.16)],
                                       startPoint: .topLeading, endPoint: .bottomTrailing)
                    }
                }
            }
        }
        .padding(9)
        .background(palette.base)
        .overlay { MuseumBorder(palette: palette, weight: 2, motifs: 2).padding(5) }
        .environment(\.locale, language.locale)
    }

    private var header: some View {
        ZStack {
            if palette.style == .impressionism,
               let source = gallery.artwork?.preview, let image = GalleryThumbnail.load(source) {
                GeometryReader { proxy in
                    Image(nsImage: image).resizable().scaledToFill()
                        .frame(width: proxy.size.width, height: proxy.size.height).clipped()
                        .overlay(palette.base.opacity(0.43))
                }
                .accessibilityHidden(true)
            }
            MuseumDecoration(palette: palette)
            GeometryReader { proxy in
                let width = min(350, proxy.size.width * 0.29)
                HStack {
                    motifImage("left", width: width, height: proxy.size.height)
                        .opacity(0.78)
                    Spacer(minLength: 0)
                    motifImage("right", width: width, height: proxy.size.height)
                        .opacity(0.78)
                }
            }
            HStack(spacing: 17) {
                Rectangle().fill(palette.gold.opacity(0.6)).frame(height: 1)
                VStack(spacing: 2) {
                    if palette.style == .japanese || palette.style == .chinese {
                        Text(palette.style == .chinese ? "藝術館" : "美術館")
                            .font(.custom(palette.scriptHeading ?? palette.heading, size: 23))
                    }
                    Text(language[palette.style == .artDeco ? .museum : .artScreen])
                        .font(.custom(palette.heading, size: palette.style == .japanese || palette.style == .chinese ? 16 : 27))
                        .tracking(palette.style == .artDeco ? 7 : 1)
                }
                .fixedSize()
                Rectangle().fill(palette.gold.opacity(0.6)).frame(height: 1)
            }
            .padding(.horizontal, 46)
            .foregroundStyle(palette.lightRail ? palette.ink : palette.paper)
        }
        .background(palette.lightRail ? palette.paper : palette.base)
        .frame(height: 58)
    }

    private var navigation: some View {
        VStack(alignment: .leading, spacing: 8) {
            ForEach(Page.allCases, id: \.self) { item in
                Button {
                    if item == .works { period = nil }
                    page = item
                } label: {
                    Label(language[item.label], systemImage: item.icon)
                        .font(.system(size: 11, weight: .medium))
                        .lineLimit(1)
                        .minimumScaleFactor(0.75)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(.vertical, 10)
                        .padding(.horizontal, 6)
                        .background {
                            if page == item {
                                RoundedRectangle(cornerRadius: 5)
                                    .fill(palette.lightRail ? palette.action : palette.paper)
                                    .overlay { MuseumBorder(palette: palette, weight: 1) }
                            }
                        }
                        .foregroundStyle(page == item
                            ? (palette.lightRail ? .white : palette.ink)
                            : (palette.lightRail ? palette.ink : palette.paper))
                }
                .buttonStyle(.plain)
            }
            Spacer(minLength: 0)
            motifImage("rail", width: 86, height: 94)
        }
        .padding(9)
        .frame(width: 108)
        .background(palette.lightRail ? palette.paper : palette.base)
    }

    @ViewBuilder
    private func motifImage(_ role: String, width: CGFloat, height: CGFloat) -> some View {
        if let motif = palette.motif,
           let file = Bundle.main.url(forResource: "motif-\(motif)-\(role)", withExtension: "jpg"),
           let image = GalleryThumbnail.load(file) {
            Image(nsImage: image)
                .resizable().scaledToFill()
                .frame(width: width, height: height)
                .clipped()
                .mask {
                    if role == "left" {
                        LinearGradient(stops: [.init(color: .black, location: 0.52), .init(color: .clear, location: 1)], startPoint: .leading, endPoint: .trailing)
                    } else if role == "right" {
                        LinearGradient(stops: [.init(color: .clear, location: 0), .init(color: .black, location: 0.48)], startPoint: .leading, endPoint: .trailing)
                    } else {
                        LinearGradient(stops: [.init(color: .clear, location: 0), .init(color: .black, location: 0.22), .init(color: .black, location: 0.8), .init(color: .clear, location: 1)], startPoint: .top, endPoint: .bottom)
                    }
                }
                .allowsHitTesting(false)
                .accessibilityHidden(true)
        }
    }

    private func exhibit(_ work: Artwork) -> some View {
        GeometryReader { proxy in
            VStack(spacing: 14) {
                HStack(alignment: .top, spacing: 13) {
                    picture(work)
                    ScrollView {
                        details(work)
                    }
                    .frame(width: min(258, proxy.size.width * 0.39))
                }
                HStack(spacing: 10) {
                    arrow(-1)
                    arrow(1)
                    Spacer(minLength: 6)
                    Button(language[gallery.isApplying ? .applying : .apply], action: gallery.applySelected)
                }
                .disabled(gallery.isApplying)
                .frame(height: 39)
            }
            .padding(12)
        }
        .foregroundStyle(palette.ink)
        .environment(\.colorScheme, .light)
    }

    private func picture(_ work: Artwork, maxPixels: Int = 740) -> some View {
        ZStack {
            palette.base.opacity(work.movement == .chinese ? 0.13 : 0.92)
            if let source = work.preview, let image = GalleryThumbnail.load(source, maxPixels: maxPixels) {
                Image(nsImage: image).resizable().scaledToFit().padding(9).accessibilityLabel(work.title(in: language))
            }
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .padding(work.movement == .chinese ? 5 : 8)
        .background(palette.gold.opacity(0.32))
        .overlay { MuseumBorder(palette: palette, weight: work.movement == .chinese ? 2 : 4) }
        .shadow(color: .black.opacity(0.22), radius: 7, y: 4)
    }

    private func details(_ work: Artwork) -> some View {
        VStack(alignment: .leading, spacing: 13) {
            Text(work.title(in: language)).font(.custom(palette.heading, size: 25)).fixedSize(horizontal: false, vertical: true)
            Text("\(work.artist(in: language)) · \(work.year(in: language))").font(.system(size: 13, design: .serif))
            Text(language.name(work.movement))
                .font(.system(size: 12, weight: .medium))
                .padding(.horizontal, 11).padding(.vertical, 5)
                .background(Capsule().strokeBorder(palette.gold, lineWidth: 1))
            Rectangle().fill(palette.gold.opacity(0.75)).frame(height: 1)
            Text(language[.story]).font(.custom(palette.heading, size: 18))
            Text(work.note(in: language)).font(.system(size: 13, design: .serif)).lineSpacing(3)
                .fixedSize(horizontal: false, vertical: true)
            HStack(alignment: .top, spacing: 14) {
                Link(destination: work.storySource ?? work.museum) { Label(language[.museumRecord], systemImage: "arrow.up.right") }
                if work.museum != work.storySource { Link(language[.imageSource], destination: work.museum) }
            }
            .font(.caption)
            .tint(palette.action)
            if let sources = work.sources, !sources.isEmpty {
                VStack(alignment: .leading, spacing: 6) {
                    Text(language[.sources]).font(.custom(palette.heading, size: 14))
                    ForEach(Array(sources.enumerated()), id: \.element) { index, source in
                        Link(destination: source.url) {
                            Text("\(index + 1). \(source.title). \(Text(source.publisher).italic())")
                                .multilineTextAlignment(.leading)
                                .fixedSize(horizontal: false, vertical: true)
                        }
                    }
                }
                .font(.system(size: 11, design: .serif))
                .tint(palette.action)
            }
            if let message = gallery.message { Text(message).font(.caption) }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(.bottom, 8)
    }

    private func arrow(_ offset: Int) -> some View {
        Button { gallery.move(offset) } label: {
            Image(systemName: offset < 0 ? "chevron.left" : "chevron.right")
                .frame(width: 34, height: 34)
                .background(Circle().strokeBorder(palette.gold))
        }
        .buttonStyle(.plain)
        .accessibilityLabel(language[offset < 0 ? .previous : .next])
    }

    private var collection: some View {
        let filtered = filtered
        return VStack(alignment: .leading, spacing: 13) {
            HStack {
                Text(period.map(language.name) ?? language[.works]).font(.custom(palette.heading, size: 28))
                Spacer()
                TextField(language[.search], text: $query).textFieldStyle(.roundedBorder).frame(width: 240)
            }
            if filtered.isEmpty { Text(language[.empty]).font(.callout) }
            ScrollView {
                LazyVGrid(columns: [GridItem(.adaptive(minimum: 145), spacing: 14)], spacing: 15) {
                    ForEach(filtered) { work in
                        Button {
                            gallery.selected = work.id
                            page = .explore
                        } label: {
                            VStack(alignment: .leading, spacing: 6) {
                                picture(work, maxPixels: 360).frame(height: 100)
                                Text(work.title(in: language)).font(.system(size: 13, weight: .semibold, design: .serif)).lineLimit(2)
                                Text(work.artist(in: language)).font(.caption).lineLimit(1)
                            }
                            .frame(maxWidth: .infinity, alignment: .leading)
                        }
                        .buttonStyle(.plain)
                    }
                }
                .padding(7)
            }
        }
        .padding(22)
        .foregroundStyle(palette.ink)
    }

    private var periodList: some View {
        ScrollView {
            LazyVGrid(columns: [GridItem(.adaptive(minimum: 170), spacing: 14)], spacing: 14) {
                ForEach(groups, id: \.self) { group in
                    Button {
                        period = group
                        query = ""
                        gallery.selected = gallery.works.first { $0.movement == group }?.id
                        page = .works
                    } label: {
                        Text(language.name(group))
                            .font(.custom(group.theme.fontName, size: 17))
                            .frame(maxWidth: .infinity, minHeight: 58)
                            .padding(.horizontal, 8)
                            .foregroundStyle(.white)
                            .background(group.theme.background)
                            .overlay { PeriodFrame(theme: group.theme) }
                    }
                    .buttonStyle(.plain)
                }
            }
            .padding(25)
        }
    }

    private var settings: some View {
        VStack(alignment: .leading, spacing: 15) {
            Text(language[.settings]).font(.custom(palette.heading, size: 31))
            Picker(language[.language], selection: Binding(get: { gallery.language }, set: gallery.setLanguage)) {
                ForEach(MuseumLanguage.allCases, id: \.self) { option in
                    Text(option.displayName).tag(option)
                }
            }
            HStack {
                Button(language[.lockFolder], action: gallery.revealLockFolder).disabled(!gallery.writtenReady)
                Button(language[.wallpaperSettings], action: gallery.openWallpaperSettings)
            }
            Toggle(language[.daily], isOn: Binding(get: { gallery.settings.automatic }, set: gallery.setAutomatic))
            if let next = gallery.settings.nextChange {
                Text("\(language[.scheduled]) \(next.formatted(.dateTime.day().month().year().hour().minute().locale(language.locale)))")
            }
            Toggle(language[.login], isOn: Binding(
                get: { gallery.login == .enabled || gallery.login == .requiresApproval }, set: gallery.setLogin))
            if gallery.login == .requiresApproval {
                Button(language[.allow]) { SMAppService.openSystemSettingsLoginItems() }
            }
            Button(language[.personal]) { gallery.pickPersonalWallpaper() }.disabled(gallery.isApplying)
            if let message = gallery.message { Text(message).font(.caption) }
            Button(language[.quit]) { NSApp.terminate(nil) }
            Spacer()
        }
        .padding(25)
        .frame(maxWidth: .infinity, alignment: .topLeading)
        .foregroundStyle(palette.ink)
        .environment(\.colorScheme, .light)
        .onAppear { gallery.updateLogin() }
    }
}

private struct MuseumBorder: View {
    let palette: MuseumPalette
    let weight: CGFloat
    /// Süslenen köşe sayısı. Pencerede yalnız üst köşeler; alttakiler düğmenin üstüne biner.
    var motifs = 4

    var body: some View {
        Canvas { canvas, size in
            guard size.width > 20, size.height > 20 else { return }
            let bounds = CGRect(origin: .zero, size: size).insetBy(dx: weight, dy: weight)
            let corners = [CGPoint(x: bounds.minX, y: bounds.minY), CGPoint(x: bounds.maxX, y: bounds.minY),
                           CGPoint(x: bounds.minX, y: bounds.maxY), CGPoint(x: bounds.maxX, y: bounds.maxY)]
            let radius: CGFloat = palette.style == .artDeco || palette.style == .chinese ? 0 : 6
            let count = weight >= 2 ? 3 : 2
            for i in 0..<count {
                let margin = CGFloat(i) * max(2, weight)
                let outline = Path(roundedRect: bounds.insetBy(dx: margin, dy: margin), cornerRadius: radius)
                canvas.stroke(outline, with: .color(i == 1 ? palette.base.opacity(0.85) : palette.gold),
                              lineWidth: i == 0 ? weight : 1)
            }
            guard weight >= 2 else { return }
            for (index, origin) in corners.prefix(motifs).enumerated() {
                let dx: CGFloat = index % 2 == 0 ? 1 : -1
                let dy: CGFloat = index < 2 ? 1 : -1
                var motif = Path()
                if palette.lightRail || palette.style == .artDeco || palette.style == .japanese {
                    for i in 1...3 {
                        let step = CGFloat(i) * 5
                        motif.move(to: CGPoint(x: origin.x + dx * 24, y: origin.y + dy * step))
                        motif.addLine(to: CGPoint(x: origin.x + dx * step, y: origin.y + dy * step))
                        motif.addLine(to: CGPoint(x: origin.x + dx * step, y: origin.y + dy * 24))
                    }
                } else {
                    let p = CGPoint(x: origin.x + dx * 9, y: origin.y + dy * 9)
                    motif.move(to: CGPoint(x: p.x + dx * 29, y: p.y))
                    motif.addQuadCurve(to: CGPoint(x: p.x, y: p.y + dy * 29), control: p)
                    motif.addQuadCurve(to: CGPoint(x: p.x + dx * 29, y: p.y), control: CGPoint(x: p.x + dx * 15, y: p.y + dy * 15))
                }
                canvas.stroke(motif, with: .color(palette.gold), lineWidth: 1)
            }
            if palette.lightRail && weight == 2 {
                for y in [bounds.minY + 3, bounds.maxY - 6] {
                    let rod = CGRect(x: bounds.minX - 1, y: y, width: bounds.width + 2, height: 5)
                    canvas.fill(Path(roundedRect: rod, cornerRadius: 2), with: .color(palette.gold))
                }
            }
        }
        .allowsHitTesting(false)
        .accessibilityHidden(true)
    }
}

private struct MuseumDecoration: View {
    let palette: MuseumPalette

    var body: some View {
        Canvas { canvas, size in
            let tint = palette.gold
            switch palette.style {
            case .japanese:
                var waves = Path()
                for row in 0..<3 {
                    for x in stride(from: -15.0, to: size.width + 15, by: 23) {
                        for ring in 0..<3 {
                            let radius = CGFloat(7 + ring * 3)
                            waves.move(to: CGPoint(x: x + radius, y: size.height - CGFloat(row * 8)))
                            waves.addArc(center: CGPoint(x: x, y: size.height - CGFloat(row * 8)),
                                         radius: radius, startAngle: .degrees(0), endAngle: .degrees(180), clockwise: true)
                        }
                    }
                }
                canvas.stroke(waves, with: .color(tint.opacity(0.3)), lineWidth: 0.8)
            case .artDeco:
                var rays = Path()
                for point in [CGPoint(x: 22, y: 0), CGPoint(x: size.width - 22, y: 0)] {
                    for i in -5...5 {
                        rays.move(to: point)
                        rays.addLine(to: CGPoint(x: point.x + CGFloat(i * 12), y: min(78, size.height)))
                    }
                }
                canvas.stroke(rays, with: .color(palette.gold.opacity(0.85)), lineWidth: 1)
            case .ottoman, .persian, .artNouveau, .chinese, .impressionism:
                let startY: CGFloat = 18
                let extent = min(size.width * 0.24, 200)
                for edge in [0.0, size.width] {
                    let sign: CGFloat = edge == 0 ? 1 : -1
                    var branches = Path()
                    branches.move(to: CGPoint(x: edge, y: startY))
                    branches.addQuadCurve(to: CGPoint(x: edge + sign * extent, y: startY),
                                          control: CGPoint(x: edge + sign * extent * 0.5, y: startY + 38))
                    canvas.stroke(branches, with: .color(tint.opacity(0.58)), lineWidth: 1.25)
                    for i in 1...6 {
                        let x = edge + CGFloat(i) * sign * extent / 7
                        let y = startY + (i % 2 == 0 ? 14 : 25)
                        let red = palette.style == .chinese || palette.style == .ottoman || palette.style == .persian
                        let blossom = red ? palette.action : palette.gold
                        for petal in 0..<5 {
                            let angle = Double(petal) * 2 * .pi / 5
                            let petalRect = CGRect(x: x + cos(angle) * 4 - 2.5, y: y + sin(angle) * 4 - 2.5, width: 5, height: 5)
                            canvas.fill(Path(ellipseIn: petalRect), with: .color(blossom.opacity(0.9)))
                            canvas.stroke(Path(ellipseIn: petalRect), with: .color(tint.opacity(0.56)), lineWidth: 0.55)
                        }
                    }
                }
            case .baroque, .renaissance:
                do {
                    for edge in [0.0, size.width] {
                        let side: CGFloat = edge == 0 ? 1 : -1
                        var fold = Path()
                        fold.move(to: CGPoint(x: edge, y: 0))
                        fold.addLine(to: CGPoint(x: edge + side * min(120, size.width / 2), y: 0))
                        fold.addQuadCurve(to: CGPoint(x: edge, y: size.height), control: CGPoint(x: edge + side * 21, y: size.height * 0.46))
                        fold.closeSubpath()
                        canvas.fill(fold, with: .color(palette.action.opacity(0.84)))
                        canvas.stroke(fold, with: .color(palette.gold.opacity(0.65)), lineWidth: 1)
                    }
                }
            default:
                for edge in [CGFloat(0), size.width] {
                    let inward: CGFloat = edge == 0 ? 1 : -1
                    let width = min(165, size.width * 0.21)
                    func point(_ x: CGFloat, _ y: CGFloat) -> CGPoint {
                        CGPoint(x: edge + inward * x * width, y: y * size.height)
                    }
                    var motif = Path()
                    switch palette.style {
                    case .classical, .neoclassical, .realism:
                        for column in 0..<5 {
                            let x = CGFloat(column) * 0.15 + 0.08
                            motif.move(to: point(x, 0.17))
                            motif.addLine(to: point(x, 0.86))
                            motif.move(to: point(x - 0.04, 0.18))
                            motif.addLine(to: point(x + 0.04, 0.18))
                        }
                        for y in [CGFloat(0.12), 0.89] {
                            motif.move(to: point(0, y))
                            motif.addLine(to: point(0.76, y))
                        }
                    case .medieval, .byzantine, .symbolism:
                        for index in 0..<4 {
                            let x = CGFloat(index) * 0.19 + 0.06
                            motif.move(to: point(x, 0.9))
                            motif.addQuadCurve(to: point(x + 0.09, 0.18), control: point(x, 0.40))
                            motif.addQuadCurve(to: point(x + 0.18, 0.9), control: point(x + 0.18, 0.40))
                        }
                    case .cubism, .abstraction, .futurism, .expressionism, .dada:
                        for index in 0..<5 {
                            let x = CGFloat(index) * 0.16
                            motif.move(to: point(x, 0.03))
                            motif.addLine(to: point(x + 0.27, 0.83))
                            motif.addLine(to: point(x + 0.04, 0.63))
                            motif.addLine(to: point(x + 0.19, 0.11))
                        }
                    case .fauvism, .neoimpressionism, .postimpressionism, .popArt:
                        for index in 0..<22 {
                            let x = CGFloat((index * 23) % 89) / 100
                            let y = CGFloat((index * 31) % 83 + 7) / 100
                            let center = point(x, y)
                            let radius: CGFloat = palette.style == .popArt ? 4 : 2.4
                            motif.addEllipse(in: CGRect(x: center.x - radius, y: center.y - radius, width: radius * 2, height: radius * 2))
                        }
                    case .rococo, .mannerism, .preraphaelite, .romanticism, .surrealism:
                        for index in 0..<4 {
                            let x = CGFloat(index) * 0.12
                            motif.move(to: point(x, 0.13))
                            motif.addCurve(to: point(x + 0.48, 0.73),
                                           control1: point(x + 0.45, 0.05), control2: point(x + 0.11, 0.95))
                        }
                    default:
                        motif.move(to: point(0.05, 0.78))
                        motif.addLine(to: point(0.7, 0.78))
                    }
                    canvas.stroke(motif, with: .color(tint.opacity(0.48)), lineWidth: 1.1)
                }
            }
        }
        .allowsHitTesting(false)
        .accessibilityHidden(true)
    }
}
